using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Content;

namespace LifeSim.Gameplay.World
{
	public readonly struct TownBounds
	{
		public int MinX { get; }
		public int MaxX { get; }
		public int MinZ { get; }
		public int MaxZ { get; }
		public bool HasArea => MinX < MaxX && MinZ < MaxZ;

		public TownBounds(int minX, int maxX, int minZ, int maxZ)
		{
			MinX = minX;
			MaxX = maxX;
			MinZ = minZ;
			MaxZ = maxZ;
		}

		public bool Contains(TownBounds other)
		{
			return other.MinX >= MinX && other.MaxX <= MaxX && other.MinZ >= MinZ && other.MaxZ <= MaxZ;
		}

		public bool Overlaps(TownBounds other)
		{
			return MinX < other.MaxX && MaxX > other.MinX && MinZ < other.MaxZ && MaxZ > other.MinZ;
		}
	}

	public static class WorldLayoutId
	{
		public static string Append(string parent, string localId)
		{
			DefinitionValidation.RequireId(localId, nameof(localId));

			if (localId.Contains("."))
			{
				throw new ArgumentException("Local layout IDs cannot contain a dot.", nameof(localId));
			}

			return string.IsNullOrEmpty(parent) ? localId : parent + "." + localId;
		}
	}

	public sealed class CityDefinition
	{
		public string Id { get; }
		public int LayoutVersion { get; }
		public TownBounds Bounds { get; }
		public IReadOnlyList<LotDefinition> Lots { get; }

		public CityDefinition(string id, int layoutVersion, TownBounds bounds, IEnumerable<LotDefinition> lots)
		{
			Id = WorldLayoutId.Append(null, id);
			DefinitionValidation.RequirePositive(layoutVersion, nameof(layoutVersion));
			LayoutVersion = layoutVersion;
			Bounds = bounds;
			Lots = DefinitionValidation.CopyValues(lots, nameof(lots)).AsReadOnly();
		}
	}

	public sealed class LotDefinition
	{
		public string Id { get; }
		public string Kind { get; }
		public string AddressCode { get; }
		public string LabelKey { get; }
		public TownBounds Bounds { get; }
		public string PlaceId { get; }
		public IReadOnlyList<DwellingDefinition> Dwellings { get; }

		public LotDefinition(string cityId, string lotId, string kind, TownBounds bounds, string placeId, IEnumerable<DwellingDefinition> dwellings, string labelKey = null)
		{
			Id = WorldLayoutId.Append(cityId, lotId);
			Kind = kind;
			AddressCode = lotId.ToUpperInvariant();
			LabelKey = string.IsNullOrWhiteSpace(labelKey) ? null : labelKey;
			Bounds = bounds;
			PlaceId = string.IsNullOrEmpty(placeId) ? null : WorldLayoutId.Append(Id, placeId);
			Dwellings = DefinitionValidation.CopyValues(dwellings, nameof(dwellings)).AsReadOnly();
		}
	}

	public sealed class DwellingDefinition
	{
		public string Id { get; }
		public string HousingDefinitionId { get; }
		public EditionAvailability Edition { get; }

		public DwellingDefinition(string lotId, string unitId, string housingDefinitionId, EditionAvailability edition)
		{
			Id = WorldLayoutId.Append(lotId, unitId);
			DefinitionValidation.RequireId(housingDefinitionId, nameof(housingDefinitionId));
			DefinitionValidation.RequireEdition(edition, nameof(edition));
			HousingDefinitionId = housingDefinitionId;
			Edition = edition;
		}
	}
}
