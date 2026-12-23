using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Housing;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class FurniturePlacementTests
	{
		private const decimal GridCellSizeMeters = 0.5m;

		[Test]
		public void LayoutConstructorRejectsInvalidDimensionsAndGridSize()
		{
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new RoomFurnitureLayout(0, 1, GridCellSizeMeters));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new RoomFurnitureLayout(1, 0, GridCellSizeMeters));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new RoomFurnitureLayout(1, 1, 0m));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new RoomFurnitureLayout(1, 1, -0.5m));
		}

		[Test]
		public void CheckPlacementRejectsNull()
		{
			RoomFurnitureLayout layout = new RoomFurnitureLayout(2, 2, GridCellSizeMeters);

			Assert.Throws<System.ArgumentNullException>(() => layout.CheckPlacement(null));
		}

		[Test]
		public void TryReplaceRejectsNullPlacements()
		{
			RoomFurnitureLayout layout = new RoomFurnitureLayout(2, 2, GridCellSizeMeters);
			FurniturePlacement placement = layout.CreatePlacement("bed.1", CreateItem("bed", 0.5m, 0.5m), 0, 0, 0);

			Assert.Throws<System.ArgumentNullException>(() => layout.TryReplace(null, placement, out RoomFurnitureLayout.PlacementRejectionReason _));
			Assert.Throws<System.ArgumentNullException>(() => layout.TryReplace(placement, null, out RoomFurnitureLayout.PlacementRejectionReason _));
		}

		[Test]
		public void TryReplaceReplacesValidPlacementAndRestoresItWhenReplacementOverlaps()
		{
			RoomFurnitureLayout layout = new RoomFurnitureLayout(4, 4, GridCellSizeMeters);
			ItemDefinition definition = CreateItem("bed", 0.5m, 0.5m);
			FurniturePlacement original = layout.CreatePlacement("bed.1", definition, 1, 1, 0);
			FurniturePlacement replacement = layout.CreatePlacement("bed.1", definition, 2, 2, 0);

			Assert.That(layout.Place(original), Is.EqualTo(RoomFurnitureLayout.PlacementRejectionReason.None));
			Assert.That(layout.TryReplace(original, replacement, out RoomFurnitureLayout.PlacementRejectionReason rejectionReason), Is.True);
			Assert.That(rejectionReason, Is.EqualTo(RoomFurnitureLayout.PlacementRejectionReason.None));

			FurniturePlacement blocker = layout.CreatePlacement("chair.1", CreateItem("chair", 0.5m, 0.5m), 0, 0, 0);
			Assert.That(layout.Place(blocker), Is.EqualTo(RoomFurnitureLayout.PlacementRejectionReason.None));
			FurniturePlacement overlappingReplacement = layout.CreatePlacement("bed.1", definition, 0, 0, 0);

			Assert.That(layout.TryReplace(replacement, overlappingReplacement, out rejectionReason), Is.False);
			Assert.That(rejectionReason, Is.EqualTo(RoomFurnitureLayout.PlacementRejectionReason.OverlapsFurniture));
			Assert.That(layout.Placements, Has.Count.EqualTo(2));
			Assert.That(layout.Placements[0], Is.SameAs(replacement));
			Assert.That(layout.Placements[1], Is.SameAs(blocker));
		}

		[Test]
		public void PlacementRoundsFootprintUpToGridCells()
		{
			RoomFurnitureLayout layout = new RoomFurnitureLayout(4, 4, GridCellSizeMeters);
			FurniturePlacement placement = layout.CreatePlacement(CreateItem("table", 0.6m, 1m), 0, 0, 0);

			Assert.That(placement.WidthCells, Is.EqualTo(2));
			Assert.That(placement.DepthCells, Is.EqualTo(2));
		}

		[Test]
		public void PreviewCheckDoesNotCommitPlacement()
		{
			RoomFurnitureLayout layout = new RoomFurnitureLayout(4, 4, GridCellSizeMeters);
			FurniturePlacement placement = layout.CreatePlacement(CreateItem("chair", 0.5m, 0.5m), 1, 1, 0);

			RoomFurnitureLayout.PlacementRejectionReason result = layout.CheckPlacement(placement);

			Assert.That(result, Is.EqualTo(RoomFurnitureLayout.PlacementRejectionReason.None));
			Assert.That(layout.Placements, Is.Empty);
		}

		[Test]
		public void PlacementOutsideRoomIsRejectedWithoutChangingLayout()
		{
			RoomFurnitureLayout layout = new RoomFurnitureLayout(2, 2, GridCellSizeMeters);
			FurniturePlacement placement = layout.CreatePlacement(CreateItem("table", 1m, 0.5m), 1, 0, 0);

			RoomFurnitureLayout.PlacementRejectionReason result = layout.Place(placement);

			Assert.That(result, Is.EqualTo(RoomFurnitureLayout.PlacementRejectionReason.OutsideRoom));
			Assert.That(layout.Placements, Is.Empty);
		}

		[Test]
		public void OverlappingPlacementIsRejectedWithoutChangingLayout()
		{
			RoomFurnitureLayout layout = new RoomFurnitureLayout(4, 4, GridCellSizeMeters);
			ItemDefinition chair = CreateItem("chair", 0.5m, 0.5m);
			FurniturePlacement first = layout.CreatePlacement(chair, 1, 1, 0);
			FurniturePlacement overlapping = layout.CreatePlacement(chair, 1, 1, 0);

			Assert.That(layout.Place(first), Is.EqualTo(RoomFurnitureLayout.PlacementRejectionReason.None));
			RoomFurnitureLayout.PlacementRejectionReason result = layout.Place(overlapping);

			Assert.That(result, Is.EqualTo(RoomFurnitureLayout.PlacementRejectionReason.OverlapsFurniture));
			Assert.That(layout.Placements, Has.Count.EqualTo(1));
		}

		[Test]
		public void RotatedFootprintSwapsWidthAndDepth()
		{
			RoomFurnitureLayout layout = new RoomFurnitureLayout(1, 2, GridCellSizeMeters);
			FurniturePlacement placement = layout.CreatePlacement(CreateItem("table", 1m, 0.5m), 0, 0, 1);

			Assert.That(placement.OrientedWidthCells, Is.EqualTo(1));
			Assert.That(placement.OrientedDepthCells, Is.EqualTo(2));
			Assert.That(layout.Place(placement), Is.EqualTo(RoomFurnitureLayout.PlacementRejectionReason.None));
		}

		[Test]
		public void PlacementFromDifferentGridIsRejected()
		{
			RoomFurnitureLayout halfMeterGrid = new RoomFurnitureLayout(4, 4, GridCellSizeMeters);
			RoomFurnitureLayout quarterMeterGrid = new RoomFurnitureLayout(8, 8, 0.25m);
			FurniturePlacement placement = quarterMeterGrid.CreatePlacement(CreateItem("chair", 0.5m, 0.5m), 0, 0, 0);

			RoomFurnitureLayout.PlacementRejectionReason result = halfMeterGrid.Place(placement);

			Assert.That(result, Is.EqualTo(RoomFurnitureLayout.PlacementRejectionReason.GridSizeMismatch));
			Assert.That(halfMeterGrid.Placements, Is.Empty);
		}

		[Test]
		public void RotationMustUseQuarterTurnIncrements()
		{
			RoomFurnitureLayout layout = new RoomFurnitureLayout(2, 2, GridCellSizeMeters);

			Assert.Throws<System.ArgumentOutOfRangeException>(() => layout.CreatePlacement(CreateItem("chair", 0.5m, 0.5m), 0, 0, -1));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => layout.CreatePlacement(CreateItem("chair", 0.5m, 0.5m), 0, 0, 4));
		}

		[Test]
		public void PlacementRequiresDefinitionAndPositiveFootprint()
		{
			RoomFurnitureLayout layout = new RoomFurnitureLayout(2, 2, GridCellSizeMeters);

			Assert.Throws<System.ArgumentNullException>(() => layout.CreatePlacement(null, 0, 0, 0));
			Assert.Throws<System.ArgumentException>(() => layout.CreatePlacement(CreateItem("zero_width", 0m, 0.5m), 0, 0, 0));
			Assert.Throws<System.ArgumentException>(() => layout.CreatePlacement(CreateItem("zero_depth", 0.5m, 0m), 0, 0, 0));
		}

		[Test]
		public void AdjacentFurnitureCanShareARoomEdge()
		{
			RoomFurnitureLayout layout = new RoomFurnitureLayout(2, 1, GridCellSizeMeters);
			ItemDefinition chair = CreateItem("chair", 0.5m, 0.5m);

			Assert.That(layout.Place(layout.CreatePlacement(chair, 0, 0, 0)), Is.EqualTo(RoomFurnitureLayout.PlacementRejectionReason.None));
			Assert.That(layout.Place(layout.CreatePlacement(chair, 1, 0, 0)), Is.EqualTo(RoomFurnitureLayout.PlacementRejectionReason.None));
			Assert.That(layout.Placements, Has.Count.EqualTo(2));
		}

		[Test]
		public void NonFloorItemCannotBePlacedInRoomLayout()
		{
			RoomFurnitureLayout layout = new RoomFurnitureLayout(2, 2, GridCellSizeMeters);

			Assert.Throws<System.ArgumentException>(() => layout.CreatePlacement(CreateItem("wall_shelf", 0.5m, 0.5m, "wall"), 0, 0, 0));
		}

		private static ItemDefinition CreateItem(string id, decimal widthMeters, decimal depthMeters, string placement = "floor")
		{
			return new ItemDefinition(id, "furniture", 100, 1, 0, widthMeters, depthMeters, placement, new string[0], EditionAvailability.AllEditions);
		}
	}
}