using System;
using LifeSim.Gameplay.Actions.Effects;

namespace LifeSim.Gameplay.Actions
{
	[Serializable]
	public sealed class ActiveActionSnapshot
	{
		public ActionExecutionSnapshot Execution;
		public ActionEffectRunSnapshot Run;
		public FoodActionPlanSnapshot FoodPlan;
	}
}
