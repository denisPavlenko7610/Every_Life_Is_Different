using System;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation.Clock;

namespace LifeSim.Gameplay.Needs
{
	public sealed class NeedsRules
	{
		public const string ParameterSystem = "needs";
		public const string WarningThresholdKey = "warning_threshold";
		public const string CriticalThresholdKey = "critical_threshold";
		public const string InitialValueKey = "initial_value";
		public const string DecaySuffix = "_decay";

		public const decimal MinimumPoints = 0m;
		public const decimal MaximumPoints = 100m;
		public const int MaximumComfort = 20;
		public const int UnitsPerPoint = GameCalendar.MinutesPerHour * 100;
		public const int DecayDecimalPlaces = 2;

		private readonly long[] _decayUnitsPerTick;

		public NeedsRules(decimal[] decayPerAwakeHour, decimal warningThreshold, decimal criticalThreshold, decimal initialPoints)
		{
			if (decayPerAwakeHour == null || decayPerAwakeHour.Length != NeedKinds.Count)
			{
				throw new ArgumentException("A decay rate is required for every need.", nameof(decayPerAwakeHour));
			}

			RequirePoints(warningThreshold, nameof(warningThreshold));
			RequirePoints(criticalThreshold, nameof(criticalThreshold));
			RequirePoints(initialPoints, nameof(initialPoints));

			if (criticalThreshold > warningThreshold)
			{
				throw new ArgumentException("The critical threshold must not exceed the warning threshold.");
			}

			_decayUnitsPerTick = new long[NeedKinds.Count];

			for (int index = 0; index < _decayUnitsPerTick.Length; index++)
			{
				_decayUnitsPerTick[index] = DecayUnits(decayPerAwakeHour[index], (NeedKind)index);
			}

			WarningThreshold = warningThreshold;
			CriticalThreshold = criticalThreshold;
			InitialPoints = initialPoints;
		}

		public decimal WarningThreshold { get; }

		public decimal CriticalThreshold { get; }

		public decimal InitialPoints { get; }

		public static NeedsRules FromCatalog(GameDataCatalog catalog)
		{
			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			decimal[] decay = new decimal[NeedKinds.Count];

			for (int index = 0; index < decay.Length; index++)
			{
				decay[index] = Require(catalog, NeedKinds.ParameterName((NeedKind)index) + DecaySuffix);
			}

			return new NeedsRules(
				decay,
				Require(catalog, WarningThresholdKey),
				Require(catalog, CriticalThresholdKey),
				Require(catalog, InitialValueKey));
		}

		public long DecayUnitsPerTick(NeedKind need)
		{
			return _decayUnitsPerTick[NeedKinds.Index(need)];
		}

		private static decimal Require(GameDataCatalog catalog, string key)
		{
			if (!catalog.TryGetParameter(ParameterSystem, key, out ParameterDefinition parameter))
			{
				throw new ArgumentException("Parameter '" + ParameterSystem + "/" + key + "' is missing from the catalog.");
			}

			return parameter.Value;
		}

		private static void RequirePoints(decimal value, string name)
		{
			if (value < MinimumPoints || value > MaximumPoints)
			{
				throw new ArgumentOutOfRangeException(name, "Points must be within 0..100.");
			}
		}

		private static long DecayUnits(decimal perHour, NeedKind need)
		{
			if (perHour < 0m || perHour > MaximumPoints)
			{
				throw new ArgumentOutOfRangeException(nameof(perHour), "Decay of " + need + " must be within 0..100 points per hour.");
			}

			decimal units = perHour * UnitsPerPoint / GameCalendar.MinutesPerHour;

			if (units != decimal.Truncate(units))
			{
				throw new ArgumentException("Decay of " + need + " must have at most " + DecayDecimalPlaces + " decimal places.");
			}

			return (long)units;
		}
	}
}
