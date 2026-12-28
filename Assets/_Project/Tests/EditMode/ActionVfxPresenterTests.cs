using LifeSim.Gameplay.Actions;
using LifeSim.Presentation.Vfx;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class ActionVfxPresenterTests
	{
		[TestCase(FoodActionHandler.CookActionId, ActionVfxCue.Steam | ActionVfxCue.Smoke)]
		[TestCase(FoodActionHandler.PrepareFoodActionId, ActionVfxCue.None)]
		[TestCase("shower", ActionVfxCue.Shower)]
		[TestCase("swim", ActionVfxCue.Swim)]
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

		[TestCase(ActionVfxCue.Steam)]
		[TestCase(ActionVfxCue.Water)]
		[TestCase(ActionVfxCue.Dust)]
		[TestCase(ActionVfxCue.Smoke)]
		[TestCase(ActionVfxCue.Shower)]
		[TestCase(ActionVfxCue.Swim)]
		public void EveryCue_HasATransparentTexturedPrefab(ActionVfxCue cue)
		{
			ParticleSystem prefab = Effects().PrefabOf(cue);

			foreach (ParticleSystemRenderer renderer in prefab.GetComponentsInChildren<ParticleSystemRenderer>(true))
			{
				Assert.IsNotNull(renderer.sharedMaterial.GetTexture("_BaseMap"), renderer.name);
				Assert.IsTrue(renderer.sharedMaterial.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"), renderer.name);
			}
		}

		[Test]
		public void TapWater_RunsFromTheTapOfEachSink()
		{
			ActionVfxAsset effects = Effects();

			Assert.AreNotEqual(effects.OffsetOf(ActionVfxCue.Water, "sink_bath"), effects.OffsetOf(ActionVfxCue.Water, "sink_kitchen"));
			Assert.AreEqual(effects.OffsetOf(ActionVfxCue.Steam, null), effects.OffsetOf(ActionVfxCue.Steam, "counter_basic"));
		}

		private static ActionVfxAsset Effects()
		{
			return AssetDatabase.LoadAssetAtPath<ActionVfxAsset>("Assets/_Project/Content/Vfx/ActionEffects.asset");
		}
	}
}