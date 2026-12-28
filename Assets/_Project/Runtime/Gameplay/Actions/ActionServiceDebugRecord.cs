#if UNITY_EDITOR
namespace LifeSim.Gameplay.Actions
{
	public sealed class ActionServiceDebugRecord
	{
		private ActionServiceDebugRecord(
			ActionCommand command,
			string executionId,
			ActionOutcome outcome,
			ActionFailure failure,
			int elapsedTicks,
			int travelTicks,
			int durationTicks)
		{
			Command = command;
			ExecutionId = executionId;
			Outcome = outcome;
			Failure = failure;
			ElapsedTicks = elapsedTicks;
			TravelTicks = travelTicks;
			DurationTicks = durationTicks;
		}

		public ActionCommand Command { get; }

		public string ExecutionId { get; }

		public ActionOutcome Outcome { get; }

		public ActionFailure Failure { get; }

		public int ElapsedTicks { get; }

		public int TravelTicks { get; }

		public int DurationTicks { get; }

		internal static ActionServiceDebugRecord FromSubmissionFailure(ActionCommand command, ActionFailure failure)
		{
			return new ActionServiceDebugRecord(command, string.Empty, ActionOutcome.Failed, failure, 0, 0, 0);
		}

		internal static ActionServiceDebugRecord FromExecution(ActionExecution execution)
		{
			int routeTicks = execution.Route == null ? 0 : execution.Route.DurationTicks;
			int elapsedTicks = execution.PerformedTicks > 0 || execution.Outcome == ActionOutcome.Completed
				? routeTicks + execution.PerformedTicks
				: execution.StageTicks;

			return new ActionServiceDebugRecord(
				execution.Command,
					execution.ExecutionId,
				execution.Outcome,
				execution.Failure,
				elapsedTicks,
				routeTicks,
				execution.DurationTicks);
		}
	}
}
#endif
