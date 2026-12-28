using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Housing;
using LifeSim.Gameplay.Simulation;
using LifeSim.Presentation.Interaction;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public sealed class HomeFurnishings
	{
		public const string RootName = "Interior";

		private const string FridgeDefinitionId = "fridge_basic";
		private const string CounterDefinitionId = "counter_basic";

		private readonly HomeBuilding _building;
		private readonly HomeGoodsAsset _catalogue;
		private readonly GameSession _session;
		private readonly InteractionPointRegistry _registry;
		private readonly string _homeId;
		private readonly string _idPrefix;
		private readonly Transform _root;
		private readonly Dictionary<string, HomeFurniture> _furniture = new Dictionary<string, HomeFurniture>(StringComparer.Ordinal);
		private readonly Dictionary<string, PoolLane> _pools = new Dictionary<string, PoolLane>(StringComparer.Ordinal);
		private readonly HashSet<InteractionPoint> _registered = new HashSet<InteractionPoint>();

		public HomeFurnishings(HomeBuilding building, HomeGoodsAsset catalogue, GameSession session, InteractionPointRegistry registry, string homeId)
		{
			_building = building;
			_catalogue = catalogue;
			_session = session;
			_registry = registry;
			_homeId = homeId;
			_idPrefix = homeId.Substring(0, homeId.LastIndexOf('.') + 1);
			_root = building.transform.Find(RootName);
			Goods = catalogue.CreateGoods(session.Catalog);

			foreach (HomeFurniture furniture in _root.GetComponentsInChildren<HomeFurniture>())
			{
				_furniture.Add(furniture.Item.Id, furniture);
			}
		}

		public HomeGoods Goods { get; }

		public HomeGoodsAsset Catalogue => _catalogue;

		public bool TryGet(string itemId, out HomeFurniture furniture)
		{
			furniture = null;

			return itemId != null && _furniture.TryGetValue(itemId, out furniture);
		}

		public bool Owns(string storageId)
		{
			return storageId.StartsWith(_idPrefix, StringComparison.Ordinal);
		}

		public bool Show(HomePlan plan)
		{
			HashSet<string> moved = new HashSet<string>(StringComparer.Ordinal);
			TakeOffSupports();
			bool isChanged = RemoveMissing(plan);

			foreach (HomeFurnishing item in plan.SortedItems())
			{
				Vector3 position = PositionOf(plan, item);

				if (!_furniture.TryGetValue(item.Id, out HomeFurniture furniture))
				{
					_furniture.Add(item.Id, HomeFurniture.Create(_root, item, _catalogue.EntryOf(item.Good), position, _idPrefix, Instantiate));
					isChanged = true;
				}
				else if (!furniture.Item.HasSamePlacement(item))
				{
					furniture.Place(item, position);
					moved.Add(item.Id);
					isChanged = true;
				}
				else
				{
					furniture.SetLight(item.Light);
				}
			}

			PutOnSupports(plan, _furniture);
			LinkSeats(plan, Goods, _furniture, moved);
			RegisterAll(moved);
			ShowPools(plan);
			KeepFood();

			return isChanged;
		}

		public static void PutOnSupports(HomePlan plan, IReadOnlyDictionary<string, HomeFurniture> furniture)
		{
			foreach (HomeFurnishing item in plan.SortedItems())
			{
				if (item.Support != null)
				{
					furniture[item.Id].StandOn(furniture[item.Support]);
				}
			}
		}

		public static void LinkSeats(HomePlan plan, HomeGoods goods, IReadOnlyDictionary<string, HomeFurniture> furniture, ISet<string> moved)
		{
			foreach (HomeFurnishing item in plan.SortedItems())
			{
				if (!goods.TryGet(item.Good, out HomeGood good) || good.SeatNeed.Kind == HomeSeatKind.None)
				{
					continue;
				}

				HomeFurniture user = furniture[item.Id];
				HomeFurnishing? found = goods.SeatFor(plan, item, user.Seat == null ? null : user.Seat.Item.Id);
				HomeFurniture seat = found.HasValue ? furniture[found.Value.Id] : null;

				if (user.Seat != seat || !ReferenceEquals(user.Seat, seat))
				{
					user.UseSeat(seat);
					moved.Add(item.Id);
				}
				else if (seat != null && moved.Contains(seat.Item.Id))
				{
					moved.Add(item.Id);
				}
			}
		}

		public List<string> FindInUse()
		{
			List<string> inUse = new List<string>();
			bool isCooking = false;

			foreach (KeyValuePair<string, HomeFurniture> pair in _furniture)
			{
				InteractionPoint point = pair.Value.Point;

				if (point != null && _session.Actions.SlotOwnerOf(point.SlotId) != null)
				{
					inUse.Add(pair.Key);
					isCooking |= point.DefinitionId == CounterDefinitionId;
				}
			}

			foreach (KeyValuePair<string, HomeFurniture> pair in _furniture)
			{
				if (isCooking && IsFridge(pair.Value) && !inUse.Contains(pair.Key))
				{
					inUse.Add(pair.Key);
				}
			}

			foreach (KeyValuePair<string, PoolLane> pair in _pools)
			{
				if (_session.Actions.SlotOwnerOf(pair.Value.Point.SlotId) != null)
				{
					inUse.Add(pair.Key);
				}
			}

			return inUse;
		}

		private void TakeOffSupports()
		{
			foreach (HomeFurniture furniture in _furniture.Values)
			{
				if (furniture.Item.Support != null)
				{
					furniture.transform.SetParent(_root, true);
				}
			}
		}

		private bool RemoveMissing(HomePlan plan)
		{
			List<string> missing = new List<string>();

			foreach (KeyValuePair<string, HomeFurniture> pair in _furniture)
			{
				if (!plan.TryGetItem(pair.Key, out HomeFurnishing item) || item.Good != pair.Value.Item.Good)
				{
					missing.Add(pair.Key);
				}
			}

			foreach (string id in missing)
			{
				HomeFurniture furniture = _furniture[id];
				_furniture.Remove(id);

				if (furniture.Point != null)
				{
					Unregister(furniture.Point);
				}

				Discard(furniture.gameObject);
			}

			return missing.Count > 0;
		}

		private void RegisterAll(HashSet<string> moved)
		{
			foreach (KeyValuePair<string, HomeFurniture> pair in _furniture)
			{
				InteractionPoint point = pair.Value.Point;

				if (point == null || _registered.Contains(point) && !moved.Contains(pair.Key))
				{
					continue;
				}

				Unregister(point);
				Register(point);
			}
		}

		private void ShowPools(HomePlan plan)
		{
			Dictionary<string, HomePool> current = new Dictionary<string, HomePool>(StringComparer.Ordinal);

			foreach (HomePool pool in HomePool.Of(plan))
			{
				current.Add(pool.Id, pool);
			}

			foreach (string id in new List<string>(_pools.Keys))
			{
				PoolLane lane = _pools[id];

				if (current.TryGetValue(id, out HomePool pool) && lane.IsFor(pool))
				{
					current.Remove(id);

					continue;
				}

				_pools.Remove(id);
				Unregister(lane.Point);
				Discard(lane.gameObject);
			}

			foreach (HomePool pool in current.Values)
			{
				PoolLane lane = PoolLane.Create(_root, _building, pool, _idPrefix, _catalogue.Swim);
				_pools.Add(pool.Id, lane);
				Register(lane.Point);
			}
		}

		private void KeepFood()
		{
			string fridge = null;

			foreach (HomeFurniture furniture in _furniture.Values)
			{
				if (!IsFridge(furniture))
				{
					continue;
				}

				string id = furniture.Point.TargetId;

				if (!_session.Pantry.Contains(id))
				{
					_session.Pantry.Register(id);
				}

				fridge = fridge == null || string.CompareOrdinal(id, fridge) < 0 ? id : fridge;
			}

			if (fridge == null)
			{
				return;
			}

			foreach (string storage in _session.Pantry.StorageIds)
			{
				if (storage.StartsWith(_idPrefix, StringComparison.Ordinal) && !_session.Objects.Contains(storage))
				{
					_session.Pantry.TryMoveAll(storage, fridge);
				}
			}
		}

		private void Register(InteractionPoint point)
		{
			_registered.Add(point);
			_registry.Register(point);

			if (!_session.Objects.Contains(point.TargetId))
			{
				Vector3 approach = point.ApproachPosition;
				_session.Objects.Register(point.TargetId, point.DefinitionId, new[] { point.SlotId },
					approachPosition: new WorldPosition(approach.x, approach.y, approach.z), homeId: _homeId);
			}
		}

		private void Unregister(InteractionPoint point)
		{
			if (_registered.Remove(point))
			{
				_registry.Remove(point);
				_session.Objects.Remove(point.TargetId);
			}
		}

		private Vector3 PositionOf(HomePlan plan, HomeFurnishing item)
		{
			return _building.ToLocal(item.Position.X, item.Position.Z) + Vector3.up * _catalogue.LevelOf(plan, item);
		}

		private static bool IsFridge(HomeFurniture furniture)
		{
			return furniture.Point != null && furniture.Point.DefinitionId == FridgeDefinitionId;
		}

		private static GameObject Instantiate(GameObject prefab, Transform parent)
		{
			return UnityEngine.Object.Instantiate(prefab, parent);
		}

		private static void Discard(GameObject part)
		{
			part.SetActive(false);
			UnityEngine.Object.Destroy(part);
		}
	}
}
