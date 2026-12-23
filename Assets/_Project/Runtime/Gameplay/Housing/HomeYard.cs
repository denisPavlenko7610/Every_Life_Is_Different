using System;

namespace LifeSim.Gameplay.Housing
{
	public enum HomeGround
	{
		Lawn,
		Path,
		Pool
	}

	public enum HomeFence
	{
		Picket,
		Board,
		Hedge
	}

	public enum HomePlant
	{
		FreshTree,
		DeepTree,
		BlossomTree,
		Pine,
		Bush,
		FlowerBush
	}

	public readonly struct HomePlanting : IEquatable<HomePlanting>
	{
		public HomePlanting(int x, int z, HomePlant plant)
		{
			X = x;
			Z = z;
			Plant = plant;
		}

		public int X { get; }

		public int Z { get; }

		public HomePlant Plant { get; }

		public bool Equals(HomePlanting other)
		{
			return X == other.X && Z == other.Z && Plant == other.Plant;
		}

		public override bool Equals(object obj)
		{
			return obj is HomePlanting other && Equals(other);
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(X, Z, Plant);
		}
	}
}
