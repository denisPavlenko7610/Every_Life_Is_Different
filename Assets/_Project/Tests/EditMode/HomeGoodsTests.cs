using System;
using System.Linq;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Housing;
using NUnit.Framework;

namespace LifeSim.EditModeTests
{
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	public sealed class HomeGoodsTests
	{
		private const string HomeId = "town.h01.home";
		private const string Account = "account.owner";
		private const long StartingBalance = 200000;
		private const long BedPrice = 18000;

		private static readonly HomeGoods Goods = new HomeGoods(new[]
		{
			new HomeGood("bed", HomeGoodCategory.Bedroom, BedPrice, Area(1f, 2f), new HomePoint(-0.9f, 0f), needsRoof: true),
			new HomeGood("chair", HomeGoodCategory.Seating, 5000, Area(0.6f, 0.6f), new HomePoint(0f, 0.7f), seat: HomeSeatKind.Chair),
			new HomeGood("sofa", HomeGoodCategory.Seating, 22000, Area(1.6f, 0.8f), new HomePoint(0f, 0.9f), seat: HomeSeatKind.Lounge),
			new HomeGood("tv", HomeGoodCategory.Fun, 29000, Area(0.9f, 0.5f), needsRoof: true, seatNeed: new HomeSeatNeed(HomeSeatKind.Lounge, 5f, true)),
			new HomeGood("rug", HomeGoodCategory.Decor, 4500, Area(1.2f, 0.8f), isFlat: true)
		});

		private Ledger _ledger;
		private HomeBuildService _homes;

		[SetUp]
		public void SetUp()
		{
			_ledger = new Ledger();
			_ledger.OpenAccount(Account, "opening", Money.FromMinorUnits(StartingBalance), 0);
			_homes = CreateService(House());
		}

		[Test]
		public void BoughtBedStandsInTheRoomAndUndoReturnsTheMoney()
		{
			HomeQuote bought = Apply(HomeEdit.PlaceItem("bed", 500, 500, 0));
			HomeFurnishing bed = _homes.PlanOf(HomeId).SortedItems().Single();

			Assert.AreEqual(HomeEditFailure.None, bought.Failure);
			Assert.AreEqual(BedPrice, bought.Cost.MinorUnits);
			Assert.AreEqual(StartingBalance - BedPrice, Balance());
			Assert.AreEqual("bed", bed.Good);

			Assert.IsTrue(_homes.Undo(HomeId, HomeSurroundings.Empty).IsAccepted);
			Assert.IsEmpty(_homes.PlanOf(HomeId).SortedItems());
			Assert.AreEqual(StartingBalance, Balance());

			Assert.IsTrue(_homes.Redo(HomeId, HomeSurroundings.Empty).IsAccepted);
			Assert.AreEqual(bed, _homes.PlanOf(HomeId).SortedItems().Single());
			Assert.AreEqual(StartingBalance - BedPrice, Balance());
		}

		[Test]
		public void MovingIsFreeAndSellingReturnsSixtyPercent()
		{
			Apply(HomeEdit.PlaceItem("bed", 500, 500, 0));
			string id = _homes.PlanOf(HomeId).SortedItems().Single().Id;
			HomeQuote moved = Apply(HomeEdit.MoveItem(id, 600, 500, 1));

			Assert.IsTrue(moved.IsAccepted);
			Assert.IsTrue(moved.Cost.IsZero);
			Assert.AreEqual(new HomeFurnishing(id, "bed", 600, 500, 1), _homes.PlanOf(HomeId).SortedItems().Single());

			HomeQuote sold = Apply(HomeEdit.SellItem(id));
			Assert.AreEqual(-BedPrice * HomePrices.RefundPercent / 100, sold.Cost.MinorUnits);
			Assert.IsEmpty(_homes.PlanOf(HomeId).SortedItems());

			Assert.IsTrue(_homes.Undo(HomeId, HomeSurroundings.Empty).IsAccepted);
			Assert.AreEqual(StartingBalance - BedPrice, Balance());
			Assert.AreEqual(id, _homes.PlanOf(HomeId).SortedItems().Single().Id);
		}

		[Test]
		public void SoldAndBoughtAgainNeverReusesAnId()
		{
			Apply(HomeEdit.PlaceItem("chair", 500, 500, 0));
			string first = _homes.PlanOf(HomeId).SortedItems().Single().Id;
			Apply(HomeEdit.SellItem(first));
			Apply(HomeEdit.PlaceItem("chair", 500, 500, 0));

			Assert.AreNotEqual(first, _homes.PlanOf(HomeId).SortedItems().Single().Id);
		}

		[Test]
		public void WithoutMoneyNothingAppears()
		{
			_ledger.Post(new Transaction("spend", Party.ForAccount(Account), Party.ForExternal("external.shop"), Money.FromMinorUnits(StartingBalance - 100),
				"test", 0, "test"));

			AssertRefused(HomeEdit.PlaceItem("bed", 500, 500, 0), HomeEditFailure.NotEnoughMoney);
		}

		[TestCase("bed", 500, 40, 0, HomeEditFailure.OutsideLot)]
		[TestCase("bed", 500, 1200, 0, HomeEditFailure.NeedsRoof)]
		[TestCase("chair", 300, 500, 0, HomeEditFailure.ObjectInTheWay)]
		[TestCase("chair", 500, 335, 0, HomeEditFailure.OpeningInTheWay)]
		[TestCase("chair", 500, 765, 0, HomeEditFailure.NeedsAccess)]
		public void BadPlacesCostNothing(string good, int x, int z, int turns, HomeEditFailure expected)
		{
			AssertRefused(HomeEdit.PlaceItem(good, x, z, turns), expected);
		}

		[Test]
		public void FurnitureNeverCoversOtherFurnitureOrItsApproach()
		{
			Apply(HomeEdit.PlaceItem("bed", 500, 500, 0));

			AssertRefused(HomeEdit.PlaceItem("chair", 520, 520, 0), HomeEditFailure.ObjectInTheWay);
			AssertRefused(HomeEdit.PlaceItem("chair", 400, 500, 0), HomeEditFailure.PathBlocked);
			Assert.IsTrue(Apply(HomeEdit.PlaceItem("rug", 520, 520, 0)).IsAccepted);
			Assert.IsTrue(Apply(HomeEdit.PlaceItem("chair", 600, 420, 0)).IsAccepted);
		}

		[Test]
		public void WallsAndPoolsRespectFurniture()
		{
			Apply(HomeEdit.PlaceItem("bed", 500, 500, 0));
			Apply(HomeEdit.PlaceItem("chair", 500, 1200, 0));

			AssertRefused(HomeEdit.Wall(9, 10, 14, 10), HomeEditFailure.ObjectInTheWay);
			AssertRefused(HomeEdit.PaintGround(8, 22, 12, 26, HomeGround.Pool), HomeEditFailure.ObjectInTheWay);
		}

		[Test]
		public void FurnitureInUseStaysWhereItIs()
		{
			Apply(HomeEdit.PlaceItem("bed", 500, 500, 0));
			string id = _homes.PlanOf(HomeId).SortedItems().Single().Id;
			HomeSurroundings busy = Busy(id);

			Assert.AreEqual(HomeEditFailure.InUse, _homes.Apply(HomeId, HomeEdit.MoveItem(id, 600, 500, 0), busy).Failure);
			Assert.AreEqual(HomeEditFailure.InUse, _homes.Apply(HomeId, HomeEdit.SellItem(id), busy).Failure);
			Assert.AreEqual(HomeEditFailure.InUse, _homes.Undo(HomeId, busy).Failure);
			Assert.IsTrue(_homes.Apply(HomeId, HomeEdit.PlaceItem("chair", 600, 600, 0), busy).IsAccepted);
			Assert.AreEqual(id, _homes.PlanOf(HomeId).SortedItems().First().Id);
		}

		[Test]
		public void PoolInUseIsNeitherFilledNorReshaped()
		{
			HomePlan plan = House();
			Assert.AreEqual(HomeEditFailure.None, HomeEditor.TryEdit(plan, HomeEdit.PaintGround(4, 22, 9, 27, HomeGround.Pool), out plan));
			_homes = CreateService(plan);
			HomeSurroundings busy = Busy(HomePool.Of(plan).Single().Id);

			Assert.AreEqual(HomeEditFailure.InUse, _homes.Apply(HomeId, HomeEdit.FillPool(5, 23), busy).Failure);
			Assert.AreEqual(HomeEditFailure.InUse, _homes.Apply(HomeId, HomeEdit.PaintGround(10, 22, 12, 27, HomeGround.Pool), busy).Failure);
			Assert.IsTrue(_homes.Apply(HomeId, HomeEdit.FillPool(5, 23), HomeSurroundings.Empty).IsAccepted);
		}

		[Test]
		public void TelevisionFindsTheSofaThatFacesIt()
		{
			HomePlan plan = House();
			HomeFurnishing tv = new HomeFurnishing("tv", "tv", 500, 750, 2);
			plan.SetItem(tv);
			Assert.IsNull(Goods.SeatFor(plan, tv));

			plan.SetItem(new HomeFurnishing("sofa.away", "sofa", 500, 600, 2));
			plan.SetItem(new HomeFurnishing("chair", "chair", 500, 650, 0));
			Assert.IsNull(Goods.SeatFor(plan, tv));

			plan.SetItem(new HomeFurnishing("sofa.far", "sofa", 500, 400, 0));
			Assert.AreEqual("sofa.far", Goods.SeatFor(plan, tv)?.Id);

			plan.SetItem(new HomeFurnishing("sofa.near", "sofa", 550, 500, 0));
			Assert.AreEqual("sofa.near", Goods.SeatFor(plan, tv)?.Id);
			Assert.AreEqual("sofa.far", Goods.SeatFor(plan, tv, "sofa.far")?.Id);
		}

		[Test]
		public void SnapshotKeepsFurnitureAndRejectsDamage()
		{
			Apply(HomeEdit.PlaceItem("bed", 500, 500, 3));
			HomeBuildService restored = new HomeBuildService(_ledger, () => 0);
			Assert.IsTrue(restored.TryRestoreSnapshot(_homes.CaptureSnapshot()));
			Assert.IsTrue(restored.PlanOf(HomeId).HasSameContent(_homes.PlanOf(HomeId)));

			Action<HomePlanSnapshot>[] damages =
			{
				plan => plan.Items = null,
				plan => plan.Items[0] = null,
				plan => plan.Items[0].Id = "",
				plan => plan.Items[0].Turns = 4,
				plan => plan.Items = new[] { plan.Items[0], plan.Items[0] }
			};

			foreach (Action<HomePlanSnapshot> damage in damages)
			{
				HomeBuildSnapshot snapshot = _homes.CaptureSnapshot();
				damage(snapshot.Homes.Single().Plan);

				Assert.IsFalse(new HomeBuildService(_ledger, () => 0).TryRestoreSnapshot(snapshot));
			}
		}

		[Test]
		public void PoolOffersALadderAndLapsInsideTheWater()
		{
			HomePlan plan = new HomePlan(40, 40);
			Assert.AreEqual(HomeEditFailure.None, HomeEditor.TryEdit(plan, HomeEdit.PaintGround(10, 10, 21, 15, HomeGround.Pool), out plan));
			Assert.AreEqual(HomeEditFailure.None, HomeEditor.TryEdit(plan, HomeEdit.PaintGround(10, 16, 15, 25, HomeGround.Pool), out plan));
			HomePool pool = HomePool.Of(plan).Single();

			Assert.IsFalse(pool.Contains(CellOf(pool.Approach.X), CellOf(pool.Approach.Z)));
			Assert.GreaterOrEqual(pool.Laps.Count, 3);
			AssertInWater(pool, pool.Laps.ToArray());
			AssertInWater(pool, pool.PathBetween(pool.Laps[0], pool.Laps[pool.Laps.Count - 1]).ToArray());
		}

		[Test]
		public void LadderAvoidsAFencedSide()
		{
			HomePlan plan = new HomePlan(40, 40);
			Assert.AreEqual(HomeEditFailure.None, HomeEditor.TryEdit(plan, HomeEdit.PaintGround(10, 10, 19, 14, HomeGround.Pool), out plan));
			HomePool open = HomePool.Of(plan).Single();
			int fenceLine = open.OutwardZ > 0 ? 16 : 9;
			Assert.AreEqual(HomeEditFailure.None, HomeEditor.TryEdit(plan, HomeEdit.FenceLine(8, fenceLine, 22, fenceLine, HomeFence.Board), out plan));
			HomePool fenced = HomePool.Of(plan).Single();

			Assert.AreEqual(-open.OutwardZ, fenced.OutwardZ);
		}

		private static void AssertInWater(HomePool pool, HomePoint[] path)
		{
			for (int index = 1; index < path.Length; index++)
			{
				for (float share = 0f; share <= 1f; share += 0.05f)
				{
					float x = path[index - 1].X + (path[index].X - path[index - 1].X) * share;
					float z = path[index - 1].Z + (path[index].Z - path[index - 1].Z) * share;
					Assert.IsTrue(pool.Contains(CellOf(x - 0.2f), CellOf(z - 0.2f)) && pool.Contains(CellOf(x + 0.2f), CellOf(z + 0.2f)));
				}
			}
		}

		private static int CellOf(float position)
		{
			return (int)Math.Floor(position / HomePlan.CellSize);
		}

		private HomeBuildService CreateService(HomePlan plan)
		{
			HomeBuildService service = new HomeBuildService(_ledger, () => 7);
			service.UseGoods(Goods);
			service.Register(HomeId, Account, plan);

			return service;
		}

		private static HomePlan House()
		{
			HomePlan plan = new HomePlan(30, 30);
			Assert.AreEqual(HomeEditFailure.None, HomeEditor.TryEdit(plan, HomeEdit.Room(6, 6, 16, 16), out plan));
			Assert.AreEqual(HomeEditFailure.None, HomeEditor.TryEdit(plan, HomeEdit.Door(new HomeEdge(9, 6, HomeAxis.X)), out plan));

			return plan;
		}

		private HomeQuote Apply(HomeEdit edit)
		{
			return _homes.Apply(HomeId, edit, HomeSurroundings.Empty);
		}

		private void AssertRefused(HomeEdit edit, HomeEditFailure expected)
		{
			HomePlan before = _homes.PlanOf(HomeId);
			long balance = Balance();

			Assert.AreEqual(expected, Apply(edit).Failure);
			Assert.IsTrue(_homes.PlanOf(HomeId).HasSameContent(before));
			Assert.AreEqual(balance, Balance());
		}

		private long Balance()
		{
			return _ledger.BalanceOf(Account).MinorUnits;
		}

		private static HomeSurroundings Busy(string id)
		{
			return new HomeSurroundings(new HomePoint(0f, 0f), new HomePoint[0], new HomeObstacle[0], new[] { id });
		}

		private static HomeObstacle Area(float width, float depth)
		{
			return new HomeObstacle(HomeObstacleKind.Furniture, -width * 0.5f, -depth * 0.5f, width * 0.5f, depth * 0.5f);
		}
	}
}
