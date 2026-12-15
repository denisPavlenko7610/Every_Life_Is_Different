using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LifeSim.Application.Text;
using LifeSim.Editor.Content;
using LifeSim.Gameplay.World;
using LifeSim.Infrastructure.Content;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.World
{
	public static class CityLayoutAuthoring
	{
		public const string WillowbrookPath = "Assets/_Project/Editor/World/Willowbrook.json";
		public const string OutputFolder = "Assets/_Project/Content/World";
		private const string CatalogDirectory = "Docs/Docs/GameData";
		private static readonly string[] ResidentialKinds = { "a", "b", "c", "d" };
		private static readonly string[] PublicKinds = { "park", "cafe", "market", "office", "garden" };

		public static CityLayoutData Read(TextAsset blueprint)
		{
			if (blueprint == null)
			{
				throw new ArgumentException("Choose a city blueprint.", nameof(blueprint));
			}

			return JsonUtility.FromJson<CityLayoutData>(blueprint.text)
				?? throw new ArgumentException("The blueprint is empty.", nameof(blueprint));
		}

		public static IReadOnlyList<string> Validate(CityLayoutData city)
		{
			List<string> errors = new List<string>();

			if (city == null || city.layoutVersion < 1 || !city.bounds.ToBounds().HasArea
				|| city.lots == null || city.lots.Length == 0 || city.roads == null || city.roads.Length == 0)
			{
				errors.Add("City needs a positive version, valid bounds, roads and lots.");

				return errors;
			}

			CsvTable housing = ReadCatalog("Housing");
			CsvTable items = ReadCatalog("Items");
			CsvTable housingText = ReadCatalog("Texts/Housing");
			CsvTable uiText = ReadCatalog("Texts/UIStrings");
			HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
			string cityId = RegisterId(null, city.cityId, ids, errors);
			TownBounds bounds = city.bounds.ToBounds();
			List<TownBounds> lots = new List<TownBounds>();
			List<TownBounds> entrances = new List<TownBounds>();

			foreach (LayoutRectangle road in city.roads)
			{
				if (!road.ToBounds().HasArea || !bounds.Contains(road.ToBounds()))
				{
					errors.Add("Road corridor exceeds the city bounds or has no area.");
				}
			}

			foreach (LayoutLot lot in city.lots)
			{
				if (lot == null)
				{
					errors.Add("Missing lot data.");
					continue;
				}

				string lotId = RegisterId(cityId, lot.id, ids, errors);
				TownBounds lotBounds = lot.bounds.ToBounds();

				if (!lotBounds.HasArea || !bounds.Contains(lotBounds)
					|| lots.Any(lotBounds.Overlaps) || city.roads.Any(road => lotBounds.Overlaps(road.ToBounds())))
				{
					errors.Add(lotId + " has invalid bounds or overlaps another lot or road.");
				}

				lots.Add(lotBounds);
				ValidateLot(lot, lotId, ids, housing, housingText, uiText, items, errors);

				foreach (LayoutEntrance entrance in lot.entrances ?? Array.Empty<LayoutEntrance>())
				{
					if (entrance == null)
					{
						errors.Add(lotId + " has a missing entrance.");
						continue;
					}

					string entranceId = RegisterId(lotId, entrance.id, ids, errors);
					LayoutRectangle rectangle = entrance.Corridor(lot.bounds);
					TownBounds corridor = rectangle.ToBounds();
					bool northSouth = entrance.side == "n" || entrance.side == "s";
					bool alongFrontage = northSouth
						? rectangle.minX >= lot.bounds.minX && rectangle.maxX <= lot.bounds.maxX
						: rectangle.minZ >= lot.bounds.minZ && rectangle.maxZ <= lot.bounds.maxZ;

					if (!corridor.HasArea || !bounds.Contains(corridor) || !alongFrontage
						|| !city.roads.Any(road => entrance.Connects(rectangle, road))
						|| city.roads.Any(road => corridor.Overlaps(road.ToBounds()))
						|| city.lots.Any(other => other != null && corridor.Overlaps(other.bounds.ToBounds()))
						|| entrances.Any(corridor.Overlaps))
					{
						errors.Add(entranceId + " must connect its lot frontage to a road without overlaps.");
					}

					entrances.Add(corridor);
				}
			}

			return errors;
		}

		public static CityLayoutAsset Export(TextAsset blueprint)
		{
			CityLayoutData city = Read(blueprint);
			IReadOnlyList<string> errors = Validate(city);

			if (errors.Count > 0)
			{
				throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
			}

			string sourceGuid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(blueprint));

			if (string.IsNullOrEmpty(sourceGuid))
			{
				throw new InvalidOperationException("Import the blueprint as a project TextAsset before exporting.");
			}

			string path = OutputFolder + "/" + city.cityId + ".asset";
			string manifest = JsonUtility.ToJson(city, true);
			string hash = Hash128.Compute(manifest).ToString();
			CityLayoutAsset asset = AssetDatabase.LoadAssetAtPath<CityLayoutAsset>(path);

			if (asset == null)
			{
				if (File.Exists(path) || !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path)))
				{
					throw new InvalidOperationException("The generated path is already occupied: " + path);
				}

				if (!AssetDatabase.IsValidFolder(OutputFolder))
				{
					AssetDatabase.CreateFolder("Assets/_Project/Content", "World");
				}

				asset = ScriptableObject.CreateInstance<CityLayoutAsset>();
				asset.SetExport(sourceGuid, hash, manifest);
				AssetDatabase.CreateAsset(asset, path);
			}
			else
			{
				if (asset.SourceGuid != sourceGuid || asset.ExportHash != Hash128.Compute(asset.Manifest).ToString())
				{
					throw new InvalidOperationException("The existing asset was edited or belongs to another blueprint: " + path);
				}

				if (asset.Manifest == manifest)
				{
					return asset;
				}

				if (asset.ReadLayout().layoutVersion > city.layoutVersion)
				{
					throw new InvalidOperationException("Layout version cannot decrease.");
				}

				Undo.RecordObject(asset, "Export city layout");
				asset.SetExport(sourceGuid, hash, manifest);
				EditorUtility.SetDirty(asset);
			}

			AssetDatabase.SaveAssetIfDirty(asset);

			return asset;
		}

		private static void ValidateLot(LayoutLot lot, string lotId, HashSet<string> ids, CsvTable housing, CsvTable housingText,
			CsvTable uiText, CsvTable items, List<string> errors)
		{
			bool residential = Array.IndexOf(ResidentialKinds, lot.kind) >= 0;
			LayoutDwelling[] units = lot.dwellings ?? Array.Empty<LayoutDwelling>();
			LayoutEntrance[] entries = lot.entrances ?? Array.Empty<LayoutEntrance>();
			int unitCount = residential ? lot.kind == "d" ? 2 : 1 : 0;

			if (units.Length != unitCount || entries.Length == 0)
			{
				errors.Add(lotId + " has the wrong number of dwellings or no entrance.");
			}

			if (residential ? !string.IsNullOrEmpty(lot.placeId) : Array.IndexOf(PublicKinds, lot.kind) < 0)
			{
				errors.Add(lotId + " has an invalid kind or place ID.");
			}

			if (!residential)
			{
				RegisterId(lotId, lot.placeId, ids, errors);
			}

			if (!string.IsNullOrEmpty(lot.labelKey) && !HasTranslations(uiText, lot.labelKey))
			{
				errors.Add(lotId + " has an incomplete localization key: " + lot.labelKey);
			}

			foreach (LayoutDwelling unit in units)
			{
				if (unit == null)
				{
					errors.Add(lotId + " has a missing dwelling.");
					continue;
				}

				string unitId = RegisterId(lotId, unit.id, ids, errors);
				CsvRow row = housing.Rows.FirstOrDefault(candidate => candidate.Get("id") == unit.housing);

				if (row == null || unit.edition != "demo" && unit.edition != "full" || unit.edition == "demo" && row.Get("edition") != "demo")
				{
					errors.Add(unitId + " has an invalid housing or edition reference.");
				}
				else if (!HasTranslations(housingText, "housing." + unit.housing + ".name"))
				{
					errors.Add(unitId + " has an incomplete housing name.");
				}

				if (!entries.Any(entry => entry != null && entry.unitId == unit.id))
				{
					errors.Add(unitId + " has no entrance.");
				}
			}

			foreach (LayoutEntrance entrance in entries)
			{
				if (entrance != null && (residential || !string.IsNullOrEmpty(entrance.unitId))
					&& !units.Any(unit => unit != null && unit.id == entrance.unitId))
				{
					errors.Add(lotId + " entrance " + entrance.id + " refers to an unknown dwelling.");
				}
			}

			foreach (LayoutObject obj in lot.objects ?? Array.Empty<LayoutObject>())
			{
				if (obj == null)
				{
					errors.Add(lotId + " has a missing object.");
					continue;
				}

				string owner = lotId;

				if (!string.IsNullOrEmpty(obj.unitId))
				{
					if (!units.Any(unit => unit != null && unit.id == obj.unitId))
					{
						errors.Add(lotId + " object " + obj.id + " refers to an unknown dwelling.");
						continue;
					}

					owner = lotId + "." + obj.unitId;
				}

				string objectId = RegisterId(owner, obj.id, ids, errors);

				if (!items.Rows.Any(row => row.Get("id") == obj.definitionId))
				{
					errors.Add(objectId + " refers to an unknown item definition.");
				}

				foreach (string slot in obj.slots ?? Array.Empty<string>())
				{
					RegisterId(objectId, slot, ids, errors);
				}
			}
		}

		private static bool HasTranslations(CsvTable table, string key)
		{
			CsvRow row = table.Rows.FirstOrDefault(candidate => candidate.Get("key") == key);

			return row != null && LocaleCodes.Supported.All(locale => !string.IsNullOrWhiteSpace(row.Get(locale)));
		}

		private static string RegisterId(string parent, string id, HashSet<string> ids, List<string> errors)
		{
			try
			{
				string fullId = WorldLayoutId.Append(parent, id);

				if (!ids.Add(fullId))
				{
					errors.Add("Duplicate layout ID: " + fullId);
				}

				return fullId;
			}
			catch (ArgumentException)
			{
				errors.Add("Invalid layout ID: " + parent + "/" + id);

				return parent + ".invalid";
			}
		}

		private static CsvTable ReadCatalog(string name)
		{
			string path = CatalogDirectory + "/" + name + ".csv";

			return CsvTable.Parse(path, File.ReadAllText(path));
		}
	}
}

