using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Housing
{
	public static class HomeSiteRules
	{
		public const float WallHalfThickness = 0.06f;
		private const float ObstacleTolerance = 0.05f;
		private const float DestinationClearance = 0.2f;
		private const float DoorClearance = 0.35f;
		private const float WalkerRadius = 0.25f;
		private const float PoolMargin = 0.05f;
		private const float TrunkRadius = 0.32f;
		private const float BushRadius = 0.4f;
		private const float SnapDistance = 0.6f;
		private const float ItemTolerance = 0.02f;
		private const float StandingRadius = 0.2f;
		private const float DeckHalfWidth = 0.3f;
		private const float DeckStart = 0.05f;
		private const float DeckEnd = 1f;
		private const int StepsPerCell = 2;
		private const float Step = HomePlan.CellSize / StepsPerCell;

		public static HomeEditFailure Check(HomePlan before, HomePlan after, HomeSurroundings surroundings)
		{
			return Check(before, after, surroundings, HomeGoods.Empty);
		}

		public static HomeEditFailure Check(HomePlan before, HomePlan after, HomeSurroundings site, HomeGoods goods)
		{
			if (before == null || after == null || site == null)
			{
				throw new ArgumentNullException(before == null ? nameof(before) : after == null ? nameof(after) : nameof(site));
			}

			if (goods == null)
			{
				throw new ArgumentNullException(nameof(goods));
			}

			if (ChangesSomethingInUse(before, after, site))
			{
				return HomeEditFailure.InUse;
			}

			HomeEditFailure itemFailure = CheckItems(before, after, site, goods);

			if (itemFailure != HomeEditFailure.None)
			{
				return itemFailure;
			}

			HomeSurroundings surroundings = Furnish(after, site, goods);

			foreach (HomeEdge edge in after.Walls)
			{
				HomeEditFailure failure = before.IsBarrier(edge) ? HomeEditFailure.None : CheckWall(edge, surroundings);

				if (failure != HomeEditFailure.None)
				{
					return failure;
				}
			}

			foreach (HomeEdge edge in after.Fences)
			{
				HomeEditFailure failure = before.IsBarrier(edge) ? HomeEditFailure.None : CheckWall(edge, surroundings);

				if (failure != HomeEditFailure.None)
				{
					return failure;
				}
			}

			foreach (HomePlanting plant in after.SortedPlants())
			{
				bool stands = before.TryGetPlant(plant.X, plant.Z, out HomePlant old) && old == plant.Plant;
				HomeEditFailure failure = stands ? HomeEditFailure.None : CheckArea(PlantArea(plant), surroundings);

				if (failure != HomeEditFailure.None)
				{
					return failure;
				}
			}

			HomeEditFailure poolFailure = CheckPool(before, after, surroundings);

			if (poolFailure != HomeEditFailure.None)
			{
				return poolFailure;
			}

			foreach (HomeOpening opening in after.SortedOpenings())
			{
				if (opening.Kind != HomeOpeningKind.Window && !(before.TryGetOpening(opening.Start, out HomeOpening old) && old.Equals(opening))
					&& IsBlocked(DoorArea(opening), surroundings))
				{
					return HomeEditFailure.ObjectInTheWay;
				}
			}

			if (CoversYard(before, after, surroundings))
			{
				return HomeEditFailure.ObjectInTheWay;
			}

			return CanReachEverything(after, surroundings) ? HomeEditFailure.None : HomeEditFailure.PathBlocked;
		}

		public static bool IsDeckFree(HomePlan plan, HomePoint edge, int outX, int outZ)
		{
			float nearX = edge.X + outX * DeckStart;
			float nearZ = edge.Z + outZ * DeckStart;
			float farX = edge.X + outX * DeckEnd;
			float farZ = edge.Z + outZ * DeckEnd;
			float sideX = outX == 0 ? DeckHalfWidth : 0f;
			float sideZ = outZ == 0 ? DeckHalfWidth : 0f;
			HomeObstacle deck = new HomeObstacle(HomeObstacleKind.Reserved, Math.Min(nearX, farX) - sideX, Math.Min(nearZ, farZ) - sideZ,
				Math.Max(nearX, farX) + sideX, Math.Max(nearZ, farZ) + sideZ);

			return IsInside(plan, deck) && !CrossesBarrier(plan, deck) && !CrossesPlant(plan, deck) && !TouchesPool(plan, deck);
		}

		public static bool CanReachEverything(HomePlan plan, HomeSurroundings surroundings)
		{
			if (surroundings.Destinations.Count == 0)
			{
				return true;
			}

			int width = plan.Width * StepsPerCell;
			int depth = plan.Depth * StepsPerCell;
			bool[] blocked = new bool[width * depth];

			foreach (HomeObstacle obstacle in surroundings.Obstacles)
			{
				if (obstacle.Kind == HomeObstacleKind.Furniture || obstacle.Kind == HomeObstacleKind.Yard)
				{
					Block(blocked, width, depth, obstacle.MinX - WalkerRadius, obstacle.MinZ - WalkerRadius, obstacle.MaxX + WalkerRadius, obstacle.MaxZ + WalkerRadius);
				}
			}

			foreach (HomeEdge edge in plan.Walls)
			{
				BlockBarrier(edge);
			}

			foreach (HomeEdge edge in plan.Fences)
			{
				BlockBarrier(edge);
			}

			foreach (HomePlanting plant in plan.SortedPlants())
			{
				HomeObstacle area = PlantArea(plant);
				Block(blocked, width, depth, area.MinX - WalkerRadius, area.MinZ - WalkerRadius, area.MaxX + WalkerRadius, area.MaxZ + WalkerRadius);
			}

			for (int z = 0; z < plan.Depth; z++)
			{
				for (int x = 0; x < plan.Width; x++)
				{
					if (plan.GroundAt(x, z) == HomeGround.Pool)
					{
						HomeObstacle cell = CellArea(x, z, WalkerRadius);
						Block(blocked, width, depth, cell.MinX, cell.MinZ, cell.MaxX, cell.MaxZ);
					}
				}
			}

			int start = Nearest(blocked, width, depth, surroundings.Entry);

			if (start < 0)
			{
				return false;
			}

			bool[] reached = Flood(blocked, width, depth, start);

			foreach (HomePoint destination in surroundings.Destinations)
			{
				int goal = Nearest(blocked, width, depth, destination);

				if (goal < 0 || !reached[goal])
				{
					return false;
				}
			}

			return true;

			void BlockBarrier(HomeEdge edge)
			{
				if (!plan.TryGetOpening(edge, out HomeOpening opening) || opening.Kind == HomeOpeningKind.Window)
				{
					HomeObstacle wall = WallArea(edge, WallHalfThickness + WalkerRadius);
					Block(blocked, width, depth, wall.MinX, wall.MinZ, wall.MaxX, wall.MaxZ);
				}
			}
		}

		private static HomeSurroundings Furnish(HomePlan plan, HomeSurroundings site, HomeGoods goods)
		{
			List<HomeObstacle> obstacles = new List<HomeObstacle>(site.Obstacles);
			List<HomePoint> destinations = new List<HomePoint>(site.Destinations);

			foreach (HomeFurnishing item in plan.SortedItems())
			{
				if (!goods.TryGet(item.Good, out HomeGood good) || good.IsFlat || good.NeedsSurface)
				{
					continue;
				}

				obstacles.Add(good.AreaOf(item));

				if (good.Approach.HasValue)
				{
					destinations.Add(item.PointAt(good.Approach.Value.X, good.Approach.Value.Z));
				}
			}

			return new HomeSurroundings(site.Entry, destinations, obstacles, site.InUse);
		}

		private static bool ChangesSomethingInUse(HomePlan before, HomePlan after, HomeSurroundings site)
		{
			if (site.InUse.Count == 0)
			{
				return false;
			}

			List<HomePool> poolsBefore = HomePool.Of(before);
			List<HomePool> poolsAfter = HomePool.Of(after);

			foreach (string id in site.InUse)
			{
				if (before.TryGetItem(id, out HomeFurnishing item) && !(after.TryGetItem(id, out HomeFurnishing same) && same.Equals(item)))
				{
					return true;
				}

				HomePool pool = poolsBefore.Find(candidate => candidate.Id == id);

				if (pool != null && !pool.HasSameShape(poolsAfter.Find(candidate => candidate.Id == id)))
				{
					return true;
				}
			}

			return false;
		}

		private static HomeEditFailure CheckItems(HomePlan before, HomePlan after, HomeSurroundings site, HomeGoods goods)
		{
			HomeRooms rooms = null;

			foreach (HomeFurnishing item in after.SortedItems())
			{
				if (before.TryGetItem(item.Id, out HomeFurnishing old) && old.Equals(item) || !goods.TryGet(item.Good, out HomeGood good))
				{
					continue;
				}

				rooms ??= new HomeRooms(after);
				HomeEditFailure failure = good.NeedsSurface || item.Support != null
					? CheckOnSurface(after, item, good, goods)
					: CheckItem(after, rooms, item, good, site, goods);

				if (failure != HomeEditFailure.None)
				{
					return failure;
				}
			}

			return HomeEditFailure.None;
		}

		private static HomeEditFailure CheckOnSurface(HomePlan plan, HomeFurnishing item, HomeGood good, HomeGoods goods)
		{
			if (!good.NeedsSurface || !plan.TryGetItem(item.Support, out HomeFurnishing support) || !goods.TryGet(support.Good, out HomeGood furniture))
			{
				return HomeEditFailure.NeedsSurface;
			}

			HomeObstacle? surface = furniture.SurfaceOf(support);
			HomeObstacle area = Shrink(good.AreaOf(item), ItemTolerance);

			if (!surface.HasValue || area.MinX < surface.Value.MinX || area.MinZ < surface.Value.MinZ || area.MaxX > surface.Value.MaxX || area.MaxZ > surface.Value.MaxZ)
			{
				return HomeEditFailure.NeedsSurface;
			}

			foreach (HomeFurnishing other in plan.ItemsOn(support.Id))
			{
				if (other.Id != item.Id && goods.TryGet(other.Good, out HomeGood neighbour) && Overlap(area, neighbour.AreaOf(other)))
				{
					return HomeEditFailure.ObjectInTheWay;
				}
			}

			return HomeEditFailure.None;
		}

		private static HomeEditFailure CheckItem(HomePlan plan, HomeRooms rooms, HomeFurnishing item, HomeGood good, HomeSurroundings site, HomeGoods goods)
		{
			HomeObstacle area = Shrink(good.AreaOf(item), ItemTolerance);

			if (!IsInside(plan, area))
			{
				return HomeEditFailure.OutsideLot;
			}

			if (TouchesPool(plan, area))
			{
				return HomeEditFailure.PoolInTheWay;
			}

			if (good.NeedsRoof && !IsIndoors(rooms, area))
			{
				return HomeEditFailure.NeedsRoof;
			}

			if (CrossesBarrier(plan, area) || CrossesPlant(plan, area))
			{
				return HomeEditFailure.ObjectInTheWay;
			}

			if (good.IsFlat)
			{
				return HomeEditFailure.None;
			}

			foreach (HomeOpening opening in plan.SortedOpenings())
			{
				if (opening.Kind != HomeOpeningKind.Window && Overlap(area, DoorArea(opening)))
				{
					return HomeEditFailure.OpeningInTheWay;
				}
			}

			HomeSurroundings others = Furnish(Without(plan, item), site, goods);
			HomeEditFailure failure = CheckArea(area, others);

			if (failure != HomeEditFailure.None)
			{
				return failure;
			}

			foreach (HomePool pool in HomePool.Of(plan))
			{
				if (Overlap(area, Around(pool.Approach, DestinationClearance)))
				{
					return HomeEditFailure.PathBlocked;
				}
			}

			if (!good.Approach.HasValue)
			{
				return HomeEditFailure.None;
			}

			HomePoint approach = item.PointAt(good.Approach.Value.X, good.Approach.Value.Z);
			HomeObstacle standing = Around(approach, StandingRadius);
			HomeObstacle reach = new HomeObstacle(HomeObstacleKind.Reserved, Math.Min(approach.X, item.Position.X), Math.Min(approach.Z, item.Position.Z),
				Math.Max(approach.X, item.Position.X), Math.Max(approach.Z, item.Position.Z));
			bool isStandingFree = !CrossesBarrier(plan, Shrink(reach, -ItemTolerance)) && IsInside(plan, standing) && !TouchesPool(plan, standing) && !CrossesBarrier(plan, standing) && !CrossesPlant(plan, standing)
				&& !IsBlocked(standing, others);

			return isStandingFree ? HomeEditFailure.None : HomeEditFailure.NeedsAccess;
		}

		private static HomePlan Without(HomePlan plan, HomeFurnishing item)
		{
			HomePlan rest = plan.Clone();
			rest.RemoveItem(item.Id);

			return rest;
		}

		private static HomeObstacle Shrink(HomeObstacle area, float margin)
		{
			return new HomeObstacle(area.Kind, area.MinX + margin, area.MinZ + margin, area.MaxX - margin, area.MaxZ - margin);
		}

		private static HomeObstacle Around(HomePoint point, float radius)
		{
			return new HomeObstacle(HomeObstacleKind.Reserved, point.X - radius, point.Z - radius, point.X + radius, point.Z + radius);
		}

		private static bool Overlap(HomeObstacle first, HomeObstacle second)
		{
			return first.Overlaps(second.MinX, second.MinZ, second.MaxX, second.MaxZ);
		}

		private static bool IsInside(HomePlan plan, HomeObstacle area)
		{
			return area.MinX >= 0f && area.MinZ >= 0f && area.MaxX <= plan.Width * HomePlan.CellSize && area.MaxZ <= plan.Depth * HomePlan.CellSize;
		}

		private static bool IsIndoors(HomeRooms rooms, HomeObstacle area)
		{
			for (int z = CellOf(area.MinZ); z <= CellOf(area.MaxZ); z++)
			{
				for (int x = CellOf(area.MinX); x <= CellOf(area.MaxX); x++)
				{
					if (!rooms.IsIndoors(x, z))
					{
						return false;
					}
				}
			}

			return true;
		}

		private static bool TouchesPool(HomePlan plan, HomeObstacle area)
		{
			for (int z = CellOf(area.MinZ); z <= CellOf(area.MaxZ); z++)
			{
				for (int x = CellOf(area.MinX); x <= CellOf(area.MaxX); x++)
				{
					if (plan.GroundAt(x, z) == HomeGround.Pool)
					{
						return true;
					}
				}
			}

			return false;
		}

		private static bool CrossesBarrier(HomePlan plan, HomeObstacle area)
		{
			for (int z = CellOf(area.MinZ); z <= CellOf(area.MaxZ) + 1; z++)
			{
				for (int x = CellOf(area.MinX); x <= CellOf(area.MaxX) + 1; x++)
				{
					foreach (HomeAxis axis in new[] { HomeAxis.X, HomeAxis.Z })
					{
						HomeEdge edge = new HomeEdge(x, z, axis);

						if (plan.IsBarrier(edge) && Overlap(area, WallArea(edge, WallHalfThickness)))
						{
							return true;
						}
					}
				}
			}

			return false;
		}

		private static bool CrossesPlant(HomePlan plan, HomeObstacle area)
		{
			foreach (HomePlanting plant in plan.SortedPlants())
			{
				if (Overlap(area, PlantArea(plant)))
				{
					return true;
				}
			}

			return false;
		}

		private static HomeEditFailure CheckPool(HomePlan before, HomePlan after, HomeSurroundings surroundings)
		{
			for (int z = 0; z < after.Depth; z++)
			{
				for (int x = 0; x < after.Width; x++)
				{
					if (after.GroundAt(x, z) != HomeGround.Pool || before.GroundAt(x, z) == HomeGround.Pool)
					{
						continue;
					}

					HomeEditFailure failure = CheckArea(CellArea(x, z, PoolMargin), surroundings);

					if (failure != HomeEditFailure.None)
					{
						return failure;
					}
				}
			}

			return HomeEditFailure.None;
		}

		private static HomeEditFailure CheckWall(HomeEdge edge, HomeSurroundings surroundings)
		{
			return CheckArea(WallArea(edge, WallHalfThickness - ObstacleTolerance), surroundings);
		}

		private static HomeEditFailure CheckArea(HomeObstacle area, HomeSurroundings surroundings)
		{
			foreach (HomeObstacle obstacle in surroundings.Obstacles)
			{
				if (obstacle.Overlaps(area.MinX, area.MinZ, area.MaxX, area.MaxZ))
				{
					return obstacle.Kind == HomeObstacleKind.Person ? HomeEditFailure.PersonInTheWay : HomeEditFailure.ObjectInTheWay;
				}
			}

			foreach (HomePoint point in surroundings.Destinations)
			{
				if (point.X > area.MinX - DestinationClearance && point.X < area.MaxX + DestinationClearance
					&& point.Z > area.MinZ - DestinationClearance && point.Z < area.MaxZ + DestinationClearance)
				{
					return HomeEditFailure.PathBlocked;
				}
			}

			return HomeEditFailure.None;
		}

		private static bool IsBlocked(HomeObstacle area, HomeSurroundings surroundings)
		{
			foreach (HomeObstacle obstacle in surroundings.Obstacles)
			{
				if ((obstacle.Kind == HomeObstacleKind.Furniture || obstacle.Kind == HomeObstacleKind.Yard)
					&& obstacle.Overlaps(area.MinX, area.MinZ, area.MaxX, area.MaxZ))
				{
					return true;
				}
			}

			return false;
		}

		private static bool CoversYard(HomePlan before, HomePlan after, HomeSurroundings surroundings)
		{
			foreach (HomeObstacle obstacle in surroundings.Obstacles)
			{
				if (obstacle.Kind != HomeObstacleKind.Yard && obstacle.Kind != HomeObstacleKind.Reserved)
				{
					continue;
				}

				int lastX = CellOf(obstacle.MaxX - ObstacleTolerance);
				int lastZ = CellOf(obstacle.MaxZ - ObstacleTolerance);

				for (int z = CellOf(obstacle.MinZ + ObstacleTolerance); z <= lastZ; z++)
				{
					for (int x = CellOf(obstacle.MinX + ObstacleTolerance); x <= lastX; x++)
					{
						if (before.FloorAt(x, z) == HomeFloor.None && after.FloorAt(x, z) != HomeFloor.None)
						{
							return true;
						}
					}
				}
			}

			return false;
		}

		private static HomeObstacle WallArea(HomeEdge edge, float halfThickness)
		{
			float x = edge.X * HomePlan.CellSize;
			float z = edge.Z * HomePlan.CellSize;

			return edge.Axis == HomeAxis.X
				? new HomeObstacle(HomeObstacleKind.Furniture, x, z - halfThickness, x + HomePlan.CellSize, z + halfThickness)
				: new HomeObstacle(HomeObstacleKind.Furniture, x - halfThickness, z, x + halfThickness, z + HomePlan.CellSize);
		}

		private static HomeObstacle CellArea(int x, int z, float margin)
		{
			return new HomeObstacle(HomeObstacleKind.Yard, x * HomePlan.CellSize - margin, z * HomePlan.CellSize - margin,
				(x + 1) * HomePlan.CellSize + margin, (z + 1) * HomePlan.CellSize + margin);
		}

		private static HomeObstacle PlantArea(HomePlanting plant)
		{
			float radius = plant.Plant == HomePlant.Bush || plant.Plant == HomePlant.FlowerBush ? BushRadius : TrunkRadius;
			float x = plant.X * HomePlan.CellSize;
			float z = plant.Z * HomePlan.CellSize;

			return new HomeObstacle(HomeObstacleKind.Yard, x - radius, z - radius, x + radius, z + radius);
		}

		private static HomeObstacle DoorArea(HomeOpening door)
		{
			HomeObstacle first = WallArea(door.Start, DoorClearance);
			HomeObstacle last = WallArea(door.Start.Step(HomeOpening.EdgeCount - 1), DoorClearance);

			return new HomeObstacle(HomeObstacleKind.Furniture, first.MinX + ObstacleTolerance, first.MinZ + ObstacleTolerance,
				last.MaxX - ObstacleTolerance, last.MaxZ - ObstacleTolerance);
		}

		private static void Block(bool[] blocked, int width, int depth, float minX, float minZ, float maxX, float maxZ)
		{
			int firstX = Math.Max(0, (int)Math.Ceiling(minX / Step - 0.5f));
			int firstZ = Math.Max(0, (int)Math.Ceiling(minZ / Step - 0.5f));
			int lastX = Math.Min(width - 1, (int)Math.Floor(maxX / Step - 0.5f));
			int lastZ = Math.Min(depth - 1, (int)Math.Floor(maxZ / Step - 0.5f));

			for (int z = firstZ; z <= lastZ; z++)
			{
				for (int x = firstX; x <= lastX; x++)
				{
					blocked[z * width + x] = true;
				}
			}
		}

		private static int Nearest(bool[] blocked, int width, int depth, HomePoint point)
		{
			int best = -1;
			float bestDistance = SnapDistance * SnapDistance;
			int reach = (int)Math.Ceiling(SnapDistance / Step);
			int centerX = (int)Math.Floor(point.X / Step);
			int centerZ = (int)Math.Floor(point.Z / Step);

			for (int z = Math.Max(0, centerZ - reach); z <= Math.Min(depth - 1, centerZ + reach); z++)
			{
				for (int x = Math.Max(0, centerX - reach); x <= Math.Min(width - 1, centerX + reach); x++)
				{
					float offsetX = (x + 0.5f) * Step - point.X;
					float offsetZ = (z + 0.5f) * Step - point.Z;
					float distance = offsetX * offsetX + offsetZ * offsetZ;

					if (!blocked[z * width + x] && distance < bestDistance)
					{
						best = z * width + x;
						bestDistance = distance;
					}
				}
			}

			return best;
		}

		private static bool[] Flood(bool[] blocked, int width, int depth, int start)
		{
			bool[] reached = new bool[blocked.Length];
			Queue<int> open = new Queue<int>();
			reached[start] = true;
			open.Enqueue(start);

			while (open.Count > 0)
			{
				int current = open.Dequeue();
				int x = current % width;
				int z = current / width;
				Visit(x > 0, current - 1);
				Visit(x < width - 1, current + 1);
				Visit(z > 0, current - width);
				Visit(z < depth - 1, current + width);
			}

			return reached;

			void Visit(bool exists, int index)
			{
				if (exists && !blocked[index] && !reached[index])
				{
					reached[index] = true;
					open.Enqueue(index);
				}
			}
		}

		private static int CellOf(float position)
		{
			return (int)Math.Floor(position / HomePlan.CellSize);
		}
	}
}
