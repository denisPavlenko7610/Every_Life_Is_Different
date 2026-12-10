using System;
using LifeSim.Gameplay.Content;

namespace LifeSim.Gameplay.Actions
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
		Unreachable,
		UnknownActor,
		UnknownAction,
		Unavailable,
		UnknownTarget,
		UnknownSlot
	}

	public sealed class ActionExecution
	{
		private readonly SlotReservations _reservations;
		private int _stageTicks;
		private int _performedTicks;

		private ActionExecution(string executionId, ActionCommand command, ActionDefinition definition, int approachTimeoutTicks, SlotReservations reservations)
		{
			ExecutionId = executionId;
			Command = command;
			Definition = definition;
			ApproachTimeoutTicks = approachTimeoutTicks;
			_reservations = reservations;
			Stage = ActionStage.Approach;
			Outcome = ActionOutcome.None;
			Failure = ActionFailure.None;
		}

		public string ExecutionId { get; }

		public ActionCommand Command { get; }

		public ActionDefinition Definition { get; }

		public int DurationTicks => Definition.Minutes;

		public int ApproachTimeoutTicks { get; }

		public ActionStage Stage { get; private set; }

		public ActionOutcome Outcome { get; private set; }

		public ActionFailure Failure { get; private set; }

		public int PerformedTicks => _performedTicks;

		public int StageTicks => _stageTicks;

		public float PerformProgress => Stage == ActionStage.Perform ? Math.Min(1f, (float)_stageTicks / DurationTicks) : Outcome == ActionOutcome.Completed ? 1f : 0f;

		public static bool TryStart(string executionId, ActionCommand command, ActionDefinition definition, int approachTimeoutTicks, SlotReservations reservations, out ActionExecution execution, out ActionFailure failure)
		{
			if (string.IsNullOrWhiteSpace(executionId))
			{
				throw new ArgumentException("Execution id must not be empty.", nameof(executionId));
			}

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

			if (definition.Minutes <= 0)
			{
				throw new ArgumentException("Action '" + definition.Id + "' must last at least one minute.", nameof(definition));
			}

			if (approachTimeoutTicks <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(approachTimeoutTicks), "Approach timeout must be positive.");
			}

			if (!reservations.TryReserve(command.SlotId, executionId))
			{
				execution = null;
				failure = ActionFailure.SlotOccupied;

				return false;
			}

			execution = new ActionExecution(executionId, command, definition, approachTimeoutTicks, reservations);
			failure = ActionFailure.None;

			return true;
		}

		public ActionExecutionSnapshot CaptureSnapshot()
		{
			return new ActionExecutionSnapshot
			{
				ExecutionId = ExecutionId,
				ActorId = Command.ActorId,
				TargetId = Command.TargetId,
				SlotId = Command.SlotId,
				ActionId = Command.ActionId,
				ApproachTimeoutTicks = ApproachTimeoutTicks,
				Stage = Stage,
				StageTicks = _stageTicks,
				PerformedTicks = _performedTicks
			};
		}

		public static bool TryRestoreSnapshot(ActionExecutionSnapshot snapshot, ActionDefinition definition, SlotReservations reservations, out ActionExecution execution)
		{
			execution = null;

			if (snapshot == null || definition == null || reservations == null
				|| string.IsNullOrWhiteSpace(snapshot.ExecutionId)
				|| snapshot.ActionId != definition.Id
				|| snapshot.ApproachTimeoutTicks <= 0
				|| snapshot.StageTicks < 0
				|| !Enum.IsDefined(typeof(ActionStage), snapshot.Stage)
				|| snapshot.Stage == ActionStage.Finished)
			{
				return false;
			}

			ActionCommand command;

			try
			{
				command = new ActionCommand(snapshot.ActorId, snapshot.TargetId, snapshot.SlotId, snapshot.ActionId);
			}
			catch (ArgumentException)
			{
				return false;
			}

			if (snapshot.Stage == ActionStage.Approach && (snapshot.StageTicks > snapshot.ApproachTimeoutTicks || snapshot.PerformedTicks != 0)
				|| snapshot.Stage == ActionStage.Perform && (snapshot.StageTicks >= definition.Minutes || snapshot.PerformedTicks != snapshot.StageTicks))
			{
				return false;
			}

			if (!reservations.TryReserve(command.SlotId, snapshot.ExecutionId))
			{
				return false;
			}

			execution = new ActionExecution(snapshot.ExecutionId, command, definition, snapshot.ApproachTimeoutTicks, reservations)
			{
				Stage = snapshot.Stage,
				_stageTicks = snapshot.StageTicks,
				_performedTicks = snapshot.PerformedTicks
			};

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

		public bool NotifyUnreachable()
		{
			if (Stage != ActionStage.Approach)
			{
				return false;
			}

			Finish(ActionOutcome.Failed, ActionFailure.Unreachable);

			return true;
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
				_performedTicks = Math.Min(_stageTicks, DurationTicks);
			}

			if (Stage == ActionStage.Approach && _stageTicks > ApproachTimeoutTicks)
			{
				Finish(ActionOutcome.Failed, ActionFailure.ApproachTimeout);
			}
			else if (Stage == ActionStage.Perform && _stageTicks >= DurationTicks)
			{
				Finish(ActionOutcome.Completed, ActionFailure.None);
			}
		}

		public bool Cancel()
		{
			if (Stage == ActionStage.Finished)
			{
				return false;
			}

			Finish(ActionOutcome.Cancelled, ActionFailure.None);

			return true;
		}

		private void Finish(ActionOutcome outcome, ActionFailure failure)
		{
			Stage = ActionStage.Finished;
			Outcome = outcome;
			Failure = failure;
			_reservations.Release(Command.SlotId, ExecutionId);
		}
	}

	[Serializable]
	public sealed class ActionExecutionSnapshot
	{
		public string ExecutionId;
		public string ActorId;
		public string TargetId;
		public string SlotId;
		public string ActionId;
		public int ApproachTimeoutTicks;
		public ActionStage Stage;
		public int StageTicks;
		public int PerformedTicks;
	}
}
