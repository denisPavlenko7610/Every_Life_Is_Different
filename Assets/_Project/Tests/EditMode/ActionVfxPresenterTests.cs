using LifeSim.Gameplay.Actions;
using LifeSim.Presentation.Vfx;
using NUnit.Framework;

namespace LifeSim.EditModeTests
{
	public sealed class ActionVfxPresenterTests
	{
		[TestCase(FoodActionHandler.CookActionId, ActionVfxCue.Steam)]
		[TestCase(FoodActionHandler.PrepareFoodActionId, ActionVfxCue.Steam)]
		[TestCase("shower", ActionVfxCue.Steam | ActionVfxCue.Water)]
		[TestCase("wash_hands", ActionVfxCue.Water)]
		[TestCase("wash_dishes", ActionVfxCue.Water)]
		[TestCase("clean", ActionVfxCue.Dust)]
		[TestCase("clean_bathroom", ActionVfxCue.Dust)]
		[TestCase("clean_fridge", ActionVfxCue.Dust)]
		[TestCase(FoodActionHandler.EatActionId, ActionVfxCue.None)]
		[TestCase("unknown", ActionVfxCue.None)]
		[TestCase(null, ActionVfxCue.None)]
		public void CuesForAction_MapsOnlyKnownPresentationEffects(string actionId, ActionVfxCue expected)
		{
			Assert.AreEqual(expected, ActionVfxPresenter.CuesForAction(actionId));
		}
	}
}