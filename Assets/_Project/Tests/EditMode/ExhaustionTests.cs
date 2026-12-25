using System;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Editor.Content;
using LifeSim.Editor.Content.Localization;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.World;
using LifeSim.Infrastructure.Content;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization.Tables;
using Object = UnityEngine.Object;

namespace LifeSim.Tests
{
	public sealed class ExhaustionTests
	{
		private const string PlayerActor = "actor.player";
		private const string NpcActor = "actor.npc";
		private const string PlayerAccount = "account.player";
		private const string NpcAccount = "account.npc";
		private const string Pool = "home_pool";
		private const string Bed = "bed_basic";
		private const string Fridge = "fridge_basic";
		private const string Table = "chair_padded";
		private const decimal Critical = 15m;
		private const decimal AboveCritical = 15.01m;
		private const int CooldownTicks = 100;

		private static readonly string[] RecoveryActions =
		{
			"sleep", "nap", "sit", "relax", "take_food", "store_food", "eat", "prepare_food", "cook", "reheat", "drink", "shop", "order_food",
			"shower", "bath", "use_toilet", "wash_hands", "wash_face", "brush_teeth"
		};

		private GameDataCatalog _catalog;
		private CharacterRegistry _characters;
		private Ledger _ledger;
		private KitchenService _kitchen;
		private ActionService _service;

		[SetUp]
		public void CreateFixture()
		{
			GameDataDefinitionsAsset asset = AssetDatabase.LoadAssetAtPath<GameDataDefinitionsAsset>(GameDataDefinitionImporter.AssetPath);
			Assert.That(asset, Is.Not.Null);

			_catalog = GameDataDefinitionLoader.Load(asset);
			_characters = new CharacterRegistry(ActionTestWorld.Rules());
			_characters.Register(PlayerActor, CharacterControl.Player, PlayerAccount);
			_characters.Register(NpcActor, CharacterControl.Npc, NpcAccount);
			_ledger = new Ledger();
			_ledger.OpenAccount(PlayerAccount, PlayerActor, Money.Zero, 0);
			_ledger.OpenAccount(NpcAccount, NpcActor, Money.Zero, 0);
			WorldObjectRegistry objects = new WorldObjectRegistry(_catalog);

			foreach (string id in new[] { Pool, Bed, Fridge, Table })
			{
				objects.Register(id, id, new[] { SlotOf(id) });
			}

			Pantry pantry = new Pantry();
			pantry.Register(Fridge);
			_kitchen = new KitchenService(_catalog, _ledger, pantry);
			FoodActionHandler food = new FoodActionHandler(_catalog, _kitchen, _characters, objects, GameEdition.Demo, () => 0);
			_service = new ActionService(_catalog, _characters, objects, GameEdition.Demo, ActionService.DefaultApproachTimeoutTicks, food.EffectValueOf, food, _ledger);
		}

		[TestCase(PlayerActor)]
		[TestCase(NpcActor)]
		public void HeavyActionIsRefusedExactlyAtTheCriticalThresholdForPlayerAndNpc(string actor)
		{
			NeedsState needs = NeedsOf(actor);
			ActionCommand swim = Command(actor, Pool, "swim");

			needs.SetPoints(NeedKind.Energy, AboveCritical);
			needs.SetPoints(NeedKind.Hunger, AboveCritical);
			Assert.That(_service.Validate(swim), Is.EqualTo(ActionFailure.None));

			needs.SetPoints(NeedKind.Hunger, Critical);
			Assert.That(_service.Validate(swim), Is.EqualTo(ActionFailure.TooHungry));

			needs.SetPoints(NeedKind.Energy, Critical);
			Assert.That(_service.Validate(swim), Is.EqualTo(ActionFailure.TooTired));
			SubmitResult refused = _service.Submit(swim);
			Assert.That(refused.Started, Is.False);
			Assert.That(refused.Failure, Is.EqualTo(ActionFailure.TooTired));
			Assert.That(_service.SlotOwnerOf(SlotOf(Pool)), Is.Null);
			Assert.That(_service.Validate(Command(actor, Table, "sit")), Is.EqualTo(ActionFailure.None));
		}

		[Test]
		public void OtherCriticalNeedsDoNotBlockHeavyActions()
		{
			NeedsState needs = NeedsOf(PlayerActor);
			needs.SetPoints(NeedKind.Fun, 0m);
			needs.SetPoints(NeedKind.Social, 0m);
			needs.SetPoints(NeedKind.Hygiene, 0m);

			Assert.That(_service.Validate(Command(PlayerActor, Pool, "swim")), Is.EqualTo(ActionFailure.None));
		}

		[Test]
		public void HeavyActionThatAlreadyStartedRunsToTheEnd()
		{
			SubmitResult result = _service.Submit(Command(PlayerActor, Pool, "swim"));
			Assert.That(result.Started, Is.True);
			Assert.That(_service.NotifyArrived(result.Execution.ExecutionId), Is.True);
			NeedsOf(PlayerActor).SetPoints(NeedKind.Energy, 0m);

			_service.Advance(result.Execution.DurationTicks);

			Assert.That(result.Execution.Outcome, Is.EqualTo(ActionOutcome.Completed));
		}

		[Test]
		public void QueueRefusesAndSkipsHeavyActionsWithTheExactReason()
		{
			List<QueueChange> changes = new List<QueueChange>();
			ActionQueueService queue = new ActionQueueService(_service, _characters, _ => true, CooldownTicks);
			queue.Changed += changes.Add;
			ActionCommand swim = Command(PlayerActor, Pool, "swim");

			Assert.That(queue.Enqueue(swim).Accepted, Is.True);
			NeedsOf(PlayerActor).SetPoints(NeedKind.Energy, 0m);
			queue.Advance(1);
			Assert.That(changes.Last(change => change.Kind == QueueChangeKind.Skipped).SkipReason, Is.EqualTo(QueueSkipReason.TooTired));
			Assert.That(queue.Enqueue(swim).Failure, Is.EqualTo(ActionFailure.TooTired));

			NeedsOf(PlayerActor).SetPoints(NeedKind.Energy, 80m);
			Assert.That(queue.Enqueue(swim).Accepted, Is.True);
			NeedsOf(PlayerActor).SetPoints(NeedKind.Hunger, 0m);
			queue.Advance(1);
			Assert.That(changes.Last(change => change.Kind == QueueChangeKind.Skipped).SkipReason, Is.EqualTo(QueueSkipReason.TooHungry));
			Assert.That(_service.CurrentOf(PlayerActor), Is.Null);
		}

		[TestCase(PlayerActor, PlayerAccount)]
		[TestCase(NpcActor, NpcAccount)]
		public void EmptyFridgeAndNoMoneyStillLeaveAFreeWayOut(string actor, string account)
		{
			NeedsState needs = NeedsOf(actor);

			foreach (NeedKind need in Enum.GetValues(typeof(NeedKind)))
			{
				needs.SetPoints(need, 0m);
			}

			Complete(Command(actor, Fridge, "take_food"));
			Assert.That(_kitchen.CarriedFoodOf(actor), Is.EqualTo(FoodActionHandler.LeftoversFoodId));
			Complete(Command(actor, Table, "eat"));
			Assert.That(needs.IsStarving, Is.False);
			Assert.That(_service.Validate(Command(actor, Pool, "swim")), Is.EqualTo(ActionFailure.TooTired));

			Complete(Command(actor, Bed, "sleep"));

			Assert.That(needs.AllowsHeavyActions, Is.True);
			Assert.That(_service.Validate(Command(actor, Pool, "swim")), Is.EqualTo(ActionFailure.None));
			Assert.That(_ledger.BalanceOf(account), Is.EqualTo(Money.Zero));
		}

		[Test]
		public void LeftoversAppearOnlyForTheStarvingAndOnlyWhenThereIsNoReadyFood()
		{
			NeedsState needs = NeedsOf(PlayerActor);
			ActionCommand take = Command(PlayerActor, Fridge, "take_food");

			needs.SetPoints(NeedKind.Hunger, AboveCritical);
			Assert.That(_service.Validate(take), Is.EqualTo(ActionFailure.Unavailable));

			needs.SetPoints(NeedKind.Hunger, Critical);
			_kitchen.Pantry.StockOf(Fridge).Add("apple", 1);
			Complete(take);
			Assert.That(_kitchen.CarriedFoodOf(PlayerActor), Is.EqualTo("apple"));

			_kitchen.ConsumeCarried(PlayerActor, WorldObject.NoHome);
			Complete(take);
			Assert.That(_kitchen.CarriedFoodOf(PlayerActor), Is.EqualTo(FoodActionHandler.LeftoversFoodId));
			Assert.That(_kitchen.TakeLeftovers(PlayerActor, Fridge, FoodActionHandler.LeftoversFoodId), Is.EqualTo(TakeFoodStatus.HandsFull));
		}

		[Test]
		public void LeftoversCannotBeHoardedOrBought()
		{
			NeedsOf(PlayerActor).SetPoints(NeedKind.Hunger, 0m);
			ActionCommand take = Command(PlayerActor, Fridge, "take_food");
			ActionCommand store = Command(PlayerActor, Fridge, "store_food");

			for (int round = 0; round < 3; round++)
			{
				Complete(take);
				Complete(store);
				Assert.That(_kitchen.AvailableOf(Fridge, FoodActionHandler.LeftoversFoodId), Is.EqualTo(1));
			}

			Assert.That(_kitchen.TakeLeftovers(PlayerActor, Fridge, "apple"), Is.EqualTo(TakeFoodStatus.UnknownFood));
			Assert.That(_kitchen.CanBuy(PlayerAccount, Fridge, FoodActionHandler.LeftoversFoodId, 1, GameEdition.Demo), Is.EqualTo(BuyStatus.NotForSale));
		}

		[Test]
		public void HeavyActionsComeFromTheDataAndNeverBlockRecovery()
		{
			Assert.That(_catalog.TryGetAction("swim", out ActionDefinition swim) && swim.IsHeavy, Is.True);
			Assert.That(_catalog.TryGetAction("exercise", out ActionDefinition exercise) && exercise.IsHeavy, Is.True);

			foreach (string id in RecoveryActions)
			{
				Assert.That(_catalog.TryGetAction(id, out ActionDefinition action), Is.True, id);
				Assert.That(action.IsHeavy, Is.False, id);
			}
		}

		[TestCase("heavy", true)]
		[TestCase("light", false)]
		[TestCase("", false)]
		public void EffortColumnSetsTheHeavyFlag(string effort, bool isHeavy)
		{
			GameDataDefinitionsAsset asset = AssetWithEffort(effort);

			try
			{
				Assert.That(GameDataDefinitionLoader.Load(asset).TryGetAction("test_action", out ActionDefinition action), Is.True);
				Assert.That(action.IsHeavy, Is.EqualTo(isHeavy));
			}
			finally
			{
				Object.DestroyImmediate(asset);
			}
		}

		[Test]
		public void UnknownEffortIsRejected()
		{
			GameDataDefinitionsAsset asset = AssetWithEffort("hevy");

			try
			{
				Assert.Throws<FormatException>(() => GameDataDefinitionLoader.Load(asset));
			}
			finally
			{
				Object.DestroyImmediate(asset);
			}
		}

		[Test]
		public void ReasonsAndHintsAreTranslatedIntoEveryLocale()
		{
			StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(GameDataLocalizationImporter.TableName);
			Assert.That(collection.StringTables.Count, Is.EqualTo(13));

			foreach (StringTable table in collection.StringTables)
			{
				foreach (string key in new[]
				{
					ActionAvailability.TiredReasonKey, ActionAvailability.TiredHintKey, ActionAvailability.HungryReasonKey, ActionAvailability.HungryHintKey
				})
				{
					Assert.That(table.GetEntry(key)?.Value, Is.Not.Null.And.Not.Empty, table.LocaleIdentifier.Code + " " + key);
				}
			}
		}

		private static GameDataDefinitionsAsset AssetWithEffort(string effort)
		{
			GameDataDefinitionsAsset asset = UnityEngine.ScriptableObject.CreateInstance<GameDataDefinitionsAsset>();
			asset.ReplaceImportedRows(new[]
			{
				new GameDataDefinitionRow(GameDataCatalogKind.Actions, "test_action", new List<GameDataDefinitionField>
				{
					new GameDataDefinitionField("minutes", "5"),
					new GameDataDefinitionField("effects", "none"),
					new GameDataDefinitionField("edition", "demo"),
					new GameDataDefinitionField(GameDataDefinitionLoader.StatusField, GameDataDefinitionLoader.ImplementedStatus),
					new GameDataDefinitionField(GameDataDefinitionLoader.EffortColumn, effort)
				})
			});

			return asset;
		}

		private NeedsState NeedsOf(string actor)
		{
			return _characters.Get(actor).Needs;
		}

		private void Complete(ActionCommand command)
		{
			SubmitResult result = _service.Submit(command);
			Assert.That(result.Started, Is.True, command.ActionId + " " + result.Failure);
			Assert.That(_service.NotifyArrived(result.Execution.ExecutionId), Is.True);
			_service.Advance(result.Execution.DurationTicks);
			Assert.That(result.Execution.Outcome, Is.EqualTo(ActionOutcome.Completed), command.ActionId);
		}

		private static ActionCommand Command(string actor, string target, string action)
		{
			return new ActionCommand(actor, target, SlotOf(target), action);
		}

		private static string SlotOf(string target)
		{
			return target + ".slot";
		}
	}
}
