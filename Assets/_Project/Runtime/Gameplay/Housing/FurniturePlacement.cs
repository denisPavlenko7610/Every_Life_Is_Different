using System;
using LifeSim.Gameplay.Content;

namespace LifeSim.Gameplay.Housing
{
	public sealed class FurniturePlacement
	{
		internal FurniturePlacement(string instanceId, ItemDefinition definition, int cellX, int cellZ, int quarterTurns, decimal gridCellSizeMeters)
		{
			if (definition == null)
			{
				throw new ArgumentNullException(nameof(definition));
			}

			if (!string.Equals(definition.Placement, "floor", StringComparison.Ordinal))
			{
				throw new ArgumentException("Only floor items can be placed in this layout.", nameof(definition));
			}

			if (definition.FootprintWidthMeters <= 0m || definition.FootprintDepthMeters <= 0m)
			{
				throw new ArgumentException("Furniture must have a positive footprint.", nameof(definition));
			}

			if (quarterTurns < 0 || quarterTurns > 3)
			{
				throw new ArgumentOutOfRangeException(nameof(quarterTurns), "Rotation must use quarter-turn increments.");
			}

			InstanceId = instanceId;
			ItemDefinitionId = definition.Id;
			CellX = cellX;
			CellZ = cellZ;
			WidthCells = ToCellCount(definition.FootprintWidthMeters, gridCellSizeMeters);
			DepthCells = ToCellCount(definition.FootprintDepthMeters, gridCellSizeMeters);
			QuarterTurns = quarterTurns;
			GridCellSizeMeters = gridCellSizeMeters;
		}

		public string ItemDefinitionId { get; }

		public string InstanceId { get; }

		public int CellX { get; }

		public int CellZ { get; }

		public int WidthCells { get; }

		public int DepthCells { get; }

		public int QuarterTurns { get; }

		public int OrientedWidthCells => QuarterTurns % 2 == 0 ? WidthCells : DepthCells;

		public int OrientedDepthCells => QuarterTurns % 2 == 0 ? DepthCells : WidthCells;

		internal decimal GridCellSizeMeters { get; }

		private static int ToCellCount(decimal footprintMeters, decimal gridCellSizeMeters)
		{
			decimal cellCount = decimal.Ceiling(footprintMeters / gridCellSizeMeters);

			if (cellCount > int.MaxValue)
			{
				throw new ArgumentOutOfRangeException(nameof(footprintMeters), "Furniture footprint exceeds the supported grid size.");
			}

			return (int)cellCount;
		}
	}
}