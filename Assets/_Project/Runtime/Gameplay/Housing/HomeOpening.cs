using System;

namespace LifeSim.Gameplay.Housing
{
	public enum HomeOpeningKind
	{
		Door,
		Window,
		Gate
	}

	public readonly struct HomeOpening : IEquatable<HomeOpening>
	{
		public const int EdgeCount = 2;

		public HomeOpening(HomeEdge start, HomeOpeningKind kind)
		{
			Start = start;
			Kind = kind;
		}

		public HomeEdge Start { get; }

		public HomeOpeningKind Kind { get; }

		public bool Equals(HomeOpening other)
		{
			return Start.Equals(other.Start) && Kind == other.Kind;
		}

		public override bool Equals(object obj)
		{
			return obj is HomeOpening other && Equals(other);
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(Start, Kind);
		}
	}
}
