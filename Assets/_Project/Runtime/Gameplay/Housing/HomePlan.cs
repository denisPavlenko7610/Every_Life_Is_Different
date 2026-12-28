using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Housing
{
	public sealed class HomePlan
	{
		public const float CellSize = 0.5f;
		public const int MaxCells = 256;

		private const char FloorBase = '0';

		private readonly HashSet<HomeEdge> _walls = new HashSet<HomeEdge>();
		private readonly Dictionary<HomeEdge, HomeOpening> _openings = new Dictionary<HomeEdge, HomeOpening>();
		private readonly Dictionary<HomeWallFace, HomeWallFinish> _finishes = new Dictionary<HomeWallFace, HomeWallFinish>();
		private readonly HomeFloor[] _floors;
		private readonly HomeGround[] _ground;
		private readonly Dictionary<HomeEdge, HomeFence> _fences = new Dictionary<HomeEdge, HomeFence>();
		private readonly Dictionary<(int x, int z), HomePlant> _plants = new Dictionary<(int x, int z), HomePlant>();
		private readonly Dictionary<string, HomeFurnishing> _items = new Dictionary<string, HomeFurnishing>(StringComparer.Ordinal);

		public HomePlan(int width, int depth)
		{
			if (width <= 0 || width > MaxCells)
			{
				throw new ArgumentOutOfRangeException(nameof(width), "Plan width is outside the supported range.");
			}

			if (depth <= 0 || depth > MaxCells)
			{
				throw new ArgumentOutOfRangeException(nameof(depth), "Plan depth is outside the supported range.");
			}

			Width = width;
			Depth = depth;
			_floors = new HomeFloor[width * depth];
			_ground = new HomeGround[width * depth];
		}

		public int Width { get; }

		public int Depth { get; }

		public int WallCount => _walls.Count;

		public IEnumerable<HomeEdge> Walls => _walls;

		public IEnumerable<HomeEdge> Fences => _fences.Keys;

		public List<HomeEdge> SortedWalls()
		{
			List<HomeEdge> sorted = new List<HomeEdge>(_walls);
			sorted.Sort();

			return sorted;
		}

		public IEnumerable<HomeWallFace> FinishedFaces => _finishes.Keys;

		public List<HomeWallFace> SortedFinishedFaces()
		{
			List<HomeWallFace> sorted = new List<HomeWallFace>(_finishes.Keys);
			sorted.Sort();

			return sorted;
		}

		public List<HomeEdge> SortedFences()
		{
			List<HomeEdge> sorted = new List<HomeEdge>(_fences.Keys);
			sorted.Sort();

			return sorted;
		}

		public List<HomePlanting> SortedPlants()
		{
			List<HomePlanting> sorted = new List<HomePlanting>();

			foreach (KeyValuePair<(int x, int z), HomePlant> pair in _plants)
			{
				sorted.Add(new HomePlanting(pair.Key.x, pair.Key.z, pair.Value));
			}

			sorted.Sort((left, right) => left.Z != right.Z ? left.Z.CompareTo(right.Z) : left.X.CompareTo(right.X));

			return sorted;
		}

		public List<HomeOpening> SortedOpenings()
		{
			List<HomeOpening> sorted = new List<HomeOpening>();

			foreach (KeyValuePair<HomeEdge, HomeOpening> pair in _openings)
			{
				if (pair.Key.Equals(pair.Value.Start))
				{
					sorted.Add(pair.Value);
				}
			}

			sorted.Sort((left, right) => left.Start.CompareTo(right.Start));

			return sorted;
		}

		public List<HomeFurnishing> SortedItems()
		{
			List<HomeFurnishing> sorted = new List<HomeFurnishing>(_items.Values);
			sorted.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));

			return sorted;
		}

		public List<HomeFurnishing> ItemsOn(string supportId)
		{
			return SortedItems().FindAll(item => item.Support != null && string.Equals(item.Support, supportId, StringComparison.Ordinal));
		}

		public bool TryGetItem(string id, out HomeFurnishing item)
		{
			item = default;

			return id != null && _items.TryGetValue(id, out item);
		}

		public void SetItem(HomeFurnishing item)
		{
			if (string.IsNullOrWhiteSpace(item.Id))
			{
				throw new ArgumentException("A furnishing needs its own id.", nameof(item));
			}

			_items[item.Id] = item;
		}

		public bool RemoveItem(string id)
		{
			return id != null && _items.Remove(id);
		}

		public bool HasWall(HomeEdge edge)
		{
			return _walls.Contains(edge);
		}

		public bool TryGetFence(HomeEdge edge, out HomeFence fence)
		{
			return _fences.TryGetValue(edge, out fence);
		}

		public bool TryGetPlant(int x, int z, out HomePlant plant)
		{
			return _plants.TryGetValue((x, z), out plant);
		}

		public bool HasBarrierAt(int nodeX, int nodeZ)
		{
			return IsBarrier(new HomeEdge(nodeX, nodeZ, HomeAxis.X)) || IsBarrier(new HomeEdge(nodeX - 1, nodeZ, HomeAxis.X))
				|| IsBarrier(new HomeEdge(nodeX, nodeZ, HomeAxis.Z)) || IsBarrier(new HomeEdge(nodeX, nodeZ - 1, HomeAxis.Z));
		}

		public bool IsBarrier(HomeEdge edge)
		{
			return _walls.Contains(edge) || _fences.ContainsKey(edge);
		}

		public HomeGround GroundAt(int x, int z)
		{
			return ContainsCell(x, z) ? _ground[z * Width + x] : HomeGround.Lawn;
		}

		public bool TryGetOpening(HomeEdge edge, out HomeOpening opening)
		{
			return _openings.TryGetValue(edge, out opening);
		}

		public HomeWallFinish FinishOf(HomeWallFace face)
		{
			return _finishes.TryGetValue(face, out HomeWallFinish finish) ? finish : HomeWallFinish.None;
		}

		public HomeFloor FloorAt(int x, int z)
		{
			return ContainsCell(x, z) ? _floors[z * Width + x] : HomeFloor.None;
		}

		public bool ContainsCell(int x, int z)
		{
			return x >= 0 && z >= 0 && x < Width && z < Depth;
		}

		public bool ContainsEdge(HomeEdge edge)
		{
			return edge.X >= 0 && edge.Z >= 0
				&& (edge.Axis == HomeAxis.X ? edge.X < Width && edge.Z <= Depth : edge.X <= Width && edge.Z < Depth);
		}

		public HomePlan Clone()
		{
			HomePlan clone = new HomePlan(Width, Depth);
			clone._walls.UnionWith(_walls);

			foreach (KeyValuePair<HomeEdge, HomeOpening> pair in _openings)
			{
				clone._openings.Add(pair.Key, pair.Value);
			}

			foreach (KeyValuePair<HomeEdge, HomeFence> pair in _fences)
			{
				clone._fences.Add(pair.Key, pair.Value);
			}

			foreach (KeyValuePair<(int x, int z), HomePlant> pair in _plants)
			{
				clone._plants.Add(pair.Key, pair.Value);
			}

			foreach (KeyValuePair<string, HomeFurnishing> pair in _items)
			{
				clone._items.Add(pair.Key, pair.Value);
			}

			foreach (KeyValuePair<HomeWallFace, HomeWallFinish> pair in _finishes)
			{
				clone._finishes.Add(pair.Key, pair.Value);
			}

			Array.Copy(_floors, clone._floors, _floors.Length);
			Array.Copy(_ground, clone._ground, _ground.Length);

			return clone;
		}

		public bool HasSameContent(HomePlan other)
		{
			return HasSameItems(other) && HasSameStructure(other);
		}

		public bool HasSameItems(HomePlan other)
		{
			if (other == null || _items.Count != other._items.Count)
			{
				return false;
			}

			foreach (KeyValuePair<string, HomeFurnishing> pair in _items)
			{
				if (!other._items.TryGetValue(pair.Key, out HomeFurnishing item) || !item.Equals(pair.Value))
				{
					return false;
				}
			}

			return true;
		}

		public bool HasSameStructure(HomePlan other)
		{
			if (other == null || Width != other.Width || Depth != other.Depth || !_walls.SetEquals(other._walls)
				|| _openings.Count != other._openings.Count || _fences.Count != other._fences.Count || _plants.Count != other._plants.Count
				|| _finishes.Count != other._finishes.Count)
			{
				return false;
			}

			foreach (KeyValuePair<HomeEdge, HomeOpening> pair in _openings)
			{
				if (!other._openings.TryGetValue(pair.Key, out HomeOpening opening) || !opening.Equals(pair.Value))
				{
					return false;
				}
			}

			foreach (KeyValuePair<HomeEdge, HomeFence> pair in _fences)
			{
				if (!other._fences.TryGetValue(pair.Key, out HomeFence fence) || fence != pair.Value)
				{
					return false;
				}
			}

			foreach (KeyValuePair<(int x, int z), HomePlant> pair in _plants)
			{
				if (!other._plants.TryGetValue(pair.Key, out HomePlant plant) || plant != pair.Value)
				{
					return false;
				}
			}

			foreach (KeyValuePair<HomeWallFace, HomeWallFinish> pair in _finishes)
			{
				if (other.FinishOf(pair.Key) != pair.Value)
				{
					return false;
				}
			}

			for (int index = 0; index < _floors.Length; index++)
			{
				if (_floors[index] != other._floors[index] || _ground[index] != other._ground[index])
				{
					return false;
				}
			}

			return true;
		}

		public bool AddWall(HomeEdge edge)
		{
			if (!ContainsEdge(edge))
			{
				throw new ArgumentOutOfRangeException(nameof(edge), "The wall is outside the plan.");
			}

			RemoveFence(edge);

			return _walls.Add(edge);
		}

		public bool RemoveWall(HomeEdge edge)
		{
			if (_walls.Remove(edge))
			{
				RemoveOpening(edge);
				_finishes.Remove(new HomeWallFace(edge, HomeWallSide.Low));
				_finishes.Remove(new HomeWallFace(edge, HomeWallSide.High));

				return true;
			}

			return false;
		}

		public void SetFinish(HomeWallFace face, HomeWallFinish finish)
		{
			if (!_walls.Contains(face.Edge))
			{
				throw new ArgumentOutOfRangeException(nameof(face), "The finish needs a wall.");
			}

			if (finish == HomeWallFinish.None)
			{
				_finishes.Remove(face);
			}
			else
			{
				_finishes[face] = finish;
			}
		}

		public void SetFence(HomeEdge edge, HomeFence fence)
		{
			if (!ContainsEdge(edge) || _walls.Contains(edge))
			{
				throw new ArgumentOutOfRangeException(nameof(edge), "The fence needs a free edge of the plan.");
			}

			_fences[edge] = fence;
		}

		public bool RemoveFence(HomeEdge edge)
		{
			if (!_fences.Remove(edge))
			{
				return false;
			}

			RemoveOpening(edge);

			return true;
		}

		public void SetPlant(int x, int z, HomePlant plant)
		{
			if (!ContainsNode(x, z))
			{
				throw new ArgumentOutOfRangeException(nameof(x), "The plant is outside the plan.");
			}

			_plants[(x, z)] = plant;
		}

		public bool RemovePlant(int x, int z)
		{
			return _plants.Remove((x, z));
		}

		public bool ContainsNode(int x, int z)
		{
			return x > 0 && z > 0 && x < Width && z < Depth;
		}

		public bool AddOpening(HomeOpening opening)
		{
			for (int index = 0; index < HomeOpening.EdgeCount; index++)
			{
				HomeEdge edge = opening.Start.Step(index);

				if (!(opening.Kind == HomeOpeningKind.Gate ? _fences.ContainsKey(edge) : _walls.Contains(edge)) || _openings.ContainsKey(edge))
				{
					return false;
				}
			}

			for (int index = 0; index < HomeOpening.EdgeCount; index++)
			{
				_openings.Add(opening.Start.Step(index), opening);
			}

			return true;
		}

		public bool RemoveOpening(HomeEdge edge)
		{
			if (!_openings.TryGetValue(edge, out HomeOpening opening))
			{
				return false;
			}

			for (int index = 0; index < HomeOpening.EdgeCount; index++)
			{
				_openings.Remove(opening.Start.Step(index));
			}

			return true;
		}

		public void SetFloor(int x, int z, HomeFloor floor)
		{
			if (!ContainsCell(x, z))
			{
				throw new ArgumentOutOfRangeException(nameof(x), "The cell is outside the plan.");
			}

			_floors[z * Width + x] = floor;
		}

		public void SetGround(int x, int z, HomeGround ground)
		{
			if (!ContainsCell(x, z))
			{
				throw new ArgumentOutOfRangeException(nameof(x), "The cell is outside the plan.");
			}

			_ground[z * Width + x] = ground;
		}

		public bool OpeningsAreClear()
		{
			foreach (HomeOpening opening in _openings.Values)
			{
				HomeEdge middle = opening.Start.Step(1);
				bool crossed = middle.Axis == HomeAxis.X
					? IsBarrier(new HomeEdge(middle.X, middle.Z, HomeAxis.Z)) || IsBarrier(new HomeEdge(middle.X, middle.Z - 1, HomeAxis.Z))
					: IsBarrier(new HomeEdge(middle.X, middle.Z, HomeAxis.X)) || IsBarrier(new HomeEdge(middle.X - 1, middle.Z, HomeAxis.X));

				if (crossed)
				{
					return false;
				}
			}

			return true;
		}

		public HomePlanSnapshot CaptureSnapshot()
		{
			List<HomeEdge> walls = SortedWalls();
			List<HomeOpening> openings = SortedOpenings();
			List<HomeEdge> fences = SortedFences();
			List<HomePlanting> plants = SortedPlants();
			List<HomeFurnishing> items = SortedItems();
			List<HomeWallFace> finishes = SortedFinishedFaces();
			HomePlanSnapshot snapshot = new HomePlanSnapshot
			{
				Width = Width,
				Depth = Depth,
				Walls = new HomeEdgeSnapshot[walls.Count],
				Openings = new HomeOpeningSnapshot[openings.Count],
				Floors = new string[Depth],
				Fences = new HomeFenceSnapshot[fences.Count],
				Ground = new string[Depth],
				Plants = new HomePlantSnapshot[plants.Count],
				Items = new HomeItemSnapshot[items.Count],
				Finishes = new HomeFinishSnapshot[finishes.Count]
			};

			for (int index = 0; index < walls.Count; index++)
			{
				snapshot.Walls[index] = new HomeEdgeSnapshot { X = walls[index].X, Z = walls[index].Z, Axis = walls[index].Axis };
			}

			for (int index = 0; index < openings.Count; index++)
			{
				HomeEdge start = openings[index].Start;
				snapshot.Openings[index] = new HomeOpeningSnapshot { X = start.X, Z = start.Z, Axis = start.Axis, Kind = openings[index].Kind };
			}

			for (int index = 0; index < fences.Count; index++)
			{
				HomeEdge edge = fences[index];
				snapshot.Fences[index] = new HomeFenceSnapshot { X = edge.X, Z = edge.Z, Axis = edge.Axis, Kind = _fences[edge] };
			}

			for (int index = 0; index < plants.Count; index++)
			{
				snapshot.Plants[index] = new HomePlantSnapshot { X = plants[index].X, Z = plants[index].Z, Kind = plants[index].Plant };
			}

			for (int index = 0; index < items.Count; index++)
			{
				HomeFurnishing item = items[index];
				snapshot.Items[index] = new HomeItemSnapshot { Id = item.Id, Good = item.Good, X = item.X, Z = item.Z, Turns = item.Turns, Support = item.Support, Light = item.Light };
			}

			for (int index = 0; index < finishes.Count; index++)
			{
				HomeWallFace face = finishes[index];
				snapshot.Finishes[index] = new HomeFinishSnapshot
				{
					X = face.Edge.X,
					Z = face.Edge.Z,
					Axis = face.Edge.Axis,
					Side = face.Side,
					Finish = _finishes[face]
				};
			}

			for (int z = 0; z < Depth; z++)
			{
				char[] row = new char[Width];
				char[] ground = new char[Width];

				for (int x = 0; x < Width; x++)
				{
					row[x] = (char)(FloorBase + (int)FloorAt(x, z));
					ground[x] = (char)(FloorBase + (int)GroundAt(x, z));
				}

				snapshot.Floors[z] = new string(row);
				snapshot.Ground[z] = new string(ground);
			}

			return snapshot;
		}

		public static bool TryRestore(HomePlanSnapshot snapshot, out HomePlan plan)
		{
			plan = null;

			if (snapshot == null || snapshot.Width <= 0 || snapshot.Width > MaxCells || snapshot.Depth <= 0 || snapshot.Depth > MaxCells
				|| snapshot.Walls == null || snapshot.Openings == null || snapshot.Floors == null || snapshot.Floors.Length != snapshot.Depth
				|| snapshot.Fences == null || snapshot.Plants == null || snapshot.Items == null || snapshot.Finishes == null || snapshot.Ground == null || snapshot.Ground.Length != snapshot.Depth)
			{
				return false;
			}

			HomePlan restored = new HomePlan(snapshot.Width, snapshot.Depth);

			foreach (HomeEdgeSnapshot wall in snapshot.Walls)
			{
				if (wall == null || !IsKnownAxis(wall.Axis))
				{
					return false;
				}

				HomeEdge edge = new HomeEdge(wall.X, wall.Z, wall.Axis);

				if (!restored.ContainsEdge(edge) || !restored.AddWall(edge))
				{
					return false;
				}
			}

			foreach (HomeFinishSnapshot finish in snapshot.Finishes)
			{
				if (finish == null || !IsKnownAxis(finish.Axis) || !Enum.IsDefined(typeof(HomeWallSide), finish.Side)
					|| !Enum.IsDefined(typeof(HomeWallFinish), finish.Finish) || finish.Finish == HomeWallFinish.None)
				{
					return false;
				}

				HomeWallFace face = new HomeWallFace(new HomeEdge(finish.X, finish.Z, finish.Axis), finish.Side);

				if (!restored.HasWall(face.Edge) || restored.FinishOf(face) != HomeWallFinish.None)
				{
					return false;
				}

				restored.SetFinish(face, finish.Finish);
			}

			foreach (HomeFenceSnapshot fence in snapshot.Fences)
			{
				if (fence == null || !IsKnownAxis(fence.Axis) || !Enum.IsDefined(typeof(HomeFence), fence.Kind))
				{
					return false;
				}

				HomeEdge edge = new HomeEdge(fence.X, fence.Z, fence.Axis);

				if (!restored.ContainsEdge(edge) || restored.IsBarrier(edge))
				{
					return false;
				}

				restored.SetFence(edge, fence.Kind);
			}

			foreach (HomePlantSnapshot plant in snapshot.Plants)
			{
				if (plant == null || !Enum.IsDefined(typeof(HomePlant), plant.Kind) || !restored.ContainsNode(plant.X, plant.Z)
					|| restored.TryGetPlant(plant.X, plant.Z, out HomePlant _))
				{
					return false;
				}

				restored.SetPlant(plant.X, plant.Z, plant.Kind);
			}

			foreach (HomeItemSnapshot item in snapshot.Items)
			{
				if (item == null || string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(item.Good) || item.Turns < 0
					|| item.Turns >= HomeFurnishing.TurnsPerCircle || !Enum.IsDefined(typeof(HomeLightMode), item.Light) || restored.TryGetItem(item.Id, out HomeFurnishing _))
				{
					return false;
				}

				restored.SetItem(new HomeFurnishing(item.Id, item.Good, item.X, item.Z, item.Turns, item.Support, item.Light));
			}

			foreach (HomeFurnishing item in restored._items.Values)
			{
				if (item.Support != null && (!restored.TryGetItem(item.Support, out HomeFurnishing support) || support.Support != null))
				{
					return false;
				}
			}

			foreach (HomeOpeningSnapshot opening in snapshot.Openings)
			{
				if (opening == null || !IsKnownAxis(opening.Axis) || !Enum.IsDefined(typeof(HomeOpeningKind), opening.Kind)
					|| !restored.AddOpening(new HomeOpening(new HomeEdge(opening.X, opening.Z, opening.Axis), opening.Kind)))
				{
					return false;
				}
			}

			for (int z = 0; z < snapshot.Depth; z++)
			{
				string row = snapshot.Floors[z];
				string ground = snapshot.Ground[z];

				if (row == null || row.Length != snapshot.Width || ground == null || ground.Length != snapshot.Width)
				{
					return false;
				}

				for (int x = 0; x < row.Length; x++)
				{
					HomeFloor floor = (HomeFloor)(row[x] - FloorBase);
					HomeGround cover = (HomeGround)(ground[x] - FloorBase);

					if (!Enum.IsDefined(typeof(HomeFloor), floor) || !Enum.IsDefined(typeof(HomeGround), cover))
					{
						return false;
					}

					restored.SetFloor(x, z, floor);
					restored.SetGround(x, z, cover);
				}
			}

			if (!restored.OpeningsAreClear() || HomeYardRules.FindConflict(restored) != HomeYardConflict.None)
			{
				return false;
			}

			plan = restored;

			return true;
		}

		private static bool IsKnownAxis(HomeAxis axis)
		{
			return axis == HomeAxis.X || axis == HomeAxis.Z;
		}
	}

	[Serializable]
	public sealed class HomePlanSnapshot
	{
		public int Width;
		public int Depth;
		public HomeEdgeSnapshot[] Walls;
		public HomeOpeningSnapshot[] Openings;
		public string[] Floors;
		public HomeFenceSnapshot[] Fences;
		public string[] Ground;
		public HomePlantSnapshot[] Plants;
		public HomeItemSnapshot[] Items;
		public HomeFinishSnapshot[] Finishes;
	}

	[Serializable]
	public sealed class HomeFinishSnapshot
	{
		public int X;
		public int Z;
		public HomeAxis Axis;
		public HomeWallSide Side;
		public HomeWallFinish Finish;
	}

	[Serializable]
	public sealed class HomeItemSnapshot
	{
		public string Id;
		public string Good;
		public int X;
		public int Z;
		public int Turns;
		public string Support;
		public HomeLightMode Light;
	}

	[Serializable]
	public sealed class HomeFenceSnapshot
	{
		public int X;
		public int Z;
		public HomeAxis Axis;
		public HomeFence Kind;
	}

	[Serializable]
	public sealed class HomePlantSnapshot
	{
		public int X;
		public int Z;
		public HomePlant Kind;
	}

	[Serializable]
	public sealed class HomeEdgeSnapshot
	{
		public int X;
		public int Z;
		public HomeAxis Axis;
	}

	[Serializable]
	public sealed class HomeOpeningSnapshot
	{
		public int X;
		public int Z;
		public HomeAxis Axis;
		public HomeOpeningKind Kind;
	}
}
