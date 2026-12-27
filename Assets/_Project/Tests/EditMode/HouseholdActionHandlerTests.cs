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

		private static ActionDefinition CreateAction(string actionId, string effectHint)
		{
			return new ActionDefinition(
				actionId,
				1,
				effectHint,
				string.Empty,
				string.Empty,
				string.Empty,
				"object",
				string.Empty,
				EditionAvailability.AllEditions,
				ContentStatus.Implemented);
		}

		private static ItemDefinition CreateItem(string id, string category, params string[] actionIds)
		{
			return new ItemDefinition(id, category, 0, 1, 0, 1m, 1m, "floor", actionIds, EditionAvailability.AllEditions);
		}

		private static ActionCommand CreateCommand(string actionId, params string[] targetIds)
		{
			List<ActionReservation> reservations = new List<ActionReservation>();

			foreach (string targetId in targetIds)
			{
				reservations.Add(new ActionReservation(targetId, targetId + ".slot"));
			}

			return new ActionCommand(ActorId, reservations, actionId);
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

		[Test]
		public void TryCreateEffectsUsesItemActionsAndRequiresSeatForMultiObjectActions()
		{
			ActionDefinition napAction = CreateAction("nap", "energy:+12");
			ActionDefinition showerAction = CreateAction("shower", "energy:+12");
			ActionDefinition playGameAction = CreateAction("play_game", "energy:+12");
			ActionDefinition watchTvAction = CreateAction("watch_tv", "energy:+12");
			ActionDefinition readAction = CreateAction("read", "energy:+12");
			ItemDefinition[] items =
			{
				CreateItem("bed_comfort", "bed", "nap"),
				CreateItem("shower.second", "appliance", "shower"),
				CreateItem("bed.unsupported", "bed"),
				CreateItem("computer.second", "electronics", "play_game"),
				CreateItem("seat.second", "seat", "watch_tv", "read"),
				CreateItem("seat.third", "seat"),
				CreateItem("tv.second", "electronics", "watch_tv"),
				CreateItem("shelf.second", "storage", "read")
			};
			ActionDefinition[] actions = { napAction, showerAction, playGameAction, watchTvAction, readAction };
			GameDataCatalog catalog = new GameDataCatalog(
				items,
				new FoodDefinition[0],
				new RecipeDefinition[0],
				actions,
				new ParameterDefinition[0]);
			WorldObjectRegistry objects = new WorldObjectRegistry(catalog);

			foreach (ItemDefinition item in items)
			{
				objects.Register(item.Id, item.Id, new[] { item.Id + ".slot" });
			}

			HouseholdActionHandler handler = new HouseholdActionHandler(catalog, objects);
			IReadOnlyList<ActionEffect> effects;

			Assert.That(handler.TryCreateEffects(CreateCommand("nap", "bed_comfort"), napAction, out effects), Is.True);
			Assert.That(handler.TryCreateEffects(CreateCommand("shower", "shower.second"), showerAction, out effects), Is.True);
			Assert.That(handler.TryCreateEffects(CreateCommand("nap", "bed.unsupported"), napAction, out effects), Is.False);
			Assert.That(effects, Is.Null);

			Assert.That(handler.TryCreateEffects(CreateCommand("play_game", "computer.second", "seat.second"), playGameAction, out effects), Is.True);
			Assert.That(handler.TryCreateEffects(CreateCommand("play_game", "computer.second"), playGameAction, out effects), Is.False);
			Assert.That(handler.TryCreateEffects(CreateCommand("watch_tv", "tv.second", "seat.second"), watchTvAction, out effects), Is.True);
			Assert.That(handler.TryCreateEffects(CreateCommand("watch_tv", "seat.second", "tv.second"), watchTvAction, out effects), Is.True);
			Assert.That(handler.TryCreateEffects(CreateCommand("watch_tv", "seat.second"), watchTvAction, out effects), Is.False);
			Assert.That(handler.TryCreateEffects(CreateCommand("watch_tv", "seat.second", "seat.third"), watchTvAction, out effects), Is.False);
			Assert.That(handler.TryCreateEffects(CreateCommand("read", "shelf.second", "seat.second"), readAction, out effects), Is.True);
			Assert.That(handler.TryCreateEffects(CreateCommand("read", "seat.second", "shelf.second"), readAction, out effects), Is.True);
			Assert.That(handler.TryCreateEffects(CreateCommand("read", "seat.second"), readAction, out effects), Is.False);
			Assert.That(handler.TryCreateEffects(CreateCommand("read", "seat.second", "seat.third"), readAction, out effects), Is.False);
		}
	}
}