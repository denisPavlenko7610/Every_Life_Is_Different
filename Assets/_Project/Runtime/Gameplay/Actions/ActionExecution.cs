using System;
using LifeSim.Gameplay.Housing;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation;

namespace LifeSim.Gameplay.Actions
{
	public enum ActionStage
	{
		Approach = 0,
		Perform = 1,
		Finished = 2,
		Commit = 3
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
		UnknownSlot,
		TooTired,
		TooHungry
	}

	public sealed class ActionExecution
	{
		private readonly SlotReservations _reservations;
		private readonly int _durationTicks;
		private readonly TravelRoute _travelRoute;
		private int _stageTicks;
		private int _performedTicks;

		private ActionExecution(
			string executionId,
			ActionCommand command,
			ActionDefinition definition,
			int durationTicks,
			int approachTimeoutTicks,
			TravelRoute travelRoute,
			SlotReservations reservations)
		{
			ExecutionId = executionId;
			Command = command;
			Definition = definition;
			_durationTicks = durationTicks;
			ApproachTimeoutTicks = approachTimeoutTicks;
			_travelRoute = travelRoute;
			_reservations = reservations;
			Stage = ActionStage.Approach;
			Outcome = ActionOutcome.None;
			Failure = ActionFailure.None;
		}

		public string ExecutionId { get; }

		public ActionCommand Command { get; }

		public ActionDefinition Definition { get; }

		public int DurationTicks => _durationTicks;

		public int ApproachTimeoutTicks { get; }

		public TravelRoute Route => _travelRoute;

		public ActionStage Stage { get; private set; }

		public ActionOutcome Outcome { get; private set; }

		public ActionFailure Failure { get; private set; }

		public int PerformedTicks => _performedTicks;

		public int StageTicks => _stageTicks;

		public float PerformProgress => Stage == ActionStage.Perform || Stage == ActionStage.Commit ? Math.Min(1f, (float)_stageTicks / DurationTicks) : Outcome == ActionOutcome.Completed ? 1f : 0f;

		public static bool TryStart(string executionId, ActionCommand command, ActionDefinition definition, int approachTimeoutTicks, SlotReservations reservations, out ActionExecution execution, out ActionFailure failure)
		{
			int durationTicks = definition == null ? 0 : definition.Minutes;

			return TryStart(executionId, command, definition, durationTicks, approachTimeoutTicks, reservations, out execution, out failure);
		}

		public static bool TryStart(
			string executionId,
			ActionCommand command,
			ActionDefinition definition,
			int durationTicks,
			int approachTimeoutTicks,
			SlotReservations reservations,
			out ActionExecution execution,
			out ActionFailure failure)
		{
			return TryStart(executionId, command, definition, durationTicks, approachTimeoutTicks, reservations, null, out execution, out failure);
		}

		public static bool TryStart(
			string executionId,
			ActionCommand command,
			ActionDefinition definition,
			int durationTicks,
			int approachTimeoutTicks,
			SlotReservations reservations,
			TravelRoute travelRoute,
			out ActionExecution execution,
			out ActionFailure failure)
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

			if (durationTicks <= 0)
			{
				throw new ArgumentException("Action duration must be positive.", nameof(durationTicks));
			}

			if (approachTimeoutTicks <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(approachTimeoutTicks), "Approach timeout must be positive.");
			}

			if (!reservations.TryReserve(command.Reservations, executionId))
			{
				execution = null;
				failure = ActionFailure.SlotOccupied;

				return false;
			}

			execution = new ActionExecution(executionId, command, definition, durationTicks, approachTimeoutTicks, travelRoute, reservations);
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
				Reservations = CaptureReservations(Command),
				ActionId = Command.ActionId,
				PurchaseRequest = Command.PurchaseRequest?.CaptureSnapshot(),
				SocialRequest = Command.SocialRequest?.CaptureSnapshot(),
				RecipeId = Command.RecipeId,
				Light = Command.Light,
				DurationTicks = DurationTicks,
				ApproachTimeoutTicks = ApproachTimeoutTicks,
				HasTravelRoute = _travelRoute != null,
				TravelRoute = _travelRoute == null ? null : _travelRoute.CaptureSnapshot(),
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
				|| snapshot.DurationTicks < 0
				|| snapshot.ApproachTimeoutTicks <= 0
				|| snapshot.StageTicks < 0
				|| !Enum.IsDefined(typeof(ActionStage), snapshot.Stage)
				|| snapshot.Stage == ActionStage.Finished)
			{
				return false;
			}

			if (!TryCreateCommand(snapshot, out ActionCommand command))
			{
				return false;
			}

			int durationTicks = snapshot.DurationTicks == 0 ? definition.Minutes : snapshot.DurationTicks;

			if (durationTicks <= 0)
			{
				return false;
			}

			TravelRoute travelRoute = null;

			if (snapshot.HasTravelRoute)
			{
				if (snapshot.TravelRoute == null
					|| !LifeSim.Gameplay.Simulation.TravelRoute.TryRestoreSnapshot(snapshot.TravelRoute, out travelRoute))
				{
					return false;
				}
			}
			else if (!IsEmptyTravelRouteSnapshot(snapshot.TravelRoute))
			{
				return false;
			}

			if (snapshot.Stage == ActionStage.Approach && (snapshot.StageTicks > snapshot.ApproachTimeoutTicks || snapshot.PerformedTicks != 0
					|| travelRoute != null && snapshot.StageTicks >= travelRoute.DurationTicks)
				|| snapshot.Stage == ActionStage.Perform && (snapshot.StageTicks >= durationTicks || snapshot.PerformedTicks != snapshot.StageTicks)
				|| snapshot.Stage == ActionStage.Commit && (snapshot.StageTicks != durationTicks || snapshot.PerformedTicks != durationTicks)
				|| travelRoute != null && snapshot.ApproachTimeoutTicks <= travelRoute.DurationTicks)
			{
				return false;
			}

			if (!reservations.TryReserve(command.Reservations, snapshot.ExecutionId))
			{
				return false;
			}

			execution = new ActionExecution(snapshot.ExecutionId, command, definition, durationTicks, snapshot.ApproachTimeoutTicks, travelRoute, reservations)
			{
				Stage = snapshot.Stage,
				_stageTicks = snapshot.StageTicks,
				_performedTicks = snapshot.PerformedTicks
			};

			return true;
		}

		private static ActionReservationSnapshot[] CaptureReservations(ActionCommand command)
		{
			ActionReservationSnapshot[] reservations = new ActionReservationSnapshot[command.Reservations.Count];

			for (int index = 0; index < command.Reservations.Count; index++)
			{
				ActionReservation reservation = command.Reservations[index];
				reservations[index] = new ActionReservationSnapshot { TargetId = reservation.TargetId, SlotId = reservation.SlotId };
			}

			return reservations;
		}

		private static bool TryCreateCommand(ActionExecutionSnapshot snapshot, out ActionCommand command)
		{
			command = default;

			try
			{
				if (!FoodPurchaseRequest.TryRestoreSnapshot(snapshot.PurchaseRequest, out FoodPurchaseRequest purchaseRequest))
				{
					return false;
				}

				if (!SocialActionRequest.TryRestoreSnapshot(snapshot.SocialRequest, out SocialActionRequest socialRequest))
				{
					return false;
				}

				if (snapshot.Reservations == null)
				{
					command = new ActionCommand(snapshot.ActorId, new[] { new ActionReservation(snapshot.TargetId, snapshot.SlotId) }, snapshot.ActionId, purchaseRequest, socialRequest, snapshot.RecipeId, snapshot.Light);

					return true;
				}

				if (snapshot.Reservations.Length == 0)
				{
					return false;
				}

				ActionReservation[] reservations = new ActionReservation[snapshot.Reservations.Length];

				for (int index = 0; index < snapshot.Reservations.Length; index++)
				{
					ActionReservationSnapshot saved = snapshot.Reservations[index];

					if (saved == null)
					{
						return false;
					}

					reservations[index] = new ActionReservation(saved.TargetId, saved.SlotId);
				}

				command = new ActionCommand(snapshot.ActorId, reservations, snapshot.ActionId, purchaseRequest, socialRequest, snapshot.RecipeId, snapshot.Light);

				return command.TargetId == snapshot.TargetId && command.SlotId == snapshot.SlotId;
			}
			catch (ArgumentException)
			{
				command = default;

				return false;
			}
		}

		private static bool IsEmptyTravelRouteSnapshot(TravelRouteSnapshot snapshot)
		{
			return snapshot == null
				|| (snapshot.Points == null || snapshot.Points.Length == 0) && snapshot.SpeedUnitsPerTick == 0f;
		}

		public bool NotifyArrived()
		{
			if (Stage != ActionStage.Approach || _travelRoute != null && _stageTicks < _travelRoute.DurationTicks)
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

			return Fail(ActionFailure.Unreachable);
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

			if (Stage == ActionStage.Approach)
			{
				int maximumTicks = _travelRoute == null ? ApproachTimeoutTicks : _travelRoute.DurationTicks;
				_stageTicks = (int)Math.Min((long)_stageTicks + ticks, maximumTicks);

				if (_travelRoute == null && _stageTicks >= ApproachTimeoutTicks)
				{
					Finish(ActionOutcome.Failed, ActionFailure.ApproachTimeout, retainReservations: false);
				}

				return;
			}

			if (Stage != ActionStage.Perform)
			{
				return;
			}

			_stageTicks = (int)Math.Min((long)_stageTicks + ticks, DurationTicks);
			_performedTicks = _stageTicks;

			if (_stageTicks >= DurationTicks)
			{
				Stage = ActionStage.Commit;
			}
		}

		public bool Complete()
		{
			return Complete(retainReservations: false);
		}

		internal bool Complete(bool retainReservations)
		{
			if (Stage != ActionStage.Commit)
			{
				return false;
			}

			Finish(ActionOutcome.Completed, ActionFailure.None, retainReservations);

			return true;
		}

		internal bool CompleteEarly(bool retainReservations)
		{
			if (Stage != ActionStage.Perform)
			{
				return false;
			}

			Finish(ActionOutcome.Completed, ActionFailure.None, retainReservations);

			return true;
		}

		public bool Fail(ActionFailure failure)
		{
			return Fail(failure, retainReservations: false);
		}

		internal bool Fail(ActionFailure failure, bool retainReservations)
		{
			if (Stage == ActionStage.Finished)
			{
				return false;
			}

			if (failure == ActionFailure.None || !Enum.IsDefined(typeof(ActionFailure), failure))
			{
				throw new ArgumentOutOfRangeException(nameof(failure), "A terminal failure reason is required.");
			}

			Finish(ActionOutcome.Failed, failure, retainReservations);

			return true;
		}

		public bool Cancel()
		{
			return Cancel(retainReservations: false);
		}

		internal bool Cancel(bool retainReservations)
		{
			if (Stage == ActionStage.Finished)
			{
				return false;
			}

			Finish(ActionOutcome.Cancelled, ActionFailure.None, retainReservations);

			return true;
		}

		private void Finish(ActionOutcome outcome, ActionFailure failure, bool retainReservations)
		{
			Stage = ActionStage.Finished;
			Outcome = outcome;
			Failure = failure;

			if (!retainReservations)
			{
				_reservations.Release(Command.Reservations, ExecutionId);
			}
		}
	}

	[Serializable]
	public sealed class ActionExecutionSnapshot
	{
		public string ExecutionId;
		public string ActorId;
		public string TargetId;
		public string SlotId;
		public ActionReservationSnapshot[] Reservations;
		public string ActionId;
		public FoodPurchaseRequestSnapshot PurchaseRequest;
		public SocialActionRequestSnapshot SocialRequest;
		public string RecipeId;
		public HomeLightMode Light;
		public int DurationTicks;
		public int ApproachTimeoutTicks;
		public bool HasTravelRoute;
		public TravelRouteSnapshot TravelRoute;
		public ActionStage Stage;
		public int StageTicks;
		public int PerformedTicks;
	}
}
