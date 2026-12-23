using System;

namespace LifeSim.Gameplay.Housing
{
	public enum HomeAxis
	{
		X,
		Z
	}

	public readonly struct HomeEdge : IEquatable<HomeEdge>, IComparable<HomeEdge>
	{
		public HomeEdge(int x, int z, HomeAxis axis)
		{
			X = x;
			Z = z;
			Axis = axis;
		}

		public int X { get; }

		public int Z { get; }

		public HomeAxis Axis { get; }

		public HomeEdge Step(int count)
		{
			return Axis == HomeAxis.X ? new HomeEdge(X + count, Z, Axis) : new HomeEdge(X, Z + count, Axis);
		}

		public bool Equals(HomeEdge other)
		{
			return X == other.X && Z == other.Z && Axis == other.Axis;
		}

		public override bool Equals(object obj)
		{
			return obj is HomeEdge other && Equals(other);
		}

		public override int GetHashCode()
		{
			return (X * 397 ^ Z) * 2 + (int)Axis;
		}

		public int CompareTo(HomeEdge other)
		{
			int axis = Axis.CompareTo(other.Axis);

			if (axis != 0)
			{
				return axis;
			}

			int line = Axis == HomeAxis.X ? Z.CompareTo(other.Z) : X.CompareTo(other.X);

			return line != 0 ? line : Axis == HomeAxis.X ? X.CompareTo(other.X) : Z.CompareTo(other.Z);
		}
	}
}
