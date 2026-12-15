using System;
using System.IO;
using System.Linq;
using LifeSim.Editor.World;
using LifeSim.Gameplay.World;
using LifeSim.Infrastructure.Content;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class CityLayoutTests
	{
		[Test]
		public void WillowbrookDefinesSeventeenLotsAndSeparatesTheDuplexUnits()
		{
			CityLayoutData layout = ReadWillowbrook();
			Assert.IsEmpty(CityLayoutAuthoring.Validate(layout));

			CityDefinition city = layout.ToDefinition();
			Assert.AreEqual("town_willowbrook", city.Id);
			Assert.AreEqual(17, city.Lots.Count);
			Assert.AreEqual(14, city.Lots.Sum(lot => lot.Dwellings.Count));
			LotDefinition duplex = city.Lots.Single(lot => lot.Id.EndsWith(".h04", StringComparison.Ordinal));
			CollectionAssert.AreEquivalent(new[] { "town_willowbrook.h04.a", "town_willowbrook.h04.b" },
				duplex.Dwellings.Select(unit => unit.Id));

			LotDefinition first = city.Lots.Single(lot => lot.Id.EndsWith(".h01", StringComparison.Ordinal));
			LotDefinition second = city.Lots.Single(lot => lot.Id.EndsWith(".h06", StringComparison.Ordinal));
			Assert.AreEqual(first.Kind, second.Kind);
			string firstObject = WorldLayoutId.Append(first.Dwellings[0].Id, "bed");
			string secondObject = WorldLayoutId.Append(second.Dwellings[0].Id, "bed");

			Assert.AreNotEqual(firstObject, secondObject);
			Assert.AreNotEqual(WorldLayoutId.Append(firstObject, "sleep"), WorldLayoutId.Append(secondObject, "sleep"));
		}

		[Test]
		public void ValidationRejectsBrokenReferencesOverlapsAndDuplicateSlots()
		{
			CityLayoutData layout = ReadWillowbrook();
			layout.lots[0].dwellings[0].housing = "missing_housing";
			layout.lots[0].entrances[0].roadEdge = 0;
			layout.lots[0].labelKey = "missing.layout.label";
			layout.lots[1].bounds = layout.lots[0].bounds;
			layout.lots[0].objects = new[]
			{
				new LayoutObject
				{
					id = "bed",
					unitId = "home",
					definitionId = "bed_basic",
					slots = new[] { "sleep", "sleep" }
				}
			};

			string errors = string.Join("\n", CityLayoutAuthoring.Validate(layout));

			StringAssert.Contains("housing or edition", errors);
			StringAssert.Contains("overlaps another lot or road", errors);
			StringAssert.Contains("must connect its lot frontage", errors);
			StringAssert.Contains("incomplete localization key", errors);
			StringAssert.Contains("Duplicate layout ID: town_willowbrook.h01.home.bed.sleep", errors);
		}

		[Test]
		public void ExportUpdatesInPlaceAndRefusesManuallyChangedOutput()
		{
			CityLayoutData layout = ReadWillowbrook();
			layout.cityId = "city_test_" + Guid.NewGuid().ToString("N");
			string blueprintPath = "Assets/_Project/Tests/EditMode/" + layout.cityId + ".json";
			string generatedPath = CityLayoutAuthoring.OutputFolder + "/" + layout.cityId + ".asset";

			try
			{
				TextAsset blueprint = WriteBlueprint(blueprintPath, layout);
				CityLayoutAsset asset = CityLayoutAuthoring.Export(blueprint);
				string guid = AssetDatabase.AssetPathToGUID(generatedPath);
				string initialId = asset.ReadLayout().ToDefinition().Lots[0].Dwellings[0].Id;
				string initialManifest = asset.Manifest;

				Assert.AreEqual(initialManifest, CityLayoutAuthoring.Export(blueprint).Manifest);

				layout.layoutVersion++;
				blueprint = WriteBlueprint(blueprintPath, layout);
				asset = CityLayoutAuthoring.Export(blueprint);

				Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(generatedPath));
				Assert.AreEqual(initialId, asset.ReadLayout().ToDefinition().Lots[0].Dwellings[0].Id);
				Assert.AreEqual(layout.layoutVersion, asset.ReadLayout().layoutVersion);

				asset.SetExport(asset.SourceGuid, asset.ExportHash, asset.Manifest + "\n");
				Assert.Throws<InvalidOperationException>(() => CityLayoutAuthoring.Export(blueprint));
			}
			finally
			{
				AssetDatabase.DeleteAsset(generatedPath);
				AssetDatabase.DeleteAsset(blueprintPath);
			}
		}

		private static CityLayoutData ReadWillowbrook()
		{
			return CityLayoutAuthoring.Read(AssetDatabase.LoadAssetAtPath<TextAsset>(CityLayoutAuthoring.WillowbrookPath));
		}

		private static TextAsset WriteBlueprint(string path, CityLayoutData layout)
		{
			File.WriteAllText(path, JsonUtility.ToJson(layout));
			AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

			return AssetDatabase.LoadAssetAtPath<TextAsset>(path);
		}
	}
}
