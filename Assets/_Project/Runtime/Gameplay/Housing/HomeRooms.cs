using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Housing
{
	public sealed class HomeRooms
	{
		public const int Outdoors = 0;

		private const int Unknown = -1;

		private readonly int[] _roomOf;
		private readonly int _width;
		private readonly int _depth;

		public HomeRooms(HomePlan plan)
		{
			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			_width = plan.Width;
			_depth = plan.Depth;
			_roomOf = new int[_width * _depth];
			Array.Fill(_roomOf, Unknown);
			Queue<(int x, int z)> open = new Queue<(int x, int z)>();

			for (int x = 0; x < _width; x++)
			{
				Enter(plan, open, x, 0, new HomeEdge(x, 0, HomeAxis.X), Outdoors);
				Enter(plan, open, x, _depth - 1, new HomeEdge(x, _depth, HomeAxis.X), Outdoors);
			}

			for (int z = 0; z < _depth; z++)
			{
				Enter(plan, open, 0, z, new HomeEdge(0, z, HomeAxis.Z), Outdoors);
				Enter(plan, open, _width - 1, z, new HomeEdge(_width, z, HomeAxis.Z), Outdoors);
			}

			Flood(plan, open, Outdoors);

			for (int index = 0; index < _roomOf.Length; index++)
			{
				if (_roomOf[index] == Unknown)
				{
					Count++;
					_roomOf[index] = Count;
					open.Enqueue((index % _width, index / _width));
					Flood(plan, open, Count);
				}
			}
		}

		public int Count { get; }

		public int RoomAt(int x, int z)
		{
			return x < 0 || z < 0 || x >= _width || z >= _depth ? Outdoors : _roomOf[z * _width + x];
		}

		public bool IsIndoors(int x, int z)
		{
			return RoomAt(x, z) != Outdoors;
		}

		private void Flood(HomePlan plan, Queue<(int x, int z)> open, int room)
		{
			while (open.Count > 0)
			{
				(int x, int z) = open.Dequeue();
				Enter(plan, open, x - 1, z, new HomeEdge(x, z, HomeAxis.Z), room);
				Enter(plan, open, x + 1, z, new HomeEdge(x + 1, z, HomeAxis.Z), room);
				Enter(plan, open, x, z - 1, new HomeEdge(x, z, HomeAxis.X), room);
				Enter(plan, open, x, z + 1, new HomeEdge(x, z + 1, HomeAxis.X), room);
			}
		}

		private void Enter(HomePlan plan, Queue<(int x, int z)> open, int x, int z, HomeEdge border, int room)
		{
			if (plan.ContainsCell(x, z) && _roomOf[z * _width + x] == Unknown && !plan.HasWall(border))
			{
				_roomOf[z * _width + x] = room;
				open.Enqueue((x, z));
			}
		}
	}
}
