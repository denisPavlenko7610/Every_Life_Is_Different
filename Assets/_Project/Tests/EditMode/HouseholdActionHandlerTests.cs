using System.Collections.Generic;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.World;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class HouseholdActionHandlerTests
	{
		private const string ActorId = "actor.a";
		private const string BedInstanceId = "bed.1";
		private const string BedDefinitionId = "bed_basic";
		private const string BedSlotId = "bed.slot";
		private const string NapActionId = "nap";

		private static ActionDefinition CreateNapAction(string effectHint)
		{
			return new ActionDefinition(
				NapActionId,
				1,
				effectHint,
				string.Empty,
				string.Empty,
				string.Empty,
				"bed",
				string.Empty,
				EditionAvailability.AllEditions,
				ContentStatus.Implemented);
		}

		private static HouseholdActionHandler CreateHandler(string effectHint, out ActionDefinition napAction)
		{
			ItemDefinition bed = new ItemDefinition(
				BedDefinitionId,
				"furniture",
				0,
				1,
				0,
				1m,
				2m,
				"floor",
				new[] { NapActionId },
				EditionAvailability.AllEditions);
			napAction = CreateNapAction(effectHint);
			GameDataCatalog catalog = new GameDataCatalog(
				new[] { bed },
				new FoodDefinition[0],
				new RecipeDefinition[0],
				new[] { napAction },
				new ParameterDefinition[0]);
			WorldObjectRegistry objects = new WorldObjectRegistry(catalog);
			objects.Register(BedInstanceId, BedDefinitionId, new[] { BedSlotId });

			return new HouseholdActionHandler(catalog, objects);
		}

		[Test]
		public void ConstructorRejectsNullDependencies()
		{
			GameDataCatalog catalog = ActionTestWorld.Catalog();
			WorldObjectRegistry objects = new WorldObjectRegistry(catalog);

			Assert.Throws<System.ArgumentNullException>(() => new HouseholdActionHandler(null, objects));
			Assert.Throws<System.ArgumentNullException>(() => new HouseholdActionHandler(catalog, null));
		}

		[Test]
		public void HandlesRecognizedHouseholdActionsAndRejectsUnknownIds()
		{
			HouseholdActionHandler handler = CreateHandler("energy:+12", out ActionDefinition _);
			string[] handledActionIds = { "nap", "relax", "shower", "use_toilet", "wash_hands", "play_game", "watch_tv", "read", "swim" };

			foreach (string actionId in handledActionIds)
			{
				Assert.That(handler.Handles(actionId), Is.True);
			}

			Assert.That(handler.Handles(null), Is.False);
			Assert.That(handler.Handles("missing_action"), Is.False);
		}

		[Test]
		public void TryCreateEffectsReturnsSupportedEffectsAndRejectsInvalidInputs()
		{
			HouseholdActionHandler handler = CreateHandler("energy:+12", out ActionDefinition napAction);
			ActionCommand command = new ActionCommand(ActorId, BedInstanceId, BedSlotId, NapActionId);

			Assert.That(handler.TryCreateEffects(command, napAction, out IReadOnlyList<ActionEffect> effects), Is.True);
			Assert.That(effects.Count, Is.EqualTo(1));
			Assert.That((effects[0].Need, effects[0].Amount), Is.EqualTo((NeedKind.Energy, 12m)));

			Assert.That(handler.TryCreateEffects(new ActionCommand(ActorId, BedInstanceId, BedSlotId, "missing_action"), napAction, out effects), Is.False);
			Assert.That(effects, Is.Null);
			Assert.That(handler.TryCreateEffects(new ActionCommand(ActorId, "missing_bed", "missing.slot", NapActionId), napAction, out effects), Is.False);
			Assert.That(effects, Is.Null);

			HouseholdActionHandler invalidEffectHandler = CreateHandler("hunger:food_value", out ActionDefinition invalidEffectAction);
			Assert.That(invalidEffectHandler.TryCreateEffects(command, invalidEffectAction, out effects), Is.False);
			Assert.That(effects, Is.Null);
		}
	}
}