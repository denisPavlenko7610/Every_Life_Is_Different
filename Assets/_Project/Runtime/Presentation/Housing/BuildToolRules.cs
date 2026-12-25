using System;
using System.Linq;
using LifeSim.Gameplay.Housing;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public enum BuildTool
	{
		Wall,
		Room,
		Floor,
		Door,
		Window,
		Fence,
		Gate,
		Path,
		Pool,
		Plant,
		Demolish,
		Goods,
		Move,
		Sell,
		Finish,
		Copy
	}

	public static class BuildToolRules
	{
		private const float MissingWallPenalty = 2f;
		private const float EdgeReach = 1.2f;
		private const float GroundEdgeReach = 0.6f;
		private const float SideNormal = 0.5f;

		public static HomeEdit? EditFor(BuildTool tool, BuildVariants variants, HomePlan plan, Vector2 from, Vector2 to)
		{
			Vector2 start = from / HomePlan.CellSize;
			Vector2 end = to / HomePlan.CellSize;
			Vector2Int first = Vector2Int.RoundToInt(start);
			Vector2Int last = Vector2Int.RoundToInt(end);

			Vector2Int near = Vector2Int.FloorToInt(start);
			Vector2Int far = Vector2Int.FloorToInt(end);

			switch (tool)
			{
				case BuildTool.Wall:
					last = AlongOneAxis(start, end);

					return first == last ? null : HomeEdit.Wall(first.x, first.y, last.x, last.y);
				case BuildTool.Fence:
					last = AlongOneAxis(start, end);

					return first == last ? null : HomeEdit.FenceLine(first.x, first.y, last.x, last.y, variants.Fence);
				case BuildTool.Room:
					return first.x == last.x || first.y == last.y ? null : HomeEdit.Room(first.x, first.y, last.x, last.y);
				case BuildTool.Floor:
					return HomeEdit.PaintFloor(near.x, near.y, far.x, far.y, variants.Floor);
				case BuildTool.Path:
					return HomeEdit.PaintGround(near.x, near.y, far.x, far.y, HomeGround.Path);
				case BuildTool.Pool:
					return near == far ? null : HomeEdit.PaintGround(near.x, near.y, far.x, far.y, HomeGround.Pool);
				case BuildTool.Plant:
					return HomeEdit.PlantAt(last.x, last.y, variants.Plant);
				case BuildTool.Gate:
					return HomeEdit.Gate(OpeningNear(HasFence, end));
				case BuildTool.Door:
					return HomeEdit.Door(OpeningNear(HasWall, end));
				case BuildTool.Window:
					return HomeEdit.Window(OpeningNear(HasWall, end));
				case BuildTool.Copy:
					return null;
				case BuildTool.Finish:
					return FinishOn(FaceNear(plan, to), variants);
				default:
					return first == last ? DemolishAt(plan, end) : HomeEdit.Demolish(first.x, first.y, last.x, last.y);
			}

			bool HasWall(HomeEdge edge)
			{
				return plan.HasWall(edge);
			}

			bool HasFence(HomeEdge edge)
			{
				return plan.TryGetFence(edge, out HomeFence _);
			}
		}

		public static HomeEdit? FinishOn(HomeWallFace? face, BuildVariants variants)
		{
			if (!face.HasValue)
			{
				return null;
			}

			return variants.WholeRoom ? HomeEdit.FinishRoom(face.Value, variants.Finish) : HomeEdit.FinishWall(face.Value, variants.Finish);
		}

		public static HomeWallFace? FaceAt(HomePlan plan, Vector2 surfacePoint, Vector3 normal)
		{
			Vector2 point = surfacePoint / HomePlan.CellSize;
			bool isAlongX = Mathf.Abs(normal.z) > Mathf.Abs(normal.x);
			float outward = isAlongX ? normal.z : normal.x;

			if (Mathf.Abs(outward) < SideNormal)
			{
				return null;
			}

			HomeEdge edge = isAlongX
				? new HomeEdge(Mathf.FloorToInt(point.x), Mathf.RoundToInt(point.y), HomeAxis.X)
				: new HomeEdge(Mathf.RoundToInt(point.x), Mathf.FloorToInt(point.y), HomeAxis.Z);

			return plan.HasWall(edge) ? new HomeWallFace(edge, outward > 0f ? HomeWallSide.High : HomeWallSide.Low) : (HomeWallFace?)null;
		}

		public static HomeWallFace? FaceNear(HomePlan plan, Vector2 groundPoint)
		{
			Vector2 point = groundPoint / HomePlan.CellSize;
			float nearestDistance = EdgeReach;
			HomeWallFace? nearest = null;

			foreach (HomeEdge edge in plan.Walls)
			{
				bool isAlongX = edge.Axis == HomeAxis.X;
				float along = isAlongX ? point.x - edge.X : point.y - edge.Z;
				float across = isAlongX ? point.y - edge.Z : point.x - edge.X;
				float distance = new Vector2(along - Mathf.Clamp01(along), across).magnitude;

				if (distance < nearestDistance)
				{
					nearest = new HomeWallFace(edge, across >= 0f ? HomeWallSide.High : HomeWallSide.Low);
					nearestDistance = distance;
				}
			}

			return nearest;
		}

		private static Vector2Int AlongOneAxis(Vector2 start, Vector2 end)
		{
			Vector2Int first = Vector2Int.RoundToInt(start);
			Vector2Int last = Vector2Int.RoundToInt(end);

			return Mathf.Abs(end.x - start.x) >= Mathf.Abs(end.y - start.y) ? new Vector2Int(last.x, first.y) : new Vector2Int(first.x, last.y);
		}

		private static HomeEdge OpeningNear(Predicate<HomeEdge> isBuilt, Vector2 point)
		{
			Vector2Int node = Vector2Int.RoundToInt(point);
			HomeEdge alongX = new HomeEdge(node.x - 1, node.y, HomeAxis.X);
			HomeEdge alongZ = new HomeEdge(node.x, node.y - 1, HomeAxis.Z);
			float costX = Mathf.Abs(point.y - node.y) + Missing(isBuilt, alongX) * MissingWallPenalty;
			float costZ = Mathf.Abs(point.x - node.x) + Missing(isBuilt, alongZ) * MissingWallPenalty;

			return costX <= costZ ? alongX : alongZ;
		}

		private static int Missing(Predicate<HomeEdge> isBuilt, HomeEdge start)
		{
			return (isBuilt(start) ? 0 : 1) + (isBuilt(start.Step(1)) ? 0 : 1);
		}

		private static HomeEdit? DemolishAt(HomePlan plan, Vector2 point)
		{
			Vector2Int cell = Vector2Int.FloorToInt(point);
			HomeGround ground = plan.GroundAt(cell.x, cell.y);
			float nearestDistance = ground == HomeGround.Lawn ? EdgeReach : GroundEdgeReach;
			HomeEdit? nearest = ground == HomeGround.Lawn ? null
				: ground == HomeGround.Pool ? HomeEdit.FillPool(cell.x, cell.y) : HomeEdit.PaintGround(cell.x, cell.y, cell.x, cell.y, HomeGround.Lawn);

			foreach (HomeEdge edge in plan.Walls.Concat(plan.Fences))
			{
				Vector2 center = edge.Axis == HomeAxis.X ? new Vector2(edge.X + 0.5f, edge.Z) : new Vector2(edge.X, edge.Z + 0.5f);
				float distance = Vector2.Distance(center, point);

				if (distance < nearestDistance)
				{
					HomeEdge end = edge.Step(1);
					nearest = plan.TryGetOpening(edge, out HomeOpening _) ? HomeEdit.RemoveOpening(edge) : HomeEdit.Demolish(edge.X, edge.Z, end.X, end.Z);
					nearestDistance = distance;
				}
			}

			foreach (HomePlanting plant in plan.SortedPlants())
			{
				float distance = Vector2.Distance(new Vector2(plant.X, plant.Z), point);

				if (distance < nearestDistance)
				{
					nearest = HomeEdit.RemovePlant(plant.X, plant.Z);
					nearestDistance = distance;
				}
			}

			return nearest;
		}
	}
}
