using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.World;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class ActionServiceDebugHistoryTests
	{
		private const string ActorId = "actor.debug";
		private const string TargetId = "bed.debug";
		private const string SlotId = "slot.bed.debug";
		private const string ActionId = "sleep";
		private const int DurationTicks = 80;

		[Test]
		public void CompletedActionIsRecordedAsLastSuccessWithElapsedTicks()
		{
			ActionService service = CreateService();
			ActionExecution execution = service.Submit(Command(ActionId)).Execution;
			Assert.AreEqual(ActionStage.Approach, execution.Stage);

			Assert.IsTrue(service.NotifyArrived(execution.ExecutionId));
			Assert.AreEqual(ActionStage.Perform, service.CurrentOf(ActorId).Stage);
			service.Advance(DurationTicks - 1);
			Assert.AreEqual(DurationTicks - 1, service.CurrentOf(ActorId).PerformedTicks);
			service.Advance(1);

			Assert.IsTrue(service.TryGetLastSuccessful(ActorId, out ActionServiceDebugRecord record));
			Assert.AreEqual(execution.ExecutionId, record.ExecutionId);
			Assert.AreEqual(ActionId, record.Command.ActionId);
			Assert.AreEqual(ActionOutcome.Completed, record.Outcome);
			Assert.AreEqual(ActionFailure.None, record.Failure);
			Assert.AreEqual(DurationTicks, record.ElapsedTicks);
			Assert.AreEqual(0, record.TravelTicks);
			Assert.AreEqual(DurationTicks, record.DurationTicks);
			Assert.IsFalse(service.TryGetLastFailure(ActorId, out ActionServiceDebugRecord _));
		}

		[Test]
		public void RejectedSubmissionAndTerminalFailureAreRecordedWithoutChangingOtherState()
		{
			ActionService service = CreateService();
			ActionExecution current = service.Submit(Command(ActionId)).Execution;
			SubmitResult rejected = service.Submit(Command("missing_action"));

			Assert.IsFalse(rejected.Started);
			Assert.AreEqual(ActionFailure.UnknownAction, rejected.Failure);
			Assert.IsTrue(service.TryGetLastFailure(ActorId, out ActionServiceDebugRecord rejectedRecord));
			Assert.AreEqual("missing_action", rejectedRecord.Command.ActionId);
			Assert.AreEqual(ActionFailure.UnknownAction, rejectedRecord.Failure);
			Assert.AreSame(current, service.CurrentOf(ActorId));
			Assert.AreEqual(ActionOutcome.None, current.Outcome);

			Assert.IsTrue(service.NotifyUnreachable(current.ExecutionId));

			Assert.IsTrue(service.TryGetLastFailure(ActorId, out ActionServiceDebugRecord terminalRecord));
			Assert.AreEqual(current.ExecutionId, terminalRecord.ExecutionId);
			Assert.AreEqual(ActionId, terminalRecord.Command.ActionId);
			Assert.AreEqual(ActionOutcome.Failed, terminalRecord.Outcome);
			Assert.AreEqual(ActionFailure.Unreachable, terminalRecord.Failure);
			Assert.IsNull(service.CurrentOf(ActorId));
		}

		private static ActionService CreateService()
		{
			ActionDefinition sleep = new ActionDefinition(ActionId, DurationTicks, "energy:+85", string.Empty, string.Empty, "none", "bed", string.Empty, EditionAvailability.AllEditions, ContentStatus.Implemented);
			GameDataCatalog catalog = ActionTestWorld.Catalog(sleep);
			CharacterRegistry characters = ActionTestWorld.Characters(ActorId);
			WorldObjectRegistry objects = ActionTestWorld.Objects((TargetId, SlotId));

			return new ActionService(catalog, characters, objects, GameEdition.Full);
		}

		private static ActionCommand Command(string actionId)
		{
			return new ActionCommand(ActorId, TargetId, SlotId, actionId);
		}
	}
}