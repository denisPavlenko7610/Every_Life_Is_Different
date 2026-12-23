using System.Collections.Generic;
using LifeSim.Editor.Content;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.World;
using LifeSim.Editor.Content.Localization;
using LifeSim.Infrastructure.Content;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization.Tables;

namespace LifeSim.Tests
{
	public sealed class HouseholdActionTests
	{
		private const string ActorA = "actor.a";
		private const string ActorB = "actor.b";

		private GameDataCatalog _catalog;
		private CharacterRegistry _characters;
		private WorldObjectRegistry _objects;
		private ActionService _service;

		[SetUp]
		public void CreateFixture()
		{
			GameDataDefinitionsAsset asset = AssetDatabase.LoadAssetAtPath<GameDataDefinitionsAsset>(GameDataDefinitionImporter.AssetPath);
			Assert.That(asset, Is.Not.Null);

			_catalog = GameDataDefinitionLoader.Load(asset);
			_characters = ActionTestWorld.Characters(ActorA, ActorB);
			_objects = new WorldObjectRegistry(_catalog);

			foreach (string definitionId in new[]
			{
				"bed_basic", "sofa_basic", "armchair_basic", "bookshelf_basic", "computer_basic", "tv_basic", "chair_office",
				"shower_basic", "toilet_basic", "sink_bath", "sink_kitchen", "fridge_basic", "home_pool"
			})
			{
				_objects.Register(definitionId, definitionId, new[] { SlotIdOf(definitionId) });
			}

			Ledger ledger = new Ledger();
			Pantry pantry = new Pantry();
			pantry.Register("fridge_basic");
			KitchenService kitchen = new KitchenService(_catalog, ledger, pantry);
			FoodActionHandler foodActionHandler = new FoodActionHandler(_catalog, kitchen, _characters, _objects, GameEdition.Demo, () => 0);
			_service = new ActionService(_catalog, _characters, _objects, GameEdition.Demo, foodActionHandler: foodActionHandler);
		}

		[Test]
		public void SixteenHouseholdActionsAreAvailableToTheDemoService()
		{
			string[] actionIds =
			{
				"sleep", "sit", "eat", "take_food", "prepare_food",
				"nap", "relax", "store_food", "wash_dishes", "shower", "use_toilet", "wash_hands", "play_game", "watch_tv", "read", "swim"
			};

			foreach (string actionId in actionIds)
			{
				Assert.That(_service.IsContentAvailable(actionId), Is.True, actionId);
			}
		}

		[Test]
		public void HouseholdActionAndItemLabelsExistInAllThirteenLocales()
		{
			StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(GameDataLocalizationImporter.TableName);
			Assert.That(collection, Is.Not.Null);
			Assert.That(collection.StringTables.Count, Is.EqualTo(13));

			string[] localeCodes = { "en", "ru", "uk", "zh-CN", "es", "pt-BR", "de", "fr", "ja", "pl", "ko", "tr", "zh-TW" };
			string[] actionIds =
			{
				"sleep", "sit", "take_food", "nap", "relax", "store_food", "wash_dishes", "shower", "use_toilet",
				"wash_hands", "play_game", "watch_tv", "read", "eat", "prepare_food", "swim"
			};
			string[] itemIds =
			{
				"armchair_basic", "chair_office", "chair_padded", "counter_basic", "sink_kitchen", "sink_bath",
				"shower_basic", "toilet_basic", "computer_basic", "tv_basic", "bookshelf_basic"
			};

			foreach (string actionId in actionIds)
			{
				AssertLocalizedKey(collection, "action." + actionId + ".name", localeCodes);
			}

			foreach (string itemId in itemIds)
			{
				AssertLocalizedKey(collection, "item." + itemId + ".name", localeCodes);
			}
		}

		[TestCase("nap", "bed_basic", "")]
		[TestCase("relax", "armchair_basic", "")]
		[TestCase("shower", "shower_basic", "")]
		[TestCase("use_toilet", "toilet_basic", "")]
		[TestCase("wash_hands", "sink_bath", "")]
		[TestCase("play_game", "computer_basic", "chair_office")]
		[TestCase("swim", "home_pool", "")]
		[TestCase("watch_tv", "tv_basic", "armchair_basic")]
		[TestCase("watch_tv", "tv_basic", "sofa_basic")]
		[TestCase("watch_tv", "sofa_basic", "tv_basic")]
		[TestCase("read", "bookshelf_basic", "armchair_basic")]
		[TestCase("read", "armchair_basic", "bookshelf_basic")]
		public void HouseholdActionCompletesAndCanBeCancelledThenRepeated(string actionId, string targetDefinitionId, string additionalDefinitionId)
		{
			ActionCommand command = Command(ActorA, actionId, targetDefinitionId, additionalDefinitionId);
			SubmitResult cancelled = _service.Submit(command);

			Assert.That(cancelled.Started, Is.True, cancelled.Failure.ToString());
			Assert.That(_service.NotifyArrived(cancelled.Execution.ExecutionId), Is.True);
			AssertReservationsOwnedBy(command, cancelled.Execution.ExecutionId);
			Assert.That(_service.Cancel(ActorA), Is.True);
			Assert.That(cancelled.Execution.Outcome, Is.EqualTo(ActionOutcome.Cancelled));
			AssertReservationsFree(command);

			SubmitResult repeated = _service.Submit(command);

			Assert.That(repeated.Started, Is.True, repeated.Failure.ToString());
			Assert.That(_service.NotifyArrived(repeated.Execution.ExecutionId), Is.True);
			_service.Advance(repeated.Execution.DurationTicks);

			Assert.That(repeated.Execution.Outcome, Is.EqualTo(ActionOutcome.Completed));
			AssertReservationsFree(command);
		}

		[Test]
		public void HouseholdActionRefusesWrongOrIncompleteTargetsWithoutReservingSlots()
		{
			ActionCommand napOnSofa = Command(ActorA, "nap", "sofa_basic", "");
			ActionCommand playWithoutSeat = Command(ActorA, "play_game", "computer_basic", "");
			ActionCommand watchWithoutSofa = Command(ActorA, "watch_tv", "tv_basic", "");
			ActionCommand readWithoutSeat = Command(ActorA, "read", "bookshelf_basic", "");

			AssertUnavailable(Command(ActorA, "swim", "shower_basic", ""));
			AssertUnavailable(napOnSofa);
			AssertUnavailable(playWithoutSeat);
			AssertUnavailable(watchWithoutSofa);
			AssertUnavailable(readWithoutSeat);
		}

		[TestCase("watch_tv", "tv_basic", "sofa_basic")]
		[TestCase("read", "bookshelf_basic", "armchair_basic")]
		[TestCase("play_game", "computer_basic", "chair_office")]
		public void HouseholdActionReservesEveryTargetAtomically(string actionId, string targetDefinitionId, string additionalDefinitionId)
		{
			ActionCommand first = Command(ActorA, actionId, targetDefinitionId, additionalDefinitionId);
			SubmitResult started = _service.Submit(first);

			Assert.That(started.Started, Is.True, started.Failure.ToString());
			AssertReservationsOwnedBy(first, started.Execution.ExecutionId);

			ActionCommand competing = Command(ActorB, actionId, targetDefinitionId, additionalDefinitionId);
			SubmitResult rejected = _service.Submit(competing);

			Assert.That(rejected.Failure, Is.EqualTo(ActionFailure.SlotOccupied));
			Assert.That(_service.Cancel(ActorA), Is.True);
			AssertReservationsFree(first);
		}

		private void AssertUnavailable(ActionCommand command)
		{
			SubmitResult result = _service.Submit(command);

			Assert.That(result.Failure, Is.EqualTo(ActionFailure.Unavailable), command.ActionId);
			AssertReservationsFree(command);
		}

		private void AssertReservationsOwnedBy(ActionCommand command, string executionId)
		{
			foreach (ActionReservation reservation in command.Reservations)
			{
				Assert.That(_service.SlotOwnerOf(reservation.SlotId), Is.EqualTo(executionId), reservation.SlotId);
			}
		}

		private void AssertReservationsFree(ActionCommand command)
		{
			foreach (ActionReservation reservation in command.Reservations)
			{
				Assert.That(_service.SlotOwnerOf(reservation.SlotId), Is.Null, reservation.SlotId);
			}
		}

		private static ActionCommand Command(string actorId, string actionId, string targetDefinitionId, string additionalDefinitionId)
		{
			List<ActionReservation> reservations = new List<ActionReservation>
			{
				new ActionReservation(targetDefinitionId, SlotIdOf(targetDefinitionId))
			};

			if (!string.IsNullOrEmpty(additionalDefinitionId))
			{
				reservations.Add(new ActionReservation(additionalDefinitionId, SlotIdOf(additionalDefinitionId)));
			}

			return new ActionCommand(actorId, reservations, actionId);
		}

		private static string SlotIdOf(string definitionId)
		{
			return "slot." + definitionId;
		}

		private static void AssertLocalizedKey(StringTableCollection collection, string key, string[] localeCodes)
		{
			foreach (string localeCode in localeCodes)
			{
				StringTable table = FindStringTable(collection, localeCode);
				Assert.That(table, Is.Not.Null, localeCode);
				StringTableEntry entry = table.GetEntry(key);
				Assert.That(entry, Is.Not.Null, key + " [" + localeCode + "]");
				Assert.That(string.IsNullOrWhiteSpace(entry.Value), Is.False, key + " [" + localeCode + "]");
			}
		}

		private static StringTable FindStringTable(StringTableCollection collection, string localeCode)
		{
			foreach (StringTable table in collection.StringTables)
			{
				if (table.LocaleIdentifier.Code == localeCode)
				{
					return table;
				}
			}

			return null;
		}
	}
}