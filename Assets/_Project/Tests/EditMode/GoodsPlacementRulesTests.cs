using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Housing;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	public sealed class GoodsPlacementRulesTests
	{
		private static readonly HomeGood Shelf = new HomeGood("shelf", HomeGoodCategory.Fun, 100,
			new HomeObstacle(HomeObstacleKind.Furniture, -0.4f, -0.15f, 0.4f, 0.15f));

		private static readonly HomeGood Rug = new HomeGood("rug", HomeGoodCategory.Decor, 100,
			new HomeObstacle(HomeObstacleKind.Furniture, -0.6f, -0.4f, 0.6f, 0.4f), isFlat: true);

		private static readonly HomeGood Table = new HomeGood("table", HomeGoodCategory.Kitchen, 100, Square(0.5f), surface: Square(0.4f));

		private static readonly HomeGood Cup = new HomeGood("cup", HomeGoodCategory.Kitchen, 100, Square(0.1f), needsSurface: true);

		private HomePlan _plan;

		[SetUp]
		public void SetUp()
		{
			Assert.AreEqual(HomeEditFailure.None, HomeEditor.TryEdit(new HomePlan(30, 30), HomeEdit.Room(6, 6, 16, 16), out _plan));
		}

		[Test]
		public void OpenFloorUsesTheQuarterMetreGrid()
		{
			Assert.AreEqual(new Vector2Int(525, 550), GoodsPlacementRules.Snap(_plan, Shelf, 0, new Vector2(5.3f, 5.41f)));
		}

		[TestCase(5.5f, 7.75f, 2)]
		[TestCase(5.5f, 3.3f, 0)]
		[TestCase(3.35f, 5.5f, 1)]
		[TestCase(7.7f, 5.5f, 3)]
		public void NearAWallTheItemTouchesItWithoutEnteringIt(float x, float z, int turns)
		{
			Vector2Int place = GoodsPlacementRules.Snap(_plan, Shelf, turns, new Vector2(x, z));
			HomeObstacle area = Shelf.AreaOf(new HomeFurnishing("shelf", "shelf", place.x, place.y, turns));
			float gap = Mathf.Min(area.MinX - 3f, 8f - area.MaxX, area.MinZ - 3f, 8f - area.MaxZ);

			Assert.That(gap, Is.InRange(HomeSiteRules.WallHalfThickness, HomeSiteRules.WallHalfThickness + 0.02f));
		}

		[Test]
		public void RugsIgnoreWalls()
		{
			Assert.AreEqual(new Vector2Int(550, 750), GoodsPlacementRules.Snap(_plan, Rug, 0, new Vector2(5.5f, 7.55f)));
		}

		[Test]
		public void PointingPrefersTheSmallerItem()
		{
			HomeGoods goods = new HomeGoods(new[] { Shelf, Rug });
			_plan.SetItem(new HomeFurnishing("rug.1", "rug", 550, 550, 0));
			_plan.SetItem(new HomeFurnishing("shelf.1", "shelf", 550, 550, 0));

			Assert.AreEqual("shelf.1", GoodsPlacementRules.ItemAt(_plan, goods, new Vector2(5.5f, 5.5f))?.Id);
			Assert.AreEqual("rug.1", GoodsPlacementRules.ItemAt(_plan, goods, new Vector2(5.5f, 5.8f))?.Id);
			Assert.IsNull(GoodsPlacementRules.ItemAt(_plan, goods, new Vector2(4f, 4f)));
		}

		[TestCase(5.52f, 5.48f, 550, 550)]
		[TestCase(5.97f, 5.5f, 580, 550)]
		[TestCase(5.03f, 5.99f, 520, 580)]
		public void SmallThingsSnapInsideTheSurface(float x, float z, int expectedX, int expectedZ)
		{
			HomeObstacle surface = Table.SurfaceOf(new HomeFurnishing("table.1", "table", 550, 550, 0)).Value;

			Assert.AreEqual(new Vector2Int(expectedX, expectedZ), GoodsPlacementRules.SnapOnSurface(surface, Cup, 0, new Vector2(x, z)));
		}

		[Test]
		public void PointingAtFurnitureFindsTheHighestSurfaceUnderThePointer()
		{
			HomeGoods goods = new HomeGoods(new[] { Shelf, Table, Cup });
			_plan.SetItem(new HomeFurnishing("low", "table", 550, 550, 0));
			_plan.SetItem(new HomeFurnishing("high", "table", 550, 640, 0));
			_plan.SetItem(new HomeFurnishing("shelf.1", "shelf", 400, 400, 0));
			Vector2? pointed = new Vector2(5.5f, 5.95f);

			Assert.AreEqual("high", GoodsPlacementRules.SupportUnder(_plan, goods, _ => pointed, item => item.Id == "high" ? 0.8f : 0.5f)?.Id);
			pointed = new Vector2(5.5f, 5.2f);
			Assert.AreEqual("low", GoodsPlacementRules.SupportUnder(_plan, goods, _ => pointed, _ => 0.5f)?.Id);
			pointed = new Vector2(4f, 4f);
			Assert.IsNull(GoodsPlacementRules.SupportUnder(_plan, goods, _ => pointed, _ => 0.5f));
			Assert.IsNull(GoodsPlacementRules.SupportUnder(_plan, goods, _ => null, _ => 0.5f));
		}

		private static HomeObstacle Square(float half)
		{
			return new HomeObstacle(HomeObstacleKind.Furniture, -half, -half, half, half);
		}
	}
}
