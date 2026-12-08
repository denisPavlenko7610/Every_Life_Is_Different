using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using LifeSim.Gameplay.Content;

namespace LifeSim.Gameplay.Housing
{
	public sealed class RoomFurnitureLayout
	{
		public enum PlacementRejectionReason
		{
			None,
			OutsideRoom,
			OverlapsFurniture,
			GridSizeMismatch
		}

		private readonly List<FurniturePlacement> _placements;
		private readonly ReadOnlyCollection<FurniturePlacement> _readOnlyPlacements;

		public RoomFurnitureLayout(int widthCells, int depthCells, decimal gridCellSizeMeters)
		{
			if (widthCells <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(widthCells), "Room width must be positive.");
			}

			if (depthCells <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(depthCells), "Room depth must be positive.");
			}

			if (gridCellSizeMeters <= 0m)
			{
				throw new ArgumentOutOfRangeException(nameof(gridCellSizeMeters), "Grid cell size must be positive.");
			}

			WidthCells = widthCells;
			DepthCells = depthCells;
			GridCellSizeMeters = gridCellSizeMeters;
			_placements = new List<FurniturePlacement>();
			_readOnlyPlacements = _placements.AsReadOnly();
		}

		public int WidthCells { get; }

		public int DepthCells { get; }

		public decimal GridCellSizeMeters { get; }

		public IReadOnlyList<FurniturePlacement> Placements => _readOnlyPlacements;

		public FurniturePlacement CreatePlacement(ItemDefinition definition, int cellX, int cellZ, int quarterTurns)
		{
			return new FurniturePlacement(definition, cellX, cellZ, quarterTurns, GridCellSizeMeters);
		}

		public PlacementRejectionReason CheckPlacement(FurniturePlacement placement)
		{
			if (placement == null)
			{
				throw new ArgumentNullException(nameof(placement));
			}

			if (placement.GridCellSizeMeters != GridCellSizeMeters)
			{
				return PlacementRejectionReason.GridSizeMismatch;
			}

			if (placement.CellX < 0 || placement.CellZ < 0 ||
				(long)placement.CellX + placement.OrientedWidthCells > WidthCells ||
				(long)placement.CellZ + placement.OrientedDepthCells > DepthCells)
			{
				return PlacementRejectionReason.OutsideRoom;
			}

			foreach (FurniturePlacement existing in _placements)
			{
				if (Overlaps(placement, existing))
				{
					return PlacementRejectionReason.OverlapsFurniture;
				}
			}

			return PlacementRejectionReason.None;
		}

		public PlacementRejectionReason Place(FurniturePlacement placement)
		{
			PlacementRejectionReason rejectionReason = CheckPlacement(placement);

			if (rejectionReason != PlacementRejectionReason.None)
			{
				return rejectionReason;
			}

			_placements.Add(placement);

			return PlacementRejectionReason.None;
		}

		private static bool Overlaps(FurniturePlacement first, FurniturePlacement second)
		{
			long firstRight = (long)first.CellX + first.OrientedWidthCells;
			long firstBack = (long)first.CellZ + first.OrientedDepthCells;
			long secondRight = (long)second.CellX + second.OrientedWidthCells;
			long secondBack = (long)second.CellZ + second.OrientedDepthCells;

			return first.CellX < secondRight && second.CellX < firstRight &&
				first.CellZ < secondBack && second.CellZ < firstBack;
		}
	}
}