namespace LifeSim.Gameplay.Actions
{
	public readonly struct SubmitResult
	{
		public SubmitResult(ActionExecution execution, ActionFailure failure)
		{
			Execution = execution;
			Failure = failure;
		}

		public ActionExecution Execution { get; }

		public ActionFailure Failure { get; }

		public bool Started => Execution != null;
	}
}
