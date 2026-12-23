using System;
using System.Collections.Generic;
using LifeSim.Application.Simulation;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Knowledge;
using LifeSim.Gameplay.Relationships;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class InteractionCoreTests
	{
		private const string ActorA = "actor.a";
		private const string ActorB = "actor.b";
		private const string BedTarget = "bed_basic";
		private const string SofaTarget = "sofa_basic";
		private const string SleepId = "sleep";
		private const string SitId = "sit";
		private const string BedSlot = "slot.bed.0";
		private const string SofaSlot = "slot.sofa.0";
		private const int SleepTicks = 80;
		private const int ApproachTimeout = 300;

		private const int SitTicks = 60;

		private int _executionSequence;

		private static ActionDefinition Sleep()
		{
			return new ActionDefinition(SleepId, SleepTicks, "energy:+85", "", "", "none", "bed", "", EditionAvailability.AllEditions, ContentStatus.Implemented);
		}

		private static ActionDefinition Sit()
		{
			return new ActionDefinition(SitId, SitTicks, "comfort:+2", "", "", "none", "seat", "", EditionAvailability.AllEditions, ContentStatus.Implemented);
		}

		private static WorldObjectRegistry Objects()
		{
			return ActionTestWorld.Objects((BedTarget, BedSlot), (SofaTarget, SofaSlot));
		}

		private static ActionService CreateService(out CharacterRegistry characters, int approachTimeout = ApproachTimeout)
		{
			characters = ActionTestWorld.Characters(ActorA, ActorB);

			return new ActionService(ActionTestWorld.Catalog(Sleep(), Sit()), characters, Objects(), GameEdition.Full, approachTimeout);
		}

		private static ActionService CreateSocialService()
		{
			ActionDefinition greet = new ActionDefinition(
				SocialActionHandler.GreetActionId,
				3,
				"social:+2",
				"communication",
				string.Empty,
				string.Empty,
				"character",
				"wave",
				EditionAvailability.AllEditions,
				ContentStatus.Implemented);
			GameDataCatalog catalog = ActionTestWorld.Catalog(greet);
			CharacterRegistry characters = ActionTestWorld.Characters(ActorA, ActorB);
			WorldObjectRegistry objects = ActionTestWorld.Objects();
			RelationshipService relationships = new RelationshipService(characters);
			WorldFactRegistry facts = new WorldFactRegistry(characters);
			KnowledgeService knowledge = new KnowledgeService(characters, facts);
			SocialActionHandler socialActions = new SocialActionHandler(
				catalog,
				characters,
				objects,
				relationships,
				facts,
				knowledge,
				GameEdition.Full,
				() => 0);

			return new ActionService(catalog, characters, objects, GameEdition.Full, socialActionHandler: socialActions);
		}

		private static ActionService CreateTravelService(ITravelRouteProvider routeProvider)
		{
			GameDataCatalog catalog = ActionTestWorld.ItemCatalog(BedTarget);
			CharacterRegistry characters = ActionTestWorld.Characters(ActorA, ActorB);
			characters.Get(ActorA).State.SetPosition(new WorldPosition(0f, 0f, 0f));
			WorldObjectRegistry objects = new WorldObjectRegistry(catalog);
			objects.Register(BedTarget, BedTarget, new[] { BedSlot }, approachPosition: new WorldPosition(3f, 0f, 0f));

			return new ActionService(catalog, characters, objects, GameEdition.Full, travelRouteProvider: routeProvider);
		}

		private string NextExecutionId()
		{
			return "exec.test." + (++_executionSequence);
		}

		private static ActionCommand SleepBy(string actor)
		{
			return new ActionCommand(actor, BedTarget, BedSlot, SleepId);
		}

		private static ActionCommand SitBy(string actor)
		{
			return new ActionCommand(actor, SofaTarget, SofaSlot, SitId);
		}

		[Test]
		public void TextKeys_BuildCatalogKeysFromIds()
		{
			Assert.AreEqual("action.take_food.name", LifeSim.Gameplay.Content.ContentTextKeys.Name("action", "take_food"));
			Assert.AreEqual("common.buy", LifeSim.Gameplay.Content.ContentTextKeys.Name("action", "buy_food"));
			Assert.AreEqual("item.bed_basic.name", LifeSim.Gameplay.Content.ContentTextKeys.Name("item", "bed_basic"));
			Assert.AreEqual(LifeSim.Gameplay.Content.ContentTextKeys.Name("action", SleepId), Sleep().NameKey);
		}

		[Test]
		public void CharacterRegistry_ConstructorRejectsNullNeedsRules()
		{
			Assert.Throws<ArgumentNullException>(() => new CharacterRegistry(null));
		}

		[Test]
		public void Execution_RejectsInvalidInputs()
		{
			SlotReservations reservations = new SlotReservations();
			ActionDefinition instant = new ActionDefinition(SleepId, 0, "none", "", "", "none", "bed", "", EditionAvailability.AllEditions, ContentStatus.Implemented);

			Assert.Throws<ArgumentException>(() => ActionExecution.TryStart("", SleepBy(ActorA), Sleep(), ApproachTimeout, reservations, out ActionExecution _, out ActionFailure _));
			Assert.Throws<ArgumentNullException>(() => ActionExecution.TryStart("e", SleepBy(ActorA), null, ApproachTimeout, reservations, out ActionExecution _, out ActionFailure _));
			Assert.Throws<ArgumentException>(() => ActionExecution.TryStart("e", SleepBy(ActorA), instant, ApproachTimeout, reservations, out ActionExecution _, out ActionFailure _));
			Assert.Throws<ArgumentOutOfRangeException>(() => ActionExecution.TryStart("e", SleepBy(ActorA), Sleep(), 0, reservations, out ActionExecution _, out ActionFailure _));
			Assert.AreEqual(0, reservations.Count);
		}

		[TestCase(ActionFailure.None)]
		[TestCase((ActionFailure)int.MaxValue)]
		public void Execution_FailRejectsInvalidFailureReasons(ActionFailure failure)
		{
			SlotReservations reservations = new SlotReservations();
			Assert.IsTrue(ActionExecution.TryStart(NextExecutionId(), SleepBy(ActorA), Sleep(), ApproachTimeout, reservations, out ActionExecution execution, out ActionFailure _));

			Assert.Throws<ArgumentOutOfRangeException>(() => execution.Fail(failure));

			Assert.AreEqual(ActionStage.Approach, execution.Stage);
			Assert.AreEqual(ActionOutcome.None, execution.Outcome);
			Assert.AreEqual(execution.ExecutionId, reservations.OwnerOf(BedSlot));
		}

		[Test]
		public void Command_RejectsEmptyIds()
		{
			Assert.Throws<ArgumentException>(() => new ActionCommand("", "t", "s", "a"));
			Assert.Throws<ArgumentException>(() => new ActionCommand("a", "", "s", "a"));
			Assert.Throws<ArgumentException>(() => new ActionCommand("a", "t", "", "a"));
			Assert.Throws<ArgumentException>(() => new ActionCommand("a", "t", "s", ""));
		}

		[Test]
		public void CreateSocial_RejectsNullSocialRequest()
		{
			ActionReservation reservation = new ActionReservation(SofaTarget, SofaSlot);

			Assert.Throws<ArgumentNullException>(() => ActionCommand.CreateSocial(
				ActorA,
				new[] { reservation },
				SocialActionHandler.GreetActionId,
				null));
		}

		[Test]
		public void CreateSocial_CreatesCommandFromMinimumValidInputs()
		{
			ActionReservation reservation = new ActionReservation(SofaTarget, SofaSlot);
			SocialActionRequest request = new SocialActionRequest(new[] { ActorB });
			ActionCommand command = ActionCommand.CreateSocial(
				ActorA,
				new[] { reservation },
				SocialActionHandler.GreetActionId,
				request);

			Assert.AreEqual(ActorA, command.ActorId);
			Assert.AreEqual(SofaTarget, command.TargetId);
			Assert.AreEqual(SofaSlot, command.SlotId);
			Assert.AreEqual(SocialActionHandler.GreetActionId, command.ActionId);
			Assert.AreSame(request, command.SocialRequest);
			Assert.IsNull(command.PurchaseRequest);
			Assert.AreEqual(1, command.Reservations.Count);
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void Reservation_RejectsEmptyTargetId(string targetId)
		{
			Assert.Throws<ArgumentException>(() => new ActionReservation(targetId, SofaSlot));
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void Reservation_RejectsEmptySlotId(string slotId)
		{
			Assert.Throws<ArgumentException>(() => new ActionReservation(SofaTarget, slotId));
		}

		[Test]
		public void Reservations_AllowOneOwnerPerSlot()
		{
			SlotReservations reservations = new SlotReservations();

			Assert.IsTrue(reservations.TryReserve(BedSlot, ActorA));
			Assert.IsTrue(reservations.TryReserve(BedSlot, ActorA));
			Assert.IsFalse(reservations.TryReserve(BedSlot, ActorB));
			Assert.AreEqual(ActorA, reservations.OwnerOf(BedSlot));
			Assert.AreEqual(1, reservations.Count);
		}

		[Test]
		public void Reservations_ReleaseOnlyByOwnerAndIdempotent()
		{
			SlotReservations reservations = new SlotReservations();
			reservations.TryReserve(BedSlot, ActorA);

			Assert.IsFalse(reservations.Release(BedSlot, ActorB));
			Assert.IsTrue(reservations.Release(BedSlot, ActorA));
			Assert.IsFalse(reservations.Release(BedSlot, ActorA));
			Assert.IsNull(reservations.OwnerOf(BedSlot));
			Assert.IsTrue(reservations.TryReserve(BedSlot, ActorB));
		}

		[Test]
		public void Reservations_GroupReservationIsAtomicAndReleaseIsIdempotent()
		{
			SlotReservations reservations = new SlotReservations();
			ActionReservation[] group =
			{
				new ActionReservation(BedTarget, BedSlot),
				new ActionReservation(SofaTarget, SofaSlot)
			};

			Assert.IsTrue(reservations.TryReserve(SofaSlot, "exec.other"));
			Assert.IsFalse(reservations.TryReserve(group, "exec.group"));
			Assert.IsNull(reservations.OwnerOf(BedSlot));
			Assert.AreEqual("exec.other", reservations.OwnerOf(SofaSlot));

			Assert.IsTrue(reservations.Release(SofaSlot, "exec.other"));
			Assert.IsTrue(reservations.TryReserve(group, "exec.group"));
			Assert.AreEqual("exec.group", reservations.OwnerOf(BedSlot));
			Assert.AreEqual("exec.group", reservations.OwnerOf(SofaSlot));
			Assert.IsTrue(reservations.Release(group, "exec.group"));
			Assert.IsFalse(reservations.Release(group, "exec.group"));
			Assert.AreEqual(0, reservations.Count);
		}

		[Test]
		public void ExecutionSnapshot_RestoresGroupedAndLegacyReservations()
		{
			ActionCommand grouped = new ActionCommand(ActorA, new[]
			{
				new ActionReservation(BedTarget, BedSlot),
				new ActionReservation(SofaTarget, SofaSlot)
			}, SleepId);
			SlotReservations originalReservations = new SlotReservations();
			ActionExecution.TryStart("exec.group", grouped, Sleep(), ApproachTimeout, originalReservations, out ActionExecution execution, out ActionFailure _);
			ActionExecutionSnapshot snapshot = execution.CaptureSnapshot();
			SlotReservations restoredReservations = new SlotReservations();

			Assert.IsTrue(ActionExecution.TryRestoreSnapshot(snapshot, Sleep(), restoredReservations, out ActionExecution restored));
			Assert.AreEqual("exec.group", restoredReservations.OwnerOf(BedSlot));
			Assert.AreEqual("exec.group", restoredReservations.OwnerOf(SofaSlot));

			snapshot.Reservations = null;
			SlotReservations legacyReservations = new SlotReservations();

			Assert.IsTrue(ActionExecution.TryRestoreSnapshot(snapshot, Sleep(), legacyReservations, out ActionExecution legacy));
			Assert.AreEqual("exec.group", legacyReservations.OwnerOf(BedSlot));
			Assert.IsNull(legacyReservations.OwnerOf(SofaSlot));
		}

		[Test]
		public void Execution_StartReservesSlotAndRejectsSecondActor()
		{
			SlotReservations reservations = new SlotReservations();

			Assert.IsTrue(ActionExecution.TryStart(NextExecutionId(), SleepBy(ActorA), Sleep(), ApproachTimeout, reservations, out ActionExecution first, out ActionFailure firstFailure));
			Assert.AreEqual(ActionFailure.None, firstFailure);
			Assert.AreEqual(ActionStage.Approach, first.Stage);

			Assert.IsFalse(ActionExecution.TryStart(NextExecutionId(), SleepBy(ActorB), Sleep(), ApproachTimeout, reservations, out ActionExecution second, out ActionFailure secondFailure));
			Assert.IsNull(second);
			Assert.AreEqual(ActionFailure.SlotOccupied, secondFailure);
			Assert.AreEqual(first.ExecutionId, reservations.OwnerOf(BedSlot));
		}

		[Test]
		public void Execution_RejectsMismatchedDefinition()
		{
			SlotReservations reservations = new SlotReservations();

			Assert.Throws<ArgumentException>(() => ActionExecution.TryStart(NextExecutionId(), SleepBy(ActorA), Sit(), ApproachTimeout, reservations, out ActionExecution _, out ActionFailure _));
			Assert.AreEqual(0, reservations.Count);
		}

		[TestCase(1)]
		[TestCase(7)]
		[TestCase(SleepTicks)]
		public void Execution_CompletesAfterDurationRegardlessOfChunking(int chunk)
		{
			SlotReservations reservations = new SlotReservations();
			ActionExecution.TryStart(NextExecutionId(), SleepBy(ActorA), Sleep(), ApproachTimeout, reservations, out ActionExecution execution, out ActionFailure _);
			execution.NotifyArrived();
			int fed = 0;

			while (execution.Stage == ActionStage.Perform)
			{
				execution.Advance(chunk);
				fed += chunk;
			}

			Assert.AreEqual(ActionStage.Commit, execution.Stage);
			Assert.AreEqual(execution.ExecutionId, reservations.OwnerOf(BedSlot));
			Assert.IsTrue(execution.Complete());
			Assert.AreEqual(ActionOutcome.Completed, execution.Outcome);
			Assert.GreaterOrEqual(fed, SleepTicks);
			Assert.Less(fed, SleepTicks + chunk);
			Assert.AreEqual(1f, execution.PerformProgress);
			Assert.IsNull(reservations.OwnerOf(BedSlot));
		}

		[Test]
		public void Execution_ProgressGrowsOnlyWhilePerforming()
		{
			SlotReservations reservations = new SlotReservations();
			ActionExecution.TryStart(NextExecutionId(), SleepBy(ActorA), Sleep(), ApproachTimeout, reservations, out ActionExecution execution, out ActionFailure _);

			execution.Advance(50);
			Assert.AreEqual(0f, execution.PerformProgress);

			execution.NotifyArrived();
			execution.Advance(SleepTicks / 2);
			Assert.AreEqual(0.5f, execution.PerformProgress, 0.0001f);
		}

		[Test]
		public void Execution_ArrivalResetsStageTicks()
		{
			SlotReservations reservations = new SlotReservations();
			ActionExecution.TryStart(NextExecutionId(), SleepBy(ActorA), Sleep(), ApproachTimeout, reservations, out ActionExecution execution, out ActionFailure _);

			execution.Advance(ApproachTimeout - 1);
			execution.NotifyArrived();
			execution.Advance(SleepTicks - 1);

			Assert.AreEqual(ActionStage.Perform, execution.Stage);

			execution.Advance(1);

			Assert.AreEqual(ActionStage.Commit, execution.Stage);
			Assert.IsTrue(execution.Complete());
			Assert.AreEqual(ActionOutcome.Completed, execution.Outcome);
		}

		[Test]
		public void Execution_ApproachTimeoutFailsAndReleasesSlot()
		{
			SlotReservations reservations = new SlotReservations();
			ActionExecution.TryStart(NextExecutionId(), SleepBy(ActorA), Sleep(), ApproachTimeout, reservations, out ActionExecution execution, out ActionFailure _);

			execution.Advance(ApproachTimeout);

			Assert.AreEqual(ActionStage.Finished, execution.Stage);
			Assert.AreEqual(ActionOutcome.Failed, execution.Outcome);
			Assert.AreEqual(ActionFailure.ApproachTimeout, execution.Failure);
			Assert.IsNull(reservations.OwnerOf(BedSlot));
		}

		[Test]
		public void Execution_UnreachableFailsOnlyDuringApproach()
		{
			SlotReservations reservations = new SlotReservations();
			ActionExecution.TryStart(NextExecutionId(), SleepBy(ActorA), Sleep(), ApproachTimeout, reservations, out ActionExecution execution, out ActionFailure _);
			execution.NotifyArrived();

			execution.NotifyUnreachable();

			Assert.AreEqual(ActionStage.Perform, execution.Stage);

			ActionExecution.TryStart(NextExecutionId(), SitBy(ActorA), Sit(), ApproachTimeout, reservations, out ActionExecution other, out ActionFailure _);
			other.NotifyUnreachable();

			Assert.AreEqual(ActionOutcome.Failed, other.Outcome);
			Assert.AreEqual(ActionFailure.Unreachable, other.Failure);
			Assert.IsNull(reservations.OwnerOf(SofaSlot));
		}

		[TestCase(0)]
		[TestCase(1)]
		public void Execution_CancelInAnyStageReleasesSlot(int stage)
		{
			SlotReservations reservations = new SlotReservations();
			ActionExecution.TryStart(NextExecutionId(), SleepBy(ActorA), Sleep(), ApproachTimeout, reservations, out ActionExecution execution, out ActionFailure _);

			if (stage == 1)
			{
				execution.NotifyArrived();
				execution.Advance(10);
			}

			execution.Cancel();

			Assert.AreEqual(ActionStage.Finished, execution.Stage);
			Assert.AreEqual(ActionOutcome.Cancelled, execution.Outcome);
			Assert.IsNull(reservations.OwnerOf(BedSlot));
		}

		[Test]
		public void Execution_FinishIsIdempotentAndCommitsOnce()
		{
			SlotReservations reservations = new SlotReservations();
			ActionExecution.TryStart(NextExecutionId(), SleepBy(ActorA), Sleep(), ApproachTimeout, reservations, out ActionExecution execution, out ActionFailure _);
			execution.NotifyArrived();
			execution.Advance(SleepTicks);
			Assert.IsTrue(execution.Complete());
			Assert.AreEqual(ActionOutcome.Completed, execution.Outcome);

			reservations.TryReserve(BedSlot, ActorB);
			execution.Cancel();
			execution.Advance(500);
			execution.NotifyUnreachable();
			Assert.IsFalse(execution.NotifyArrived());

			Assert.AreEqual(ActionOutcome.Completed, execution.Outcome);
			Assert.AreEqual(ActorB, reservations.OwnerOf(BedSlot));
		}

		[Test]
		public void Execution_RejectsNegativeTicks()
		{
			SlotReservations reservations = new SlotReservations();
			ActionExecution.TryStart(NextExecutionId(), SleepBy(ActorA), Sleep(), ApproachTimeout, reservations, out ActionExecution execution, out ActionFailure _);

			Assert.Throws<ArgumentOutOfRangeException>(() => execution.Advance(-1));
		}

		[Test]
		public void Accumulator_ConvertsSecondsToTicksWithoutDrift()
		{
			FixedTickAccumulator accumulator = new FixedTickAccumulator(10);
			int total = 0;

			for (int frame = 0; frame < 600; frame++)
			{
				total += accumulator.Advance(1f / 60f);
			}

			Assert.AreEqual(100, total, 1);
		}

		[TestCase(30)]
		[TestCase(144)]
		public void Accumulator_TotalTicksIndependentOfFrameRate(int fps)
		{
			FixedTickAccumulator accumulator = new FixedTickAccumulator(10);
			int total = 0;

			for (int frame = 0; frame < fps * 5; frame++)
			{
				total += accumulator.Advance(1f / fps);
			}

			Assert.AreEqual(50, total, 1);
		}

		[Test]
		public void Accumulator_IgnoresInvalidDeltaAndRejectsInvalidRate()
		{
			FixedTickAccumulator accumulator = new FixedTickAccumulator(10);

			Assert.AreEqual(0, accumulator.Advance(-1f));
			Assert.AreEqual(0, accumulator.Advance(float.NaN));
			Assert.AreEqual(0, accumulator.Advance(float.PositiveInfinity));
			Assert.AreEqual(5, accumulator.Advance(0.5f));
			Assert.Throws<ArgumentOutOfRangeException>(() => new FixedTickAccumulator(0));
		}

		[Test]
		public void Accumulator_ResetClearsFractionalRemainder()
		{
			FixedTickAccumulator accumulator = new FixedTickAccumulator(10);

			Assert.AreEqual(0, accumulator.Advance(0.05f));
			accumulator.Reset();
			Assert.AreEqual(0, accumulator.Advance(0.05f));
			Assert.AreEqual(1, accumulator.Advance(0.05f));
		}

		[Test]
		public void Service_SubmitStartsAndPublishesStages()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			int changes = 0;
			service.ExecutionChanged += _ => changes++;

			SubmitResult result = service.Submit(SleepBy(ActorA));

			Assert.IsTrue(result.Started);
			Assert.AreSame(result.Execution, service.CurrentOf(ActorA));
			Assert.AreSame(result.Execution, service.Find(result.Execution.ExecutionId));
			Assert.AreEqual(1, changes);

			Assert.IsTrue(service.NotifyArrived(result.Execution.ExecutionId));
			Assert.AreEqual(ActionStage.Perform, result.Execution.Stage);
			Assert.IsTrue(service.IsPerforming(ActorA, SleepId));
			Assert.AreEqual(2, changes);

			service.Advance(SleepTicks);
			Assert.AreEqual(ActionOutcome.Completed, result.Execution.Outcome);
			Assert.AreEqual(3, changes);
			Assert.IsNull(service.CurrentOf(ActorA));
			Assert.IsNull(service.Find(result.Execution.ExecutionId));
			Assert.IsNull(service.SlotOwnerOf(BedSlot));
			Assert.AreEqual(1, service.CommittedEffectCount);
		}

		[Test]
		public void Service_AssignsUniqueExecutionIds()
		{
			ActionService service = CreateService(out CharacterRegistry _);

			string first = service.Submit(SleepBy(ActorA)).Execution.ExecutionId;
			string second = service.Submit(SleepBy(ActorA)).Execution.ExecutionId;
			string third = service.Submit(SitBy(ActorB)).Execution.ExecutionId;

			Assert.That(new[] { first, second, third }, Is.Unique);
		}

		[Test]
		public void Service_RejectsOccupiedSlotWithoutTouchingCurrentAction()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			ActionExecution sleeping = service.Submit(SleepBy(ActorA)).Execution;
			ActionExecution sitting = service.Submit(SitBy(ActorB)).Execution;

			SubmitResult result = service.Submit(SleepBy(ActorB));

			Assert.IsFalse(result.Started);
			Assert.AreEqual(ActionFailure.SlotOccupied, result.Failure);
			Assert.AreSame(sitting, service.CurrentOf(ActorB));
			Assert.AreEqual(ActionOutcome.None, sitting.Outcome);
			Assert.AreEqual(sleeping.ExecutionId, service.SlotOwnerOf(BedSlot));
			Assert.AreEqual(sitting.ExecutionId, service.SlotOwnerOf(SofaSlot));
		}

		[Test]
		public void Service_GroupReservationsFailAtomicallyAndTargetRemovalReleasesEverySlot()
		{
			CharacterRegistry characters = ActionTestWorld.Characters(ActorA, ActorB);
			WorldObjectRegistry objects = ActionTestWorld.Objects((BedTarget, BedSlot), ("bed.extra", "slot.bed.extra"));
			ActionService service = new ActionService(ActionTestWorld.Catalog(Sleep()), characters, objects, GameEdition.Full);
			ActionExecution blocking = service.Submit(new ActionCommand(ActorB, "bed.extra", "slot.bed.extra", SleepId)).Execution;
			ActionCommand grouped = new ActionCommand(ActorA, new[]
			{
				new ActionReservation(BedTarget, BedSlot),
				new ActionReservation("bed.extra", "slot.bed.extra")
			}, SleepId);

			SubmitResult rejected = service.Submit(grouped);

			Assert.AreEqual(ActionFailure.SlotOccupied, rejected.Failure);
			Assert.IsNull(service.SlotOwnerOf(BedSlot));
			Assert.AreEqual(blocking.ExecutionId, service.SlotOwnerOf("slot.bed.extra"));

			service.Cancel(ActorB);
			ActionExecution cancelled = service.Submit(grouped).Execution;
			Assert.IsTrue(service.Cancel(ActorA));
			Assert.AreEqual(ActionOutcome.Cancelled, cancelled.Outcome);
			Assert.IsNull(service.SlotOwnerOf(BedSlot));
			Assert.IsNull(service.SlotOwnerOf("slot.bed.extra"));

			ActionExecution execution = service.Submit(grouped).Execution;

			Assert.AreEqual(execution.ExecutionId, service.SlotOwnerOf(BedSlot));
			Assert.AreEqual(execution.ExecutionId, service.SlotOwnerOf("slot.bed.extra"));
			Assert.IsTrue(objects.Remove("bed.extra"));
			Assert.AreEqual(ActionOutcome.Cancelled, execution.Outcome);
			Assert.IsNull(service.SlotOwnerOf(BedSlot));
			Assert.IsNull(service.SlotOwnerOf("slot.bed.extra"));
		}

		[Test]
		public void Service_RejectedCommandNeverCancelsTheRunningAction()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			ActionExecution sleeping = service.Submit(SleepBy(ActorA)).Execution;

			Assert.AreEqual(ActionFailure.UnknownActor, service.Submit(SitBy("actor.ghost")).Failure);
			Assert.AreEqual(ActionFailure.UnknownAction, service.Submit(new ActionCommand(ActorA, SofaTarget, SofaSlot, "ghost")).Failure);

			Assert.AreSame(sleeping, service.CurrentOf(ActorA));
			Assert.AreEqual(ActionOutcome.None, sleeping.Outcome);
			Assert.AreEqual(sleeping.ExecutionId, service.SlotOwnerOf(BedSlot));
		}

		[Test]
		public void Service_RejectsActionsOutsideTheEdition()
		{
			ActionDefinition fullOnly = new ActionDefinition(SleepId, SleepTicks, "none", "", "", "none", "bed", "", EditionAvailability.FullOnly, ContentStatus.Implemented);
			CharacterRegistry characters = ActionTestWorld.Characters(ActorA);
			ActionService demo = new ActionService(ActionTestWorld.Catalog(fullOnly), characters, Objects(), GameEdition.Demo);
			ActionService full = new ActionService(ActionTestWorld.Catalog(fullOnly), characters, Objects(), GameEdition.Full);

			Assert.AreEqual(ActionFailure.Unavailable, demo.Submit(SleepBy(ActorA)).Failure);
			Assert.IsTrue(full.Submit(SleepBy(ActorA)).Started);
			Assert.AreEqual(0, demo.ActiveCount);
		}

		[Test]
		public void Service_RejectsActionsWithUnsupportedEffectsBeforeStarting()
		{
			ActionDefinition broken = new ActionDefinition("broken", 10, "cleanliness:+10", "", "", "none", "floor", "", EditionAvailability.AllEditions, ContentStatus.Implemented);
			CharacterRegistry characters = ActionTestWorld.Characters(ActorA);
			ActionService service = new ActionService(ActionTestWorld.Catalog(broken), characters, Objects(), GameEdition.Full);

			SubmitResult result = service.Submit(new ActionCommand(ActorA, BedTarget, BedSlot, "broken"));

			Assert.AreEqual(ActionFailure.Unavailable, result.Failure);
			Assert.IsNull(service.SlotOwnerOf(BedSlot));
		}

		[Test]
		public void Service_NewCommandReplacesCurrentAndReleasesItsSlot()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			ActionExecution first = service.Submit(SleepBy(ActorA)).Execution;

			SubmitResult second = service.Submit(SitBy(ActorA));

			Assert.IsTrue(second.Started);
			Assert.AreEqual(ActionOutcome.Cancelled, first.Outcome);
			Assert.IsNull(service.SlotOwnerOf(BedSlot));
			Assert.AreEqual(second.Execution.ExecutionId, service.SlotOwnerOf(SofaSlot));
			Assert.AreEqual(1, service.ActiveCount);
		}

		[Test]
		public void Service_ResubmittingSameSlotReplacesExecution()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			ActionExecution first = service.Submit(SleepBy(ActorA)).Execution;

			ActionExecution second = service.Submit(SleepBy(ActorA)).Execution;

			Assert.AreNotSame(first, second);
			Assert.AreEqual(ActionOutcome.Cancelled, first.Outcome);
			Assert.AreEqual(second.ExecutionId, service.SlotOwnerOf(BedSlot));
		}

		[Test]
		public void Service_VisualExitReservationPreventsReuseAndStaleCompletion()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			ActionExecution first = service.Submit(SleepBy(ActorA)).Execution;
			Assert.IsTrue(service.NotifyArrived(first.ExecutionId));
			Assert.IsTrue(service.RequestVisualExitReservation(first.ExecutionId));
			Assert.IsTrue(service.RequestVisualExitReservation(first.ExecutionId));

			SubmitResult replacement = service.Submit(SleepBy(ActorA));
			Assert.AreEqual(ActionFailure.SlotOccupied, replacement.Failure);
			Assert.AreSame(first, service.CurrentOf(ActorA));
			Assert.IsTrue(service.Cancel(ActorA));
			Assert.AreEqual(first.ExecutionId, service.SlotOwnerOf(BedSlot));
			Assert.AreEqual(ActionFailure.SlotOccupied, service.Validate(SleepBy(ActorB)));

			Assert.IsTrue(service.CompleteVisualExit(first.ExecutionId));
			Assert.IsFalse(service.CompleteVisualExit(first.ExecutionId));
			ActionExecution second = service.Submit(SleepBy(ActorB)).Execution;

			Assert.AreEqual(second.ExecutionId, service.SlotOwnerOf(BedSlot));
			Assert.IsFalse(service.CompleteVisualExit(first.ExecutionId));
			Assert.AreEqual(second.ExecutionId, service.SlotOwnerOf(BedSlot));
		}

		[Test]
		public void Service_VisualExitDelaysReplacementApproachWithoutBlockingOtherActors()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			ActionExecution first = service.Submit(SleepBy(ActorA)).Execution;
			Assert.IsTrue(service.NotifyArrived(first.ExecutionId));
			Assert.IsTrue(service.RequestVisualExitReservation(first.ExecutionId));

			ActionExecution replacement = service.Submit(SitBy(ActorA)).Execution;
			Assert.IsNotNull(replacement);
			Assert.IsFalse(service.NotifyArrived(replacement.ExecutionId));
			service.Advance(ApproachTimeout);

			Assert.AreEqual(ActionStage.Approach, replacement.Stage);
			Assert.AreEqual(first.ExecutionId, service.SlotOwnerOf(BedSlot));
			Assert.IsTrue(service.CompleteVisualExit(first.ExecutionId));
			Assert.IsTrue(service.NotifyArrived(replacement.ExecutionId));
			Assert.IsTrue(service.Submit(SleepBy(ActorB)).Started);
		}

		[Test]
		public void Service_CompletedActionRetainsVisualExitReservationUntilAcknowledged()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			ActionExecution execution = service.Submit(SleepBy(ActorA)).Execution;
			service.NotifyArrived(execution.ExecutionId);
			service.RequestVisualExitReservation(execution.ExecutionId);

			service.Advance(SleepTicks);

			Assert.AreEqual(ActionOutcome.Completed, execution.Outcome);
			Assert.IsNull(service.CurrentOf(ActorA));
			Assert.AreEqual(execution.ExecutionId, service.SlotOwnerOf(BedSlot));
			Assert.IsTrue(service.CompleteVisualExit(execution.ExecutionId));
			Assert.IsNull(service.SlotOwnerOf(BedSlot));
		}

		[Test]
		public void Service_ReleaseAllPresentationReservationsClearsPendingAndRetainedState()
		{
			ActionService pendingService = CreateService(out CharacterRegistry _);
			ActionExecution pendingExecution = pendingService.Submit(SleepBy(ActorA)).Execution;
			Assert.IsTrue(pendingService.NotifyArrived(pendingExecution.ExecutionId));
			Assert.IsTrue(pendingService.RequestVisualExitReservation(pendingExecution.ExecutionId));

			pendingService.ReleaseAllPresentationReservations();
			pendingService.Advance(SleepTicks);

			Assert.AreEqual(ActionOutcome.Completed, pendingExecution.Outcome);
			Assert.IsNull(pendingService.SlotOwnerOf(BedSlot));
			pendingService.ReleaseAllPresentationReservations();

			ActionService retainedService = CreateService(out CharacterRegistry _);
			ActionExecution retainedExecution = retainedService.Submit(SleepBy(ActorA)).Execution;
			Assert.IsTrue(retainedService.NotifyArrived(retainedExecution.ExecutionId));
			Assert.IsTrue(retainedService.RequestVisualExitReservation(retainedExecution.ExecutionId));
			retainedService.Advance(SleepTicks);

			Assert.AreEqual(retainedExecution.ExecutionId, retainedService.SlotOwnerOf(BedSlot));
			retainedService.ReleaseAllPresentationReservations();

			Assert.IsNull(retainedService.SlotOwnerOf(BedSlot));
			retainedService.ReleaseAllPresentationReservations();
		}

		[Test]
		public void Service_SocialHelpersExposeResultsAndBoundaryValues()
		{
			ActionService service = CreateSocialService();
			SocialActionRequest request = new SocialActionRequest(new[] { ActorB });
			ActionCommand command = SocialActionHandler.CreateConversationCommand(ActorA, SocialActionHandler.GreetActionId, request);
			IReadOnlyList<ActionCommand> candidates = service.GetAutonomousSocialCandidates(ActorA);

			Assert.AreEqual(1, candidates.Count);
			Assert.AreEqual(SocialActionHandler.GreetActionId, candidates[0].ActionId);
			Assert.AreSame(request, command.SocialRequest);
			Assert.AreEqual(1m, service.SocialFitOf(command));
			Assert.IsTrue(service.TryGetSocialEffects(command, out IReadOnlyList<ActionEffect> effects));
			Assert.IsNotEmpty(effects);

			Assert.IsEmpty(service.GetAutonomousSocialCandidates("actor.missing"));
			Assert.AreEqual(0m, service.SocialFitOf(new ActionCommand(ActorA, BedTarget, BedSlot, SocialActionHandler.GreetActionId)));
			Assert.IsFalse(service.TryGetSocialEffects(new ActionCommand(ActorA, BedTarget, BedSlot, "missing_action"), out effects));
			Assert.IsNull(effects);
		}

		[Test]
		public void Service_TryGetTravelTicksReturnsValidRouteDuration()
		{
			ActionService service = CreateTravelService(new TestTravelRouteProvider(true));
			ActionCommand command = new ActionCommand(ActorA, BedTarget, BedSlot, SleepId);

			Assert.IsTrue(service.TryGetTravelTicks(command, out int travelTicks));
			Assert.AreEqual(3, travelTicks);
		}

		[Test]
		public void Service_TryGetTravelTicksHandlesMissingProviderAndRoute()
		{
			ActionCommand command = new ActionCommand(ActorA, BedTarget, BedSlot, SleepId);
			ActionService noProviderService = CreateTravelService(null);
			ActionService missingRouteService = CreateTravelService(new TestTravelRouteProvider(false));

			Assert.IsTrue(noProviderService.TryGetTravelTicks(command, out int noProviderTicks));
			Assert.AreEqual(0, noProviderTicks);
			Assert.IsFalse(missingRouteService.TryGetTravelTicks(command, out int missingRouteTicks));
			Assert.AreEqual(0, missingRouteTicks);
		}

		[Test]
		public void Service_CancelPublishesOnceAndIsIdempotent()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			int cancelled = 0;
			service.ExecutionChanged += execution =>
			{
				if (execution.Outcome == ActionOutcome.Cancelled)
				{
					cancelled++;
				}
			};
			service.Submit(SleepBy(ActorA));

			Assert.IsTrue(service.Cancel(ActorA));
			Assert.IsFalse(service.Cancel(ActorA));
			Assert.IsFalse(service.Cancel("actor.ghost"));
			Assert.AreEqual(1, cancelled);
			Assert.IsNull(service.SlotOwnerOf(BedSlot));
		}

		[Test]
		public void Service_CancelTargetingCancelsEveryActorUsingTheTarget()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			ActionExecution a = service.Submit(SleepBy(ActorA)).Execution;
			ActionExecution b = service.Submit(SitBy(ActorB)).Execution;

			Assert.AreEqual(1, service.CancelTargeting(BedTarget));
			Assert.AreEqual(0, service.CancelTargeting(BedTarget));

			Assert.AreEqual(ActionOutcome.Cancelled, a.Outcome);
			Assert.AreEqual(ActionOutcome.None, b.Outcome);
		}

		[Test]
		public void Service_ApproachTimeoutFinishesAndPublishesFailure()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			ActionExecution last = null;
			service.ExecutionChanged += execution => last = execution;
			service.Submit(SleepBy(ActorA));

			service.Advance(ApproachTimeout);

			Assert.AreEqual(ActionFailure.ApproachTimeout, last.Failure);
			Assert.IsNull(service.CurrentOf(ActorA));
			Assert.IsNull(service.SlotOwnerOf(BedSlot));
			Assert.AreEqual(0, service.CommittedEffectCount);
		}

		[Test]
		public void Service_RevalidatesBeforeCommitAndDoesNotApplyTheLastTickOnFailure()
		{
			CharacterRegistry characters = ActionTestWorld.Characters(ActorA);
			ActionDefinition eat = new ActionDefinition("eat", 4, "hunger:food_value", "", "", "none", "bed", "", EditionAvailability.AllEditions, ContentStatus.Implemented);
			bool foodAvailable = true;
			ActionService service = new ActionService(
				ActionTestWorld.Catalog(eat),
				characters,
				Objects(),
				GameEdition.Full,
				ApproachTimeout,
				_ => foodAvailable ? 10m : (decimal?)null);
			ActionExecution execution = service.Submit(new ActionCommand(ActorA, BedTarget, BedSlot, "eat")).Execution;
			service.NotifyArrived(execution.ExecutionId);
			service.Advance(1);
			foodAvailable = false;

			service.Advance(10);

			Assert.AreEqual(ActionOutcome.Failed, execution.Outcome);
			Assert.AreEqual(ActionFailure.Unavailable, execution.Failure);
			Assert.AreEqual(3, execution.PerformedTicks);
			Assert.AreEqual(82.5m, characters.Get(ActorA).Needs.PointsOf(LifeSim.Gameplay.Needs.NeedKind.Hunger));
			Assert.AreEqual(0, service.CommittedEffectCount);
			Assert.IsNull(service.SlotOwnerOf(BedSlot));
		}

		[Test]
		public void Service_UnreachablePublishesFailure()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			ActionExecution last = null;
			service.ExecutionChanged += execution => last = execution;
			ActionExecution execution = service.Submit(SleepBy(ActorA)).Execution;

			Assert.IsTrue(service.NotifyUnreachable(execution.ExecutionId));

			Assert.AreEqual(ActionFailure.Unreachable, last.Failure);
			Assert.IsNull(service.CurrentOf(ActorA));
		}

		[Test]
		public void Service_StaleCallbacksAreRejectedByExecutionId()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			ActionExecution first = service.Submit(SleepBy(ActorA)).Execution;
			ActionExecution second = service.Submit(SitBy(ActorA)).Execution;

			Assert.IsFalse(service.NotifyArrived(first.ExecutionId));
			Assert.IsFalse(service.NotifyUnreachable(first.ExecutionId));
			Assert.IsFalse(service.NotifyArrived("exec.unknown"));
			Assert.IsFalse(service.NotifyArrived(null));
			Assert.AreEqual(ActionStage.Approach, second.Stage);
			Assert.AreSame(second, service.CurrentOf(ActorA));

			Assert.IsTrue(service.NotifyArrived(second.ExecutionId));
			Assert.IsFalse(service.NotifyArrived(second.ExecutionId));
			Assert.AreEqual(ActionStage.Perform, second.Stage);
		}

		[Test]
		public void Service_TwoActorsRunIndependently()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			ActionExecution a = service.Submit(SleepBy(ActorA)).Execution;
			ActionExecution b = service.Submit(SitBy(ActorB)).Execution;
			service.NotifyArrived(a.ExecutionId);
			service.NotifyArrived(b.ExecutionId);

			service.Advance(SitTicks);

			Assert.AreEqual(ActionStage.Perform, a.Stage);
			Assert.AreEqual(ActionOutcome.Completed, b.Outcome);
			Assert.IsNull(service.CurrentOf(ActorB));
			Assert.IsNotNull(service.CurrentOf(ActorA));
		}

		[Test]
		public void Service_DeliversEffectsToTheActorsOwnNeeds()
		{
			ActionService service = CreateService(out CharacterRegistry characters);
			characters.Get(ActorA).Needs.SetPoints(LifeSim.Gameplay.Needs.NeedKind.Energy, 10m);
			characters.Get(ActorB).Needs.SetPoints(LifeSim.Gameplay.Needs.NeedKind.Energy, 10m);
			ActionExecution sleeping = service.Submit(SleepBy(ActorA)).Execution;
			service.NotifyArrived(sleeping.ExecutionId);

			service.Advance(SleepTicks / 2);

			Assert.AreEqual(10m + 85m / 2m, characters.Get(ActorA).Needs.PointsOf(LifeSim.Gameplay.Needs.NeedKind.Energy));
			Assert.AreEqual(10m, characters.Get(ActorB).Needs.PointsOf(LifeSim.Gameplay.Needs.NeedKind.Energy));

			service.Advance(SleepTicks);
			service.Advance(SleepTicks);

			Assert.AreEqual(10m + 85m, characters.Get(ActorA).Needs.PointsOf(LifeSim.Gameplay.Needs.NeedKind.Energy));
			Assert.AreEqual(1, service.CommittedEffectCount);
		}

		[Test]
		public void Service_RejectsInvalidConstruction()
		{
			CharacterRegistry characters = ActionTestWorld.Characters(ActorA);
			GameDataCatalog catalog = ActionTestWorld.Catalog(Sleep());

			WorldObjectRegistry objects = Objects();

			Assert.Throws<ArgumentNullException>(() => new ActionService(null, characters, objects, GameEdition.Full));
			Assert.Throws<ArgumentNullException>(() => new ActionService(catalog, null, objects, GameEdition.Full));
			Assert.Throws<ArgumentNullException>(() => new ActionService(catalog, characters, null, GameEdition.Full));
			Assert.Throws<ArgumentOutOfRangeException>(() => new ActionService(catalog, characters, objects, GameEdition.Full, 0));
		}

		private sealed class TestTravelRouteProvider : ITravelRouteProvider
		{
			private readonly bool _hasRoute;

			public TestTravelRouteProvider(bool hasRoute)
			{
				_hasRoute = hasRoute;
			}

			public bool TryCreateRoute(string actorId, WorldPosition origin, WorldPosition destination, out TravelRoute route)
			{
				if (!_hasRoute)
				{
					route = null;

					return false;
				}

				route = new TravelRoute(new[] { origin, destination }, 1f);

				return true;
			}
		}
	}
}
