using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Needs;

namespace LifeSim.Gameplay.Actions.Effects
{
	public enum ActionEffectRunState
	{
		Pending,
		Running,
		Committed,
		Cancelled
	}

	public sealed class ActionEffectRun
	{
		private readonly IReadOnlyList<ActionEffect> _effects;
		private readonly NeedsState _needs;
		private readonly ActionEffectLedger _ledger;
		private readonly long[] _deliveredUnits;

		private int _performedTicks;
		private int _comfortApplied;

		public ActionEffectRun(string runId, IReadOnlyList<ActionEffect> effects, int durationTicks, NeedsState needs, ActionEffectLedger ledger)
		{
			if (string.IsNullOrWhiteSpace(runId))
			{
				throw new ArgumentException("Run id must not be empty.", nameof(runId));
			}

			if (durationTicks <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(durationTicks), "Duration must be positive.");
			}

			_effects = effects ?? throw new ArgumentNullException(nameof(effects));
			_needs = needs ?? throw new ArgumentNullException(nameof(needs));
			_ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));

			if (ledger.IsCommitted(runId))
			{
				throw new InvalidOperationException("Run '" + runId + "' has already been committed.");
			}

			RunId = runId;
			DurationTicks = durationTicks;
			State = ActionEffectRunState.Pending;
			_deliveredUnits = new long[effects.Count];
		}

		public string RunId { get; }

		public int DurationTicks { get; }

		public ActionEffectRunState State { get; private set; }

		public int PerformedTicks => _performedTicks;

		public bool IsFinished => State == ActionEffectRunState.Committed || State == ActionEffectRunState.Cancelled;

		public void Start()
		{
			if (State != ActionEffectRunState.Pending)
			{
				return;
			}

			State = ActionEffectRunState.Running;

			foreach (ActionEffect effect in _effects)
			{
				if (effect.Kind == ActionEffectKind.Comfort)
				{
					_comfortApplied += _needs.ChangeComfort((int)effect.Amount);
				}
			}
		}

		public void AdvanceTo(int performedTicks)
		{
			if (State != ActionEffectRunState.Running)
			{
				return;
			}

			int target = Math.Max(_performedTicks, Math.Min(DurationTicks, performedTicks));
			_performedTicks = target;

			for (int index = 0; index < _effects.Count; index++)
			{
				ActionEffect effect = _effects[index];

				if (effect.Kind != ActionEffectKind.Need)
				{
					continue;
				}

				long deliveredNow = (long)decimal.Round(effect.Amount * NeedsRules.UnitsPerPoint * target / DurationTicks, MidpointRounding.AwayFromZero);
				_needs.ChangeUnits(effect.Need, deliveredNow - _deliveredUnits[index]);
				_deliveredUnits[index] = deliveredNow;
			}
		}

		public bool Complete()
		{
			if (State != ActionEffectRunState.Running)
			{
				return false;
			}

			if (!_ledger.TryCommit(RunId))
			{
				return false;
			}

			AdvanceTo(DurationTicks);
			ReleaseComfort();
			State = ActionEffectRunState.Committed;

			return true;
		}

		public void Cancel()
		{
			if (IsFinished)
			{
				return;
			}

			ReleaseComfort();
			State = ActionEffectRunState.Cancelled;
		}

		private void ReleaseComfort()
		{
			if (_comfortApplied != 0)
			{
				_needs.ChangeComfort(-_comfortApplied);
				_comfortApplied = 0;
			}
		}
	}
}
