using System;

namespace LifeSim.Interaction.Domain
{
	public enum ActionStage
	{
		Approach,
		Perform,
		Finished
	}

	public enum ActionOutcome
	{
		None,
		Completed,
		Cancelled,
		Failed
	}

	public enum ActionFailure
	{
		None,
		SlotOccupied,
		ApproachTimeout,
		Unreachable
	}

	public sealed class ActionExecution
	{
		private readonly SlotReservations _reservations;
		private int _stageTicks;
		private int _performedTicks;

		private ActionExecution(ActionCommand command, ActionDefinition definition, SlotReservations reservations)
		{
			Command = command;
			Definition = definition;
			_reservations = reservations;
			Stage = ActionStage.Approach;
			Outcome = ActionOutcome.None;
			Failure = ActionFailure.None;
		}

		public ActionCommand Command { get; }

		public ActionDefinition Definition { get; }

		public ActionStage Stage { get; private set; }

		public ActionOutcome Outcome { get; private set; }

		public ActionFailure Failure { get; private set; }

		public int PerformedTicks => _performedTicks;

		public float PerformProgress => Stage == ActionStage.Perform ? Math.Min(1f, (float)_stageTicks / Definition.DurationTicks) : Outcome == ActionOutcome.Completed ? 1f : 0f;

		public static bool TryStart(ActionCommand command, ActionDefinition definition, SlotReservations reservations, out ActionExecution execution, out ActionFailure failure)
		{
			if (definition == null)
			{
				throw new ArgumentNullException(nameof(definition));
			}

			if (reservations == null)
			{
				throw new ArgumentNullException(nameof(reservations));
			}

			if (definition.Id != command.ActionId)
			{
				throw new ArgumentException("Command action id does not match the definition.", nameof(definition));
			}

			if (!reservations.TryReserve(command.SlotId, command.ActorId))
			{
				execution = null;
				failure = ActionFailure.SlotOccupied;

				return false;
			}

			execution = new ActionExecution(command, definition, reservations);
			failure = ActionFailure.None;

			return true;
		}

		public bool NotifyArrived()
		{
			if (Stage != ActionStage.Approach)
			{
				return false;
			}

			Stage = ActionStage.Perform;
			_stageTicks = 0;
			_performedTicks = 0;

			return true;
		}

		public void NotifyUnreachable()
		{
			if (Stage == ActionStage.Approach)
			{
				Finish(ActionOutcome.Failed, ActionFailure.Unreachable);
			}
		}

		public void Advance(int ticks)
		{
			if (ticks < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(ticks), "Ticks must not be negative.");
			}

			if (Stage == ActionStage.Finished || ticks == 0)
			{
				return;
			}

			_stageTicks += ticks;

			if (Stage == ActionStage.Perform)
			{
				_performedTicks = Math.Min(_stageTicks, Definition.DurationTicks);
			}

			if (Stage == ActionStage.Approach && _stageTicks > Definition.ApproachTimeoutTicks)
			{
				Finish(ActionOutcome.Failed, ActionFailure.ApproachTimeout);
			}
			else if (Stage == ActionStage.Perform && _stageTicks >= Definition.DurationTicks)
			{
				Finish(ActionOutcome.Completed, ActionFailure.None);
			}
		}

		public void Cancel()
		{
			if (Stage != ActionStage.Finished)
			{
				Finish(ActionOutcome.Cancelled, ActionFailure.None);
			}
		}

		private void Finish(ActionOutcome outcome, ActionFailure failure)
		{
			Stage = ActionStage.Finished;
			Outcome = outcome;
			Failure = failure;
			_reservations.Release(Command.SlotId, Command.ActorId);
		}
	}
}
