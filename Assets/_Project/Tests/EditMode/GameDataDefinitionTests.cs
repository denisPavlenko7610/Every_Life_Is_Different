using System;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Domain.Content;
using LifeSim.Editor.Content;
using LifeSim.Infrastructure.Content;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class GameDataDefinitionTests
	{
		[Test]
		public void LoaderCreatesDefinitionsAndFiltersActionsByEdition()
		{
			GameDataDefinitionsAsset asset = CreateAsset(
				Row(GameDataCatalogKind.Items, "bed_basic",
					"name_en", "Simple bed",
					"name_ru", "Простая кровать",
					"category", "bed",
					"price", "180",
					"quality", "1",
					"comfort", "0",
					"footprint_w_m", "1",
					"footprint_d_m", "2",
					"placement", "floor",
					"actions", "sleep;work_shift",
					"edition", "full"),
				Row(GameDataCatalogKind.Food, "bread",
					"name_en", "Bread",
					"name_ru", "Хлеб",
					"kind", "ingredient",
					"price", "3",
					"hunger", "10",
					"shelf_days", "4",
					"edition", "demo"),
				Row(GameDataCatalogKind.Food, "toast",
					"name_en", "Toast",
					"name_ru", "Тост",
					"kind", "meal",
					"price", "4",
					"hunger", "30",
					"edition", "demo"),
				Row(GameDataCatalogKind.Recipes, "make_toast",
					"name_en", "Toast",
					"name_ru", "Тост",
					"ingredients", "bread:1",
					"output", "toast:1",
					"skill_min", "0",
					"minutes", "5",
					"equipment", "bed_basic",
					"edition", "demo"),
				Row(GameDataCatalogKind.Actions, "sleep",
					"name_en", "Sleep",
					"name_ru", "Спать",
					"minutes", "480",
					"effects", "energy:+85",
					"edition", "demo"),
				Row(GameDataCatalogKind.Actions, "work_shift",
					"name_en", "Work shift",
					"name_ru", "Рабочая смена",
					"minutes", "0",
					"effects", "money:+999",
					"edition", "full"),
				Row(GameDataCatalogKind.Parameters, "needs.start",
					"system", "needs",
					"key", "start",
					"value", "75",
					"unit", "percent",
					"status", "PROPOSED",
					"value_type", "decimal",
					"min_value", "0",
					"max_value", "100",
					"edition", "both",
					"integration_status", "not_implemented"));

			try
			{
				string fingerprintBeforeLoad = asset.CurrentFingerprint;
				GameDataCatalog catalog = GameDataDefinitionLoader.Load(asset);

				Assert.IsTrue(catalog.TryGetItem("bed_basic", out ItemDefinition item));
				Assert.AreEqual(18000, item.PriceMinorUnits);
				Assert.AreEqual(1, catalog.GetAvailableActionsForItem("bed_basic", GameEdition.Demo).Count);
				Assert.AreEqual("sleep", catalog.GetAvailableActionsForItem("bed_basic", GameEdition.Demo)[0].Id);
				Assert.AreEqual(2, catalog.GetAvailableActionsForItem("bed_basic", GameEdition.Full).Count);
				Assert.IsTrue(catalog.TryGetAction("work_shift", out ActionDefinition action));
				Assert.AreEqual("money:+999", action.EffectHint);
				Assert.IsTrue(catalog.TryGetParameter("needs", "start", out ParameterDefinition parameter));
				Assert.AreEqual(75m, parameter.Value);
				Assert.IsTrue(catalog.TryGetRecipe("make_toast", out RecipeDefinition recipe));
				Assert.AreEqual(1, recipe.Ingredients[0].Quantity);
				Assert.AreEqual(fingerprintBeforeLoad, asset.CurrentFingerprint);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(asset);
			}
		}

		[Test]
		public void LoaderRejectsDanglingRecipeReferences()
		{
			GameDataDefinitionsAsset asset = CreateAsset(
				Row(GameDataCatalogKind.Recipes, "make_ghost",
					"name_en", "Ghost",
					"name_ru", "Призрак",
					"ingredients", "missing_food:1",
					"output", "missing_food:1",
					"skill_min", "0",
					"minutes", "5",
					"edition", "demo"));

			try
			{
				ArgumentException exception = Assert.Throws<ArgumentException>(() => GameDataDefinitionLoader.Load(asset));
				StringAssert.Contains("missing definition 'missing_food'", exception.Message);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(asset);
			}
		}

		[Test]
		public void LoaderRejectsPricesThatCannotUseMinorUnits()
		{
			GameDataDefinitionsAsset asset = CreateAsset(
				Row(GameDataCatalogKind.Food, "food",
					"name_en", "Food",
					"name_ru", "Еда",
					"kind", "meal",
					"price", "1.235",
					"hunger", "10",
					"edition", "demo"));

			try
			{
				FormatException exception = Assert.Throws<FormatException>(() => GameDataDefinitionLoader.Load(asset));
				StringAssert.Contains("whole minor currency units", exception.Message);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(asset);
			}
		}

		[Test]
		public void ParameterSetKeepsCompositeKeysUnambiguous()
		{
			ParameterSet parameters = new ParameterSet(new[]
			{
				new ParameterDefinition("a", "b.c", 1m, string.Empty, string.Empty, string.Empty, null, null, "both", string.Empty),
				new ParameterDefinition("a.b", "c", 2m, string.Empty, string.Empty, string.Empty, null, null, "both", string.Empty)
			});

			Assert.IsTrue(parameters.TryGet("a", "b.c", out ParameterDefinition first));
			Assert.IsTrue(parameters.TryGet("a.b", "c", out ParameterDefinition second));
			Assert.AreEqual(1m, first.Value);
			Assert.AreEqual(2m, second.Value);
		}

		[Test]
		public void ImportPlanUpsertsWithoutDeletingAndIsIdempotent()
		{
			GameDataDefinitionsAsset asset = CreateAsset(
				Row(GameDataCatalogKind.Items, "old_item", "category", "decor", "price", "10"),
				Row(GameDataCatalogKind.Items, "updated_item", "category", "decor", "price", "10"));
			List<GameDataDefinitionRow> incoming = new List<GameDataDefinitionRow>
			{
				Row(GameDataCatalogKind.Items, "updated_item", "category", "furniture", "price", "12"),
				Row(GameDataCatalogKind.Items, "new_item", "category", "food", "price", "5")
			};

			try
			{
				GameDataDefinitionUpsertPlan first = GameDataDefinitionImporter.BuildUpsertPlan(asset.Rows, incoming);

				Assert.AreEqual(1, first.Added);
				Assert.AreEqual(1, first.Updated);
				Assert.AreEqual(1, first.Retained);
				Assert.AreEqual(3, first.Rows.Count);

				asset.ReplaceImportedRows(first.Rows);
				GameDataDefinitionUpsertPlan second = GameDataDefinitionImporter.BuildUpsertPlan(asset.Rows, incoming);

				Assert.AreEqual(0, second.Added);
				Assert.AreEqual(0, second.Updated);
				Assert.AreEqual(2, second.Unchanged);
				Assert.AreEqual(1, second.Retained);
				Assert.AreEqual(3, second.Rows.Count);
				Assert.IsTrue(asset.IsUntouchedImportedAsset);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(asset);
			}
		}

		[Test]
		public void ImportPlanReportsCsvValidationErrorsWithExactRowAndField()
		{
			Dictionary<string, string> data = GameDataValidatorTests.Baseline();
			data["Items"] = "id,name_en,name_ru,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition\nbed_basic,Bed,Кровать,bed,-1,1,0,1,2,floor,sleep,demo\n";

			GameDataDefinitionImportPlan plan = GameDataDefinitionImporter.CreatePlan(GameDataSet.FromTexts(data, null), null);

			Assert.IsFalse(plan.CanApply);
			Assert.IsTrue(plan.Validation.Findings.Any(finding => finding.File == "Items.csv" && finding.Line == 2 && finding.Field == "price"));
		}

		private static GameDataDefinitionsAsset CreateAsset(params GameDataDefinitionRow[] rows)
		{
			GameDataDefinitionsAsset asset = ScriptableObject.CreateInstance<GameDataDefinitionsAsset>();
			asset.ReplaceImportedRows(rows);

			return asset;
		}

		private static GameDataDefinitionRow Row(GameDataCatalogKind catalog, string id, params string[] nameValues)
		{
			if (nameValues.Length % 2 != 0)
			{
				throw new ArgumentException("Expected name/value pairs.", nameof(nameValues));
			}

			List<GameDataDefinitionField> fields = new List<GameDataDefinitionField>();

			for (int index = 0; index < nameValues.Length; index += 2)
			{
				fields.Add(new GameDataDefinitionField(nameValues[index], nameValues[index + 1]));
			}

			return new GameDataDefinitionRow(catalog, id, fields);
		}
	}
}
