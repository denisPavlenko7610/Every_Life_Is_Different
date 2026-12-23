using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Housing
{
	public enum HomeObstacleKind
	{
		Furniture,
		Yard,
		Reserved,
		Person
	}

	public readonly struct HomePoint
	{
		public HomePoint(float x, float z)
		{
			X = x;
			Z = z;
		}

		public float X { get; }

		public float Z { get; }
	}

	public readonly struct HomeObstacle
	{
		public HomeObstacle(HomeObstacleKind kind, float minX, float minZ, float maxX, float maxZ)
		{
			Kind = kind;
			MinX = minX;
			MinZ = minZ;
			MaxX = maxX;
			MaxZ = maxZ;
		}

		public HomeObstacleKind Kind { get; }

		public float MinX { get; }

		public float MinZ { get; }

		public float MaxX { get; }

		public float MaxZ { get; }

		public bool Overlaps(float minX, float minZ, float maxX, float maxZ)
		{
			return MinX < maxX && minX < MaxX && MinZ < maxZ && minZ < MaxZ;
		}
	}

	public sealed class HomeSurroundings
	{
		private static readonly string[] NothingInUse = new string[0];

		public static readonly HomeSurroundings Empty = new HomeSurroundings(new HomePoint(0f, 0f), new HomePoint[0], new HomeObstacle[0]);

		public HomeSurroundings(HomePoint entry, IReadOnlyList<HomePoint> destinations, IReadOnlyList<HomeObstacle> obstacles,
			IReadOnlyCollection<string> inUse = null)
		{
			Entry = entry;
			Destinations = destinations ?? throw new ArgumentNullException(nameof(destinations));
			Obstacles = obstacles ?? throw new ArgumentNullException(nameof(obstacles));
			InUse = inUse ?? NothingInUse;
		}

		public HomePoint Entry { get; }

		public IReadOnlyList<HomePoint> Destinations { get; }

		public IReadOnlyList<HomeObstacle> Obstacles { get; }

		public IReadOnlyCollection<string> InUse { get; }
	}
}
