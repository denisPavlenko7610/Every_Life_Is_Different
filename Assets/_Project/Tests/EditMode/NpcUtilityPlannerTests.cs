using System;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Application.Session;
using LifeSim.Gameplay.AI;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
using LifeSim.Infrastructure.Content;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class NpcUtilityPlannerTests
	{
		private const string PlayerId = "actor.player";
		private const string PlayerAccountId = "account.actor.player";
		private const string NpcId = "actor.npc";
		private const string StorageInstanceId = "storage.fridge";
		private const string CounterInstanceId = "object.counter";
		private const string PlateInstanceId = "object.plate";
		private const string QuickInstanceId = "object.quick";
		private const string BedInstanceId = "object.bed";
		private const string LockedInstanceId = "object.locked";
		private const string PaidInstanceId = "object.paid";
		private const string FridgeSlotId = "slot.fridge";
		private const string CounterSlotId = "slot.counter";
		private const string PlateSlotId = "slot.plate";
		private const string QuickSlotId = "slot.quick";
		private const string BedSlotId = "slot.bed";
		private const string LockedSlotId = "slot.locked";
		private const string PaidSlotId = "slot.paid";
		private const long Seed = 817263;

		public enum InvalidPlannerConstructorArgument
		{
			None,
			Catalog,
			Characters,
			Objects,
			Actions,
			Ledger,
			RandomStreams,
			Edition,
			Weights,
			RepetitionCooldownTicks
		}

		[TestCase(InvalidPlannerConstructorArgument.None)]
		[TestCase(InvalidPlannerConstructorArgument.Catalog)]
		[TestCase(InvalidPlannerConstructorArgument.Characters)]
		[TestCase(InvalidPlannerConstructorArgument.Objects)]
		[TestCase(InvalidPlannerConstructorArgument.Actions)]
		[TestCase(InvalidPlannerConstructorArgument.Ledger)]
		[TestCase(InvalidPlannerConstructorArgument.RandomStreams)]
		[TestCase(InvalidPlannerConstructorArgument.Edition)]
		[TestCase(InvalidPlannerConstructorArgument.Weights)]
		[TestCase(InvalidPlannerConstructorArgument.RepetitionCooldownTicks)]
		public void Constructor_ValidatesRequiredArguments(InvalidPlannerConstructorArgument invalidArgument)
		{
			using (GameSession session = CreateSession(Seed, false, false, false, false, false))
			{
				if (invalidArgument == InvalidPlannerConstructorArgument.None)
				{
					Assert.That(CreatePlanner(session, invalidArgument), Is.Not.Null);

					return;
				}

				if (invalidArgument == InvalidPlannerConstructorArgument.Edition
					|| invalidArgument == InvalidPlannerConstructorArgument.RepetitionCooldownTicks)
				{
					Assert.Throws<ArgumentOutOfRangeException>(() => CreatePlanner(session, invalidArgument));

					return;
				}

				Assert.Throws<ArgumentNullException>(() => CreatePlanner(session, invalidArgument));
			}
		}

		[Test]
		public void ActionDefinition_RejectsNegativeRequiredFunds()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new ActionDefinition(
				"paid_action",
				1,
				"none",
				string.Empty,
				string.Empty,
				"none",
				"bed",
				string.Empty,
				EditionAvailability.AllEditions,
				ContentStatus.Implemented,
				-1));
		}

		[Test]
		public void GameDataCatalog_TryGetFoodReturnsDefinitionOrMissingResult()
		{
			FoodDefinition apple = new FoodDefinition("apple", "fruit", 150, 10m, 4m, EditionAvailability.AllEditions);
			GameDataCatalog catalog = new GameDataCatalog(
				new ItemDefinition[0],
				new[] { apple },
				new RecipeDefinition[0],
				new ActionDefinition[0],
				new ParameterDefinition[0]);

			Assert.That(catalog.TryGetFood("apple", out FoodDefinition foundFood), Is.True);
			Assert.That(foundFood, Is.SameAs(apple));
			Assert.That(catalog.TryGetFood("missing_food", out foundFood), Is.False);
			Assert.That(foundFood, Is.Null);
		}

		[Test]
		public void GameDataCatalog_GetAvailableActionsRejectsMissingItem()
		{
			ActionDefinition sleep = new ActionDefinition(
				"sleep",
				1,
				"energy:+1",
				string.Empty,
				string.Empty,
				"none",
				"bed",
				string.Empty,
				EditionAvailability.AllEditions,
				ContentStatus.Implemented);
			ItemDefinition bed = new ItemDefinition(
				"bed_basic",
				"bed",
				0,
				1,
				0,
				1m,
				2m,
				"floor",
				new[] { sleep.Id },
				EditionAvailability.AllEditions);
			GameDataCatalog catalog = new GameDataCatalog(
				new[] { bed },
				new FoodDefinition[0],
				new RecipeDefinition[0],
				new[] { sleep },
				new ParameterDefinition[0]);

			Assert.That(catalog.GetAvailableActionsForItem(bed.Id, GameEdition.Full), Is.EqualTo(new[] { sleep }));
			Assert.Throws<KeyNotFoundException>(() => catalog.GetAvailableActionsForItem("missing_item", GameEdition.Full));
		}

		[Test]
		public void SaveMetadata_RejectsEmptyFieldsAndKeepsValidValues()
		{
			Assert.Throws<ArgumentException>(() => new SaveMetadata(Seed, null, "content", "build", "save", "life"));
			Assert.Throws<ArgumentException>(() => new SaveMetadata(Seed, "generator", string.Empty, "build", "save", "life"));
			Assert.Throws<ArgumentException>(() => new SaveMetadata(Seed, "generator", "content", " ", "save", "life"));
			Assert.Throws<ArgumentException>(() => new SaveMetadata(Seed, "generator", "content", "build", string.Empty, "life"));
			Assert.Throws<ArgumentException>(() => new SaveMetadata(Seed, "generator", "content", "build", "save", "\t"));

			SaveMetadata metadata = new SaveMetadata(Seed, "generator", "content", "build", "save", "First life");
			Assert.That(metadata.Seed, Is.EqualTo(Seed));
			Assert.That(metadata.GeneratorVersion, Is.EqualTo("generator"));
			Assert.That(metadata.ContentVersion, Is.EqualTo("content"));
			Assert.That(metadata.BuildVersion, Is.EqualTo("build"));
			Assert.That(metadata.SaveId, Is.EqualTo("save"));
			Assert.That(metadata.DisplayName, Is.EqualTo("First life"));
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void Choose_RejectsEmptyActorIds(string actorId)
		{
			using (GameSession session = CreateSession(Seed, false, false, false, false, false))
			{
				Assert.Throws<ArgumentException>(() => session.UtilityPlanner.Choose(actorId, session.Clock.Tick));
			}
		}

		[Test]
		public void Choose_RejectsNegativeCurrentTick()
		{
			using (GameSession session = CreateSession(Seed, false, false, false, false, false))
			{
				Assert.Throws<ArgumentOutOfRangeException>(() => session.UtilityPlanner.Choose(NpcId, -1));
			}
		}

		[Test]
		public void Choose_RejectsUnregisteredActorId()
		{
			using (GameSession session = CreateSession(Seed, false, false, false, false, false))
			{
				Assert.Throws<KeyNotFoundException>(() => session.UtilityPlanner.Choose("actor.missing", session.Clock.Tick));
			}
		}

		[Test]
		public void Choose_SelectsQuickFoodOverALongerRecipeAndExplainsTheBreakdown()
		{
			using (GameSession session = CreateSession(Seed, true, true, false, false, false))
			{
				Character npc = session.Characters.Get(NpcId);
				npc.Needs.Change(NeedKind.Hunger, -50m);
				npc.State.SetNextObligation(session.Clock.Tick + 30);

				UtilityDecision decision = session.UtilityPlanner.Choose(NpcId, session.Clock.Tick);

				Assert.That(decision.HasAction, Is.True);
				Assert.That(decision.Command.ActionId, Is.EqualTo("quick_snack"));
				UtilityCandidateEvaluation cooking = decision.Candidates.Single(candidate => candidate.Command.ActionId == FoodActionHandler.PrepareFoodActionId);
				UtilityCandidateEvaluation snack = decision.Candidates.Single(candidate => candidate.Command.ActionId == "quick_snack");
				Assert.That(cooking.IsEligible, Is.True);
				Assert.That(cooking.SchedulePressure, Is.GreaterThan(0m));
				Assert.That(cooking.NeedFit, Is.GreaterThan(snack.NeedFit));
				Assert.That(snack.SchedulePressure, Is.GreaterThan(cooking.SchedulePressure));
			}
		}

		[Test]
		public void Choose_IncludesNavMeshTravelTicksInCandidateTimeCost()
		{
			WorldPosition origin = new WorldPosition(0f, 0f, 0f);
			FixedTravelRouteProvider routeProvider = new FixedTravelRouteProvider();
			GameSessionSettings settings = new GameSessionSettings(
				PlayerId,
				PlayerAccountId,
				8,
				GameEdition.Full,
				60,
				Seed,
				new[] { NpcId },
				CreateWeights());
			CharacterDefinition[] characters =
			{
				new CharacterDefinition(PlayerId, "Player", CharacterDefinition.UnassignedAppearanceId, new string[0], new string[0], new string[0]),
				new CharacterDefinition(NpcId, "NPC", CharacterDefinition.UnassignedAppearanceId, new string[0], new string[0], new string[0])
			};

			using (GameSession session = GameSession.StartNew(settings, CreateCatalog(), characters, routeProvider))
			{
				session.Characters.Get(NpcId).State.SetPosition(origin);
				session.Objects.Register("object.near", "tie_station_a", new[] { "slot.near" }, approachPosition: new WorldPosition(2f, 0f, 0f));
				session.Objects.Register("object.far", "tie_station_b", new[] { "slot.far" }, approachPosition: new WorldPosition(12f, 0f, 0f));

				UtilityDecision decision = session.UtilityPlanner.Choose(NpcId, session.Clock.Tick);
				UtilityCandidateEvaluation near = decision.Candidates.Single(candidate => candidate.Command.TargetId == "object.near");
				UtilityCandidateEvaluation far = decision.Candidates.Single(candidate => candidate.Command.TargetId == "object.far");

				Assert.That(near.IsEligible, Is.True);
				Assert.That(far.IsEligible, Is.True);
				Assert.That(near.TimeCost, Is.LessThan(far.TimeCost));
				Assert.That(near.TimeCost, Is.Zero);
				Assert.That(far.TimeCost, Is.EqualTo(1m));
			}
		}

		[Test]
		public void Queue_ReplansFoodChainFromCookingToTakingAndEating()
		{
			using (GameSession session = CreateSession(Seed, true, false, false, false, false))
			{
				session.Characters.Get(NpcId).Needs.Change(NeedKind.Hunger, -50m);

				session.Queue.Advance(1);
				ActionExecution cooking = session.Actions.CurrentOf(NpcId);

				Assert.That(cooking, Is.Not.Null);
				Assert.That(cooking.Command.ActionId, Is.EqualTo(FoodActionHandler.PrepareFoodActionId));
				Assert.That(cooking.DurationTicks, Is.EqualTo(10));
				Assert.That(session.Kitchen.AvailableOf(StorageInstanceId, "bread"), Is.Zero);
				Assert.That(session.Kitchen.AvailableOf(StorageInstanceId, "cheese"), Is.Zero);
				Assert.That(session.Actions.NotifyArrived(cooking.ExecutionId), Is.True);
				session.Actions.Advance(10);
				Assert.That(session.Pantry.StockOf(StorageInstanceId).QuantityOf("sandwich"), Is.EqualTo(1));

				session.Queue.Advance(1);
				ActionExecution taking = session.Actions.CurrentOf(NpcId);
				Assert.That(taking.Command.ActionId, Is.EqualTo(FoodActionHandler.TakeFoodActionId));
				Assert.That(session.Actions.NotifyArrived(taking.ExecutionId), Is.True);
				session.Actions.Advance(1);
				Assert.That(session.Kitchen.CarriedFoodOf(NpcId), Is.EqualTo("sandwich"));

				decimal hungerBeforeEating = session.Characters.Get(NpcId).Needs.PointsOf(NeedKind.Hunger);
				session.Queue.Advance(1);
				ActionExecution eating = session.Actions.CurrentOf(NpcId);
				Assert.That(eating.Command.ActionId, Is.EqualTo(FoodActionHandler.EatActionId));
				Assert.That(session.Actions.NotifyArrived(eating.ExecutionId), Is.True);
				session.Actions.Advance(1);

				Assert.That(session.Kitchen.CarriedFoodOf(NpcId), Is.Null);
				Assert.That(session.Characters.Get(NpcId).Needs.PointsOf(NeedKind.Hunger), Is.GreaterThan(hungerBeforeEating));
			}
		}

		[Test]
		public void ImportedFoodRows_RunTheSupportedSandwichChainAfterTargetedVerification()
		{
			GameDataCatalog catalog = CreateVerifiedFoodCatalog();

			using (GameSession session = CreateSession(Seed, true, false, false, false, false, catalog))
			{
				session.Characters.Get(NpcId).Needs.Change(NeedKind.Hunger, -50m);
				session.Queue.Advance(1);
				ActionExecution preparation = session.Actions.CurrentOf(NpcId);

				Assert.That(preparation.Command.ActionId, Is.EqualTo(FoodActionHandler.PrepareFoodActionId));
				Assert.That(preparation.DurationTicks, Is.EqualTo(10));
				Assert.That(session.Actions.NotifyArrived(preparation.ExecutionId), Is.True);
				session.Actions.Advance(10);
				Assert.That(session.Pantry.StockOf(StorageInstanceId).QuantityOf("sandwich"), Is.EqualTo(1));

				session.Queue.Advance(1);
				ActionExecution taking = session.Actions.CurrentOf(NpcId);
				Assert.That(taking.Command.ActionId, Is.EqualTo(FoodActionHandler.TakeFoodActionId));
				Assert.That(session.Actions.NotifyArrived(taking.ExecutionId), Is.True);
				session.Actions.Advance(3);

				session.Queue.Advance(1);
				ActionExecution eating = session.Actions.CurrentOf(NpcId);
				Assert.That(session.UtilityPlanner.TryGetLastDecision(NpcId, out UtilityDecision lastDecision), Is.True);
				UtilityCandidateEvaluation storeFood = lastDecision.Candidates.Single(candidate => candidate.Command.ActionId == FoodActionHandler.StoreFoodActionId);
				Assert.That(storeFood.Rejection, Is.EqualTo(UtilityCandidateRejection.ActionUnavailable));
				string candidateDetails = string.Join("; ", lastDecision.Candidates.Select(candidate => candidate.Command.ActionId + ":" + candidate.Rejection + "/" + candidate.Score + "/need=" + candidate.NeedFit + "/time=" + candidate.TimeCost));
				Assert.That(eating, Is.Not.Null, candidateDetails);
				Assert.That(eating.Command.ActionId, Is.EqualTo(FoodActionHandler.EatActionId));
				Assert.That(session.Actions.NotifyArrived(eating.ExecutionId), Is.True);
				session.Actions.Advance(25);
				Assert.That(session.Kitchen.CarriedFoodOf(NpcId), Is.Null);
			}
		}

		[Test]
		public void StarvingNpcWithAnEmptyFridgeTakesAndEatsLeftovers()
		{
			using (GameSession session = CreateSession(Seed, true, false, false, false, false, CreateVerifiedFoodCatalog()))
			{
				FoodStock stock = session.Pantry.StockOf(StorageInstanceId);
				Assert.That(stock.TryRemove("bread", 1) && stock.TryRemove("cheese", 1), Is.True);
				session.Characters.Get(NpcId).Needs.SetPoints(NeedKind.Hunger, 0m);

				session.Queue.Advance(1);
				ActionExecution taking = session.Actions.CurrentOf(NpcId);
				Assert.That(taking?.Command.ActionId, Is.EqualTo(FoodActionHandler.TakeFoodActionId));
				Assert.That(session.Actions.NotifyArrived(taking.ExecutionId), Is.True);
				session.Actions.Advance(taking.DurationTicks);
				Assert.That(session.Kitchen.CarriedFoodOf(NpcId), Is.EqualTo(FoodActionHandler.LeftoversFoodId));

				session.Queue.Advance(1);
				ActionExecution eating = session.Actions.CurrentOf(NpcId);
				Assert.That(eating?.Command.ActionId, Is.EqualTo(FoodActionHandler.EatActionId));
				Assert.That(session.Actions.NotifyArrived(eating.ExecutionId), Is.True);
				session.Actions.Advance(eating.DurationTicks);
				Assert.That(session.Characters.Get(NpcId).Needs.IsStarving, Is.False);
			}
		}

		[Test]
		public void Choose_DoesNotAutonomouslyStartStoreFoodOrWashDishesWithoutHouseholdTaskGoals()
		{
			GameDataCatalog catalog = CreateVerifiedFoodCatalog();

			using (GameSession session = CreateSession(Seed, true, false, false, false, false, catalog))
			{
				session.Objects.Register("object.kitchen_sink", "sink_kitchen", new[] { "slot.kitchen_sink" });
				session.Pantry.StockOf(StorageInstanceId).Add("sandwich", 1);
				Assert.That(session.Kitchen.TakeFood(NpcId, StorageInstanceId, "sandwich"), Is.EqualTo(TakeFoodStatus.Taken));
				Assert.That(session.Kitchen.ConsumeCarried(NpcId, WorldObject.NoHome), Is.Not.Null);

				UtilityDecision decision = session.UtilityPlanner.Choose(NpcId, session.Clock.Tick);
				UtilityCandidateEvaluation storeFood = decision.Candidates.Single(candidate => candidate.Command.ActionId == FoodActionHandler.StoreFoodActionId);
				UtilityCandidateEvaluation washDishes = decision.Candidates.Single(candidate => candidate.Command.ActionId == FoodActionHandler.WashDishesActionId);

				Assert.That(storeFood.Rejection, Is.EqualTo(UtilityCandidateRejection.ActionUnavailable));
				Assert.That(washDishes.Rejection, Is.EqualTo(UtilityCandidateRejection.ActionUnavailable));
			}
		}

		[Test]
		public void Choose_RejectsInaccessibleUnaffordableAndReservedCandidates()
		{
			using (GameSession session = CreateSession(Seed, false, false, false, true, true))
			{
				SubmitResult playerSleep = session.Actions.Submit(new ActionCommand(PlayerId, BedInstanceId, BedSlotId, "sleep"));
				Assert.That(playerSleep.Started, Is.True);

				UtilityDecision decision = session.UtilityPlanner.Choose(NpcId, session.Clock.Tick);

				Assert.That(decision.HasAction, Is.False);
				Assert.That(decision.IdleReason, Is.EqualTo(UtilityIdleReason.NoEligibleActions));
				Assert.That(decision.Candidates.Single(candidate => candidate.Command.ActionId == "locked_action").Rejection,
					Is.EqualTo(UtilityCandidateRejection.Inaccessible));
				Assert.That(decision.Candidates.Single(candidate => candidate.Command.ActionId == "paid_action").Rejection,
					Is.EqualTo(UtilityCandidateRejection.InsufficientFunds));
				Assert.That(decision.Candidates.Single(candidate => candidate.Command.ActionId == "sleep").Rejection,
					Is.EqualTo(UtilityCandidateRejection.SlotUnavailable));
			}
		}

		[Test]
		public void Choose_UsesStableNpcSeedForTiesAndRandomStreamRestoresAtomically()
		{
			UtilityDecision firstDecision;
			UtilityDecision secondDecision;

			using (GameSession first = CreateSession(Seed, false, false, true, false, false))
			{
				firstDecision = first.UtilityPlanner.Choose(NpcId, first.Clock.Tick);
			}

			using (GameSession second = CreateSession(Seed, false, false, true, false, false))
			{
				secondDecision = second.UtilityPlanner.Choose(NpcId, second.Clock.Tick);
			}

			Assert.That(firstDecision.Command.ActionId, Is.EqualTo(secondDecision.Command.ActionId));
			UtilityCandidateEvaluation[] closeCandidates = firstDecision.Candidates.Where(candidate => candidate.IsEligible).ToArray();
			Assert.That(closeCandidates.Length, Is.EqualTo(2));
			Assert.That(closeCandidates.All(candidate => candidate.TieBreakNoise > 0m && candidate.TieBreakNoise < 1m), Is.True);
			Assert.That(closeCandidates[0].Score, Is.Not.EqualTo(closeCandidates[1].Score));

			NpcRandomStreams streams = new NpcRandomStreams(Seed, new[] { NpcId, "actor.other" });
			NpcRandomStreamsSnapshot snapshot = streams.CaptureSnapshot();
			decimal expected = streams.ForActor(NpcId).NextUnit();
			NpcRandomStreams restored = new NpcRandomStreams(Seed, new[] { NpcId, "actor.other" });
			Assert.That(restored.TryRestoreSnapshot(snapshot), Is.True);
			Assert.That(restored.ForActor(NpcId).NextUnit(), Is.EqualTo(expected));

			NpcRandomStreams invalidTarget = new NpcRandomStreams(Seed, new[] { NpcId, "actor.other" });
			long originalState = invalidTarget.ForActor(NpcId).State;
			NpcRandomStreamsSnapshot invalidSnapshot = invalidTarget.CaptureSnapshot();
			invalidSnapshot.Streams[1].State = 0;

			Assert.That(invalidTarget.TryRestoreSnapshot(invalidSnapshot), Is.False);
			Assert.That(invalidTarget.ForActor(NpcId).State, Is.EqualTo(originalState));
		}

		[Test]
		public void RandomStreams_RejectsNullEmptyAndDuplicateActorIds()
		{
			Assert.Throws<ArgumentNullException>(() => new NpcRandomStreams(Seed, null));
			Assert.Throws<ArgumentException>(() => new NpcRandomStreams(Seed, new[] { string.Empty }));
			Assert.Throws<ArgumentException>(() => new NpcRandomStreams(Seed, new[] { " " }));
			Assert.Throws<ArgumentException>(() => new NpcRandomStreams(Seed, new[] { NpcId, NpcId }));
		}

		[Test]
		public void RandomStreams_ForActorRequiresConfiguredActor()
		{
			NpcRandomStreams streams = new NpcRandomStreams(Seed, new[] { NpcId });
			NpcRandomStream stream = streams.ForActor(NpcId);

			Assert.That(streams.ForActor(NpcId), Is.SameAs(stream));
			Assert.Throws<KeyNotFoundException>(() => streams.ForActor(null));
			Assert.Throws<KeyNotFoundException>(() => streams.ForActor("actor.missing"));
		}

		[Test]
		public void Queue_KeepsPreviousEligibleActionAcrossCloseCompletedCandidates()
		{
			using (GameSession session = CreateSession(Seed, false, false, true, false, false))
			{
				session.Characters.Get(NpcId).Needs.Change(NeedKind.Hunger, -50m);
				string selectedActionId = null;
				string selectedTargetId = null;

				for (int iteration = 0; iteration < 3; iteration++)
				{
					session.Queue.Advance(1);
					ActionExecution execution = session.Actions.CurrentOf(NpcId);

					Assert.That(execution, Is.Not.Null);

					if (selectedActionId == null)
					{
						selectedActionId = execution.Command.ActionId;
						selectedTargetId = execution.Command.TargetId;
					}
					else
					{
						Assert.That(execution.Command.ActionId, Is.EqualTo(selectedActionId));
						Assert.That(execution.Command.TargetId, Is.EqualTo(selectedTargetId));
					}

					Assert.That(session.Actions.NotifyArrived(execution.ExecutionId), Is.True);
					session.Actions.Advance(5);
				}
			}
		}

		[Test]
		public void SaveLoad_RestoresKeptChoiceWithNonPositiveScore()
		{
			using (GameSession session = CreateSession(Seed, false, false, true, false, false, startHour: 10))
			{
				Character npc = session.Characters.Get(NpcId);
				npc.Needs.SetPoints(NeedKind.Hunger, 10m);
				UtilityDecision first = session.UtilityPlanner.Choose(NpcId, session.Clock.Tick);
				npc.State.RecordAutonomyAction(first.Command.ActionId, first.Command.TargetId, first.Command.SlotId, session.Clock.Tick);
				UtilityDecision kept = session.UtilityPlanner.Choose(NpcId, session.Clock.Tick);

				Assert.That(kept.Command.ActionId, Is.EqualTo(first.Command.ActionId));
				Assert.That(kept.Selected.Score, Is.LessThanOrEqualTo(0m));

				SaveMetadata metadata = new SaveMetadata(Seed, "generator", "content", "build", "save.utility", "Utility session");
				bool restoreSucceeded = GameSession.TryCreateFromSnapshot(session.Catalog, session.CaptureSnapshot(metadata), out GameSession restored);

				Assert.That(restoreSucceeded, Is.True);
				restored.Dispose();
			}
		}

		[Test]
		public void SaveLoad_RestoresUtilityBreakdownAndNpcRandomState()
		{
			using (GameSession session = CreateSession(Seed, false, false, true, false, false))
			{
				UtilityDecision decision = session.UtilityPlanner.Choose(NpcId, session.Clock.Tick);
				NpcRandomStreamSnapshot expectedStream = session.RandomStreams.CaptureSnapshot().Streams.Single(stream => stream.ActorId == NpcId);
				SaveMetadata metadata = new SaveMetadata(Seed, "generator", "content", "build", "save.utility", "Utility session");
				GameSessionSnapshot snapshot = session.CaptureSnapshot(metadata);
				bool directRestoreSucceeded = GameSession.TryCreateFromSnapshot(session.Catalog, snapshot, out GameSession directRestore);
				Assert.That(directRestoreSucceeded, Is.True, "Direct snapshot restore");
				directRestore.Dispose();
				GameSessionSnapshot serialized = JsonUtility.FromJson<GameSessionSnapshot>(JsonUtility.ToJson(snapshot));
				Assert.That(serialized.NpcRandomStreams.Streams, Is.Not.Null);
				Assert.That(serialized.UtilityWeights.Need, Is.EqualTo(NpcUtilitySnapshotValue.UnitsPerValue));
				Assert.That(serialized.UtilityDecisions.Decisions, Is.Not.Null);

				bool serializedRestoreSucceeded = GameSession.TryCreateFromSnapshot(session.Catalog, serialized, out GameSession restored);
				Assert.That(serializedRestoreSucceeded, Is.True, "JSON snapshot restore");

				using (restored)
				{
					Assert.That(restored.RandomStreams.ForActor(NpcId).State, Is.EqualTo(expectedStream.State));
					Assert.That(restored.UtilityPlanner.TryGetLastDecision(NpcId, out UtilityDecision savedDecision), Is.True);
					Assert.That(savedDecision.Command.ActionId, Is.EqualTo(decision.Command.ActionId));
					Assert.That(savedDecision.Candidates.Count, Is.EqualTo(decision.Candidates.Count));
					Assert.That(savedDecision.GameTick, Is.EqualTo(decision.GameTick));
				}
			}
		}

		[Test]
		public void SaveLoad_RestoresNpcSessionBeforeItsFirstUtilityDecision()
		{
			using (GameSession session = CreateSession(Seed, false, false, true, false, false))
			{
				SaveMetadata metadata = new SaveMetadata(Seed, "generator", "content", "build", "save.new-npc", "New NPC session");
				GameSessionSnapshot snapshot = session.CaptureSnapshot(metadata);
				GameSessionSnapshot serialized = JsonUtility.FromJson<GameSessionSnapshot>(JsonUtility.ToJson(snapshot));

				Assert.That(GameSession.TryCreateFromSnapshot(session.Catalog, serialized, out GameSession restored), Is.True);

				using (restored)
				{
					Assert.That(restored.UtilityPlanner.TryGetLastDecision(NpcId, out UtilityDecision _), Is.False);
				}
			}
		}

		[Test]
		public void SaveLoad_AcceptsLegacySessionSnapshotWithoutNpcStreams()
		{
			GameSessionSettings settings = new GameSessionSettings(PlayerId, PlayerAccountId, 8, GameEdition.Full, 60, Seed);

			using (GameSession session = GameSession.StartNew(settings, CreateCatalog()))
			{
				SaveMetadata metadata = new SaveMetadata(Seed, "generator", "content", "build", "save.legacy", "Legacy session");
				GameSessionSnapshot snapshot = session.CaptureSnapshot(metadata);
				snapshot.NpcRandomStreams = null;
				snapshot.UtilityDecisions = null;
				snapshot.UtilityWeights = null;
				GameSessionSnapshot serialized = JsonUtility.FromJson<GameSessionSnapshot>(JsonUtility.ToJson(snapshot));

				Assert.That(GameSession.TryCreateFromSnapshot(session.Catalog, serialized, out GameSession restored), Is.True);
				restored.Dispose();
			}
		}

		[Test]
		public void SaveLoad_RestoresRecipeDrivenActiveCookingAndItsActionPlan()
		{
			using (GameSession session = CreateSession(Seed, true, false, false, false, false))
			{
				session.Characters.Get(NpcId).Needs.Change(NeedKind.Hunger, -50m);
				session.Queue.Advance(1);
				ActionExecution cooking = session.Actions.CurrentOf(NpcId);
				Assert.That(session.Actions.NotifyArrived(cooking.ExecutionId), Is.True);
				session.Actions.Advance(4);
				SaveMetadata metadata = new SaveMetadata(Seed, "generator", "content", "build", "save.cooking", "Cooking session");
				GameSessionSnapshot snapshot = session.CaptureSnapshot(metadata);
				bool directRestoreSucceeded = GameSession.TryCreateFromSnapshot(session.Catalog, snapshot, out GameSession directRestore);
				Assert.That(directRestoreSucceeded, Is.True, "Direct active-action snapshot restore");
				directRestore.Dispose();
				Assert.That(snapshot.Actions.ActiveActions[0].Execution.HasTravelRoute, Is.False);
				GameSessionSnapshot serialized = JsonUtility.FromJson<GameSessionSnapshot>(JsonUtility.ToJson(snapshot));
				Assert.That(serialized.Actions.ActiveActions[0].Execution.HasTravelRoute, Is.False);

				bool serializedRestoreSucceeded = GameSession.TryCreateFromSnapshot(session.Catalog, serialized, out GameSession restored);
				Assert.That(serializedRestoreSucceeded, Is.True, "JSON active-action snapshot restore");

				using (restored)
				{
					ActionExecution resumed = restored.Actions.CurrentOf(NpcId);
					Assert.That(resumed.DurationTicks, Is.EqualTo(10));
					Assert.That(resumed.PerformedTicks, Is.EqualTo(4));
					Assert.That(restored.Kitchen.TryGetActiveRun(resumed.ExecutionId, out CookingRun resumedCook), Is.True);
					Assert.That(resumedCook.PerformedTicks, Is.EqualTo(4));
					restored.Actions.Advance(6);
					Assert.That(restored.Pantry.StockOf(StorageInstanceId).QuantityOf("sandwich"), Is.EqualTo(1));
				}
			}
		}

		[Test]
		public void CancelCooking_ReleasesIngredientsAndRejectsAStaleArrival()
		{
			using (GameSession session = CreateSession(Seed, true, false, false, false, false))
			{
				session.Characters.Get(NpcId).Needs.Change(NeedKind.Hunger, -50m);
				session.Queue.Advance(1);
				ActionExecution cooking = session.Actions.CurrentOf(NpcId);
				Assert.That(session.Kitchen.AvailableOf(StorageInstanceId, "bread"), Is.Zero);
				Assert.That(session.Kitchen.AvailableOf(StorageInstanceId, "cheese"), Is.Zero);

				Assert.That(session.Actions.Cancel(NpcId), Is.True);
				Assert.That(session.Actions.NotifyArrived(cooking.ExecutionId), Is.False);
				Assert.That(session.Actions.CurrentOf(NpcId), Is.Null);
				Assert.That(session.Actions.SlotOwnerOf(CounterSlotId), Is.Null);
				Assert.That(session.Kitchen.AvailableOf(StorageInstanceId, "bread"), Is.EqualTo(1));
				Assert.That(session.Kitchen.AvailableOf(StorageInstanceId, "cheese"), Is.EqualTo(1));
				Assert.That(session.Pantry.StockOf(StorageInstanceId).QuantityOf("sandwich"), Is.Zero);
			}
		}

		private static GameSession CreateSession(
			long seed,
			bool includeStorage,
			bool includeQuick,
			bool includeTies,
			bool includePaidAccessCases,
			bool includeOccupiedBed,
			GameDataCatalog catalog = null,
			int startHour = 8)
		{
			GameSessionSettings settings = new GameSessionSettings(
				PlayerId,
				PlayerAccountId,
				startHour,
				GameEdition.Full,
				60,
				seed,
				new[] { NpcId },
				CreateWeights());
			CharacterDefinition[] characters =
			{
				new CharacterDefinition(PlayerId, "Player", CharacterDefinition.UnassignedAppearanceId, new string[0], new string[0], new string[0]),
				new CharacterDefinition(NpcId, "NPC", CharacterDefinition.UnassignedAppearanceId, new[] { "creative" }, new string[0], new[] { "cooking" })
			};
			GameDataCatalog sessionCatalog = catalog ?? CreateCatalog();
			GameSession session = GameSession.StartNew(settings, sessionCatalog, characters);

			if (includeStorage)
			{
				session.Objects.Register(StorageInstanceId, "fridge_basic", new[] { FridgeSlotId });
				session.Objects.Register(CounterInstanceId, "counter_basic", new[] { CounterSlotId });
				session.Objects.Register(PlateInstanceId, "table_basic", new[] { PlateSlotId });
				session.Pantry.Register(StorageInstanceId, 10);
				session.Kitchen.AddStartingStock(StorageInstanceId, new[]
				{
					new KeyValuePair<string, int>("bread", 1),
					new KeyValuePair<string, int>("cheese", 1)
				});
			}

			if (includeQuick)
			{
				session.Objects.Register(QuickInstanceId, "quick_station", new[] { QuickSlotId });
			}

			if (includeTies)
			{
				session.Objects.Register("object.tie.a", "tie_station_a", new[] { "slot.tie.a" });
				session.Objects.Register("object.tie.b", "tie_station_b", new[] { "slot.tie.b" });
			}

			if (includePaidAccessCases)
			{
				session.Objects.Register(LockedInstanceId, "locked_station", new[] { LockedSlotId }, WorldObjectAccess.Inaccessible);
				session.Objects.Register(PaidInstanceId, "paid_station", new[] { PaidSlotId });
			}

			if (includeOccupiedBed)
			{
				session.Objects.Register(BedInstanceId, "bed_basic", new[] { BedSlotId });
			}

			return session;
		}

		private static NpcUtilityPlanner CreatePlanner(GameSession session, InvalidPlannerConstructorArgument invalidArgument)
		{
			return new NpcUtilityPlanner(
				invalidArgument == InvalidPlannerConstructorArgument.Catalog ? null : session.Catalog,
				invalidArgument == InvalidPlannerConstructorArgument.Characters ? null : session.Characters,
				invalidArgument == InvalidPlannerConstructorArgument.Objects ? null : session.Objects,
				invalidArgument == InvalidPlannerConstructorArgument.Actions ? null : session.Actions,
				invalidArgument == InvalidPlannerConstructorArgument.Ledger ? null : session.Ledger,
				invalidArgument == InvalidPlannerConstructorArgument.RandomStreams ? null : session.RandomStreams,
				invalidArgument == InvalidPlannerConstructorArgument.Edition ? (GameEdition)(-1) : GameEdition.Full,
				invalidArgument == InvalidPlannerConstructorArgument.Weights ? null : CreateWeights(),
				invalidArgument == InvalidPlannerConstructorArgument.RepetitionCooldownTicks ? -1 : 0);
		}

		private static GameDataCatalog CreateVerifiedFoodCatalog()
		{
			string[] guids = AssetDatabase.FindAssets("t:GameDataDefinitionsAsset");
			Assert.That(guids.Length, Is.EqualTo(1));
			string assetPath = AssetDatabase.GUIDToAssetPath(guids[0]);
			GameDataDefinitionsAsset imported = AssetDatabase.LoadAssetAtPath<GameDataDefinitionsAsset>(assetPath);
			Assert.That(imported, Is.Not.Null);
			Assert.That(imported.IsUntouchedImportedAsset, Is.True);
			GameDataCatalog catalog = GameDataDefinitionLoader.Load(imported);

			Assert.That(catalog.TryGetAction(FoodActionHandler.EatActionId, out ActionDefinition eat), Is.True);
			Assert.That(eat.Status, Is.EqualTo(ContentStatus.Implemented));
			Assert.That(catalog.TryGetAction(FoodActionHandler.PrepareFoodActionId, out ActionDefinition prepareFood), Is.True);
			Assert.That(prepareFood.Status, Is.EqualTo(ContentStatus.Implemented));
			Assert.That(catalog.TryGetRecipe("make_sandwich", out RecipeDefinition recipe), Is.True);
			Assert.That(recipe.Status, Is.EqualTo(ContentStatus.Implemented));
			Assert.That(recipe.ActionId, Is.EqualTo(FoodActionHandler.PrepareFoodActionId));

			return catalog;
		}

		private static GameDataCatalog CreateCatalog()
		{
			ActionDefinition[] actions =
			{
				new ActionDefinition("quick_snack", 2, "hunger:+25", "", "", "", "", "", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition("quick_a", 5, "hunger:+20", "", "", "", "", "", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition("quick_b", 5, "hunger:+21", "", "", "", "", "", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(FoodActionHandler.PrepareFoodActionId, 10, "recipe_progress", "", "", "cooking", "counter", "prepare food", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(FoodActionHandler.TakeFoodActionId, 1, "none", "", "", "", "", "", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(FoodActionHandler.EatActionId, 1, "hunger:food_value", "", "", "", "", "", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition("sleep", 10, "energy:+85", "", "", "", "", "", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition("paid_action", 1, "hunger:+10", "", "", "", "", "", EditionAvailability.AllEditions, ContentStatus.Implemented, 60000),
				new ActionDefinition("locked_action", 1, "fun:+10", "", "", "", "", "", EditionAvailability.AllEditions, ContentStatus.Implemented)
			};
			ItemDefinition[] items =
			{
				Item("fridge_basic", FoodActionHandler.TakeFoodActionId),
				Item("counter_basic", FoodActionHandler.PrepareFoodActionId),
				Item("table_basic", FoodActionHandler.EatActionId),
				Item("quick_station", "quick_snack"),
				Item("tie_station_a", "quick_a"),
				Item("tie_station_b", "quick_b"),
				Item("bed_basic", "sleep"),
				Item("paid_station", "paid_action"),
				Item("locked_station", "locked_action")
			};
			FoodDefinition[] food =
			{
				new FoodDefinition("bread", "ingredient", 0, 12m, null, EditionAvailability.AllEditions),
				new FoodDefinition("cheese", "ingredient", 0, 10m, null, EditionAvailability.AllEditions),
				new FoodDefinition("sandwich", "meal", 0, 35m, null, EditionAvailability.AllEditions)
			};
			RecipeDefinition[] recipes =
			{
				new RecipeDefinition(
					"make_sandwich",
					new[] { new RecipeIngredient("bread", 1), new RecipeIngredient("cheese", 1) },
					new[] { new RecipeIngredient("sandwich", 1) },
					0,
					10m,
					new[] { "counter_basic" },
					EditionAvailability.AllEditions,
					ContentStatus.Implemented,
					FoodActionHandler.PrepareFoodActionId)
			};
			List<ParameterDefinition> parameters = new List<ParameterDefinition>
			{
				Parameter("needs", "hunger_decay", 3m, "points"),
				Parameter("needs", "energy_decay", 4m, "points"),
				Parameter("needs", "hygiene_decay", 2.5m, "points"),
				Parameter("needs", "social_decay", 2m, "points"),
				Parameter("needs", "fun_decay", 2.5m, "points"),
				Parameter("needs", "warning_threshold", 30m, "points"),
				Parameter("needs", "critical_threshold", 15m, "points"),
				Parameter("needs", "initial_value", 75m, "points"),
				Parameter("economy", "minor_units_per_unit", 100m, "minor_units/unit"),
				Parameter("economy", "start_cash", 500m, "units")
			};

			return new GameDataCatalog(items, food, recipes, actions, parameters);
		}

		private static ItemDefinition Item(string id, params string[] actionIds)
		{
			return new ItemDefinition(id, "furniture", 0, 1, 0, 1m, 1m, "floor", actionIds, EditionAvailability.AllEditions);
		}

		private static ParameterDefinition Parameter(string system, string key, decimal value, string unit)
		{
			return new ParameterDefinition(system, key, value, unit, "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "test_fixture");
		}

		private static NpcUtilityWeights CreateWeights()
		{
			return new NpcUtilityWeights(1m, 1m, 1m, 1m, 1m, 1m, 1m, 1m, 1m);
		}

		private sealed class FixedTravelRouteProvider : ITravelRouteProvider
		{
			public bool TryCreateRoute(string actorId, WorldPosition origin, WorldPosition destination, out TravelRoute route)
			{
				route = new TravelRoute(new[] { origin, destination }, 1f);

				return true;
			}
		}
	}
}