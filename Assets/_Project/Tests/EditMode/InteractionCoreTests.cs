using System;
using LifeSim.Application.Text;
using LifeSim.Application.Ticks;
using LifeSim.Interaction.Application;
using LifeSim.Interaction.Domain;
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

		private static ActionDefinition Sleep()
		{
			return new ActionDefinition(SleepId, TextKeys.ActionName(SleepId), "lie", SleepTicks, ApproachTimeout);
		}

		private static ActionDefinition Sit()
		{
			return new ActionDefinition(SitId, TextKeys.ActionName(SitId), "sit", 60, ApproachTimeout);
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
			Assert.AreEqual("action.take_food.name", TextKeys.ActionName("take_food"));
			Assert.AreEqual("item.bed_basic.name", TextKeys.ItemName("bed_basic"));
			Assert.AreEqual(TextKeys.ActionName(SleepId), Sleep().LabelKey);
		}

		[Test]
		public void Definition_RejectsInvalidValues()
		{
			Assert.Throws<ArgumentException>(() => new ActionDefinition("", "k", "p", 1, 1));
			Assert.Throws<ArgumentException>(() => new ActionDefinition("a", "", "p", 1, 1));
			Assert.Throws<ArgumentException>(() => new ActionDefinition("a", "k", "", 1, 1));
			Assert.Throws<ArgumentOutOfRangeException>(() => new ActionDefinition("a", "k", "p", 0, 1));
			Assert.Throws<ArgumentOutOfRangeException>(() => new ActionDefinition("a", "k", "p", 1, 0));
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
		public void Execution_StartReservesSlotAndRejectsSecondActor()
		{
			SlotReservations reservations = new SlotReservations();

			Assert.IsTrue(ActionExecution.TryStart(SleepBy(ActorA), Sleep(), reservations, out ActionExecution first, out ActionFailure firstFailure));
			Assert.AreEqual(ActionFailure.None, firstFailure);
			Assert.AreEqual(ActionStage.Approach, first.Stage);

			Assert.IsFalse(ActionExecution.TryStart(SleepBy(ActorB), Sleep(), reservations, out ActionExecution second, out ActionFailure secondFailure));
			Assert.IsNull(second);
			Assert.AreEqual(ActionFailure.SlotOccupied, secondFailure);
			Assert.AreEqual(ActorA, reservations.OwnerOf(BedSlot));
		}

		[Test]
		public void Execution_RejectsMismatchedDefinition()
		{
			SlotReservations reservations = new SlotReservations();

			Assert.Throws<ArgumentException>(() => ActionExecution.TryStart(SleepBy(ActorA), Sit(), reservations, out ActionExecution _, out ActionFailure _));
			Assert.AreEqual(0, reservations.Count);
		}

		[TestCase(1)]
		[TestCase(7)]
		[TestCase(SleepTicks)]
		public void Execution_CompletesAfterDurationRegardlessOfChunking(int chunk)
		{
			SlotReservations reservations = new SlotReservations();
			ActionExecution.TryStart(SleepBy(ActorA), Sleep(), reservations, out ActionExecution execution, out ActionFailure _);
			execution.NotifyArrived();
			int fed = 0;

			while (execution.Stage == ActionStage.Perform)
			{
				execution.Advance(chunk);
				fed += chunk;
			}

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
			ActionExecution.TryStart(SleepBy(ActorA), Sleep(), reservations, out ActionExecution execution, out ActionFailure _);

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
			ActionExecution.TryStart(SleepBy(ActorA), Sleep(), reservations, out ActionExecution execution, out ActionFailure _);

			execution.Advance(ApproachTimeout);
			execution.NotifyArrived();
			execution.Advance(SleepTicks - 1);

			Assert.AreEqual(ActionStage.Perform, execution.Stage);

			execution.Advance(1);

			Assert.AreEqual(ActionOutcome.Completed, execution.Outcome);
		}

		[Test]
		public void Execution_ApproachTimeoutFailsAndReleasesSlot()
		{
			SlotReservations reservations = new SlotReservations();
			ActionExecution.TryStart(SleepBy(ActorA), Sleep(), reservations, out ActionExecution execution, out ActionFailure _);

			execution.Advance(ApproachTimeout);
			Assert.AreEqual(ActionStage.Approach, execution.Stage);

			execution.Advance(1);

			Assert.AreEqual(ActionStage.Finished, execution.Stage);
			Assert.AreEqual(ActionOutcome.Failed, execution.Outcome);
			Assert.AreEqual(ActionFailure.ApproachTimeout, execution.Failure);
			Assert.IsNull(reservations.OwnerOf(BedSlot));
		}

		[Test]
		public void Execution_UnreachableFailsOnlyDuringApproach()
		{
			SlotReservations reservations = new SlotReservations();
			ActionExecution.TryStart(SleepBy(ActorA), Sleep(), reservations, out ActionExecution execution, out ActionFailure _);
			execution.NotifyArrived();

			execution.NotifyUnreachable();

			Assert.AreEqual(ActionStage.Perform, execution.Stage);

			ActionExecution.TryStart(SitBy(ActorA), Sit(), reservations, out ActionExecution other, out ActionFailure _);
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
			ActionExecution.TryStart(SleepBy(ActorA), Sleep(), reservations, out ActionExecution execution, out ActionFailure _);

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
			ActionExecution.TryStart(SleepBy(ActorA), Sleep(), reservations, out ActionExecution execution, out ActionFailure _);
			execution.NotifyArrived();
			execution.Advance(SleepTicks);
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
			ActionExecution.TryStart(SleepBy(ActorA), Sleep(), reservations, out ActionExecution execution, out ActionFailure _);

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
		public void Service_SubmitStartsAndPublishesStages()
		{
			ActionService service = new ActionService();
			int changes = 0;
			service.ExecutionChanged += _ => changes++;

			SubmitResult result = service.Submit(SleepBy(ActorA), Sleep());

			Assert.IsTrue(result.Started);
			Assert.AreSame(result.Execution, service.CurrentOf(ActorA));
			Assert.AreEqual(1, changes);

			service.NotifyArrived(ActorA);
			Assert.AreEqual(ActionStage.Perform, result.Execution.Stage);
			Assert.AreEqual(2, changes);

			service.Advance(SleepTicks);
			Assert.AreEqual(ActionOutcome.Completed, result.Execution.Outcome);
			Assert.AreEqual(3, changes);
			Assert.IsNull(service.CurrentOf(ActorA));
			Assert.AreEqual(0, service.Reservations.Count);
		}

		[Test]
		public void Service_RejectsOccupiedSlotWithoutTouchingCurrentAction()
		{
			ActionService service = new ActionService();
			service.Submit(SleepBy(ActorA), Sleep());
			service.Submit(SitBy(ActorB), Sit());

			SubmitResult result = service.Submit(SleepBy(ActorB), Sleep());

			Assert.IsFalse(result.Started);
			Assert.AreEqual(ActionFailure.SlotOccupied, result.Failure);
			Assert.AreEqual(SitId, service.CurrentOf(ActorB).Definition.Id);
			Assert.AreEqual(ActorA, service.Reservations.OwnerOf(BedSlot));
		}

		[Test]
		public void Service_NewCommandReplacesCurrentAndReleasesItsSlot()
		{
			ActionService service = new ActionService();
			ActionExecution first = service.Submit(SleepBy(ActorA), Sleep()).Execution;

			SubmitResult second = service.Submit(SitBy(ActorA), Sit());

			Assert.IsTrue(second.Started);
			Assert.AreEqual(ActionOutcome.Cancelled, first.Outcome);
			Assert.IsNull(service.Reservations.OwnerOf(BedSlot));
			Assert.AreEqual(ActorA, service.Reservations.OwnerOf(SofaSlot));
			Assert.AreEqual(1, service.ActiveCount);
		}

		[Test]
		public void Service_ResubmittingSameSlotReplacesExecution()
		{
			ActionService service = new ActionService();
			ActionExecution first = service.Submit(SleepBy(ActorA), Sleep()).Execution;

			ActionExecution second = service.Submit(SleepBy(ActorA), Sleep()).Execution;

			Assert.AreNotSame(first, second);
			Assert.AreEqual(ActionOutcome.Cancelled, first.Outcome);
			Assert.AreEqual(ActorA, service.Reservations.OwnerOf(BedSlot));
		}

		[Test]
		public void Service_CancelPublishesOnceAndIsIdempotent()
		{
			ActionService service = new ActionService();
			int cancelled = 0;
			service.ExecutionChanged += execution =>
			{
				if (execution.Outcome == ActionOutcome.Cancelled)
				{
					cancelled++;
				}
			};
			service.Submit(SleepBy(ActorA), Sleep());

			Assert.IsTrue(service.Cancel(ActorA));
			Assert.IsFalse(service.Cancel(ActorA));
			Assert.AreEqual(1, cancelled);
			Assert.AreEqual(0, service.Reservations.Count);
		}

		[Test]
		public void Service_ApproachTimeoutFinishesAndPublishesFailure()
		{
			ActionService service = new ActionService();
			ActionExecution last = null;
			service.ExecutionChanged += execution => last = execution;
			service.Submit(SleepBy(ActorA), Sleep());

			service.Advance(ApproachTimeout + 1);

			Assert.AreEqual(ActionFailure.ApproachTimeout, last.Failure);
			Assert.IsNull(service.CurrentOf(ActorA));
			Assert.AreEqual(0, service.Reservations.Count);
		}

		[Test]
		public void Service_UnreachablePublishesFailure()
		{
			ActionService service = new ActionService();
			ActionExecution last = null;
			service.ExecutionChanged += execution => last = execution;
			service.Submit(SleepBy(ActorA), Sleep());

			service.NotifyUnreachable(ActorA);

			Assert.AreEqual(ActionFailure.Unreachable, last.Failure);
			Assert.IsNull(service.CurrentOf(ActorA));
		}

		[Test]
		public void Service_TwoActorsRunIndependently()
		{
			ActionService service = new ActionService();
			ActionExecution a = service.Submit(SleepBy(ActorA), Sleep()).Execution;
			ActionExecution b = service.Submit(SitBy(ActorB), Sit()).Execution;
			service.NotifyArrived(ActorA);
			service.NotifyArrived(ActorB);

			service.Advance(60);

			Assert.AreEqual(ActionStage.Perform, a.Stage);
			Assert.AreEqual(ActionOutcome.Completed, b.Outcome);
			Assert.IsNull(service.CurrentOf(ActorB));
			Assert.IsNotNull(service.CurrentOf(ActorA));
		}
	}
}
