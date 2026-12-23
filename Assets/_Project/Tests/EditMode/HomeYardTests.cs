using System;
using System.Linq;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Housing;
using NUnit.Framework;

namespace LifeSim.EditModeTests
{
	public sealed class HomeYardTests
	{
		private const string HomeId = "town.h01.home";
		private const string Account = "account.owner";
		private const long StartingBalance = 1000000;

		private static readonly HomeEdge GateStart = new HomeEdge(10, 6, HomeAxis.X);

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
		public void HomePrices_CostOfRejectsNullPlansAndPricesValidChanges()
		{
			HomePlan before = new HomePlan(4, 4);
			HomePlan after = before.Clone();
			HomeEdge doorStart = new HomeEdge(1, 1, HomeAxis.X);
			after.AddWall(doorStart);
			after.AddWall(doorStart.Step(1));
			Assert.That(after.AddOpening(new HomeOpening(doorStart, HomeOpeningKind.Door)), Is.True);
			after.SetFence(new HomeEdge(1, 2, HomeAxis.Z), HomeFence.Picket);
			after.SetPlant(3, 3, HomePlant.Pine);
			after.SetFloor(1, 1, HomeFloor.Wood);
			after.SetGround(2, 1, HomeGround.Path);

			Assert.That(HomePrices.CostOf(before, after).MinorUnits, Is.EqualTo(17670));
			Assert.Throws<ArgumentNullException>(() => HomePrices.CostOf(null, after));
			Assert.Throws<ArgumentNullException>(() => HomePrices.CostOf(before, null));
		}

		[Test]
		public void HomePrices_PriceOfRejectsUnknownEnumValues()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => HomePrices.PriceOf((HomeOpeningKind)int.MaxValue));
			Assert.Throws<ArgumentOutOfRangeException>(() => HomePrices.PriceOf((HomeFence)int.MaxValue));
			Assert.Throws<ArgumentOutOfRangeException>(() => HomePrices.PriceOf((HomePlant)int.MaxValue));
			Assert.Throws<ArgumentOutOfRangeException>(() => HomePrices.PriceOf((HomeGround)int.MaxValue));
			Assert.Throws<ArgumentOutOfRangeException>(() => HomePrices.PriceOf((HomeFloor)int.MaxValue));
		}

		[Test]
		public void HomeSurroundings_ConstructorRejectsNullCollectionsAndKeepsOptionalInUseEmpty()
		{
			Assert.Throws<ArgumentNullException>(() => new HomeSurroundings(new HomePoint(1f, 2f), null, new HomeObstacle[0]));
			Assert.Throws<ArgumentNullException>(() => new HomeSurroundings(new HomePoint(1f, 2f), new HomePoint[0], null));

			HomeSurroundings surroundings = new HomeSurroundings(new HomePoint(1f, 2f), new HomePoint[0], new HomeObstacle[0]);
			Assert.That(surroundings.Entry, Is.EqualTo(new HomePoint(1f, 2f)));
			Assert.That(surroundings.Destinations, Is.Empty);
			Assert.That(surroundings.Obstacles, Is.Empty);
			Assert.That(surroundings.InUse, Is.Empty);
		}

		[Test]
		public void FenceStopsTheWalkerUntilItGetsAGate()
		{
			HomeSurroundings surroundings = Visiting(new HomePoint(5f, 7f));
			HomeEdit fence = HomeEdit.FenceLine(0, 6, 20, 6, HomeFence.Picket);

			AssertRefused(fence, surroundings, HomeEditFailure.PathBlocked);

			Accept(HomeEdit.FenceLine(0, 6, 10, 6, HomeFence.Picket), surroundings);
			Accept(HomeEdit.Gate(GateStart), surroundings);
			Accept(HomeEdit.FenceLine(12, 6, 20, 6, HomeFence.Picket), surroundings);

			Assert.AreEqual(20, Plan().Fences.Count());
			AssertRefused(HomeEdit.RemoveOpening(GateStart), surroundings, HomeEditFailure.PathBlocked);
			AssertRefused(HomeEdit.Gate(new HomeEdge(5, 15, HomeAxis.X)), surroundings, HomeEditFailure.NeedsFence);
		}

		[Test]
		public void PoolStopsTheWalker()
		{
			HomeSurroundings surroundings = Visiting(new HomePoint(5f, 7f));

			AssertRefused(HomeEdit.PaintGround(0, 6, 19, 9, HomeGround.Pool), surroundings, HomeEditFailure.PathBlocked);
			Accept(HomeEdit.PaintGround(0, 6, 14, 9, HomeGround.Pool), surroundings);
			AssertRefused(HomeEdit.PaintGround(8, 12, 12, 16, HomeGround.Pool), surroundings, HomeEditFailure.PathBlocked);
		}

		[Test]
		public void PoolTakesAnyShapeButNotANarrowOne()
		{
			Accept(HomeEdit.PaintGround(2, 2, 9, 5, HomeGround.Pool));
			Accept(HomeEdit.PaintGround(2, 6, 4, 12, HomeGround.Pool));

			AssertRefused(HomeEdit.PaintGround(12, 12, 13, 18, HomeGround.Pool), HomeSurroundings.Empty, HomeEditFailure.PoolTooNarrow);
			AssertRefused(HomeEdit.Demolish(2, 2, 10, 4), HomeSurroundings.Empty, HomeEditFailure.PoolTooNarrow);
			Accept(HomeEdit.FillPool(9, 5));
			Assert.IsTrue(Plan().HasSameContent(new HomePlan(20, 20)));
		}

		[Test]
		public void HouseFencePoolAndTreeKeepOutOfEachOther()
		{
			Accept(HomeEdit.Room(2, 2, 8, 8));
			Accept(HomeEdit.PaintGround(10, 2, 14, 6, HomeGround.Pool));
			Accept(HomeEdit.PlantAt(12, 12, HomePlant.FreshTree));
			Accept(HomeEdit.FenceLine(2, 16, 10, 16, HomeFence.Board));

			AssertRefused(HomeEdit.PaintGround(6, 6, 12, 10, HomeGround.Pool), HomeSurroundings.Empty, HomeEditFailure.NeedsYard);
			AssertRefused(HomeEdit.PaintGround(4, 14, 8, 18, HomeGround.Pool), HomeSurroundings.Empty, HomeEditFailure.NeedsYard);
			AssertRefused(HomeEdit.PaintGround(10, 10, 13, 13, HomeGround.Pool), HomeSurroundings.Empty, HomeEditFailure.ObjectInTheWay);
			AssertRefused(HomeEdit.Room(10, 2, 18, 8), HomeSurroundings.Empty, HomeEditFailure.PoolInTheWay);
			AssertRefused(HomeEdit.FenceLine(12, 0, 12, 10, HomeFence.Picket), HomeSurroundings.Empty, HomeEditFailure.PoolInTheWay);
			AssertRefused(HomeEdit.PaintFloor(10, 2, 11, 3, HomeFloor.Stone), HomeSurroundings.Empty, HomeEditFailure.PoolInTheWay);
			AssertRefused(HomeEdit.Room(10, 10, 14, 14), HomeSurroundings.Empty, HomeEditFailure.ObjectInTheWay);
			AssertRefused(HomeEdit.PlantAt(4, 4, HomePlant.Bush), HomeSurroundings.Empty, HomeEditFailure.NeedsYard);
			AssertRefused(HomeEdit.PlantAt(4, 16, HomePlant.Bush), HomeSurroundings.Empty, HomeEditFailure.NeedsYard);
			AssertRefused(HomeEdit.PlantAt(0, 4, HomePlant.Bush), HomeSurroundings.Empty, HomeEditFailure.OutsideLot);
			AssertRefused(HomeEdit.FenceLine(15, 15, 22, 15, HomeFence.Hedge), HomeSurroundings.Empty, HomeEditFailure.OutsideLot);
		}

		[Test]
		public void NewRoomReplacesThePathAndTheFenceUnderIt()
		{
			Accept(HomeEdit.PaintGround(0, 4, 19, 5, HomeGround.Path));
			Accept(HomeEdit.FenceLine(0, 6, 20, 6, HomeFence.Hedge));
			Accept(HomeEdit.Room(4, 2, 12, 10));

			Assert.AreEqual(HomeGround.Lawn, Plan().GroundAt(5, 4));
			Assert.AreEqual(HomeGround.Path, Plan().GroundAt(2, 4));
			Assert.IsFalse(Plan().TryGetFence(new HomeEdge(6, 6, HomeAxis.X), out HomeFence _));
			Assert.IsTrue(Plan().TryGetFence(new HomeEdge(2, 6, HomeAxis.X), out HomeFence _));
		}

		[Test]
		public void PathGoesAroundTheHouseAndThePool()
		{
			Accept(HomeEdit.Room(2, 2, 6, 6));
			Accept(HomeEdit.PaintGround(10, 2, 13, 6, HomeGround.Pool));
			Accept(HomeEdit.PaintGround(0, 3, 19, 4, HomeGround.Path));

			Assert.AreEqual(HomeGround.Lawn, Plan().GroundAt(3, 3));
			Assert.AreEqual(HomeGround.Pool, Plan().GroundAt(11, 3));
			Assert.AreEqual(HomeGround.Path, Plan().GroundAt(8, 3));
		}

		[Test]
		public void WholeYardIsUndoneAndRedoneWithTheMoney()
		{
			HomePlan empty = Plan();
			HomeEdit[] edits =
			{
				HomeEdit.FenceLine(0, 6, 20, 6, HomeFence.Picket),
				HomeEdit.Gate(GateStart),
				HomeEdit.PaintGround(10, 0, 11, 12, HomeGround.Path),
				HomeEdit.PaintGround(2, 8, 7, 12, HomeGround.Pool),
				HomeEdit.PlantAt(15, 15, HomePlant.BlossomTree)
			};
			long price = 20 * HomePrices.PriceOf(HomeFence.Picket) + HomePrices.Gate + 26 * HomePrices.PathCell + 30 * HomePrices.PoolCell
				+ HomePrices.PriceOf(HomePlant.BlossomTree);

			foreach (HomeEdit edit in edits)
			{
				Accept(edit);
			}

			HomePlan full = Plan();
			Assert.AreEqual(StartingBalance - price, Balance());

			foreach (HomeEdit _ in edits)
			{
				Assert.IsTrue(_homes.Undo(HomeId, HomeSurroundings.Empty).IsAccepted);
			}

			Assert.IsTrue(Plan().HasSameContent(empty));
			Assert.AreEqual(StartingBalance, Balance());

			foreach (HomeEdit _ in edits)
			{
				Assert.IsTrue(_homes.Redo(HomeId, HomeSurroundings.Empty).IsAccepted);
			}

			Assert.IsTrue(Plan().HasSameContent(full));
			Accept(HomeEdit.Demolish(0, 0, 20, 20));
			Assert.IsTrue(Plan().HasSameContent(empty));
			Assert.AreEqual(StartingBalance - price + price * HomePrices.RefundPercent / 100, Balance());
		}

		[TestCase(HomeObstacleKind.Furniture, HomeEditFailure.ObjectInTheWay)]
		[TestCase(HomeObstacleKind.Yard, HomeEditFailure.ObjectInTheWay)]
		[TestCase(HomeObstacleKind.Person, HomeEditFailure.PersonInTheWay)]
		public void NothingIsBuiltThroughAnObjectOrAPerson(HomeObstacleKind kind, HomeEditFailure expected)
		{
			HomeSurroundings surroundings = new HomeSurroundings(new HomePoint(0f, 0f), new HomePoint[0], new[] { new HomeObstacle(kind, 2.8f, 2.8f, 3.2f, 3.2f) });

			AssertRefused(HomeEdit.PaintGround(4, 4, 8, 8, HomeGround.Pool), surroundings, expected);
			AssertRefused(HomeEdit.FenceLine(4, 6, 9, 6, HomeFence.Picket), surroundings, expected);
			AssertRefused(HomeEdit.PlantAt(6, 6, HomePlant.Pine), surroundings, expected);
			Accept(HomeEdit.PaintGround(4, 4, 8, 8, HomeGround.Path), surroundings);
		}

		[Test]
		public void SavedYardIsRestoredAndADamagedOneIsRejected()
		{
			Accept(HomeEdit.FenceLine(0, 6, 20, 6, HomeFence.Hedge));
			Accept(HomeEdit.Gate(GateStart));
			Accept(HomeEdit.PaintGround(2, 8, 7, 12, HomeGround.Pool));
			Accept(HomeEdit.PaintGround(10, 0, 11, 12, HomeGround.Path));
			Accept(HomeEdit.PlantAt(15, 15, HomePlant.FlowerBush));
			HomeBuildService restored = new HomeBuildService(_ledger, () => 9);

			Assert.IsTrue(restored.TryRestoreSnapshot(_homes.CaptureSnapshot()));
			Assert.IsTrue(restored.PlanOf(HomeId).HasSameContent(Plan()));

			Action<HomePlanSnapshot>[] damages =
			{
				plan => plan.Fences = null,
				plan => plan.Fences[1] = plan.Fences[0],
				plan => plan.Fences[0].Kind = (HomeFence)9,
				plan => plan.Fences = new HomeFenceSnapshot[0],
				plan => plan.Ground = null,
				plan => plan.Ground[3] = "0",
				plan => plan.Ground[3] = new string('7', plan.Width),
				plan => plan.Ground[17] = new string('2', plan.Width),
				plan => plan.Floors[9] = new string('1', plan.Width),
				plan => plan.Plants = null,
				plan => plan.Plants[0].X = 0,
				plan => plan.Plants[0].Kind = (HomePlant)40
			};

			for (int index = 0; index < damages.Length; index++)
			{
				HomeBuildSnapshot snapshot = _homes.CaptureSnapshot();
				damages[index](snapshot.Homes.Single().Plan);

				Assert.IsFalse(new HomeBuildService(_ledger, () => 0).TryRestoreSnapshot(snapshot), "damage " + index);
			}
		}

		private void Accept(HomeEdit edit)
		{
			Accept(edit, HomeSurroundings.Empty);
		}

		private void Accept(HomeEdit edit, HomeSurroundings surroundings)
		{
			Assert.AreEqual(HomeEditFailure.None, _homes.Apply(HomeId, edit, surroundings).Failure, edit.Kind.ToString());
		}

		private void AssertRefused(HomeEdit edit, HomeSurroundings surroundings, HomeEditFailure expected)
		{
			HomePlan before = Plan();
			long balance = Balance();

			Assert.AreEqual(expected, _homes.Apply(HomeId, edit, surroundings).Failure, edit.Kind.ToString());
			Assert.IsTrue(Plan().HasSameContent(before));
			Assert.AreEqual(balance, Balance());
		}

		private HomePlan Plan()
		{
			return _homes.PlanOf(HomeId);
		}

		private long Balance()
		{
			return _ledger.BalanceOf(Account).MinorUnits;
		}

		private static HomeSurroundings Visiting(HomePoint destination)
		{
			return new HomeSurroundings(new HomePoint(5f, 0.25f), new[] { destination }, new HomeObstacle[0]);
		}
	}
}
