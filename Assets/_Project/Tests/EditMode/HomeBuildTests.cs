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
			HomeBuildService restored = new HomeBuildService(_ledger, () => 9);

			Assert.IsTrue(restored.TryRestoreSnapshot(_homes.CaptureSnapshot()));
			Assert.IsTrue(restored.PlanOf(HomeId).HasSameContent(_homes.PlanOf(HomeId)));
			Assert.IsTrue(restored.Apply(HomeId, HomeEdit.Window(new HomeEdge(2, 4, HomeAxis.Z)), HomeSurroundings.Empty).IsAccepted);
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
