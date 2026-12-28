namespace LifeSim.Gameplay.Actions
{
	internal sealed class SocialActionPlan
	{
		public SocialActionPlan(ActionCommand command, bool accepted)
		{
			Command = command;
			Accepted = accepted;
		}

		public ActionCommand Command { get; }

		public bool Accepted { get; }
	}
}
