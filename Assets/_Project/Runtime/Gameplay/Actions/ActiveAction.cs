using LifeSim.Gameplay.Actions.Effects;

namespace LifeSim.Gameplay.Actions
{
	internal sealed class ActiveAction
	{
		public ActiveAction(ActionExecution execution, ActionEffectRun run, FoodActionPlan foodPlan, SocialActionPlan socialPlan)
		{
			Execution = execution;
			Run = run;
			FoodPlan = foodPlan;
			SocialPlan = socialPlan;
		}

		public ActionExecution Execution { get; }

		public ActionEffectRun Run { get; }

		public FoodActionPlan FoodPlan { get; }

		public SocialActionPlan SocialPlan { get; set; }
	}
}
