using System;

namespace LifeSim.Gameplay.Housing
{
	public enum HomeLightMode
	{
		Auto,
		On,
		Off
	}

	public readonly struct HomeFurnishing : IEquatable<HomeFurnishing>
	{
		public const int UnitsPerMeter = 100;
		public const int TurnsPerCircle = 4;

		public HomeFurnishing(string id, string good, int x, int z, int turns, string support = null,
			HomeLightMode light = HomeLightMode.Auto)
		{
			if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(good))
			{
				throw new ArgumentException("A furnishing needs its own id and a good.", string.IsNullOrWhiteSpace(id) ? nameof(id) : nameof(good));
			}

			if (turns < 0 || turns >= TurnsPerCircle)
			{
				throw new ArgumentOutOfRangeException(nameof(turns), "Rotation must use quarter turns.");
			}

			Light = light;
			Id = id;
			Good = good;
			X = x;
			Z = z;
			Turns = turns;
			Support = string.IsNullOrEmpty(support) ? null : support;
		}

		public string Id { get; }

		public string Good { get; }

		public int X { get; }

		public int Z { get; }

		public int Turns { get; }

		public string Support { get; }

		public HomeLightMode Light { get; }

		public HomeFurnishing WithLight(HomeLightMode light)
		{
			return new HomeFurnishing(Id, Good, X, Z, Turns, Support, light);
		}

		public HomePoint Position => new HomePoint((float)X / UnitsPerMeter, (float)Z / UnitsPerMeter);

		public HomePoint PointAt(float localX, float localZ)
		{
			HomePoint turned = Turn(localX, localZ, Turns);
			HomePoint position = Position;

			return new HomePoint(position.X + turned.X, position.Z + turned.Z);
		}

		public HomeFurnishing CarriedBy(HomeFurnishing before, HomeFurnishing after)
		{
			int quarters = (after.Turns - before.Turns + TurnsPerCircle) % TurnsPerCircle;
			HomePoint offset = Turn(X - before.X, Z - before.Z, quarters);

			return new HomeFurnishing(Id, Good, after.X + (int)offset.X, after.Z + (int)offset.Z, (Turns + quarters) % TurnsPerCircle, Support, Light);
		}

		public static HomePoint Turn(float localX, float localZ, int turns)
		{
			switch (turns)
			{
				case 0:
					return new HomePoint(localX, localZ);
				case 1:
					return new HomePoint(localZ, -localX);
				case 2:
					return new HomePoint(-localX, -localZ);
				case 3:
					return new HomePoint(-localZ, localX);
				default:
					throw new ArgumentOutOfRangeException(nameof(turns), "Rotation must use quarter turns.");
			}
		}

		public bool HasSamePlacement(HomeFurnishing other)
		{
			return string.Equals(Id, other.Id, StringComparison.Ordinal) && string.Equals(Good, other.Good, StringComparison.Ordinal)
				&& X == other.X && Z == other.Z && Turns == other.Turns && string.Equals(Support, other.Support, StringComparison.Ordinal);
		}

		public bool Equals(HomeFurnishing other)
		{
			return HasSamePlacement(other) && Light == other.Light;
		}

		public override bool Equals(object obj)
		{
			return obj is HomeFurnishing other && Equals(other);
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(Id, Good, X, Z, Turns, Support, Light);
		}
	}
}
