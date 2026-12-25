using System;
using System.Linq;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Housing;
using NUnit.Framework;

namespace LifeSim.EditModeTests
{
	public sealed class HomeBuildTests
	{
		private const string HomeId = "town.h01.home";
		private const string Account = "account.owner";
		private const long StartingBalance = 100000;

		private static readonly HomeWallFace SouthInside = new HomeWallFace(new HomeEdge(4, 2, HomeAxis.X), HomeWallSide.High);

		private Ledger _ledger;
		private HomeBuildService _homes;

		[SetUp]
		public void SetUp()
		{
			_ledger = new Ledger();
			_ledger.OpenAccount(Account, "opening", Money.FromMinorUnits(StartingBalance), 0);
			_homes = new HomeBuildService(_ledger, () => 7);
			_homes.Register(HomeId, Account, new HomePlan(20, 20));
		}

		[Test]
		public void HomeBuildService_ConstructorRejectsNullDependencies()
		{
			Assert.Throws<ArgumentNullException>(() => new HomeBuildService(null, () => 7));
			Assert.Throws<ArgumentNullException>(() => new HomeBuildService(_ledger, null));
		}

		[Test]
		public void HomePlan_RejectsInvalidDimensionsAndOutOfBoundsChanges()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new HomePlan(0, 1));
			Assert.Throws<ArgumentOutOfRangeException>(() => new HomePlan(HomePlan.MaxCells + 1, 1));
			Assert.Throws<ArgumentOutOfRangeException>(() => new HomePlan(1, 0));
			Assert.Throws<ArgumentOutOfRangeException>(() => new HomePlan(1, HomePlan.MaxCells + 1));

			HomePlan plan = new HomePlan(4, 4);
			HomeEdge outsideEdge = new HomeEdge(4, 1, HomeAxis.X);
			Assert.Throws<ArgumentOutOfRangeException>(() => plan.AddWall(outsideEdge));
			Assert.Throws<ArgumentOutOfRangeException>(() => plan.SetFence(outsideEdge, HomeFence.Picket));
			plan.AddWall(new HomeEdge(1, 1, HomeAxis.X));
			Assert.Throws<ArgumentOutOfRangeException>(() => plan.SetFence(new HomeEdge(1, 1, HomeAxis.X), HomeFence.Picket));
			Assert.Throws<ArgumentOutOfRangeException>(() => plan.SetPlant(4, 1, HomePlant.Pine));
			Assert.Throws<ArgumentOutOfRangeException>(() => plan.SetFloor(4, 1, HomeFloor.Wood));
			Assert.Throws<ArgumentOutOfRangeException>(() => plan.SetGround(1, 4, HomeGround.Path));
		}

		[Test]
		public void HomePlan_SortsBarriersLooksUpPlantsAndFindsAdjacentBarriers()
		{
			HomePlan plan = new HomePlan(4, 4);
			HomeEdge firstWall = new HomeEdge(1, 1, HomeAxis.X);
			HomeEdge secondWall = new HomeEdge(2, 1, HomeAxis.X);
			HomeEdge xFence = new HomeEdge(1, 2, HomeAxis.X);
			HomeEdge zFence = new HomeEdge(2, 1, HomeAxis.Z);

			plan.AddWall(secondWall);
			plan.AddWall(firstWall);
			plan.SetFence(zFence, HomeFence.Hedge);
			plan.SetFence(xFence, HomeFence.Picket);
			plan.SetPlant(2, 2, HomePlant.Pine);

			CollectionAssert.AreEqual(new[] { firstWall, secondWall }, plan.SortedWalls());
			CollectionAssert.AreEqual(new[] { xFence, zFence }, plan.SortedFences());
			Assert.That(plan.TryGetPlant(2, 2, out HomePlant plant), Is.True);
			Assert.That(plant, Is.EqualTo(HomePlant.Pine));
			Assert.That(plan.TryGetPlant(0, 0, out plant), Is.False);
			Assert.That(plan.HasBarrierAt(1, 1), Is.True);
			Assert.That(plan.HasBarrierAt(1, 2), Is.True);
			Assert.That(plan.HasBarrierAt(0, 0), Is.False);
		}

		[Test]
		public void HomePlan_ChecksCellsEdgesAndBarriersAndClonesIndependently()
		{
			HomePlan plan = new HomePlan(3, 3);
			HomeEdge wall = new HomeEdge(1, 1, HomeAxis.X);
			HomeEdge fence = new HomeEdge(2, 1, HomeAxis.Z);
			plan.AddWall(wall);
			plan.SetFence(fence, HomeFence.Hedge);
			plan.SetPlant(1, 1, HomePlant.Pine);
			plan.SetFloor(1, 1, HomeFloor.Wood);
			plan.SetGround(1, 1, HomeGround.Path);

			Assert.That(plan.ContainsCell(0, 0), Is.True);
			Assert.That(plan.ContainsCell(3, 0), Is.False);
			Assert.That(plan.ContainsEdge(new HomeEdge(2, 3, HomeAxis.X)), Is.True);
			Assert.That(plan.ContainsEdge(new HomeEdge(3, 1, HomeAxis.X)), Is.False);
			Assert.That(plan.IsBarrier(wall), Is.True);
			Assert.That(plan.IsBarrier(fence), Is.True);
			Assert.That(plan.IsBarrier(new HomeEdge(0, 0, HomeAxis.X)), Is.False);

			HomePlan clone = plan.Clone();
			Assert.That(clone, Is.Not.SameAs(plan));
			Assert.That(clone.HasSameContent(plan), Is.True);

			clone.RemoveWall(wall);
			clone.RemoveFence(fence);
			clone.SetPlant(1, 1, HomePlant.Bush);
			clone.SetFloor(1, 1, HomeFloor.Tile);
			clone.SetGround(1, 1, HomeGround.Pool);

			Assert.That(plan.HasWall(wall), Is.True);
			Assert.That(plan.TryGetFence(fence, out HomeFence originalFence), Is.True);
			Assert.That(originalFence, Is.EqualTo(HomeFence.Hedge));
			Assert.That(plan.TryGetPlant(1, 1, out HomePlant originalPlant), Is.True);
			Assert.That(originalPlant, Is.EqualTo(HomePlant.Pine));
			Assert.That(plan.FloorAt(1, 1), Is.EqualTo(HomeFloor.Wood));
			Assert.That(plan.GroundAt(1, 1), Is.EqualTo(HomeGround.Path));
		}

		[Test]
		public void HomePlan_AddsAndRemovesWallsAndFencesIdempotently()
		{
			HomePlan plan = new HomePlan(4, 4);
			HomeEdge wall = new HomeEdge(1, 1, HomeAxis.X);
			HomeEdge fence = new HomeEdge(2, 1, HomeAxis.Z);

			Assert.That(plan.AddWall(wall), Is.True);
			Assert.That(plan.HasWall(wall), Is.True);
			Assert.That(plan.AddWall(wall), Is.False);
			Assert.That(plan.RemoveWall(wall), Is.True);
			Assert.That(plan.RemoveWall(wall), Is.False);

			plan.SetFence(fence, HomeFence.Picket);
			Assert.That(plan.TryGetFence(fence, out HomeFence placedFence), Is.True);
			Assert.That(placedFence, Is.EqualTo(HomeFence.Picket));
			Assert.That(plan.RemoveFence(fence), Is.True);
			Assert.That(plan.RemoveFence(fence), Is.False);
			Assert.That(plan.TryGetFence(fence, out placedFence), Is.False);
		}

		[Test]
		public void HomePlan_ContainsNodesAndAddsOpeningsOnlyAcrossCompleteBarriers()
		{
			HomePlan plan = new HomePlan(4, 4);
			HomeEdge doorStart = new HomeEdge(1, 1, HomeAxis.X);
			HomeOpening door = new HomeOpening(doorStart, HomeOpeningKind.Door);

			Assert.That(plan.ContainsNode(1, 1), Is.True);
			Assert.That(plan.ContainsNode(0, 1), Is.False);
			Assert.That(plan.ContainsNode(4, 1), Is.False);
			Assert.That(plan.AddWall(doorStart), Is.True);
			Assert.That(plan.AddOpening(door), Is.False);
			Assert.That(plan.TryGetOpening(doorStart, out HomeOpening _), Is.False);
			Assert.That(plan.AddWall(doorStart.Step(1)), Is.True);
			Assert.That(plan.AddOpening(door), Is.True);
			Assert.That(plan.TryGetOpening(doorStart, out HomeOpening storedDoor), Is.True);
			Assert.That(storedDoor, Is.EqualTo(door));
			Assert.That(plan.AddOpening(door), Is.False);

			HomeEdge gateStart = new HomeEdge(1, 2, HomeAxis.X);
			HomeOpening gate = new HomeOpening(gateStart, HomeOpeningKind.Gate);
			plan.SetFence(gateStart, HomeFence.Board);
			plan.SetFence(gateStart.Step(1), HomeFence.Hedge);
			Assert.That(plan.AddOpening(gate), Is.True);
			Assert.That(plan.TryGetOpening(gateStart.Step(1), out HomeOpening storedGate), Is.True);
			Assert.That(storedGate, Is.EqualTo(gate));
		}

		[Test]
		public void HomePlan_SetGroundAndRestoreSnapshotPreservePlanData()
		{
			HomePlan original = new HomePlan(4, 4);
			original.SetGround(2, 1, HomeGround.Path);
			original.SetFloor(2, 1, HomeFloor.Wood);
			original.SetPlant(1, 3, HomePlant.Pine);
			HomePlanSnapshot snapshot = original.CaptureSnapshot();

			Assert.That(original.GroundAt(2, 1), Is.EqualTo(HomeGround.Path));
			Assert.That(HomePlan.TryRestore(snapshot, out HomePlan restored), Is.True);
			Assert.That(restored, Is.Not.Null);
			Assert.That(restored.HasSameContent(original), Is.True);
			Assert.That(restored.GroundAt(2, 1), Is.EqualTo(HomeGround.Path));

			Assert.That(HomePlan.TryRestore(null, out restored), Is.False);
			Assert.That(restored, Is.Null);

			HomePlanSnapshot invalidSnapshot = original.CaptureSnapshot();
			invalidSnapshot.Width = 0;
			Assert.That(HomePlan.TryRestore(invalidSnapshot, out restored), Is.False);
			Assert.That(restored, Is.Null);
		}

		[Test]
		public void HomePlan_OpeningsAreClearUntilACrossingBarrierIsAdded()
		{
			HomePlan plan = new HomePlan(4, 4);
			HomeEdge doorStart = new HomeEdge(1, 1, HomeAxis.X);
			plan.AddWall(doorStart);
			plan.AddWall(doorStart.Step(1));
			Assert.That(plan.AddOpening(new HomeOpening(doorStart, HomeOpeningKind.Door)), Is.True);
			Assert.That(plan.OpeningsAreClear(), Is.True);

			plan.SetFence(new HomeEdge(2, 1, HomeAxis.Z), HomeFence.Picket);

			Assert.That(plan.OpeningsAreClear(), Is.False);
		}

		[Test]
		public void HomeRooms_ConstructorRejectsNullPlan()
		{
			Assert.Throws<ArgumentNullException>(() => new HomeRooms(null));
		}

		[Test]
		public void HomeRooms_RoomAtFindsIndoorCellsAndRejectsOtherCells()
		{
			HomePlan plan = Edited(new HomePlan(6, 6), HomeEdit.Room(1, 1, 5, 5));
			HomeRooms rooms = new HomeRooms(plan);

			Assert.That(rooms.RoomAt(2, 2), Is.GreaterThan(HomeRooms.Outdoors));
			Assert.That(rooms.RoomAt(0, 0), Is.EqualTo(HomeRooms.Outdoors));
			Assert.That(rooms.RoomAt(6, 2), Is.EqualTo(HomeRooms.Outdoors));
		}

		[Test]
		public void ClosedWallsMakeARoomAndAGapOpensIt()
		{
			HomePlan plan = Edited(new HomePlan(20, 20), HomeEdit.Room(2, 2, 8, 8));

			Assert.AreEqual(1, new HomeRooms(plan).Count);
			Assert.IsTrue(new HomeRooms(plan).IsIndoors(2, 2));
			Assert.IsFalse(new HomeRooms(plan).IsIndoors(8, 8));
			Assert.AreEqual(HomeFloor.Wood, plan.FloorAt(7, 7));

			plan = Edited(plan, HomeEdit.Wall(5, 2, 5, 8));
			Assert.AreEqual(2, new HomeRooms(plan).Count);

			plan = Edited(plan, HomeEdit.Demolish(2, 2, 3, 2));
			Assert.AreEqual(1, new HomeRooms(plan).Count);
			Assert.IsFalse(new HomeRooms(plan).IsIndoors(2, 2));
			Assert.IsTrue(new HomeRooms(plan).IsIndoors(6, 6));
		}

		[Test]
		public void RoomReachingTheLotBorderIsStillClosed()
		{
			HomePlan plan = Edited(new HomePlan(6, 6), HomeEdit.Room(0, 0, 6, 6));

			Assert.AreEqual(1, new HomeRooms(plan).Count);
			Assert.IsTrue(new HomeRooms(plan).IsIndoors(0, 0));
		}

		[Test]
		public void DemolishedWallTakesItsWindowAlong()
		{
			HomePlan plan = Edited(new HomePlan(20, 20), HomeEdit.Room(2, 2, 8, 8));
			plan = Edited(plan, HomeEdit.Window(new HomeEdge(3, 2, HomeAxis.X)));
			Assert.AreEqual(1, plan.SortedOpenings().Count);

			plan = Edited(plan, HomeEdit.Demolish(4, 2, 5, 2));

			Assert.AreEqual(0, plan.SortedOpenings().Count);
			Assert.IsTrue(plan.HasWall(new HomeEdge(3, 2, HomeAxis.X)));
			Assert.IsFalse(plan.TryGetOpening(new HomeEdge(3, 2, HomeAxis.X), out HomeOpening _));
		}

		[Test]
		public void OpeningsRefuseBadPlaces()
		{
			HomePlan plan = Edited(new HomePlan(20, 20), HomeEdit.Room(2, 2, 8, 8));
			plan = Edited(plan, HomeEdit.Door(new HomeEdge(4, 2, HomeAxis.X)));

			Assert.AreEqual(HomeEditFailure.NeedsWall, HomeEditor.TryEdit(plan, HomeEdit.Door(new HomeEdge(14, 14, HomeAxis.X)), out HomePlan _));
			Assert.AreEqual(HomeEditFailure.OpeningInTheWay, HomeEditor.TryEdit(plan, HomeEdit.Window(new HomeEdge(5, 2, HomeAxis.X)), out HomePlan _));
			Assert.AreEqual(HomeEditFailure.OpeningInTheWay, HomeEditor.TryEdit(plan, HomeEdit.Wall(5, 2, 5, 8), out HomePlan _));
			Assert.AreEqual(HomeEditFailure.OutsideLot, HomeEditor.TryEdit(plan, HomeEdit.Wall(18, 5, 21, 5), out HomePlan _));
			Assert.AreEqual(HomeEditFailure.OutsideLot, HomeEditor.TryEdit(plan, HomeEdit.Room(-1, 5, 3, 9), out HomePlan _));
			Assert.AreEqual(HomeEditFailure.FloorNeeded, HomeEditor.TryEdit(plan, HomeEdit.PaintFloor(3, 3, 3, 3, HomeFloor.None), out HomePlan _));
			Assert.AreEqual(HomeEditFailure.NothingToChange, HomeEditor.TryEdit(plan, HomeEdit.Wall(2, 2, 2, 8), out HomePlan _));
		}

		[Test]
		public void RoomIsBuiltDemolishedAndReturnedByUndoWithTheMoney()
		{
			HomePlan empty = _homes.PlanOf(HomeId);
			HomeQuote built = _homes.Apply(HomeId, HomeEdit.Room(2, 2, 8, 8), HomeSurroundings.Empty);
			HomePlan room = _homes.PlanOf(HomeId);
			long price = 24 * HomePrices.WallEdge + 36 * HomePrices.PriceOf(HomeFloor.Wood);

			Assert.IsTrue(built.IsAccepted);
			Assert.AreEqual(price, built.Cost.MinorUnits);
			Assert.AreEqual(StartingBalance - price, Balance());

			HomeQuote demolished = _homes.Apply(HomeId, HomeEdit.Demolish(2, 2, 8, 8), HomeSurroundings.Empty);
			Assert.IsTrue(demolished.IsAccepted);
			Assert.AreEqual(0, _homes.PlanOf(HomeId).WallCount);
			Assert.AreEqual(-24 * HomePrices.WallEdge * HomePrices.RefundPercent / 100, demolished.Cost.MinorUnits);

			Assert.IsTrue(_homes.Undo(HomeId, HomeSurroundings.Empty).IsAccepted);
			Assert.IsTrue(_homes.PlanOf(HomeId).HasSameContent(room));
			Assert.AreEqual(StartingBalance - price, Balance());

			Assert.IsTrue(_homes.Undo(HomeId, HomeSurroundings.Empty).IsAccepted);
			Assert.IsTrue(_homes.PlanOf(HomeId).HasSameContent(empty));
			Assert.AreEqual(StartingBalance, Balance());
			Assert.IsFalse(_homes.CanUndo(HomeId));

			Assert.IsTrue(_homes.Redo(HomeId, HomeSurroundings.Empty).IsAccepted);
			Assert.IsTrue(_homes.PlanOf(HomeId).HasSameContent(room));
			Assert.AreEqual(StartingBalance - price, Balance());
		}

		[Test]
		public void NewEditForgetsTheRedoneBranch()
		{
			_homes.Apply(HomeId, HomeEdit.Wall(2, 2, 6, 2), HomeSurroundings.Empty);
			_homes.Undo(HomeId, HomeSurroundings.Empty);
			Assert.IsTrue(_homes.CanRedo(HomeId));

			_homes.Apply(HomeId, HomeEdit.Wall(2, 4, 6, 4), HomeSurroundings.Empty);

			Assert.IsFalse(_homes.CanRedo(HomeId));
			Assert.AreEqual(HomeEditFailure.NothingToChange, _homes.Redo(HomeId, HomeSurroundings.Empty).Failure);
		}

		[TestCase(HomeObstacleKind.Furniture, HomeEditFailure.ObjectInTheWay)]
		[TestCase(HomeObstacleKind.Yard, HomeEditFailure.ObjectInTheWay)]
		[TestCase(HomeObstacleKind.Reserved, HomeEditFailure.ObjectInTheWay)]
		[TestCase(HomeObstacleKind.Person, HomeEditFailure.PersonInTheWay)]
		public void WallThroughAnObstacleChangesNothing(HomeObstacleKind kind, HomeEditFailure expected)
		{
			HomeSurroundings surroundings = With(new HomeObstacle(kind, 2f, 1.8f, 3f, 2.2f));

			AssertRefused(HomeEdit.Wall(2, 4, 8, 4), surroundings, expected);
		}

		[Test]
		public void RoomCannotSwallowSomethingFromTheYard()
		{
			AssertRefused(HomeEdit.Room(2, 2, 10, 10), With(new HomeObstacle(HomeObstacleKind.Yard, 2.6f, 2.6f, 2.9f, 2.9f)), HomeEditFailure.ObjectInTheWay);
		}

		[Test]
		public void PlaceThatMustBeReachedCannotBeWalledIn()
		{
			HomeSurroundings surroundings = new HomeSurroundings(new HomePoint(5f, 0.25f), new[] { new HomePoint(4.2f, 4.2f) }, new HomeObstacle[0]);

			AssertRefused(HomeEdit.Room(6, 6, 12, 12), surroundings, HomeEditFailure.PathBlocked);
			Assert.IsTrue(_homes.Apply(HomeId, HomeEdit.Wall(6, 6, 6, 12), surroundings).IsAccepted);
			Assert.IsTrue(_homes.Apply(HomeId, HomeEdit.Wall(12, 6, 12, 12), surroundings).IsAccepted);
			Assert.IsTrue(_homes.Apply(HomeId, HomeEdit.Wall(6, 12, 12, 12), surroundings).IsAccepted);
			Assert.IsTrue(_homes.Apply(HomeId, HomeEdit.Wall(6, 6, 7, 6), surroundings).IsAccepted);
			Assert.IsTrue(_homes.Apply(HomeId, HomeEdit.Door(new HomeEdge(7, 6, HomeAxis.X)), surroundings).IsAccepted);
			Assert.IsTrue(_homes.Apply(HomeId, HomeEdit.Wall(9, 6, 12, 6), surroundings).IsAccepted);
			AssertRefused(HomeEdit.RemoveOpening(new HomeEdge(7, 6, HomeAxis.X)), surroundings, HomeEditFailure.PathBlocked);
		}

		[Test]
		public void MissingMoneyRefusesTheRoomAndTheUndoOfARefund()
		{
			_homes = new HomeBuildService(_ledger, () => 7);
			_homes.Register(HomeId, Account, Edited(new HomePlan(20, 20), HomeEdit.Room(2, 2, 8, 8)));
			Assert.IsTrue(_homes.Apply(HomeId, HomeEdit.Demolish(2, 2, 8, 8), HomeSurroundings.Empty).IsAccepted);
			_ledger.Post(new Transaction("spend", Party.ForAccount(Account), Party.ForExternal("shop"), Money.FromMinorUnits(Balance() - 100), "test", 8, "test"));

			AssertRefused(HomeEdit.Room(10, 10, 16, 16), HomeSurroundings.Empty, HomeEditFailure.NotEnoughMoney);
			Assert.AreEqual(HomeEditFailure.NotEnoughMoney, _homes.Undo(HomeId, HomeSurroundings.Empty).Failure);
			Assert.AreEqual(100, Balance());
			Assert.IsTrue(_homes.CanUndo(HomeId));
		}

		[Test]
		public void SnapshotRestoresTheSameHomeAndKeepsPaymentIdsUnique()
		{
			_homes.Apply(HomeId, HomeEdit.Room(2, 2, 8, 8), HomeSurroundings.Empty);
			_homes.Apply(HomeId, HomeEdit.Door(new HomeEdge(4, 2, HomeAxis.X)), HomeSurroundings.Empty);
			_homes.Apply(HomeId, HomeEdit.PaintFloor(3, 3, 5, 5, HomeFloor.Tile), HomeSurroundings.Empty);
			_homes.Apply(HomeId, HomeEdit.FinishWall(SouthInside, HomeWallFinish.StripedPaper), HomeSurroundings.Empty);
			_homes.Apply(HomeId, HomeEdit.FinishRoom(SouthInside.Opposite, HomeWallFinish.Brick), HomeSurroundings.Empty);
			HomeBuildService restored = new HomeBuildService(_ledger, () => 9);

			Assert.IsTrue(restored.TryRestoreSnapshot(_homes.CaptureSnapshot()));
			Assert.IsTrue(restored.PlanOf(HomeId).HasSameContent(_homes.PlanOf(HomeId)));
			Assert.AreEqual(HomeWallFinish.StripedPaper, restored.PlanOf(HomeId).FinishOf(SouthInside));
			Assert.AreEqual(HomeWallFinish.Brick, restored.PlanOf(HomeId).FinishOf(SouthInside.Opposite));
			Assert.IsTrue(restored.Apply(HomeId, HomeEdit.Window(new HomeEdge(2, 4, HomeAxis.Z)), HomeSurroundings.Empty).IsAccepted);
		}

		[Test]
		public void SidesOfOneWallAreFinishedSeparatelyAndUndoReturnsLookAndMoney()
		{
			_homes.Apply(HomeId, HomeEdit.Room(2, 2, 8, 8), HomeSurroundings.Empty);
			HomePlan bare = _homes.PlanOf(HomeId);
			long balance = Balance();
			long paper = 6 * HomePrices.PriceOf(HomeWallFinish.FloralPaper);
			long brick = 6 * HomePrices.PriceOf(HomeWallFinish.Brick);

			Assert.AreEqual(paper, _homes.Apply(HomeId, HomeEdit.FinishWall(SouthInside, HomeWallFinish.FloralPaper), HomeSurroundings.Empty).Cost.MinorUnits);
			Assert.AreEqual(brick, _homes.Apply(HomeId, HomeEdit.FinishWall(SouthInside.Opposite, HomeWallFinish.Brick), HomeSurroundings.Empty).Cost.MinorUnits);
			Assert.AreEqual(HomeWallFinish.FloralPaper, _homes.PlanOf(HomeId).FinishOf(SouthInside));
			Assert.AreEqual(HomeWallFinish.Brick, _homes.PlanOf(HomeId).FinishOf(SouthInside.Opposite));
			Assert.AreEqual(balance - paper - brick, Balance());
			Assert.IsFalse(_homes.PlanOf(HomeId).HasSameContent(bare));
			AssertRefused(HomeEdit.FinishWall(SouthInside, HomeWallFinish.FloralPaper), HomeSurroundings.Empty, HomeEditFailure.NothingToChange);

			Assert.IsTrue(_homes.Undo(HomeId, HomeSurroundings.Empty).IsAccepted);
			Assert.IsTrue(_homes.Undo(HomeId, HomeSurroundings.Empty).IsAccepted);
			Assert.IsTrue(_homes.PlanOf(HomeId).HasSameContent(bare));
			Assert.AreEqual(balance, Balance());
		}

		[Test]
		public void ReplacedFinishAndDemolishedWallReturnPartOfThePrice()
		{
			_homes.Apply(HomeId, HomeEdit.Room(2, 2, 8, 8), HomeSurroundings.Empty);
			_homes.Apply(HomeId, HomeEdit.FinishWall(SouthInside, HomeWallFinish.Tile), HomeSurroundings.Empty);
			long tile = 6 * HomePrices.PriceOf(HomeWallFinish.Tile);
			long paint = 6 * HomePrices.PriceOf(HomeWallFinish.BluePaint);

			Assert.AreEqual(paint - tile * HomePrices.RefundPercent / 100,
				_homes.Check(HomeId, HomeEdit.FinishWall(SouthInside, HomeWallFinish.BluePaint), HomeSurroundings.Empty).Cost.MinorUnits);
			Assert.AreEqual(-(tile + 6 * HomePrices.WallEdge) * HomePrices.RefundPercent / 100,
				_homes.Apply(HomeId, HomeEdit.Demolish(2, 2, 8, 2), HomeSurroundings.Empty).Cost.MinorUnits);
			Assert.IsEmpty(_homes.PlanOf(HomeId).SortedFinishedFaces());
		}

		[Test]
		public void FinishWithoutMoneyOrWallChangesNothing()
		{
			_homes.Apply(HomeId, HomeEdit.Room(2, 2, 8, 8), HomeSurroundings.Empty);
			_ledger.Post(new Transaction("spend", Party.ForAccount(Account), Party.ForExternal("shop"), Money.FromMinorUnits(Balance() - 100), "test", 8, "test"));

			AssertRefused(HomeEdit.FinishRoom(SouthInside, HomeWallFinish.Tile), HomeSurroundings.Empty, HomeEditFailure.NotEnoughMoney);
			AssertRefused(HomeEdit.FinishWall(SouthInside.Step(10), HomeWallFinish.Tile), HomeSurroundings.Empty, HomeEditFailure.NothingToChange);
			Assert.Throws<ArgumentOutOfRangeException>(() => new HomePlan(4, 4).SetFinish(new HomeWallFace(new HomeEdge(1, 1, HomeAxis.X), HomeWallSide.Low), HomeWallFinish.Tile));
		}

		[Test]
		public void OneWallEndsAtTheCrossingWallOfItsOwnSide()
		{
			HomePlan plan = Edited(Edited(new HomePlan(20, 20), HomeEdit.Room(2, 2, 8, 8)), HomeEdit.Wall(5, 2, 5, 8));

			CollectionAssert.AreEqual(new[] { 2, 3, 4 }, HomeWallFaces.OfWall(plan, SouthInside).Select(face => face.Edge.X));
			CollectionAssert.AreEqual(new[] { 2, 3, 4, 5, 6, 7 }, HomeWallFaces.OfWall(plan, SouthInside.Opposite).Select(face => face.Edge.X));
		}

		[Test]
		public void WholeRoomKeepsTheNextRoomAndTheFacadeKeepsTheRooms()
		{
			HomePlan plan = Edited(Edited(new HomePlan(20, 20), HomeEdit.Room(2, 2, 8, 8)), HomeEdit.Wall(5, 2, 5, 8));
			plan = Edited(plan, HomeEdit.Room(12, 12, 15, 15));
			HomePlan room = Edited(plan, HomeEdit.FinishRoom(SouthInside, HomeWallFinish.SagePaint));
			HomePlan facade = Edited(plan, HomeEdit.FinishRoom(SouthInside.Opposite, HomeWallFinish.Brick));
			HomeWallFace partition = new HomeWallFace(new HomeEdge(5, 4, HomeAxis.Z), HomeWallSide.Low);

			Assert.AreEqual(18, room.SortedFinishedFaces().Count);
			Assert.AreEqual(HomeWallFinish.SagePaint, room.FinishOf(partition));
			Assert.AreEqual(HomeWallFinish.None, room.FinishOf(partition.Opposite));
			Assert.AreEqual(HomeWallFinish.None, room.FinishOf(SouthInside.Opposite));
			Assert.AreEqual(24, facade.SortedFinishedFaces().Count);
			Assert.AreEqual(HomeWallFinish.None, facade.FinishOf(SouthInside));
			Assert.AreEqual(HomeWallFinish.None, facade.FinishOf(partition));
		}

		[Test]
		public void FinishStaysWhenARoomIsAttachedAndWhenTheWallGetsADoor()
		{
			HomePlan plan = Edited(Edited(new HomePlan(20, 20), HomeEdit.Room(2, 4, 8, 10)), HomeEdit.FinishRoom(
				new HomeWallFace(new HomeEdge(4, 4, HomeAxis.X), HomeWallSide.Low), HomeWallFinish.Brick));
			int finished = plan.SortedFinishedFaces().Count;
			plan = Edited(Edited(plan, HomeEdit.Room(8, 4, 12, 10)), HomeEdit.Door(new HomeEdge(8, 6, HomeAxis.Z)));

			Assert.AreEqual(finished, plan.SortedFinishedFaces().Count);
			Assert.AreEqual(HomeWallFinish.Brick, plan.FinishOf(new HomeWallFace(new HomeEdge(8, 6, HomeAxis.Z), HomeWallSide.High)));
		}

		[Test]
		public void DamagedSnapshotsAreRejected()
		{
			_homes.Apply(HomeId, HomeEdit.Room(2, 2, 8, 8), HomeSurroundings.Empty);
			Action<HomePlanSnapshot>[] damages =
			{
				plan => plan.Width = 0,
				plan => plan.Walls = null,
				plan => plan.Walls[0].X = 90,
				plan => plan.Walls[0] = plan.Walls[1],
				plan => plan.Finishes = null,
				plan => plan.Finishes = new[] { new HomeFinishSnapshot { X = 15, Z = 15, Axis = HomeAxis.X, Finish = HomeWallFinish.Tile } },
				plan => plan.Finishes = new[] { new HomeFinishSnapshot { X = 2, Z = 2, Axis = HomeAxis.X, Finish = HomeWallFinish.None } },
				plan => plan.Finishes = new[] { new HomeFinishSnapshot { X = 2, Z = 2, Axis = HomeAxis.X, Finish = (HomeWallFinish)99 } },
				plan => plan.Finishes = Enumerable.Repeat(new HomeFinishSnapshot { X = 2, Z = 2, Axis = HomeAxis.X, Finish = HomeWallFinish.Tile }, 2).ToArray(),
				plan => plan.Floors[2] = "1",
				plan => plan.Floors[2] = new string('9', plan.Width),
				plan => plan.Openings = new[] { new HomeOpeningSnapshot { X = 15, Z = 15, Axis = HomeAxis.X, Kind = HomeOpeningKind.Door } }
			};

			foreach (Action<HomePlanSnapshot> damage in damages)
			{
				HomeBuildSnapshot snapshot = _homes.CaptureSnapshot();
				damage(snapshot.Homes.Single().Plan);

				Assert.IsFalse(new HomeBuildService(_ledger, () => 0).TryRestoreSnapshot(snapshot));
			}
		}

		private void AssertRefused(HomeEdit edit, HomeSurroundings surroundings, HomeEditFailure expected)
		{
			HomePlan before = _homes.PlanOf(HomeId);
			long balance = Balance();
			HomeQuote quote = _homes.Apply(HomeId, edit, surroundings);

			Assert.AreEqual(expected, quote.Failure);
			Assert.IsTrue(_homes.PlanOf(HomeId).HasSameContent(before));
			Assert.AreEqual(balance, Balance());
		}

		private long Balance()
		{
			return _ledger.BalanceOf(Account).MinorUnits;
		}

		private static HomeSurroundings With(HomeObstacle obstacle)
		{
			return new HomeSurroundings(new HomePoint(0f, 0f), new HomePoint[0], new[] { obstacle });
		}

		private static HomePlan Edited(HomePlan plan, HomeEdit edit)
		{
			Assert.AreEqual(HomeEditFailure.None, HomeEditor.TryEdit(plan, edit, out HomePlan result), edit.Kind.ToString());

			return result;
		}
	}
}
