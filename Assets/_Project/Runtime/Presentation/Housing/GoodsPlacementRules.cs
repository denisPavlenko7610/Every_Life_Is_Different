using System;
using LifeSim.Gameplay.Housing;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public static class GoodsPlacementRules
	{
		private const float Grid = 0.25f;
		private const float SurfaceGrid = 0.05f;
		private const float WallReach = 0.2f;
		private const float WallFace = HomeSiteRules.WallHalfThickness + 0.01f;

		public static Vector2Int Snap(HomePlan plan, HomeGood good, int turns, Vector2 point)
		{
			Vector2 position = new Vector2(Mathf.Round(point.x / Grid), Mathf.Round(point.y / Grid)) * Grid;

			if (!good.IsFlat)
			{
				HomeObstacle area = AreaAt(good, turns, point);
				position.x += WallShift(plan, HomeAxis.Z, area.MinX, area.MaxX, point.y, point.x - position.x);
				position.y += WallShift(plan, HomeAxis.X, area.MinZ, area.MaxZ, point.x, point.y - position.y);
			}

			return new Vector2Int(Mathf.RoundToInt(position.x * HomeFurnishing.UnitsPerMeter), Mathf.RoundToInt(position.y * HomeFurnishing.UnitsPerMeter));
		}

		public static Vector2Int SnapOnSurface(HomeObstacle surface, HomeGood good, int turns, Vector2 point)
		{
			HomeObstacle area = AreaAt(good, turns, Vector2.zero);

			return new Vector2Int(SnapInside(point.x, surface.MinX - area.MinX, surface.MaxX - area.MaxX),
				SnapInside(point.y, surface.MinZ - area.MinZ, surface.MaxZ - area.MaxZ));
		}

		public static HomeFurnishing? SupportUnder(HomePlan plan, HomeGoods goods, Func<HomeFurnishing, Vector2?> pointAt, Func<HomeFurnishing, float> heightOf)
		{
			HomeFurnishing? found = null;
			float highest = 0f;

			foreach (HomeFurnishing item in plan.SortedItems())
			{
				if (!goods.TryGet(item.Good, out HomeGood good) || !good.Surface.HasValue || heightOf(item) <= highest)
				{
					continue;
				}

				Vector2? point = pointAt(item);

				if (point.HasValue && Contains(good.AreaOf(item), point.Value))
				{
					found = item;
					highest = heightOf(item);
				}
			}

			return found;
		}

		public static HomeFurnishing? ItemAt(HomePlan plan, HomeGoods goods, Vector2 point)
		{
			HomeFurnishing? found = null;
			float smallest = float.PositiveInfinity;

			foreach (HomeFurnishing item in plan.SortedItems())
			{
				if (!goods.TryGet(item.Good, out HomeGood good))
				{
					continue;
				}

				HomeObstacle area = good.AreaOf(item);
				float size = (area.MaxX - area.MinX) * (area.MaxZ - area.MinZ);

				if (Contains(area, point) && size < smallest)
				{
					found = item;
					smallest = size;
				}
			}

			return found;
		}

		private static bool Contains(HomeObstacle area, Vector2 point)
		{
			return point.x >= area.MinX && point.x <= area.MaxX && point.y >= area.MinZ && point.y <= area.MaxZ;
		}

		private static int SnapInside(float position, float min, float max)
		{
			float snapped = Mathf.Round(position / SurfaceGrid) * SurfaceGrid;

			return Mathf.RoundToInt((min > max ? (min + max) * 0.5f : Mathf.Clamp(snapped, min, max)) * HomeFurnishing.UnitsPerMeter);
		}

		private static float WallShift(HomePlan plan, HomeAxis wallAxis, float min, float max, float across, float unsnapped)
		{
			float near = DistanceToWall(plan, wallAxis, min, across, 1f);
			float far = DistanceToWall(plan, wallAxis, max, across, -1f);

			if (Mathf.Abs(near) > WallReach && Mathf.Abs(far) > WallReach)
			{
				return 0f;
			}

			return unsnapped + (Mathf.Abs(near) <= Mathf.Abs(far) ? near : far);
		}

		private static float DistanceToWall(HomePlan plan, HomeAxis wallAxis, float side, float across, float inward)
		{
			int line = Mathf.RoundToInt((side - inward * WallFace) / HomePlan.CellSize);
			int along = Mathf.FloorToInt(across / HomePlan.CellSize);
			HomeEdge edge = wallAxis == HomeAxis.Z ? new HomeEdge(line, along, HomeAxis.Z) : new HomeEdge(along, line, HomeAxis.X);

			return plan.HasWall(edge) ? line * HomePlan.CellSize + inward * WallFace - side : float.PositiveInfinity;
		}

		private static HomeObstacle AreaAt(HomeGood good, int turns, Vector2 point)
		{
			HomeObstacle area = good.AreaOf(new HomeFurnishing(good.Id, good.Id, 0, 0, turns));

			return new HomeObstacle(area.Kind, area.MinX + point.x, area.MinZ + point.y, area.MaxX + point.x, area.MaxZ + point.y);
		}
	}
}
