using System;
using LifeSim.Gameplay.Economy;

namespace LifeSim.Gameplay.Housing
{
	public static class HomePrices
	{
		public const long WallEdge = 1000;
		public const long Door = 6000;
		public const long Window = 4500;
		public const long Gate = 3000;
		public const long PathCell = 120;
		public const long PoolCell = 4000;
		public const long RefundPercent = 60;

		public static Money CostOf(HomePlan before, HomePlan after)
		{
			return CostOf(before, after, HomeGoods.Empty);
		}

		public static Money CostOf(HomePlan before, HomePlan after, HomeGoods goods)
		{
			if (before == null || after == null)
			{
				throw new ArgumentNullException(before == null ? nameof(before) : nameof(after));
			}

			long added = 0;
			long removed = 0;

			foreach (HomeEdge edge in after.Walls)
			{
				added += before.HasWall(edge) ? 0 : WallEdge;
			}

			foreach (HomeEdge edge in before.Walls)
			{
				removed += after.HasWall(edge) ? 0 : WallEdge;
			}

			foreach (HomeOpening opening in after.SortedOpenings())
			{
				added += Contains(before, opening) ? 0 : PriceOf(opening.Kind);
			}

			foreach (HomeOpening opening in before.SortedOpenings())
			{
				removed += Contains(after, opening) ? 0 : PriceOf(opening.Kind);
			}

			foreach (HomeEdge edge in after.Fences)
			{
				after.TryGetFence(edge, out HomeFence fence);
				added += before.TryGetFence(edge, out HomeFence old) && old == fence ? 0 : PriceOf(fence);
			}

			foreach (HomeEdge edge in before.Fences)
			{
				before.TryGetFence(edge, out HomeFence fence);
				removed += after.TryGetFence(edge, out HomeFence current) && current == fence ? 0 : PriceOf(fence);
			}

			foreach (HomePlanting plant in after.SortedPlants())
			{
				added += Contains(before, plant) ? 0 : PriceOf(plant.Plant);
			}

			foreach (HomePlanting plant in before.SortedPlants())
			{
				removed += Contains(after, plant) ? 0 : PriceOf(plant.Plant);
			}

			foreach (HomeWallFace face in after.FinishedFaces)
			{
				added += before.FinishOf(face) == after.FinishOf(face) ? 0 : PriceOf(after.FinishOf(face));
			}

			foreach (HomeWallFace face in before.FinishedFaces)
			{
				removed += before.FinishOf(face) == after.FinishOf(face) ? 0 : PriceOf(before.FinishOf(face));
			}

			foreach (HomeFurnishing item in after.SortedItems())
			{
				added += before.TryGetItem(item.Id, out HomeFurnishing _) ? 0 : PriceOf(item, goods);
			}

			foreach (HomeFurnishing item in before.SortedItems())
			{
				removed += after.TryGetItem(item.Id, out HomeFurnishing _) ? 0 : PriceOf(item, goods);
			}

			for (int z = 0; z < after.Depth; z++)
			{
				for (int x = 0; x < after.Width; x++)
				{
					HomeFloor old = before.FloorAt(x, z);
					HomeFloor current = after.FloorAt(x, z);

					if (old != current)
					{
						added += PriceOf(current);
						removed += PriceOf(old);
					}

					HomeGround oldGround = before.GroundAt(x, z);
					HomeGround ground = after.GroundAt(x, z);

					if (oldGround != ground)
					{
						added += PriceOf(ground);
						removed += PriceOf(oldGround);
					}
				}
			}

			return Money.FromMinorUnits(added - removed * RefundPercent / 100);
		}

		public static long PriceOf(HomeOpeningKind kind)
		{
			switch (kind)
			{
				case HomeOpeningKind.Door:
					return Door;
				case HomeOpeningKind.Window:
					return Window;
				case HomeOpeningKind.Gate:
					return Gate;
				default:
					throw new ArgumentOutOfRangeException(nameof(kind), "Unknown opening.");
			}
		}

		public static long PriceOf(HomeFence fence)
		{
			switch (fence)
			{
				case HomeFence.Picket:
					return 400;
				case HomeFence.Board:
					return 550;
				case HomeFence.Hedge:
					return 700;
				default:
					throw new ArgumentOutOfRangeException(nameof(fence), "Unknown fence.");
			}
		}

		public static long PriceOf(HomePlant plant)
		{
			switch (plant)
			{
				case HomePlant.FreshTree:
				case HomePlant.DeepTree:
				case HomePlant.Pine:
					return 9000;
				case HomePlant.BlossomTree:
					return 12000;
				case HomePlant.Bush:
					return 2000;
				case HomePlant.FlowerBush:
					return 2500;
				default:
					throw new ArgumentOutOfRangeException(nameof(plant), "Unknown plant.");
			}
		}

		public static long PriceOf(HomeGround ground)
		{
			switch (ground)
			{
				case HomeGround.Lawn:
					return 0;
				case HomeGround.Path:
					return PathCell;
				case HomeGround.Pool:
					return PoolCell;
				default:
					throw new ArgumentOutOfRangeException(nameof(ground), "Unknown ground.");
			}
		}

		public static long PriceOf(HomeWallFinish finish)
		{
			switch (finish)
			{
				case HomeWallFinish.None:
					return 0;
				case HomeWallFinish.WhitePaint:
				case HomeWallFinish.SagePaint:
				case HomeWallFinish.BluePaint:
				case HomeWallFinish.RosePaint:
					return 100;
				case HomeWallFinish.StripedPaper:
				case HomeWallFinish.FloralPaper:
					return 180;
				case HomeWallFinish.Siding:
					return 200;
				case HomeWallFinish.Planks:
					return 250;
				case HomeWallFinish.Tile:
					return 300;
				case HomeWallFinish.Brick:
					return 350;
				default:
					throw new ArgumentOutOfRangeException(nameof(finish), "Unknown wall finish.");
			}
		}

		public static long PriceOf(HomeFloor floor)
		{
			switch (floor)
			{
				case HomeFloor.None:
					return 0;
				case HomeFloor.Wood:
				case HomeFloor.LightWood:
					return 150;
				case HomeFloor.Tile:
					return 250;
				case HomeFloor.Stone:
					return 200;
				default:
					throw new ArgumentOutOfRangeException(nameof(floor), "Unknown floor.");
			}
		}

		private static long PriceOf(HomeFurnishing item, HomeGoods goods)
		{
			return goods.TryGet(item.Good, out HomeGood good) ? good.Price : 0;
		}

		private static bool Contains(HomePlan plan, HomePlanting planting)
		{
			return plan.TryGetPlant(planting.X, planting.Z, out HomePlant existing) && existing == planting.Plant;
		}

		private static bool Contains(HomePlan plan, HomeOpening opening)
		{
			return plan.TryGetOpening(opening.Start, out HomeOpening existing) && existing.Equals(opening);
		}
	}
}
