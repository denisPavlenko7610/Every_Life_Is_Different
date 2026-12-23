using System;

namespace LifeSim.Gameplay.Housing
{
	public enum HomeYardConflict
	{
		None,
		PoolCovered,
		PlantCovered,
		PoolTooNarrow
	}

	public static class HomeYardRules
	{
		public const int NarrowestPool = 3;

		public static void Settle(HomePlan plan)
		{
			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			for (int z = 0; z < plan.Depth; z++)
			{
				for (int x = 0; x < plan.Width; x++)
				{
					if (plan.FloorAt(x, z) != HomeFloor.None && plan.GroundAt(x, z) == HomeGround.Path)
					{
						plan.SetGround(x, z, HomeGround.Lawn);
					}
				}
			}

			HomeRooms rooms = new HomeRooms(plan);

			foreach (HomeEdge fence in plan.SortedFences())
			{
				bool isIndoors = fence.Axis == HomeAxis.X
					? rooms.IsIndoors(fence.X, fence.Z) && rooms.IsIndoors(fence.X, fence.Z - 1)
					: rooms.IsIndoors(fence.X, fence.Z) && rooms.IsIndoors(fence.X - 1, fence.Z);

				if (isIndoors)
				{
					plan.RemoveFence(fence);
				}
			}
		}

		public static HomeYardConflict FindConflict(HomePlan plan)
		{
			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			bool isNarrow = false;

			for (int z = 0; z < plan.Depth; z++)
			{
				for (int x = 0; x < plan.Width; x++)
				{
					if (plan.GroundAt(x, z) != HomeGround.Pool)
					{
						continue;
					}

					if (plan.FloorAt(x, z) != HomeFloor.None || HasBarrierAround(plan, x, z))
					{
						return HomeYardConflict.PoolCovered;
					}

					isNarrow |= !IsWideEnough(plan, x, z);
				}
			}

			foreach (HomePlanting plant in plan.SortedPlants())
			{
				if (!IsFree(plan, plant.X, plant.Z))
				{
					return HomeYardConflict.PlantCovered;
				}
			}

			return isNarrow ? HomeYardConflict.PoolTooNarrow : HomeYardConflict.None;
		}

		private static bool IsFree(HomePlan plan, int nodeX, int nodeZ)
		{
			if (plan.HasBarrierAt(nodeX, nodeZ))
			{
				return false;
			}

			for (int z = nodeZ - 1; z <= nodeZ; z++)
			{
				for (int x = nodeX - 1; x <= nodeX; x++)
				{
					if (plan.FloorAt(x, z) != HomeFloor.None || plan.GroundAt(x, z) == HomeGround.Pool)
					{
						return false;
					}
				}
			}

			return true;
		}

		private static bool HasBarrierAround(HomePlan plan, int x, int z)
		{
			return plan.IsBarrier(new HomeEdge(x, z, HomeAxis.X)) || plan.IsBarrier(new HomeEdge(x, z + 1, HomeAxis.X))
				|| plan.IsBarrier(new HomeEdge(x, z, HomeAxis.Z)) || plan.IsBarrier(new HomeEdge(x + 1, z, HomeAxis.Z));
		}

		private static bool IsWideEnough(HomePlan plan, int x, int z)
		{
			for (int startZ = z - NarrowestPool + 1; startZ <= z; startZ++)
			{
				for (int startX = x - NarrowestPool + 1; startX <= x; startX++)
				{
					if (IsPoolBlock(plan, startX, startZ))
					{
						return true;
					}
				}
			}

			return false;
		}

		private static bool IsPoolBlock(HomePlan plan, int startX, int startZ)
		{
			for (int z = startZ; z < startZ + NarrowestPool; z++)
			{
				for (int x = startX; x < startX + NarrowestPool; x++)
				{
					if (plan.GroundAt(x, z) != HomeGround.Pool)
					{
						return false;
					}
				}
			}

			return true;
		}
	}
}
