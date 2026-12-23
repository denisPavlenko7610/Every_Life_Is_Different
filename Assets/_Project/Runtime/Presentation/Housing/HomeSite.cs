using System.Collections.Generic;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Characters;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public sealed class HomeSite
	{
		private const float PersonRadius = 0.3f;
		private const float WalkableHeight = 2f;
		private const float PlantMargin = 0.4f;
		private const float PathMargin = 0.1f;
		private const float EntryDepth = 0.25f;
		private const string GroundName = "Ground";

		private readonly HomeBuilding _building;
		private readonly Transform _arrival;
		private readonly List<GameObject> _plants = new List<GameObject>();

		public HomeSite(HomeBuilding building, Transform arrival)
		{
			_building = building;
			_arrival = arrival;

			foreach (Transform child in building.transform.parent)
			{
				if (child != building.transform && child.name != GroundName && child.GetComponentInChildren<Collider>(true) == null)
				{
					_plants.Add(child.gameObject);
				}
			}
		}

		public HomeSurroundings Read(IReadOnlyCollection<string> inUse)
		{
			List<HomeObstacle> obstacles = new List<HomeObstacle>();
			List<HomePoint> destinations = new List<HomePoint> { PointOf(_arrival.position) };

			foreach (Collider collider in _building.transform.parent.GetComponentsInChildren<Collider>())
			{
				if (!collider.isTrigger && collider.enabled && collider.bounds.min.y < WalkableHeight && !collider.transform.IsChildOf(_building.Structure)
					&& collider.GetComponentInParent<HomeFurniture>() == null)
				{
					obstacles.Add(AreaOf(HomeObstacleKind.Yard, collider.bounds));
				}
			}

			if (_building.HasPorch)
			{
				RectInt porch = _building.PorchArea;
				obstacles.Add(new HomeObstacle(HomeObstacleKind.Reserved, porch.xMin * HomePlan.CellSize, porch.yMin * HomePlan.CellSize,
					porch.xMax * HomePlan.CellSize, porch.yMax * HomePlan.CellSize - PersonRadius));
			}

			foreach (CharacterView person in Object.FindObjectsByType<CharacterView>())
			{
				HomePoint feet = PointOf(person.transform.position);
				obstacles.Add(new HomeObstacle(HomeObstacleKind.Person, feet.X - PersonRadius, feet.Z - PersonRadius, feet.X + PersonRadius, feet.Z + PersonRadius));
			}

			return new HomeSurroundings(new HomePoint(destinations[0].X, EntryDepth), destinations, obstacles, inUse);
		}

		public void ClearPlants(HomePlan plan, HomeGoods goods)
		{
			foreach (GameObject plant in _plants)
			{
				HomePoint point = PointOf(plant.transform.position);
				plant.SetActive(!IsBuiltOver(plan, point) && !IsOnPath(plan, point) && !IsUnderFurniture(plan, goods, point));
			}
		}

		private static bool IsBuiltOver(HomePlan plan, HomePoint point)
		{
			int lastX = CellOf(point.X + PlantMargin);
			int lastZ = CellOf(point.Z + PlantMargin);

			for (int z = CellOf(point.Z - PlantMargin); z <= lastZ; z++)
			{
				for (int x = CellOf(point.X - PlantMargin); x <= lastX; x++)
				{
					bool wallInside = x < lastX && plan.HasWall(new HomeEdge(x + 1, z, HomeAxis.Z)) || z < lastZ && plan.HasWall(new HomeEdge(x, z + 1, HomeAxis.X));

					if (plan.FloorAt(x, z) != HomeFloor.None || plan.GroundAt(x, z) == HomeGround.Pool || wallInside)
					{
						return true;
					}
				}
			}

			return false;
		}

		private static bool IsUnderFurniture(HomePlan plan, HomeGoods goods, HomePoint point)
		{
			foreach (HomeFurnishing item in plan.SortedItems())
			{
				if (goods.TryGet(item.Good, out HomeGood good)
					&& good.AreaOf(item).Overlaps(point.X - PathMargin, point.Z - PathMargin, point.X + PathMargin, point.Z + PathMargin))
				{
					return true;
				}
			}

			return false;
		}

		private static bool IsOnPath(HomePlan plan, HomePoint point)
		{
			foreach (float offsetX in new[] { -PathMargin, PathMargin })
			{
				foreach (float offsetZ in new[] { -PathMargin, PathMargin })
				{
					if (plan.GroundAt(CellOf(point.X + offsetX), CellOf(point.Z + offsetZ)) == HomeGround.Path)
					{
						return true;
					}
				}
			}

			return false;
		}

		private HomeObstacle AreaOf(HomeObstacleKind kind, Bounds bounds)
		{
			Vector2 first = _building.ToPlan(bounds.min);
			Vector2 second = _building.ToPlan(bounds.max);
			Vector2 min = Vector2.Min(first, second);
			Vector2 max = Vector2.Max(first, second);

			return new HomeObstacle(kind, min.x, min.y, max.x, max.y);
		}

		private HomePoint PointOf(Vector3 world)
		{
			Vector2 point = _building.ToPlan(world);

			return new HomePoint(point.x, point.y);
		}

		private static int CellOf(float position)
		{
			return Mathf.FloorToInt(position / HomePlan.CellSize);
		}
	}
}
