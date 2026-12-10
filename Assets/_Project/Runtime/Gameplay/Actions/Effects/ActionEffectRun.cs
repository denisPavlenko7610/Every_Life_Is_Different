using System;
using System.Collections.Generic;
using System.Globalization;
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

		public ActionEffectRunSnapshot CaptureSnapshot()
		{
			ActionEffectSnapshot[] effects = new ActionEffectSnapshot[_effects.Count];

			for (int index = 0; index < _effects.Count; index++)
			{
				effects[index] = new ActionEffectSnapshot
				{
					Kind = _effects[index].Kind,
					Need = _effects[index].Need,
					Amount = _effects[index].Amount.ToString(CultureInfo.InvariantCulture)
				};
			}

			return new ActionEffectRunSnapshot
			{
				RunId = RunId,
				DurationTicks = DurationTicks,
				State = State,
				PerformedTicks = _performedTicks,
				ComfortApplied = _comfortApplied,
				Effects = effects,
				DeliveredUnits = (long[])_deliveredUnits.Clone()
			};
		}

		public static bool TryRestoreSnapshot(ActionEffectRunSnapshot snapshot, NeedsState needs, ActionEffectLedger ledger, out ActionEffectRun run)
		{
			run = null;

			if (snapshot == null || snapshot.Effects == null || snapshot.DeliveredUnits == null
				|| snapshot.DurationTicks <= 0
				|| snapshot.Effects.Length != snapshot.DeliveredUnits.Length
				|| snapshot.PerformedTicks < 0 || snapshot.PerformedTicks > snapshot.DurationTicks
				|| snapshot.ComfortApplied < -NeedsRules.MaximumComfort || snapshot.ComfortApplied > NeedsRules.MaximumComfort
				|| (snapshot.State != ActionEffectRunState.Pending && snapshot.State != ActionEffectRunState.Running))
			{
				return false;
			}

			List<ActionEffect> effects = new List<ActionEffect>(snapshot.Effects.Length);

			foreach (ActionEffectSnapshot effect in snapshot.Effects)
			{
				if (effect == null || !Enum.IsDefined(typeof(ActionEffectKind), effect.Kind)
					|| !Enum.IsDefined(typeof(NeedKind), effect.Need)
					|| !decimal.TryParse(effect.Amount, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal amount))
				{
					return false;
				}

				effects.Add(new ActionEffect(effect.Kind, effect.Need, amount));
			}

			try
			{
				run = new ActionEffectRun(snapshot.RunId, effects, snapshot.DurationTicks, needs, ledger);
			}
			catch (ArgumentException)
			{
				return false;
			}
			catch (InvalidOperationException)
			{
				return false;
			}

			if (snapshot.State == ActionEffectRunState.Pending && (snapshot.PerformedTicks != 0 || snapshot.ComfortApplied != 0))
			{
				run = null;

				return false;
			}

			try
			{
				for (int index = 0; index < effects.Count; index++)
				{
					long expected = effects[index].Kind == ActionEffectKind.Need
						? (long)decimal.Round(effects[index].Amount * NeedsRules.UnitsPerPoint * snapshot.PerformedTicks / snapshot.DurationTicks, MidpointRounding.AwayFromZero)
						: 0L;

					if (snapshot.DeliveredUnits[index] != expected)
					{
						run = null;

						return false;
					}
				}
			}
			catch (OverflowException)
			{
				run = null;

				return false;
			}

			run.State = snapshot.State;
			run._performedTicks = snapshot.PerformedTicks;
			run._comfortApplied = snapshot.ComfortApplied;
			Array.Copy(snapshot.DeliveredUnits, run._deliveredUnits, run._deliveredUnits.Length);

			return true;
		}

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

	[Serializable]
	public sealed class ActionEffectRunSnapshot
	{
		public string RunId;
		public int DurationTicks;
		public ActionEffectRunState State;
		public int PerformedTicks;
		public int ComfortApplied;
		public ActionEffectSnapshot[] Effects;
		public long[] DeliveredUnits;
	}

	[Serializable]
	public sealed class ActionEffectSnapshot
	{
		public ActionEffectKind Kind;
		public NeedKind Need;
		public string Amount;
	}
}
