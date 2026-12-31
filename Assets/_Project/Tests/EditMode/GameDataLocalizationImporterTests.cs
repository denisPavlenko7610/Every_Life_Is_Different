using System;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Editor.Content.Localization;
using NUnit.Framework;
using UnityEditor;

namespace LifeSim.Tests
{
	public sealed class GameDataLocalizationImporterTests
	{
		private static readonly string[] LocaleCodes =
		{
			"en", "ru", "uk", "zh_cn", "es", "pt_br", "de", "fr", "ja", "pl", "ko", "tr", "zh_tw"
		};

		private static readonly string[] RequiredContentKeys =
		{
			"action.sleep.name",
			"item.bed_basic.name"
		};

		[Test]
		public void ValidSourceMapsAllThirteenLocalesAndReviewedContentNames()
		{
			GameDataLocalizationImportPlan plan = CreatePlan(CreateSource());

			Assert.IsTrue(plan.CanApply, plan.ToText());
			Assert.AreEqual(8, plan.Entries.Count);
			Assert.AreEqual(LocaleCodes.Length, FindEntry(plan, "common.cancel").Values.Count);
			Assert.AreEqual("zh-CN", FindValue(FindEntry(plan, "common.cancel"), "zh-CN").LocaleCode);
			Assert.AreEqual("pt-BR", FindValue(FindEntry(plan, "common.cancel"), "pt-BR").LocaleCode);
			Assert.IsTrue(plan.Entries.Any(entry => entry.Key == "action.sleep.name"));
			Assert.IsTrue(plan.Entries.Any(entry => entry.Key == "item.bed_basic.name"));
		}

		[Test]
		public void ProjectSourcesProvideCompleteThirteenLocaleTextForTask019Labels()
		{
			string[] requiredKeys =
			{
				"action.sleep.name", "action.sit.name", "action.take_food.name", "action.nap.name", "action.relax.name",
				"action.store_food.name", "action.wash_dishes.name", "action.shower.name", "action.use_toilet.name",
				"action.wash_hands.name", "action.play_game.name", "action.watch_tv.name", "action.read.name", "action.eat.name",
				"action.prepare_food.name", "item.armchair_basic.name", "item.chair_office.name", "item.chair_padded.name",
				"item.counter_basic.name", "item.sink_kitchen.name", "item.sink_bath.name", "item.shower_basic.name",
				"item.toilet_basic.name", "item.computer_basic.name", "item.tv_basic.name", "item.bookshelf_basic.name"
			};
			GameDataLocalizationImportPlan plan = GameDataLocalizationImporter.CreatePlanForRequiredKeys(requiredKeys);

			Assert.IsTrue(plan.CanApply, plan.ToText());

			foreach (string key in requiredKeys)
			{
				GameDataLocalizationEntry entry = FindEntry(plan, key);
				Assert.AreEqual(LocaleCodes.Length, entry.Values.Count, key);
				CollectionAssert.AreEquivalent(
					new[] { "en", "ru", "uk", "zh-CN", "es", "pt-BR", "de", "fr", "ja", "pl", "ko", "tr", "zh-TW" },
					entry.Values.Select(value => value.LocaleCode),
					key);

				foreach (GameDataLocalizationValue value in entry.Values)
				{
					Assert.IsFalse(string.IsNullOrWhiteSpace(value.LocaleCode), key);
					Assert.IsFalse(string.IsNullOrWhiteSpace(value.Value), key + " [" + value.LocaleCode + "]");
				}
			}
		}

		[Test]
		public void DuplicateKeysAndEmptyTranslationsBlockPlan()
		{
			Dictionary<string, string> source = CreateSource(emptyRussianTranslation: true, duplicateUiKey: true);
			GameDataLocalizationImportPlan plan = CreatePlan(source);

			Assert.IsFalse(plan.CanApply);
			Assert.IsTrue(plan.Issues.Any(issue => issue.Code == "LOC005"));
			Assert.IsTrue(plan.Issues.Any(issue => issue.Code == "LOC008"));
		}

		[Test]
		public void MissingLocaleColumnBlocksPlan()
		{
			GameDataLocalizationImportPlan plan = CreatePlan(CreateSource(missingLocaleColumn: "zh_tw"));

			Assert.IsFalse(plan.CanApply);
			Assert.IsTrue(plan.Issues.Any(issue => issue.Code == "LOC003" && issue.Message.Contains("zh_tw")));
		}

		[Test]
		public void MismatchedAndMalformedPlaceholdersBlockPlan()
		{
			GameDataLocalizationImportPlan mismatchPlan = CreatePlan(CreateSource(placeholderMismatchLocale: "ru"));
			GameDataLocalizationImportPlan malformedPlan = CreatePlan(CreateSource(malformedPlaceholderLocale: "ja"));

			Assert.IsTrue(mismatchPlan.Issues.Any(issue => issue.Code == "LOC010"));
			Assert.IsTrue(malformedPlan.Issues.Any(issue => issue.Code == "LOC009"));
		}

		[Test]
		public void ContentNameWithoutTextRowBlocksRuntimeCoverage()
		{
			Dictionary<string, string> source = CreateSource(omitContentRows: true);
			GameDataLocalizationImportPlan plan = CreatePlan(source);

			Assert.IsFalse(plan.CanApply);
			Assert.IsFalse(plan.Entries.Any(entry => entry.Key == "action.sleep.name"));
			Assert.IsTrue(plan.Issues.Any(issue => issue.Code == "LOC012" && issue.Key == "action.sleep.name"));
		}

		[Test]
		public void MissingRuntimeKeyBlocksPlan()
		{
			Dictionary<string, string> source = CreateSource();
			GameDataLocalizationImportPlan plan = GameDataLocalizationImporter.CreatePlanFromTexts(
				source,
				new[] { "action.sleep.name", "item.bed_basic.name", "action.unknown.name" });

			Assert.IsFalse(plan.CanApply);
			Assert.IsTrue(plan.Issues.Any(issue => issue.Code == "LOC012" && issue.Key == "action.unknown.name"));
		}

		[Test]
		public void FingerprintIsDeterministicAndDetectsEditedValues()
		{
			GameDataLocalizationImportPlan plan = CreatePlan(CreateSource());
			GameDataLocalizationImportPlan repeatedPlan = CreatePlan(CreateSource());
			List<GameDataLocalizationEntry> editedEntries = new List<GameDataLocalizationEntry>(plan.Entries);
			GameDataLocalizationEntry original = FindEntry(plan, "common.cancel");
			List<GameDataLocalizationValue> editedValues = new List<GameDataLocalizationValue>(original.Values);
			GameDataLocalizationValue firstValue = editedValues[0];
			editedValues[0] = new GameDataLocalizationValue(firstValue.LocaleCode, firstValue.Value + " edited", firstValue.IsSmart);
			int entryIndex = editedEntries.FindIndex(entry => entry.Key == original.Key);
			editedEntries[entryIndex] = new GameDataLocalizationEntry(original.Key, editedValues.AsReadOnly());
			string unchangedFingerprint = GameDataLocalizationFingerprint.Compute(plan.Entries);
			string editedFingerprint = GameDataLocalizationFingerprint.Compute(editedEntries);

			Assert.AreEqual(plan.ContentFingerprint, unchangedFingerprint);
			Assert.AreEqual(plan.ContentFingerprint, repeatedPlan.ContentFingerprint);
			Assert.AreNotEqual(unchangedFingerprint, editedFingerprint);
			Assert.IsTrue(GameDataLocalizationImporter.IsGeneratedTableUnmodified(unchangedFingerprint, unchangedFingerprint));
			Assert.IsFalse(GameDataLocalizationImporter.IsGeneratedTableUnmodified(unchangedFingerprint, editedFingerprint));
			Assert.IsFalse(GameDataLocalizationImporter.IsGeneratedTableUnmodified(string.Empty, unchangedFingerprint));
		}

		[Test]
		public void ProjectDryRunDoesNotChangeAssetPaths()
		{
			string[] before = AssetDatabase.GetAllAssetPaths();
			GameDataLocalizationImportPlan plan = GameDataLocalizationImporter.CreateProjectPlan();
			string[] after = AssetDatabase.GetAllAssetPaths();

			TestContext.WriteLine(plan.ToText());
			CollectionAssert.AreEquivalent(before, after);
			Assert.IsTrue(plan.CanApply, plan.ToText());
		}

		[Test]
		public void InvalidPlanCannotBeAppliedOrCreateAssets()
		{
			GameDataLocalizationImportPlan plan = CreatePlan(CreateSource(omitContentRows: true));
			string[] before = AssetDatabase.GetAllAssetPaths();

			Assert.Throws<InvalidOperationException>(() => GameDataLocalizationImporter.Apply(plan));
			CollectionAssert.AreEquivalent(before, AssetDatabase.GetAllAssetPaths());
		}

		private static GameDataLocalizationImportPlan CreatePlan(Dictionary<string, string> source)
		{
			return GameDataLocalizationImporter.CreatePlanFromTexts(source, RequiredContentKeys);
		}

		private static Dictionary<string, string> CreateSource(
			bool omitContentRows = false,
			bool emptyRussianTranslation = false,
			bool duplicateUiKey = false,
			string missingLocaleColumn = null,
			string placeholderMismatchLocale = null,
			string malformedPlaceholderLocale = null)
		{
			List<string> uiHeader = new List<string> { "key" };
			List<string> contentHeader = new List<string> { "key" };

			foreach (string locale in LocaleCodes)
			{
				if (locale == missingLocaleColumn)
				{
					continue;
				}

				uiHeader.Add(locale);
				contentHeader.Add(locale);
			}

			List<string> uiRows = new List<string>();
			string[] uiKeys =
			{
				"status.approach",
				"common.cancel",
				"msg.slot_occupied",
				"msg.approach_timeout",
				"msg.unreachable",
				"format.demo"
			};

			foreach (string key in uiKeys)
			{
				List<string> row = new List<string> { key };

				foreach (string locale in LocaleCodes)
				{
					if (locale == missingLocaleColumn)
					{
						continue;
					}

					string value = key == "format.demo" ? "Value {0}" : key + " " + locale;

					if (key == "format.demo" && locale == placeholderMismatchLocale)
					{
						value = "Value {1}";
					}

					if (key == "format.demo" && locale == malformedPlaceholderLocale)
					{
						value = "Value {0";
					}

					if (key == "common.cancel" && locale == "ru" && emptyRussianTranslation)
					{
						value = string.Empty;
					}

					row.Add(value);
				}

				uiRows.Add(ToCsvRow(row));
			}

			if (duplicateUiKey)
			{
				uiRows.Add(uiRows[1]);
			}

			return new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "UIStrings", string.Join("\n", new[] { ToCsvRow(uiHeader) }.Concat(uiRows)) },
				{ "Actions", CreateContentTable(contentHeader, "action.sleep.name", "Sleep", omitContentRows, missingLocaleColumn) },
				{ "Items", CreateContentTable(contentHeader, "item.bed_basic.name", "Simple bed", omitContentRows, missingLocaleColumn) },
				{ "Food", CreateContentTable(contentHeader, "food.bread.name", "Bread", omitContentRows, missingLocaleColumn) },
				{ "Recipes", CreateContentTable(contentHeader, "recipe.make_sandwich.name", "Sandwich", omitContentRows, missingLocaleColumn) }
			};
		}

		private static string CreateContentTable(List<string> header, string key, string name, bool omitRow, string missingLocaleColumn)
		{
			List<string> lines = new List<string> { ToCsvRow(header) };

			if (!omitRow)
			{
				List<string> row = new List<string> { key };

				foreach (string locale in LocaleCodes)
				{
					if (locale != missingLocaleColumn)
					{
						row.Add(name + " " + locale);
					}
				}

				lines.Add(ToCsvRow(row));
			}

			return string.Join("\n", lines);
		}

		private static string ToCsvRow(IReadOnlyList<string> cells)
		{
			string[] escaped = new string[cells.Count];

			for (int index = 0; index < cells.Count; index++)
			{
				string value = cells[index] ?? string.Empty;

				if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
				{
					value = "\"" + value.Replace("\"", "\"\"") + "\"";
				}

				escaped[index] = value;
			}

			return string.Join(",", escaped);
		}

		private static GameDataLocalizationEntry FindEntry(GameDataLocalizationImportPlan plan, string key)
		{
			return plan.Entries.First(entry => entry.Key == key);
		}

		private static GameDataLocalizationValue FindValue(GameDataLocalizationEntry entry, string localeCode)
		{
			return entry.Values.First(value => value.LocaleCode == localeCode);
		}
	}
}