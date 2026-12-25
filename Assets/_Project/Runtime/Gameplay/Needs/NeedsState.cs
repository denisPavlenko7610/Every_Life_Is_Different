using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Needs
{
	public sealed class NeedsState
	{
		private readonly NeedsRules _rules;
		private readonly long[] _units = new long[NeedKinds.Count];

		private int _comfort;

		public NeedsState(NeedsRules rules)
		{
			_rules = rules ?? throw new ArgumentNullException(nameof(rules));

			long initial = ToUnits(rules.InitialPoints);

			for (int index = 0; index < _units.Length; index++)
			{
				_units[index] = initial;
			}
		}

		public int Comfort => _comfort;

		public NeedsStateSnapshot CaptureSnapshot()
		{
			return new NeedsStateSnapshot
			{
				Units = (long[])_units.Clone(),
				Comfort = _comfort
			};
		}

		public bool RestoreSnapshot(NeedsStateSnapshot snapshot)
		{
			if (snapshot == null)
			{
				return false;
			}

			long maximum = ToUnits(NeedsRules.MaximumPoints);

			if (snapshot.Units == null || snapshot.Units.Length != NeedKinds.Count || snapshot.Comfort < 0 || snapshot.Comfort > NeedsRules.MaximumComfort)
			{
				return false;
			}

			for (int index = 0; index < snapshot.Units.Length; index++)
			{
				if (snapshot.Units[index] < 0 || snapshot.Units[index] > maximum)
				{
					return false;
				}
			}

			Array.Copy(snapshot.Units, _units, _units.Length);
			_comfort = snapshot.Comfort;

			return true;
		}

		public bool IsExhausted => LevelOf(NeedKind.Energy) == NeedLevel.Critical;

		public bool IsStarving => LevelOf(NeedKind.Hunger) == NeedLevel.Critical;

		public bool AllowsHeavyActions => !IsExhausted && !IsStarving;

		public decimal PointsOf(NeedKind need)
		{
			return (decimal)_units[NeedKinds.Index(need)] / NeedsRules.UnitsPerPoint;
		}

		public NeedLevel LevelOf(NeedKind need)
		{
			decimal points = PointsOf(need);

			if (points <= _rules.CriticalThreshold)
			{
				return NeedLevel.Critical;
			}

			return points <= _rules.WarningThreshold ? NeedLevel.Warning : NeedLevel.Normal;
		}

		public IReadOnlyList<NeedSuggestion> Suggestions()
		{
			List<NeedSuggestion> suggestions = new List<NeedSuggestion>();

			if (IsExhausted)
			{
				suggestions.Add(NeedSuggestion.Sleep);
			}

			if (IsStarving)
			{
				suggestions.Add(NeedSuggestion.CheapFood);
			}

			return suggestions.AsReadOnly();
		}

		public void SetPoints(NeedKind need, decimal points)
		{
			if (points < NeedsRules.MinimumPoints || points > NeedsRules.MaximumPoints)
			{
				throw new ArgumentOutOfRangeException(nameof(points), "Points must be within 0..100.");
			}

			_units[NeedKinds.Index(need)] = ToUnits(points);
		}

		public void Change(NeedKind need, decimal deltaPoints)
		{
			int index = NeedKinds.Index(need);
			long maximum = ToUnits(NeedsRules.MaximumPoints);
			long changed = _units[index] + ToUnits(deltaPoints);

			_units[index] = Math.Max(0L, Math.Min(maximum, changed));
		}

		public void ChangeUnits(NeedKind need, long deltaUnits)
		{
			int index = NeedKinds.Index(need);
			long maximum = ToUnits(NeedsRules.MaximumPoints);

			_units[index] = Math.Max(0L, Math.Min(maximum, _units[index] + deltaUnits));
		}

		public void SetComfort(int comfort)
		{
			_comfort = Math.Max(0, Math.Min(NeedsRules.MaximumComfort, comfort));
		}

		public int ChangeComfort(int delta)
		{
			int before = _comfort;
			SetComfort(before + delta);

			return _comfort - before;
		}

		public void Advance(int ticks, bool isAsleep)
		{
			if (ticks < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(ticks), "Ticks must not be negative.");
			}

			if (ticks == 0 || isAsleep)
			{
				return;
			}

			for (int index = 0; index < _units.Length; index++)
			{
				long decay = _rules.DecayUnitsPerTick((NeedKind)index) * ticks;
				_units[index] = Math.Max(0L, _units[index] - decay);
			}
		}

		private static long ToUnits(decimal points)
		{
			return (long)decimal.Round(points * NeedsRules.UnitsPerPoint, MidpointRounding.AwayFromZero);
		}
	}

	[Serializable]
	public sealed class NeedsStateSnapshot
	{
		public long[] Units;
		public int Comfort;
	}
}
