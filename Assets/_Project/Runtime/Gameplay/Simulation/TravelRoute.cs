using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LifeSim.Gameplay.Simulation
{
	[Serializable]
	public readonly struct WorldPosition : IEquatable<WorldPosition>
	{
		public WorldPosition(float x, float y, float z)
		{
			if (float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(y) || float.IsInfinity(y)
				|| float.IsNaN(z) || float.IsInfinity(z))
			{
				throw new ArgumentOutOfRangeException(nameof(x), "Position coordinates must be finite.");
			}

			X = x;
			Y = y;
			Z = z;
		}

		public float X { get; }

		public float Y { get; }

		public float Z { get; }

		public float DistanceTo(WorldPosition other)
		{
			double x = (double)other.X - X;
			double y = (double)other.Y - Y;
			double z = (double)other.Z - Z;
			double distance = Math.Sqrt(x * x + y * y + z * z);

			if (distance > float.MaxValue)
			{
				throw new ArgumentOutOfRangeException(nameof(other), "Position distance exceeds the supported range.");
			}

			return (float)distance;
		}

		public bool Equals(WorldPosition other)
		{
			return X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z);
		}

		public override bool Equals(object obj)
		{
			return obj is WorldPosition other && Equals(other);
		}

		public override int GetHashCode()
		{
			unchecked
			{
				int hashCode = X.GetHashCode();
				hashCode = (hashCode * 397) ^ Y.GetHashCode();
				hashCode = (hashCode * 397) ^ Z.GetHashCode();

				return hashCode;
			}
		}

		public static WorldPosition Lerp(WorldPosition from, WorldPosition to, float amount)
		{
			float clampedAmount = Math.Max(0f, Math.Min(1f, amount));

			return new WorldPosition(
				from.X + (to.X - from.X) * clampedAmount,
				from.Y + (to.Y - from.Y) * clampedAmount,
				from.Z + (to.Z - from.Z) * clampedAmount);
		}
	}

	public sealed class TravelRoute
	{
		private readonly ReadOnlyCollection<WorldPosition> _points;
		private readonly double _distance;

		public TravelRoute(IEnumerable<WorldPosition> points, float speedUnitsPerTick)
		{
			if (points == null)
			{
				throw new ArgumentNullException(nameof(points));
			}

			if (speedUnitsPerTick <= 0f || float.IsNaN(speedUnitsPerTick) || float.IsInfinity(speedUnitsPerTick))
			{
				throw new ArgumentOutOfRangeException(nameof(speedUnitsPerTick), "Travel speed must be positive and finite.");
			}

			List<WorldPosition> copiedPoints = new List<WorldPosition>(points);

			if (copiedPoints.Count == 0)
			{
				throw new ArgumentException("A travel route must contain at least one point.", nameof(points));
			}

			for (int index = 1; index < copiedPoints.Count; index++)
			{
				double segmentDistance = copiedPoints[index - 1].DistanceTo(copiedPoints[index]);

				if (_distance + segmentDistance > float.MaxValue)
				{
					throw new ArgumentOutOfRangeException(nameof(points), "Travel route distance exceeds the supported range.");
				}

				_distance += segmentDistance;
			}

			double duration = _distance == 0d ? 0d : Math.Ceiling(_distance / speedUnitsPerTick);

			if (duration > int.MaxValue)
			{
				throw new ArgumentOutOfRangeException(nameof(points), "Travel route duration exceeds the supported range.");
			}

			_points = copiedPoints.AsReadOnly();
			SpeedUnitsPerTick = speedUnitsPerTick;
			DurationTicks = (int)duration;
		}

		public IReadOnlyList<WorldPosition> Points => _points;

		public float SpeedUnitsPerTick { get; }

		public float Distance => (float)_distance;

		public int DurationTicks { get; }

		public WorldPosition Origin => _points[0];

		public WorldPosition Destination => _points[_points.Count - 1];

		public WorldPosition PositionAtTick(int tick)
		{
			if (tick < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(tick), "Travel tick must not be negative.");
			}

			if (tick == 0 || _distance == 0d)
			{
				return Origin;
			}

			if (tick >= DurationTicks)
			{
				return Destination;
			}

			double remainingDistance = Math.Min(_distance, (double)SpeedUnitsPerTick * tick);

			for (int index = 1; index < _points.Count; index++)
			{
				WorldPosition from = _points[index - 1];
				WorldPosition to = _points[index];
				double segmentDistance = from.DistanceTo(to);

				if (remainingDistance <= segmentDistance)
				{
					float amount = segmentDistance == 0d ? 0f : (float)(remainingDistance / segmentDistance);

					return WorldPosition.Lerp(from, to, amount);
				}

				remainingDistance -= segmentDistance;
			}

			return Destination;
		}

		public TravelRoute StopShort(float distance)
		{
			if (distance < 0f || float.IsNaN(distance) || float.IsInfinity(distance))
			{
				throw new ArgumentOutOfRangeException(nameof(distance), "Stopping distance must be finite and not negative.");
			}

			double remainingDistance = _distance - distance;
			List<WorldPosition> points = new List<WorldPosition> { Origin };

			for (int index = 1; index < _points.Count && remainingDistance > 0d; index++)
			{
				WorldPosition from = _points[index - 1];
				WorldPosition to = _points[index];
				double segmentDistance = from.DistanceTo(to);
				points.Add(remainingDistance >= segmentDistance ? to : WorldPosition.Lerp(from, to, (float)(remainingDistance / segmentDistance)));
				remainingDistance -= segmentDistance;
			}

			return new TravelRoute(points, SpeedUnitsPerTick);
		}

		public TravelRouteSnapshot CaptureSnapshot()
		{
			WorldPositionSnapshot[] points = new WorldPositionSnapshot[_points.Count];

			for (int index = 0; index < _points.Count; index++)
			{
				WorldPosition point = _points[index];
				points[index] = new WorldPositionSnapshot { X = point.X, Y = point.Y, Z = point.Z };
			}

			return new TravelRouteSnapshot { Points = points, SpeedUnitsPerTick = SpeedUnitsPerTick };
		}

		public static bool TryRestoreSnapshot(TravelRouteSnapshot snapshot, out TravelRoute route)
		{
			route = null;

			if (snapshot == null || snapshot.Points == null || snapshot.Points.Length == 0)
			{
				return false;
			}

			List<WorldPosition> points = new List<WorldPosition>(snapshot.Points.Length);

			try
			{
				foreach (WorldPositionSnapshot point in snapshot.Points)
				{
					if (point == null)
					{
						return false;
					}

					points.Add(new WorldPosition(point.X, point.Y, point.Z));
				}

				route = new TravelRoute(points, snapshot.SpeedUnitsPerTick);

				return true;
			}
			catch (ArgumentException)
			{
				return false;
			}
		}
	}

	public interface ITravelRouteProvider
	{
		bool TryCreateRoute(string actorId, WorldPosition origin, WorldPosition destination, out TravelRoute route);
	}

	[Serializable]
	public sealed class TravelRouteSnapshot
	{
		public WorldPositionSnapshot[] Points;
		public float SpeedUnitsPerTick;
	}

	[Serializable]
	public sealed class WorldPositionSnapshot
	{
		public float X;
		public float Y;
		public float Z;
	}
}