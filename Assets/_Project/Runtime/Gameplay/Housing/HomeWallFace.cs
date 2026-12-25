using System;

namespace LifeSim.Gameplay.Housing
{
	public enum HomeWallSide
	{
		Low,
		High
	}

	public readonly struct HomeWallFace : IEquatable<HomeWallFace>, IComparable<HomeWallFace>
	{
		public HomeWallFace(HomeEdge edge, HomeWallSide side)
		{
			Edge = edge;
			Side = side;
		}

		public HomeEdge Edge { get; }

		public HomeWallSide Side { get; }

		public HomeWallFace Opposite => new HomeWallFace(Edge, Side == HomeWallSide.Low ? HomeWallSide.High : HomeWallSide.Low);

		public int CellX => Edge.Axis == HomeAxis.Z && Side == HomeWallSide.Low ? Edge.X - 1 : Edge.X;

		public int CellZ => Edge.Axis == HomeAxis.X && Side == HomeWallSide.Low ? Edge.Z - 1 : Edge.Z;

		public HomeWallFace Step(int count)
		{
			return new HomeWallFace(Edge.Step(count), Side);
		}

		public bool Equals(HomeWallFace other)
		{
			return Edge.Equals(other.Edge) && Side == other.Side;
		}

		public override bool Equals(object obj)
		{
			return obj is HomeWallFace other && Equals(other);
		}

		public override int GetHashCode()
		{
			return Edge.GetHashCode() * 2 + (int)Side;
		}

		public int CompareTo(HomeWallFace other)
		{
			int edge = Edge.CompareTo(other.Edge);

			return edge != 0 ? edge : Side.CompareTo(other.Side);
		}
	}
}
