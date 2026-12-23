using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Housing;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public readonly struct RoofLine
	{
		public readonly Vector3 From;
		public readonly Vector3 To;
		public readonly Vector3 Outward;

		public RoofLine(Vector3 from, Vector3 to, Vector3 outward)
		{
			From = from;
			To = to;
			Outward = outward;
		}
	}

	public sealed class HomeRoofShape
	{
		public const float Pitch = 0.72f;

		private const int Overhang = 1;
		private const int StepsPerCell = 2;
		private const int HighestStep = 24;
		private const float StepSize = HomePlan.CellSize / StepsPerCell;

		private static readonly Vector2Int[] Sides = { Vector2Int.left, Vector2Int.right, Vector2Int.down, Vector2Int.up };

		private readonly HomePlan _plan;
		private readonly HomeRooms _rooms;
		private readonly int _margin;
		private readonly int _width;
		private readonly int _depth;
		private readonly bool[] _covered;
		private readonly bool[] _field;
		private readonly int[] _steps;
		private readonly List<Vector3[]> _faces = new List<Vector3[]>();
		private readonly List<RoofLine> _eaves = new List<RoofLine>();
		private readonly List<RoofLine> _gables = new List<RoofLine>();

		public HomeRoofShape(HomePlan plan, HomeRooms rooms)
		{
			_plan = plan;
			_rooms = rooms;

			if (rooms.Count == 0)
			{
				return;
			}

			_margin = HighestStep / StepsPerCell + Overhang + 2;
			_width = plan.Width + _margin * 2;
			_depth = plan.Depth + _margin * 2;
			_covered = new bool[_width * _depth];

			for (int z = 0; z < _depth; z++)
			{
				for (int x = 0; x < _width; x++)
				{
					_covered[z * _width + x] = IsNearRoom(x - _margin, z - _margin);
				}
			}

			_field = (bool[])_covered.Clone();
			OpenGables();
			_steps = MeasureSteps();
			AddFaces();
			AddEaves();
			AddGables();
		}

		public IReadOnlyList<Vector3[]> Faces => _faces;

		public IReadOnlyList<RoofLine> Eaves => _eaves;

		public IReadOnlyList<RoofLine> Gables => _gables;

		private int NodesAcross => _width * StepsPerCell + 1;

		private int NodesAlong => _depth * StepsPerCell + 1;

		private bool IsNearRoom(int cellX, int cellZ)
		{
			for (int z = cellZ - Overhang; z <= cellZ + Overhang; z++)
			{
				for (int x = cellX - Overhang; x <= cellX + Overhang; x++)
				{
					if (_rooms.IsIndoors(x, z))
					{
						return true;
					}
				}
			}

			return false;
		}

		private bool IsCovered(Vector2Int cell)
		{
			return IsSet(_covered, cell);
		}

		private bool IsSet(bool[] cells, Vector2Int cell)
		{
			return cell.x >= 0 && cell.y >= 0 && cell.x < _width && cell.y < _depth && cells[cell.y * _width + cell.x];
		}

		private void OpenGables()
		{
			List<RoofEnd> ends = new List<RoofEnd>();

			foreach (Vector2Int side in Sides)
			{
				foreach (RoofEnd edge in EdgesFacing(side))
				{
					if (IsWingEnd(edge))
					{
						ends.Add(edge);
					}
				}
			}

			ends.Sort((left, right) => left.Length != right.Length ? left.Length.CompareTo(right.Length) : left.Order.CompareTo(right.Order));
			HashSet<Vector2Int> usedCorners = new HashSet<Vector2Int>();

			foreach (RoofEnd end in ends)
			{
				Vector2Int last = end.First + end.Along * (end.Length - 1);

				if (usedCorners.Contains(end.First) || usedCorners.Contains(last) || !HasFreeSpaceAhead(end))
				{
					continue;
				}

				usedCorners.Add(end.First);
				usedCorners.Add(last);

				for (int distance = 1; distance <= ReachOf(end); distance++)
				{
					for (int index = 0; index < end.Length; index++)
					{
						Vector2Int cell = end.First + end.Along * index + end.Outward * distance;
						_field[cell.y * _width + cell.x] = true;
					}
				}
			}
		}

		private List<RoofEnd> EdgesFacing(Vector2Int side)
		{
			List<RoofEnd> edges = new List<RoofEnd>();
			Vector2Int along = side.x != 0 ? Vector2Int.up : Vector2Int.right;
			Vector2Int across = side.x != 0 ? Vector2Int.right : Vector2Int.up;
			int lines = side.x != 0 ? _width : _depth;
			int places = side.x != 0 ? _depth : _width;

			for (int line = 0; line < lines; line++)
			{
				int length = 0;

				for (int place = 0; place <= places; place++)
				{
					Vector2Int cell = across * line + along * place;

					if (IsCovered(cell) && !IsCovered(cell + side))
					{
						length++;
					}
					else if (length > 0)
					{
						edges.Add(new RoofEnd(cell - along * length, along, side, length, edges.Count + (side.x != 0 ? 0 : _width * _depth)));
						length = 0;
					}
				}
			}

			return edges;
		}

		private bool IsWingEnd(RoofEnd edge)
		{
			int depth = Mathf.Min((edge.Length + 1) / 2, HighestStep / StepsPerCell);

			for (int distance = -1; distance < depth; distance++)
			{
				Vector2Int first = edge.First - edge.Outward * distance;

				if (IsCovered(first - edge.Along) || IsCovered(first + edge.Along * edge.Length))
				{
					return false;
				}

				for (int index = 0; distance >= 0 && index < edge.Length; index++)
				{
					if (!IsCovered(first + edge.Along * index))
					{
						return false;
					}
				}
			}

			return true;
		}

		private bool HasFreeSpaceAhead(RoofEnd end)
		{
			for (int distance = 1; distance <= ReachOf(end); distance++)
			{
				for (int index = -1; index <= end.Length; index++)
				{
					if (IsSet(_field, end.First + end.Along * index + end.Outward * distance))
					{
						return false;
					}
				}
			}

			return true;
		}

		private static int ReachOf(RoofEnd end)
		{
			return Mathf.Min((end.Length + 1) / 2, HighestStep / StepsPerCell) + 1;
		}

		private int[] MeasureSteps()
		{
			int[] steps = new int[NodesAcross * NodesAlong];

			for (int z = 0; z < NodesAlong; z++)
			{
				for (int x = 0; x < NodesAcross; x++)
				{
					bool isInside = x > 0 && z > 0 && x < NodesAcross - 1 && z < NodesAlong - 1
						&& IsFieldAt(x - 1, z - 1) && IsFieldAt(x, z - 1) && IsFieldAt(x - 1, z) && IsFieldAt(x, z);
					steps[z * NodesAcross + x] = isInside ? HighestStep : 0;
				}
			}

			for (int z = 1; z < NodesAlong - 1; z++)
			{
				for (int x = 1; x < NodesAcross - 1; x++)
				{
					int node = z * NodesAcross + x;
					int near = Mathf.Min(steps[node - 1], steps[node - NodesAcross - 1], steps[node - NodesAcross], steps[node - NodesAcross + 1]);
					steps[node] = Mathf.Min(steps[node], near + 1);
				}
			}

			for (int z = NodesAlong - 2; z > 0; z--)
			{
				for (int x = NodesAcross - 2; x > 0; x--)
				{
					int node = z * NodesAcross + x;
					int near = Mathf.Min(steps[node + 1], steps[node + NodesAcross - 1], steps[node + NodesAcross], steps[node + NodesAcross + 1]);
					steps[node] = Mathf.Min(steps[node], near + 1);
				}
			}

			return steps;
		}

		private bool IsFieldAt(int stepX, int stepZ)
		{
			return _field[stepZ / StepsPerCell * _width + stepX / StepsPerCell];
		}

		private int StepAt(int x, int z)
		{
			return _steps[z * NodesAcross + x];
		}

		private void AddFaces()
		{
			Dictionary<(int, int, int), int> planes = new Dictionary<(int, int, int), int>();
			List<RectInt> flat = CellRects.Of(NodesAcross - 1, NodesAlong - 1, PlaneOf);

			foreach (RectInt rect in flat)
			{
				_faces.Add(new[] { Node(rect.xMin, rect.yMin), Node(rect.xMin, rect.yMax), Node(rect.xMax, rect.yMax), Node(rect.xMax, rect.yMin) });
			}

			int PlaneOf(int x, int z)
			{
				if (!_covered[z / StepsPerCell * _width + x / StepsPerCell])
				{
					return CellRects.Skipped;
				}

				int origin = StepAt(x, z);
				int alongX = StepAt(x + 1, z) - origin;
				int alongZ = StepAt(x, z + 1) - origin;

				if (StepAt(x + 1, z + 1) != origin + alongX + alongZ)
				{
					AddCreased(x, z);

					return CellRects.Skipped;
				}

				(int, int, int) plane = (alongX, alongZ, origin - alongX * x - alongZ * z);

				if (!planes.TryGetValue(plane, out int group))
				{
					group = planes.Count + 1;
					planes.Add(plane, group);
				}

				return group;
			}
		}

		private void AddCreased(int x, int z)
		{
			Vector3 a = Node(x, z);
			Vector3 b = Node(x, z + 1);
			Vector3 c = Node(x + 1, z + 1);
			Vector3 d = Node(x + 1, z);
			int lowest = Mathf.Min(StepAt(x, z), StepAt(x, z + 1), StepAt(x + 1, z + 1), StepAt(x + 1, z));

			if (StepAt(x, z) + StepAt(x + 1, z + 1) == lowest * 2 + 1)
			{
				_faces.Add(new[] { a, b, c });
				_faces.Add(new[] { a, c, d });
			}
			else
			{
				_faces.Add(new[] { a, b, d });
				_faces.Add(new[] { b, c, d });
			}
		}

		private void AddEaves()
		{
			foreach (Vector2Int side in Sides)
			{
				foreach (RoofEnd edge in EdgesFacing(side))
				{
					AddLines(_eaves, edge.First, edge, edge.Length);
				}
			}
		}

		private void AddGables()
		{
			foreach (HomeEdge wall in _plan.SortedWalls())
			{
				Vector2Int cell = new Vector2Int(wall.X, wall.Z);
				Vector2Int before = wall.Axis == HomeAxis.X ? Vector2Int.down : Vector2Int.left;
				bool isInside = _rooms.IsIndoors(cell.x, cell.y);
				bool isBeforeInside = _rooms.IsIndoors(cell.x + before.x, cell.y + before.y);

				if (isInside == isBeforeInside)
				{
					continue;
				}

				Vector2Int first = isInside ? cell : cell + before;
				Vector2Int along = wall.Axis == HomeAxis.X ? Vector2Int.right : Vector2Int.up;
				RoofEnd edge = new RoofEnd(first + new Vector2Int(_margin, _margin), along, isInside ? before : -before, 1, 0);
				AddLines(_gables, edge.First, edge, 1);
			}

			_gables.RemoveAll(line => line.From.y <= 0f && line.To.y <= 0f);
		}

		private void AddLines(List<RoofLine> lines, Vector2Int firstCell, RoofEnd edge, int length)
		{
			Vector2Int start = firstCell * StepsPerCell;
			start += new Vector2Int(edge.Outward.x > 0 ? StepsPerCell : 0, edge.Outward.y > 0 ? StepsPerCell : 0);
			Vector3 outward = new Vector3(edge.Outward.x, 0f, edge.Outward.y);
			int last = length * StepsPerCell;
			int from = 0;

			for (int step = 1; step <= last; step++)
			{
				if (step == last || Rise(start, edge.Along, step + 1) != Rise(start, edge.Along, step))
				{
					lines.Add(new RoofLine(Node(start + edge.Along * from), Node(start + edge.Along * step), outward));
					from = step;
				}
			}
		}

		private int Rise(Vector2Int start, Vector2Int along, int step)
		{
			Vector2Int node = start + along * step;
			Vector2Int previous = node - along;

			return StepAt(node.x, node.y) - StepAt(previous.x, previous.y);
		}

		private Vector3 Node(Vector2Int node)
		{
			return Node(node.x, node.y);
		}

		private Vector3 Node(int x, int z)
		{
			return new Vector3((x - _margin * StepsPerCell) * StepSize, (StepAt(x, z) - Overhang * StepsPerCell) * StepSize * Pitch, (z - _margin * StepsPerCell) * StepSize);
		}

		private readonly struct RoofEnd
		{
			public readonly Vector2Int First;
			public readonly Vector2Int Along;
			public readonly Vector2Int Outward;
			public readonly int Length;
			public readonly int Order;

			public RoofEnd(Vector2Int first, Vector2Int along, Vector2Int outward, int length, int order)
			{
				First = first;
				Along = along;
				Outward = outward;
				Length = length;
				Order = order;
			}
		}
	}
}
