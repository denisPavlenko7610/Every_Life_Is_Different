using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Housing
{
	public sealed class HomePool
	{
		public const string IdPrefix = "pool";
		public const float ApproachDistance = 0.7f;

		private const float WaterStep = 0.1f;

		private static readonly (int x, int z)[] Around = { (1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (-1, -1), (1, -1) };

		private readonly HashSet<(int x, int z)> _cells;
		private readonly HashSet<(int x, int z)> _open = new HashSet<(int x, int z)>();
		private readonly List<(int x, int z)> _sortedOpen = new List<(int x, int z)>();

		private HomePool(HashSet<(int x, int z)> cells, List<(int x, int z)> sorted, HomePlan plan)
		{
			_cells = cells;
			Id = IdPrefix + "." + sorted[0].x + "." + sorted[0].z;

			foreach ((int x, int z) cell in sorted)
			{
				EndX = Math.Max(EndX, cell.x + 1);
				EndZ = Math.Max(EndZ, cell.z + 1);

				if (IsSurroundedByWater(cell))
				{
					_open.Add(cell);
					_sortedOpen.Add(cell);
				}
			}

			PlaceLadder(plan, sorted);
			Laps = FindLaps();
		}

		public string Id { get; }

		public int CellCount => _cells.Count;

		public int EndX { get; }

		public int EndZ { get; }

		public HomePoint Ladder { get; private set; }

		public int OutwardX { get; private set; }

		public int OutwardZ { get; private set; }

		public HomePoint Approach => new HomePoint(Ladder.X + OutwardX * ApproachDistance, Ladder.Z + OutwardZ * ApproachDistance);

		public IReadOnlyList<HomePoint> Laps { get; }

		public static List<HomePool> Of(HomePlan plan)
		{
			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			List<HomePool> pools = new List<HomePool>();
			HashSet<(int x, int z)> known = new HashSet<(int x, int z)>();

			for (int z = 0; z < plan.Depth; z++)
			{
				for (int x = 0; x < plan.Width; x++)
				{
					if (plan.GroundAt(x, z) != HomeGround.Pool || known.Contains((x, z)))
					{
						continue;
					}

					HashSet<(int x, int z)> cells = Flood(plan, x, z);
					known.UnionWith(cells);
					List<(int x, int z)> sorted = new List<(int x, int z)>(cells);
					sorted.Sort((left, right) => left.z != right.z ? left.z.CompareTo(right.z) : left.x.CompareTo(right.x));
					pools.Add(new HomePool(cells, sorted, plan));
				}
			}

			return pools;
		}

		public bool Contains(int cellX, int cellZ)
		{
			return _cells.Contains((cellX, cellZ));
		}

		public bool HasSameShape(HomePool other)
		{
			return other != null && _cells.SetEquals(other._cells);
		}

		public List<HomePoint> PathBetween(HomePoint from, HomePoint to)
		{
			(int x, int z) start = NearestOpen(from);
			(int x, int z) goal = NearestOpen(to);
			Dictionary<(int x, int z), (int x, int z)> previous = Search(start, out (int x, int z) _);
			List<HomePoint> path = new List<HomePoint> { to };

			if (previous.ContainsKey(goal))
			{
				(int x, int z) cell = goal;

				while (cell != start)
				{
					path.Add(CenterOf(cell));
					cell = previous[cell];
				}
			}

			path.Add(CenterOf(start));
			path.Add(from);
			path.Reverse();

			return Straighten(path);
		}

		private static HashSet<(int x, int z)> Flood(HomePlan plan, int startX, int startZ)
		{
			HashSet<(int x, int z)> cells = new HashSet<(int x, int z)>();
			Stack<(int x, int z)> open = new Stack<(int x, int z)>();
			open.Push((startX, startZ));

			while (open.Count > 0)
			{
				(int x, int z) = open.Pop();

				if (plan.GroundAt(x, z) != HomeGround.Pool || !cells.Add((x, z)))
				{
					continue;
				}

				open.Push((x - 1, z));
				open.Push((x + 1, z));
				open.Push((x, z - 1));
				open.Push((x, z + 1));
			}

			return cells;
		}

		private bool IsSurroundedByWater((int x, int z) cell)
		{
			foreach ((int x, int z) offset in Around)
			{
				if (!_cells.Contains((cell.x + offset.x, cell.z + offset.z)))
				{
					return false;
				}
			}

			return true;
		}

		private void PlaceLadder(HomePlan plan, List<(int x, int z)> sorted)
		{
			int bestLength = 0;
			bool bestIsFree = false;

			for (int direction = 0; direction < 4; direction++)
			{
				(int outX, int outZ) = Around[direction];
				int alongX = outX == 0 ? 1 : 0;
				int alongZ = outZ == 0 ? 1 : 0;

				foreach ((int x, int z) cell in sorted)
				{
					if (!IsSide(cell, outX, outZ) || IsSide((cell.x - alongX, cell.z - alongZ), outX, outZ))
					{
						continue;
					}

					int length = 1;

					while (IsSide((cell.x + alongX * length, cell.z + alongZ * length), outX, outZ))
					{
						length++;
					}

					float edgeX = outX == 0 ? cell.x + length * 0.5f : cell.x + (outX + 1) * 0.5f;
					float edgeZ = outZ == 0 ? cell.z + length * 0.5f : cell.z + (outZ + 1) * 0.5f;
					HomePoint middle = new HomePoint(edgeX * HomePlan.CellSize, edgeZ * HomePlan.CellSize);
					bool isFree = HomeSiteRules.IsDeckFree(plan, middle, outX, outZ);

					if (isFree && !bestIsFree || isFree == bestIsFree && length > bestLength)
					{
						bestLength = length;
						bestIsFree = isFree;
						Ladder = middle;
						OutwardX = outX;
						OutwardZ = outZ;
					}
				}
			}
		}

		private bool IsSide((int x, int z) cell, int outX, int outZ)
		{
			return _cells.Contains(cell) && !_cells.Contains((cell.x + outX, cell.z + outZ));
		}

		private List<HomePoint> FindLaps()
		{
			(int x, int z) entry = NearestOpen(Ladder);
			Search(entry, out (int x, int z) first);
			Search(first, out (int x, int z) second);

			return PathBetween(CenterOf(first), CenterOf(second));
		}

		private Dictionary<(int x, int z), (int x, int z)> Search((int x, int z) start, out (int x, int z) farthest)
		{
			Dictionary<(int x, int z), (int x, int z)> previous = new Dictionary<(int x, int z), (int x, int z)> { { start, start } };
			Queue<(int x, int z)> open = new Queue<(int x, int z)>();
			open.Enqueue(start);
			farthest = start;

			while (open.Count > 0)
			{
				(int x, int z) cell = open.Dequeue();
				farthest = cell;

				foreach ((int x, int z) offset in Around)
				{
					(int x, int z) next = (cell.x + offset.x, cell.z + offset.z);
					bool isPassable = _open.Contains(next) && _open.Contains((cell.x + offset.x, cell.z)) && _open.Contains((cell.x, cell.z + offset.z));

					if (isPassable && !previous.ContainsKey(next))
					{
						previous.Add(next, cell);
						open.Enqueue(next);
					}
				}
			}

			return previous;
		}

		private (int x, int z) NearestOpen(HomePoint point)
		{
			(int x, int z) best = _sortedOpen[0];
			float bestDistance = float.MaxValue;

			foreach ((int x, int z) cell in _sortedOpen)
			{
				float distance = SquaredDistance(CenterOf(cell), point);

				if (distance < bestDistance)
				{
					best = cell;
					bestDistance = distance;
				}
			}

			return best;
		}

		private List<HomePoint> Straighten(List<HomePoint> path)
		{
			List<HomePoint> straight = new List<HomePoint> { path[0] };
			int current = 0;

			while (current < path.Count - 1)
			{
				int next = path.Count - 1;

				while (next > current + 1 && !IsOpenWater(path[current], path[next]))
				{
					next--;
				}

				if (SquaredDistance(path[current], path[next]) > WaterStep * WaterStep)
				{
					straight.Add(path[next]);
				}

				current = next;
			}

			return straight;
		}

		private bool IsOpenWater(HomePoint from, HomePoint to)
		{
			int steps = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(SquaredDistance(from, to)) / WaterStep));

			for (int step = 0; step <= steps; step++)
			{
				float share = (float)step / steps;
				int x = (int)Math.Floor((from.X + (to.X - from.X) * share) / HomePlan.CellSize);
				int z = (int)Math.Floor((from.Z + (to.Z - from.Z) * share) / HomePlan.CellSize);

				if (!_open.Contains((x, z)))
				{
					return false;
				}
			}

			return true;
		}

		private static HomePoint CenterOf((int x, int z) cell)
		{
			return new HomePoint((cell.x + 0.5f) * HomePlan.CellSize, (cell.z + 0.5f) * HomePlan.CellSize);
		}

		private static float SquaredDistance(HomePoint first, HomePoint second)
		{
			float x = first.X - second.X;
			float z = first.Z - second.Z;

			return x * x + z * z;
		}
	}
}
