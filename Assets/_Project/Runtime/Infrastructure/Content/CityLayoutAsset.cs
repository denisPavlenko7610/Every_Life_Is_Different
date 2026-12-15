using System;
using System.Collections.Generic;
using LifeSim.Application.World;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
using UnityEngine;

namespace LifeSim.Infrastructure.Content
{
	public sealed class CityLayoutAsset : ScriptableObject
	{
		[SerializeField, HideInInspector] private string _sourceGuid;
		[SerializeField, HideInInspector] private string _exportHash;
		[SerializeField, HideInInspector] private string _manifest;

		public string SourceGuid => _sourceGuid;
		public string ExportHash => _exportHash;
		public string Manifest => _manifest;

		public CityLayoutData ReadLayout()
		{
			return JsonUtility.FromJson<CityLayoutData>(_manifest);
		}

#if UNITY_EDITOR
		public void SetExport(string sourceGuid, string exportHash, string manifest)
		{
			_sourceGuid = sourceGuid;
			_exportHash = exportHash;
			_manifest = manifest;
		}
#endif
	}

	[Serializable]
	public sealed class CityLayoutData
	{
		public string cityId;
		public int layoutVersion;
		public LayoutRectangle bounds;
		public LayoutRectangle[] roads;
		public LayoutLot[] lots;

		public CityDefinition ToDefinition()
		{
			List<LotDefinition> definitions = new List<LotDefinition>();

			foreach (LayoutLot lot in lots)
			{
				string lotId = WorldLayoutId.Append(cityId, lot.id);
				List<DwellingDefinition> units = new List<DwellingDefinition>();

				foreach (LayoutDwelling unit in lot.dwellings ?? Array.Empty<LayoutDwelling>())
				{
					EditionAvailability edition = unit.edition == "full" ? EditionAvailability.FullOnly : EditionAvailability.AllEditions;
					units.Add(new DwellingDefinition(lotId, unit.id, unit.housing, edition));
				}

				definitions.Add(new LotDefinition(cityId, lot.id, lot.kind, lot.bounds.ToBounds(), lot.placeId, units, lot.labelKey));
			}

			return new CityDefinition(cityId, layoutVersion, bounds.ToBounds(), definitions);
		}

		public List<TownEntrance> ToEntrances(Func<string, string, WorldPosition> arrivalAt)
		{
			List<TownEntrance> entrances = new List<TownEntrance>();

			foreach (LayoutLot lot in lots)
			{
				string lotId = WorldLayoutId.Append(cityId, lot.id);
				string placeId = string.IsNullOrEmpty(lot.placeId) ? null : WorldLayoutId.Append(lotId, lot.placeId);

				foreach (LayoutEntrance entrance in lot.entrances ?? Array.Empty<LayoutEntrance>())
				{
					string dwellingId = string.IsNullOrEmpty(entrance.unitId) ? null : WorldLayoutId.Append(lotId, entrance.unitId);
					WorldPosition arrival = arrivalAt(lotId, entrance.id);
					entrances.Add(new TownEntrance(lotId, entrance.id, dwellingId ?? placeId, dwellingId,
						dwellingId == null && lot.publicAccess, arrival));
				}
			}

			return entrances;
		}
	}

	[Serializable]
	public struct LayoutRectangle
	{
		public int minX;
		public int maxX;
		public int minZ;
		public int maxZ;

		public TownBounds ToBounds()
		{
			return new TownBounds(minX, maxX, minZ, maxZ);
		}
	}

	[Serializable]
	public sealed class LayoutLot
	{
		public string id;
		public string kind;
		public string placeId;
		public string labelKey;
		public bool publicAccess;
		public LayoutRectangle bounds;
		public LayoutDwelling[] dwellings;
		public LayoutEntrance[] entrances;
		public LayoutObject[] objects;
	}

	[Serializable]
	public sealed class LayoutDwelling
	{
		public string id;
		public string housing;
		public string edition;
	}

	[Serializable]
	public sealed class LayoutEntrance
	{
		public string id;
		public string unitId;
		public string side;
		public int center;
		public int roadEdge;
		public int halfWidth;

		public LayoutRectangle Corridor(LayoutRectangle lot)
		{
			return side switch
			{
				"n" => new LayoutRectangle { minX = center - halfWidth, maxX = center + halfWidth, minZ = lot.maxZ, maxZ = roadEdge },
				"s" => new LayoutRectangle { minX = center - halfWidth, maxX = center + halfWidth, minZ = roadEdge, maxZ = lot.minZ },
				"e" => new LayoutRectangle { minX = lot.maxX, maxX = roadEdge, minZ = center - halfWidth, maxZ = center + halfWidth },
				"w" => new LayoutRectangle { minX = roadEdge, maxX = lot.minX, minZ = center - halfWidth, maxZ = center + halfWidth },
				_ => default
			};
		}

		public bool Connects(LayoutRectangle entrance, LayoutRectangle road)
		{
			return side switch
			{
				"n" => road.minZ == roadEdge && road.minX <= entrance.minX && road.maxX >= entrance.maxX,
				"s" => road.maxZ == roadEdge && road.minX <= entrance.minX && road.maxX >= entrance.maxX,
				"e" => road.minX == roadEdge && road.minZ <= entrance.minZ && road.maxZ >= entrance.maxZ,
				"w" => road.maxX == roadEdge && road.minZ <= entrance.minZ && road.maxZ >= entrance.maxZ,
				_ => false
			};
		}
	}

	[Serializable]
	public sealed class LayoutObject
	{
		public string id;
		public string unitId;
		public string definitionId;
		public string[] slots;
	}
}

