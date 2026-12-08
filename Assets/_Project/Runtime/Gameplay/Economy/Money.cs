using System;

namespace LifeSim.Gameplay.Economy
{
	public readonly struct Money : IEquatable<Money>, IComparable<Money>
	{
		public const int MinorUnitsPerUnit = 100;
		public const long MaxMinorUnits = 1_000_000_000_000L;

		private readonly long _minorUnits;

		private Money(long minorUnits)
		{
			if (minorUnits > MaxMinorUnits || minorUnits < -MaxMinorUnits)
			{
				throw new OverflowException("Money is outside the supported range.");
			}

			_minorUnits = minorUnits;
		}

		public static Money Zero => new Money(0);

		public long MinorUnits => _minorUnits;

		public bool IsZero => _minorUnits == 0;

		public bool IsNegative => _minorUnits < 0;

		public bool IsPositive => _minorUnits > 0;

		public static Money FromMinorUnits(long minorUnits)
		{
			return new Money(minorUnits);
		}

		public static Money FromUnits(decimal units)
		{
			return new Money(RoundToMinorUnits(units * MinorUnitsPerUnit));
		}

		public Money Scale(decimal factor)
		{
			return new Money(RoundToMinorUnits(_minorUnits * factor));
		}

		public static Money operator +(Money left, Money right)
		{
			return new Money(checked(left._minorUnits + right._minorUnits));
		}

		public static Money operator -(Money left, Money right)
		{
			return new Money(checked(left._minorUnits - right._minorUnits));
		}

		public static Money operator -(Money value)
		{
			return new Money(-value._minorUnits);
		}

		public static bool operator ==(Money left, Money right)
		{
			return left._minorUnits == right._minorUnits;
		}

		public static bool operator !=(Money left, Money right)
		{
			return left._minorUnits != right._minorUnits;
		}

		public static bool operator <(Money left, Money right)
		{
			return left._minorUnits < right._minorUnits;
		}

		public static bool operator >(Money left, Money right)
		{
			return left._minorUnits > right._minorUnits;
		}

		public static bool operator <=(Money left, Money right)
		{
			return left._minorUnits <= right._minorUnits;
		}

		public static bool operator >=(Money left, Money right)
		{
			return left._minorUnits >= right._minorUnits;
		}

		public bool Equals(Money other)
		{
			return _minorUnits == other._minorUnits;
		}

		public override bool Equals(object obj)
		{
			return obj is Money other && Equals(other);
		}

		public override int GetHashCode()
		{
			return _minorUnits.GetHashCode();
		}

		public int CompareTo(Money other)
		{
			return _minorUnits.CompareTo(other._minorUnits);
		}

		public override string ToString()
		{
			return _minorUnits.ToString(System.Globalization.CultureInfo.InvariantCulture);
		}

		private static long RoundToMinorUnits(decimal minorUnits)
		{
			decimal rounded = decimal.Round(minorUnits, 0, MidpointRounding.AwayFromZero);

			if (rounded > MaxMinorUnits || rounded < -MaxMinorUnits)
			{
				throw new OverflowException("Money is outside the supported range.");
			}

			return (long)rounded;
		}
	}
}
