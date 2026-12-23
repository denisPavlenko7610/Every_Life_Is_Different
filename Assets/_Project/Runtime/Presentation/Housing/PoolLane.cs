using System.Collections.Generic;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Interaction;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	[DisallowMultipleComponent]
	public sealed class PoolLane : MonoBehaviour
	{
		public const string DefinitionId = "home_pool";

		private const float TouchTop = 0.05f;
		private const float TouchHeight = 0.4f;
		private const float LadderReach = 0.35f;
		private const float EdgeReach = 0.1f;
		private const string SlotPrefix = "slot.";

		private HomeBuilding _building;
		private HomePool _pool;

		public InteractionPoint Point { get; private set; }

		public Vector3 Deck => WorldOf(_pool.Approach);

		public Vector3 Edge => WorldAtLadder(EdgeReach);

		public Vector3 LadderWater => WorldAtLadder(-LadderReach);

		public Quaternion FacingDeck => _building.transform.rotation * Quaternion.LookRotation(new Vector3(_pool.OutwardX, 0f, _pool.OutwardZ));

		public static PoolLane Create(Transform root, HomeBuilding building, HomePool pool, string idPrefix, ActionDefinitionAsset swim)
		{
			GameObject holder = new GameObject(pool.Id);
			holder.transform.SetParent(root, false);
			PoolLane lane = holder.AddComponent<PoolLane>();
			lane._building = building;
			lane._pool = pool;
			lane.AddTouchArea();
			Transform approach = lane.Marker("Approach", lane.Deck, lane.FacingDeck * Quaternion.Euler(0f, 180f, 0f));
			Transform anchor = lane.Marker("Anchor", lane.LadderWater, lane.FacingDeck);
			lane.Point = holder.AddComponent<InteractionPoint>();
			lane.Point.Configure(idPrefix + pool.Id, DefinitionId, idPrefix + SlotPrefix + pool.Id, approach, anchor, new[] { swim });

			return lane;
		}

		public bool IsFor(HomePool pool)
		{
			return _pool.HasSameShape(pool) && _pool.Ladder.X == pool.Ladder.X && _pool.Ladder.Z == pool.Ladder.Z
				&& _pool.OutwardX == pool.OutwardX && _pool.OutwardZ == pool.OutwardZ;
		}

		public List<Vector3> Laps()
		{
			return WorldOf(_pool.Laps);
		}

		public List<Vector3> PathTo(Vector3 from, Vector3 to)
		{
			return WorldOf(_pool.PathBetween(PlanOf(from), PlanOf(to)));
		}

		private void AddTouchArea()
		{
			foreach (RectInt rect in CellRects.Of(_pool.EndX, _pool.EndZ, (x, z) => _pool.Contains(x, z) ? 1 : CellRects.Skipped))
			{
				Vector3 from = _building.ToLocal(rect.xMin * HomePlan.CellSize, rect.yMin * HomePlan.CellSize);
				Vector3 to = _building.ToLocal(rect.xMax * HomePlan.CellSize, rect.yMax * HomePlan.CellSize);
				BoxCollider area = gameObject.AddComponent<BoxCollider>();
				area.isTrigger = true;
				area.center = (from + to) * 0.5f + Vector3.up * (TouchTop - TouchHeight * 0.5f);
				area.size = to - from + Vector3.up * TouchHeight;
			}
		}

		private Transform Marker(string markerName, Vector3 position, Quaternion rotation)
		{
			Transform marker = new GameObject(markerName).transform;
			marker.SetParent(transform, false);
			marker.SetPositionAndRotation(position, rotation);

			return marker;
		}

		private Vector3 WorldAtLadder(float outward)
		{
			return WorldOf(new HomePoint(_pool.Ladder.X + _pool.OutwardX * outward, _pool.Ladder.Z + _pool.OutwardZ * outward));
		}

		private List<Vector3> WorldOf(IReadOnlyList<HomePoint> points)
		{
			List<Vector3> world = new List<Vector3>(points.Count);

			foreach (HomePoint point in points)
			{
				world.Add(WorldOf(point));
			}

			return world;
		}

		private Vector3 WorldOf(HomePoint point)
		{
			return _building.transform.TransformPoint(_building.ToLocal(point.X, point.Z));
		}

		private HomePoint PlanOf(Vector3 world)
		{
			Vector2 point = _building.ToPlan(world);

			return new HomePoint(point.x, point.y);
		}
	}
}
