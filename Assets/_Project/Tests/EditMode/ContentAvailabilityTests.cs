using System.Collections.Generic;
using LifeSim.Editor.Content;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.World;
using LifeSim.Infrastructure.Content;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class ContentAvailabilityTests
	{
		private const string ActorA = "actor.a";
		private const string ActorB = "actor.b";
		private const string BedDefinition = "bed_basic";
		private const string BedTarget = "bed.1";
		private const string BedSlot = "bed.1.slot";
		private const int Ticks = 100;
		private const string StatusField = "implementation_status";

		[Test]
		public void GameDataDefinitionRow_ValidatesIdAndFieldsAndExposesValues()
		{
			GameDataDefinitionField name = new GameDataDefinitionField("name", "Bed");
			GameDataDefinitionField price = new GameDataDefinitionField("price", "10");

			Assert.Throws<System.ArgumentException>(() => new GameDataDefinitionRow(GameDataCatalogKind.Items, null, new[] { name }));
			Assert.Throws<System.ArgumentException>(() => new GameDataDefinitionRow(GameDataCatalogKind.Items, " ", new[] { name }));
			Assert.Throws<System.ArgumentNullException>(() => new GameDataDefinitionRow(GameDataCatalogKind.Items, "bed_basic", null));
			Assert.Throws<System.ArgumentException>(() => new GameDataDefinitionRow(GameDataCatalogKind.Items, "bed_basic", new GameDataDefinitionField[] { null }));
			Assert.Throws<System.ArgumentException>(() => new GameDataDefinitionRow(GameDataCatalogKind.Items, "bed_basic", new[] { name, new GameDataDefinitionField("name", "Duplicate") }));

			GameDataDefinitionRow row = new GameDataDefinitionRow(GameDataCatalogKind.Items, "bed_basic", new[] { name, price });
			Assert.That(row.Catalog, Is.EqualTo(GameDataCatalogKind.Items));
			Assert.That(row.Id, Is.EqualTo("bed_basic"));
			Assert.That(row.Fields.Count, Is.EqualTo(2));
			Assert.That(row.TryGetField("price", out string value), Is.True);
			Assert.That(value, Is.EqualTo("10"));
			Assert.That(row.TryGetField("missing", out value), Is.False);
			Assert.That(value, Is.Empty);
		}

		[Test]
		public void Loader_OnlyTheImplementedStatusMakesARowPlayable()
		{
			GameDataDefinitionsAsset asset = CreateAsset(
				ActionRow("sleep", StatusField, "implemented"),
				ActionRow("padded", StatusField, " implemented "),
				ActionRow("nap", StatusField, "existing_definition_unverified"),
				ActionRow("rest", StatusField, "candidate_unverified"),
				ActionRow("typo", StatusField, "implmented"),
				ActionRow("shouting", StatusField, "IMPLEMENTED"),
				ActionRow("blank", StatusField, ""),
				ActionRow("absent"),
				Row(GameDataCatalogKind.Food, "bread", "kind", "ingredient", "price", "3", "hunger", "10", "edition", "demo"),
				Row(GameDataCatalogKind.Food, "toast", "kind", "meal", "price", "4", "hunger", "30", "edition", "demo"),
				RecipeRow("make_toast", StatusField, "implemented"),
				RecipeRow("make_blocked", StatusField, "blocked_action_binding"),
				RecipeRow("make_unmarked"));

			try
			{
				GameDataCatalog catalog = GameDataDefinitionLoader.Load(asset);

				Assert.That(PlayableIds(catalog, "sleep", "padded", "nap", "rest", "typo", "shouting", "blank", "absent"), Is.EqualTo(new[] { "sleep", "padded" }));
				Assert.That(catalog.TryGetRecipe("make_toast", out RecipeDefinition toast) && toast.IsPlayableIn(GameEdition.Full), Is.True);
				Assert.That(catalog.TryGetRecipe("make_blocked", out RecipeDefinition blocked) && blocked.IsPlayableIn(GameEdition.Full), Is.False);
				Assert.That(catalog.TryGetRecipe("make_unmarked", out RecipeDefinition unmarked) && unmarked.IsPlayableIn(GameEdition.Full), Is.False);
				Assert.That(unmarked.Status, Is.EqualTo(ContentStatus.Draft));
			}
			finally
			{
				Object.DestroyImmediate(asset);
			}
		}

		[Test]
		public void Definition_FullOnlyContentIsNotPlayableInTheDemo()
		{
			ActionDefinition fullOnly = Action("clean", "none", EditionAvailability.FullOnly, ContentStatus.Implemented);
			ActionDefinition draft = Action("draft", "none", EditionAvailability.AllEditions, ContentStatus.Draft);

			Assert.That(fullOnly.IsPlayableIn(GameEdition.Demo), Is.False);
			Assert.That(fullOnly.IsPlayableIn(GameEdition.Full), Is.True);
			Assert.That(draft.IsPlayableIn(GameEdition.Demo), Is.False);
			Assert.That(draft.IsPlayableIn(GameEdition.Full), Is.False);
			Assert.Throws<System.ArgumentOutOfRangeException>(() => Action("broken", "none", EditionAvailability.AllEditions, (ContentStatus)9));
		}

		[Test]
		public void Service_NeverStartsDraftContentOrContentWithoutAHandler()
		{
			ActionService service = CreateService(
				GameEdition.Demo,
				Action("sit", "comfort:+2", EditionAvailability.AllEditions, ContentStatus.Implemented),
				Action("flirt", "comfort:+2", EditionAvailability.AllEditions, ContentStatus.Draft),
				Action("greet", "social_command", EditionAvailability.AllEditions, ContentStatus.Implemented),
				Action("store_food", "none", EditionAvailability.AllEditions, ContentStatus.Implemented),
				Action("clean", "comfort:+2", EditionAvailability.FullOnly, ContentStatus.Implemented));

			foreach (string actionId in new[] { "flirt", "greet", "store_food", "clean", "ghost" })
			{
				ActionFailure expected = actionId == "ghost" ? ActionFailure.UnknownAction : ActionFailure.Unavailable;
				SubmitResult result = service.Submit(new ActionCommand(ActorA, BedTarget, BedSlot, actionId));

				Assert.That(result.Failure, Is.EqualTo(expected), actionId);
				Assert.That(result.Started, Is.False, actionId);
				Assert.That(service.Validate(new ActionCommand(ActorA, BedTarget, BedSlot, actionId)), Is.EqualTo(expected), actionId);
				Assert.That(service.IsContentAvailable(actionId), Is.False, actionId);
				Assert.That(service.ActiveCount, Is.EqualTo(0), actionId);
				Assert.That(service.SlotOwnerOf(BedSlot), Is.Null, actionId);
			}

			Assert.That(service.IsContentAvailable("sit"), Is.True);
			Assert.That(service.Submit(new ActionCommand(ActorA, BedTarget, BedSlot, "sit")).Started, Is.True);
		}

		[Test]
		public void Service_RejectsHouseholdActionWhenTargetDoesNotOfferIt()
		{
			ActionDefinition nap = Action("nap", "energy:+12", EditionAvailability.AllEditions, ContentStatus.Implemented);
			ActionDefinition sit = Action("sit", "comfort:+2", EditionAvailability.AllEditions, ContentStatus.Implemented);
			ItemDefinition sofa = new ItemDefinition("sofa_basic", "seat", 0, 1, 0, 1m, 1m, "floor", new[] { "sit" }, EditionAvailability.AllEditions);
			GameDataCatalog catalog = new GameDataCatalog(
				new[] { sofa },
				new FoodDefinition[0],
				new RecipeDefinition[0],
				new[] { nap, sit },
				new ParameterDefinition[0]);
			CharacterRegistry characters = ActionTestWorld.Characters(ActorA);
			WorldObjectRegistry objects = new WorldObjectRegistry(catalog);
			const string targetId = "sofa.1";
			const string slotId = "sofa.1.slot";
			objects.Register(targetId, sofa.Id, new[] { slotId });
			ActionService service = new ActionService(catalog, characters, objects, GameEdition.Demo);

			SubmitResult result = service.Submit(new ActionCommand(ActorA, targetId, slotId, "nap"));

			Assert.That(result.Failure, Is.EqualTo(ActionFailure.Unavailable));
			Assert.That(service.SlotOwnerOf(slotId), Is.Null);
			Assert.That(service.CurrentOf(ActorA), Is.Null);
		}

		[Test]
		public void Service_TheMenuAndTheExecutionShareOneContract()
		{
			ActionService service = CreateService(
				GameEdition.Demo,
				Action("ok", "comfort:+2", EditionAvailability.AllEditions, ContentStatus.Implemented),
				Action("draft", "comfort:+2", EditionAvailability.AllEditions, ContentStatus.Draft),
				Action("full", "comfort:+2", EditionAvailability.FullOnly, ContentStatus.Implemented),
				Action("instant", "comfort:+2", EditionAvailability.AllEditions, ContentStatus.Implemented, 0),
				Action("unknown_effect", "social_command", EditionAvailability.AllEditions, ContentStatus.Implemented),
				Action("food", "hunger:food_value", EditionAvailability.AllEditions, ContentStatus.Implemented));

			foreach (string actionId in new[] { "ok", "draft", "full", "instant", "unknown_effect", "ghost" })
			{
				bool startable = service.Validate(new ActionCommand(ActorA, BedTarget, BedSlot, actionId)) == ActionFailure.None;

				Assert.That(service.IsContentAvailable(actionId), Is.EqualTo(startable), actionId);
			}

			Assert.That(service.IsContentAvailable("food"), Is.True);
			Assert.That(service.Validate(new ActionCommand(ActorA, BedTarget, BedSlot, "food")), Is.EqualTo(ActionFailure.Unavailable));
		}

		[Test]
		public void Queue_RejectsDraftContentFromThePlayerAndFromAutonomy()
		{
			CharacterRegistry characters = ActionTestWorld.Characters(ActorA);
			ActionService service = CreateService(
				GameEdition.Demo,
				characters,
				Action("sleep", "energy:+85", EditionAvailability.AllEditions, ContentStatus.Draft),
				Action("sit", "comfort:+2", EditionAvailability.AllEditions, ContentStatus.Implemented));
			ActionQueueService queue = new ActionQueueService(service, characters, command => true, 10, ChooseSleep);
			characters.Get(ActorA).Needs.SetPoints(NeedKind.Energy, 1m);

			EnqueueResult player = queue.Enqueue(new ActionCommand(ActorA, BedTarget, BedSlot, "sleep"));

			Assert.That(player.Accepted, Is.False);
			Assert.That(player.Failure, Is.EqualTo(ActionFailure.Unavailable));

			queue.SetMode(ActorA, AutonomyMode.BasicNeeds);
			queue.Advance(1);

			Assert.That(queue.QueueOf(ActorA), Is.Empty);
			Assert.That(service.CurrentOf(ActorA), Is.Null);
			Assert.That(queue.InterruptForCriticalNeed(ActorA), Is.False);
			Assert.That(service.ActiveCount, Is.EqualTo(0));
			Assert.That(queue.Enqueue(new ActionCommand(ActorA, BedTarget, BedSlot, "sit")).Accepted, Is.True);
		}

		[Test]
		public void RealCatalog_TheCsvStatusIsTheOnlyThingThatAdmitsARow()
		{
			GameDataDefinitionImportPlan plan = GameDataDefinitionImporter.CreateProjectPlan();
			Assert.That(plan.CanApply, Is.True, plan.ToText());

			GameDataDefinitionsAsset asset = CreateAsset(ToArray(plan.Rows));

			try
			{
				GameDataCatalog catalog = GameDataDefinitionLoader.Load(asset);
				int implemented = 0;
				int drafts = 0;

				foreach (GameDataDefinitionRow row in plan.Rows)
				{
					if (row.Catalog != GameDataCatalogKind.Actions)
					{
						continue;
					}

					row.TryGetField(StatusField, out string status);
					bool playable = catalog.TryGetAction(row.Id, out ActionDefinition action) && action.IsPlayableIn(GameEdition.Full);

					Assert.That(playable, Is.EqualTo(status == GameDataDefinitionLoader.ImplementedStatus), row.Id + " [" + status + "]");

					if (playable)
					{
						implemented++;
					}
					else
					{
						drafts++;
					}
				}

				Assert.That(PlayableIds(catalog, "sleep", "sit", "take_food"), Is.EqualTo(new[] { "sleep", "sit", "take_food" }));
 				Assert.That(PlayableIds(catalog, "nap", "flirt", "play_game", "clean"), Is.EqualTo(new[] { "nap", "flirt", "play_game" }));
				Assert.That(implemented, Is.GreaterThan(0));
				Assert.That(drafts, Is.GreaterThan(implemented));
				Assert.That(catalog.TryGetRecipe("make_salad", out RecipeDefinition salad) && salad.IsPlayableIn(GameEdition.Demo), Is.True);
			}
			finally
			{
				Object.DestroyImmediate(asset);
			}
		}

		[Test]
		public void RealCatalog_TheImportedAssetCarriesTheSameStatusesAsTheCsv()
		{
			GameDataDefinitionsAsset imported = AssetDatabase.LoadAssetAtPath<GameDataDefinitionsAsset>(GameDataDefinitionImporter.AssetPath);
			Assert.That(imported, Is.Not.Null);

			GameDataCatalog catalog = GameDataDefinitionLoader.Load(imported);
			CharacterRegistry characters = ActionTestWorld.Characters(ActorA, ActorB);
			WorldObjectRegistry objects = new WorldObjectRegistry(catalog);
			objects.Register(BedTarget, BedDefinition, new[] { BedSlot });
			ActionService service = new ActionService(catalog, characters, objects, GameEdition.Demo);

			Assert.That(service.IsContentAvailable("sleep"), Is.True);
			Assert.That(service.IsContentAvailable("nap"), Is.True);
			SubmitResult nap = service.Submit(new ActionCommand(ActorB, BedTarget, BedSlot, "nap"));
			Assert.That(nap.Started, Is.True);
			Assert.That(service.Cancel(ActorB), Is.True);
			Assert.That(service.SlotOwnerOf(BedSlot), Is.Null);
			Assert.That(service.Submit(new ActionCommand(ActorA, BedTarget, BedSlot, "sleep")).Started, Is.True);
		}

		[Test]
		public void RealCatalog_ActivatesSixteenHouseholdActionsInTheDemo()
		{
			GameDataDefinitionsAsset imported = AssetDatabase.LoadAssetAtPath<GameDataDefinitionsAsset>(GameDataDefinitionImporter.AssetPath);
			Assert.That(imported, Is.Not.Null);

			GameDataCatalog catalog = GameDataDefinitionLoader.Load(imported);
			string[] actionIds =
			{
				"sleep", "sit", "eat", "take_food", "prepare_food",
				"nap", "relax", "store_food", "shower", "use_toilet", "wash_hands", "play_game", "watch_tv", "read", "wash_dishes", "swim"
			};
			int available = 0;

			foreach (string actionId in actionIds)
			{
				bool isAvailable = catalog.TryGetAction(actionId, out ActionDefinition action) && action.IsPlayableIn(GameEdition.Demo);
				Assert.That(isAvailable, Is.True, actionId);
				available += isAvailable ? 1 : 0;
			}

			Assert.That(available, Is.EqualTo(16));
		}

		[Test]
		public void RealCatalog_ReimportChangesNothingAndKeepsEveryDefinition()
		{
			GameDataDefinitionImportPlan plan = GameDataDefinitionImporter.CreateProjectPlan();

			Assert.That(plan.CanApply, Is.True, plan.ToText());
			Assert.That(plan.Added, Is.EqualTo(0), plan.ToText());
			Assert.That(plan.Updated, Is.EqualTo(0), plan.ToText());
			Assert.That(plan.Retained, Is.EqualTo(0), plan.ToText());
			Assert.That(plan.Unchanged, Is.GreaterThan(0));
		}

		private static bool ChooseSleep(string actorId, NeedSuggestion suggestion, out ActionCommand command)
		{
			command = new ActionCommand(actorId, BedTarget, BedSlot, "sleep");

			return true;
		}

		private static ActionService CreateService(GameEdition edition, params ActionDefinition[] actions)
		{
			return CreateService(edition, ActionTestWorld.Characters(ActorA, ActorB), actions);
		}

		private static ActionService CreateService(GameEdition edition, CharacterRegistry characters, params ActionDefinition[] actions)
		{
			return new ActionService(ActionTestWorld.Catalog(actions), characters, ActionTestWorld.Objects((BedTarget, BedSlot)), edition);
		}

		private static ActionDefinition Action(string id, string effects, EditionAvailability edition, ContentStatus status, int minutes = Ticks)
		{
			return new ActionDefinition(id, minutes, effects, "", "", "none", "bed", "", edition, status);
		}

		private static List<string> PlayableIds(GameDataCatalog catalog, params string[] ids)
		{
			List<string> playable = new List<string>();

			foreach (string id in ids)
			{
				if (catalog.TryGetAction(id, out ActionDefinition action) && action.IsPlayableIn(GameEdition.Full))
				{
					playable.Add(id);
				}
			}

			return playable;
		}

		private static GameDataDefinitionRow[] ToArray(IReadOnlyList<GameDataDefinitionRow> rows)
		{
			GameDataDefinitionRow[] copy = new GameDataDefinitionRow[rows.Count];

			for (int index = 0; index < copy.Length; index++)
			{
				copy[index] = rows[index];
			}

			return copy;
		}

		private static GameDataDefinitionsAsset CreateAsset(params GameDataDefinitionRow[] rows)
		{
			GameDataDefinitionsAsset asset = ScriptableObject.CreateInstance<GameDataDefinitionsAsset>();
			asset.ReplaceImportedRows(rows);

			return asset;
		}

		private static GameDataDefinitionRow ActionRow(string id, params string[] extra)
		{
			List<string> pairs = new List<string> { "minutes", "10", "effects", "comfort:+2", "edition", "demo" };
			pairs.AddRange(extra);

			return Row(GameDataCatalogKind.Actions, id, pairs.ToArray());
		}

		private static GameDataDefinitionRow RecipeRow(string id, params string[] extra)
		{
			List<string> pairs = new List<string> { "ingredients", "bread:1", "output", "toast:1", "skill_min", "0", "minutes", "5", "edition", "demo" };
			pairs.AddRange(extra);

			return Row(GameDataCatalogKind.Recipes, id, pairs.ToArray());
		}

		private static GameDataDefinitionRow Row(GameDataCatalogKind catalog, string id, params string[] nameValues)
		{
			List<GameDataDefinitionField> fields = new List<GameDataDefinitionField>();

			for (int index = 0; index < nameValues.Length; index += 2)
			{
				fields.Add(new GameDataDefinitionField(nameValues[index], nameValues[index + 1]));
			}

			return new GameDataDefinitionRow(catalog, id, fields);
		}
	}
}
