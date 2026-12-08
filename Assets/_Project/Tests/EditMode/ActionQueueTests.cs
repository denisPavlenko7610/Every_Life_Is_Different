using System.Collections.Generic;
using System.Linq;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Needs;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class ActionQueueTests
	{
		private const string ActorA = "actor.a";
		private const string ActorB = "actor.b";
		private const string BedSlot = "bed.slot";
		private const string SofaSlot = "sofa.slot";
		private const string FridgeSlot = "fridge.slot";
		private const int ShortTicks = 10;
		private const int SleepTicks = 100;
		private const int ApproachTimeout = 50;
		private const int CooldownTicks = 100;

		private ActionService _service;
		private ActionQueueService _queue;
		private HashSet<string> _missingTargets;
		private CharacterRegistry _characters;
		private List<QueueChange> _changes;
		private bool _chooserAvailable;

		[SetUp]
		public void CreateFixture()
		{
			_characters = ActionTestWorld.Characters(ActorA, ActorB);
			_service = CreateService(_characters);
			_missingTargets = new HashSet<string>();
			_changes = new List<QueueChange>();
			_chooserAvailable = true;
			_queue = new ActionQueueService(_service, _characters, command => !_missingTargets.Contains(command.TargetId), CooldownTicks, Choose);
			_queue.Changed += _changes.Add;
		}

		[Test]
		public void Enqueue_KeepsPlayerItemsFirstAndInOrder()
		{
			int sit = _queue.Enqueue(SitCommand(ActorA)).ItemId;
			int autonomous = _queue.Enqueue(SleepCommand(ActorA), QueueSource.Autonomy).ItemId;
			int eat = _queue.Enqueue(TakeFoodCommand(ActorA)).ItemId;

			Assert.That(_queue.QueueOf(ActorA).Select(item => item.Id), Is.EqualTo(new[] { sit, eat, autonomous }));
			Assert.That(_queue.QueueOf(ActorB), Is.Empty);
		}

		[Test]
		public void Edit_RemoveReplaceMoveClearPublishChanges()
		{
			int first = _queue.Enqueue(SitCommand(ActorA)).ItemId;
			int second = _queue.Enqueue(TakeFoodCommand(ActorA)).ItemId;
			int autonomous = _queue.Enqueue(SleepCommand(ActorA), QueueSource.Autonomy).ItemId;
			_changes.Clear();

			Assert.That(_queue.Move(ActorA, second, 0), Is.True);
			Assert.That(_queue.QueueOf(ActorA).Select(item => item.Id), Is.EqualTo(new[] { second, first, autonomous }));
			Assert.That(_queue.Move(ActorA, first, 99), Is.False);
			Assert.That(_queue.Move(ActorA, autonomous, 0), Is.False);

			Assert.That(_queue.Replace(ActorA, first, SleepCommand(ActorA)), Is.True);
			Assert.That(_queue.QueueOf(ActorA)[1].Command.ActionId, Is.EqualTo("sleep"));
			Assert.Throws<System.ArgumentException>(() => _queue.Replace(ActorA, first, SleepCommand(ActorB)));

			Assert.That(_queue.Remove(ActorA, second), Is.True);
			Assert.That(_queue.Remove(ActorA, second), Is.False);
			Assert.That(_queue.Clear(ActorA), Is.EqualTo(2));
			Assert.That(_queue.QueueOf(ActorA), Is.Empty);

			Assert.That(_changes.Select(change => change.Kind), Is.EqualTo(new[]
			{
				QueueChangeKind.Moved,
				QueueChangeKind.Replaced,
				QueueChangeKind.Removed,
				QueueChangeKind.Removed,
				QueueChangeKind.Removed
			}));
		}

		[Test]
		public void Advance_StartsItemsOneAfterAnotherAsActionsComplete()
		{
			_queue.Enqueue(SitCommand(ActorA));
			_queue.Enqueue(TakeFoodCommand(ActorA));

			_queue.Advance(1);
			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("sit"));

			Perform(ActorA, ShortTicks);
			Assert.That(_service.CurrentOf(ActorA), Is.Null);

			_queue.Advance(1);
			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("take_food"));
			Assert.That(_queue.QueueOf(ActorA), Is.Empty);
		}

		[Test]
		public void CancelCurrent_KeepsFutureObligations()
		{
			_queue.Enqueue(SitCommand(ActorA));
			_queue.Enqueue(TakeFoodCommand(ActorA));
			_queue.Advance(1);

			Assert.That(_queue.CancelCurrent(ActorA), Is.True);
			Assert.That(_queue.QueueOf(ActorA).Count, Is.EqualTo(1));
			Assert.That(_service.IsSlotFreeFor(SofaSlot, ActorB), Is.True);

			_queue.Advance(1);
			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("take_food"));
		}

		[Test]
		public void EveryTerminalState_ReleasesTheSlotAndTheQueueMovesOn()
		{
			foreach (string ending in new[] { "completed", "cancelled", "timeout", "unreachable" })
			{
				CharacterRegistry characters = ActionTestWorld.Characters(ActorA, ActorB);
				ActionService service = CreateService(characters);
				ActionQueueService queue = new ActionQueueService(service, characters, _ => true, CooldownTicks);
				queue.Enqueue(SitCommand(ActorA));
				queue.Enqueue(TakeFoodCommand(ActorA));
				queue.Advance(1);

				switch (ending)
				{
					case "completed":
						Arrive(service, ActorA);
						service.Advance(ShortTicks);
						break;
					case "cancelled":
						Arrive(service, ActorA);
						service.Cancel(ActorA);
						break;
					case "timeout":
						service.Advance(ApproachTimeout + 1);
						break;
					default:
						service.NotifyUnreachable(service.CurrentOf(ActorA).ExecutionId);
						break;
				}

				Assert.That(service.IsSlotFreeFor(SofaSlot, ActorB), Is.True, ending);
				queue.Advance(1);
				Assert.That(service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("take_food"), ending);
			}
		}

		[Test]
		public void StaleTarget_IsRecheckedBeforeStartAndSkippedWithReason()
		{
			_queue.Enqueue(SitCommand(ActorA));
			_queue.Enqueue(TakeFoodCommand(ActorA));
			_missingTargets.Add("sofa_basic");
			_changes.Clear();

			_queue.Advance(1);

			QueueChange skipped = _changes.Single(change => change.Kind == QueueChangeKind.Skipped);
			Assert.That(skipped.SkipReason, Is.EqualTo(QueueSkipReason.TargetUnavailable));
			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("take_food"));
		}

		[Test]
		public void OccupiedSlot_SkipsTheItemWithReason()
		{
			_service.Submit(SitCommand(ActorB));
			_queue.Enqueue(SitCommand(ActorA));
			_queue.Enqueue(TakeFoodCommand(ActorA));
			_changes.Clear();

			_queue.Advance(1);

			Assert.That(_changes.Single(change => change.Kind == QueueChangeKind.Skipped).SkipReason, Is.EqualTo(QueueSkipReason.SlotOccupied));
			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("take_food"));
		}

		[Test]
		public void Pause_AllowsEditingButNeverStartsActions()
		{
			_queue.Enqueue(SitCommand(ActorA));
			_queue.Advance(0);
			Assert.That(_service.CurrentOf(ActorA), Is.Null);

			int added = _queue.Enqueue(TakeFoodCommand(ActorA)).ItemId;
			_queue.Move(ActorA, added, 0);
			_queue.Advance(0);
			Assert.That(_service.CurrentOf(ActorA), Is.Null);
			Assert.That(_queue.QueueOf(ActorA).First().Id, Is.EqualTo(added));

			_queue.Advance(1);
			_queue.CancelCurrent(ActorA);
			_queue.Advance(0);
			Assert.That(_service.CurrentOf(ActorA), Is.Null);
			Assert.That(_queue.QueueOf(ActorA).Count, Is.EqualTo(1));
		}

		[Test]
		public void PlayerCommand_InterruptsOptionalAutonomousAction()
		{
			_queue.Enqueue(SleepCommand(ActorA), QueueSource.Autonomy);
			_queue.Advance(1);
			Arrive(_service, ActorA);
			Assert.That(_service.IsSlotFreeFor(BedSlot, ActorB), Is.False);
			_changes.Clear();

			_queue.Enqueue(SitCommand(ActorA));

			Assert.That(_service.CurrentOf(ActorA), Is.Null);
			Assert.That(_service.IsSlotFreeFor(BedSlot, ActorB), Is.True);
			Assert.That(_changes.Single(change => change.Kind == QueueChangeKind.CurrentInterrupted).InterruptReason, Is.EqualTo(QueueInterruptReason.PlayerPriority));

			_queue.Advance(1);
			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("sit"));
		}

		[Test]
		public void PlayerCommand_DoesNotInterruptAPlayerAction()
		{
			_queue.Enqueue(SitCommand(ActorA));
			_queue.Advance(1);

			_queue.Enqueue(TakeFoodCommand(ActorA));

			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("sit"));
		}

		[Test]
		public void CriticalNeed_WarnsOncePerEpisode()
		{
			NeedsState needs = NeedsOf(ActorA);
			needs.SetPoints(NeedKind.Energy, 5m);

			_queue.Advance(1);
			_queue.Advance(1);
			Assert.That(_changes.Count(change => change.Kind == QueueChangeKind.CriticalNeed), Is.EqualTo(1));
			Assert.That(_changes.Single(change => change.Kind == QueueChangeKind.CriticalNeed).Suggestion, Is.EqualTo(NeedSuggestion.Sleep));

			needs.SetPoints(NeedKind.Energy, 80m);
			_queue.Advance(1);
			needs.SetPoints(NeedKind.Energy, 5m);
			_queue.Advance(1);

			Assert.That(_changes.Count(change => change.Kind == QueueChangeKind.CriticalNeed), Is.EqualTo(2));
		}

		[Test]
		public void Autonomy_OffNeverQueuesAndBasicNeedsQueuesRestorativeAction()
		{
			NeedsOf(ActorA).SetPoints(NeedKind.Energy, 5m);

			_queue.Advance(1);
			Assert.That(_queue.QueueOf(ActorA), Is.Empty);
			Assert.That(_service.CurrentOf(ActorA), Is.Null);

			_queue.SetMode(ActorA, AutonomyMode.BasicNeeds);
			_queue.Advance(1);

			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("sleep"));
			Assert.That(_changes.Any(change => change.Kind == QueueChangeKind.Started && change.Source == QueueSource.Autonomy), Is.True);
		}

		[Test]
		public void Autonomy_YieldsToPlayerItemsAndRespectsCooldown()
		{
			NeedsOf(ActorA).SetPoints(NeedKind.Energy, 5m);
			_queue.SetMode(ActorA, AutonomyMode.BasicNeeds);
			_queue.Enqueue(SitCommand(ActorA));
			_queue.Advance(1);
			Assert.That(_queue.QueueOf(ActorA).Any(item => item.Source == QueueSource.Autonomy), Is.False);

			_queue.CancelCurrent(ActorA);
			_missingTargets.Add("bed_basic");
			_queue.Advance(1);
			Assert.That(_changes.Count(change => change.Kind == QueueChangeKind.Skipped), Is.EqualTo(1));

			_missingTargets.Remove("bed_basic");
			_queue.Advance(CooldownTicks - 2);
			Assert.That(_service.CurrentOf(ActorA), Is.Null);

			_queue.Advance(2);
			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("sleep"));
		}

		[Test]
		public void InterruptForCriticalNeed_IsAnOptionNotAnAutomaticAction()
		{
			NeedsOf(ActorA).SetPoints(NeedKind.Energy, 5m);
			_queue.Enqueue(SitCommand(ActorA));
			_queue.Advance(1);
			_queue.Advance(1);
			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("sit"));

			_chooserAvailable = false;
			Assert.That(_queue.InterruptForCriticalNeed(ActorA), Is.False);
			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("sit"));

			_chooserAvailable = true;
			Assert.That(_queue.InterruptForCriticalNeed(ActorA), Is.True);
			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("sleep"));
			Assert.That(_service.IsSlotFreeFor(SofaSlot, ActorB), Is.True);
			Assert.That(_changes.Single(change => change.Kind == QueueChangeKind.CurrentInterrupted).InterruptReason, Is.EqualTo(QueueInterruptReason.CriticalNeed));
		}

		[Test]
		public void ReplaceCurrent_IsExplicitAndKeepsTheQueue()
		{
			_queue.Enqueue(SitCommand(ActorA));
			_queue.Enqueue(TakeFoodCommand(ActorA));
			_queue.Advance(1);
			_changes.Clear();

			SubmitResult result = _queue.ReplaceCurrent(SleepCommand(ActorA));

			Assert.That(result.Started, Is.True);
			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("sleep"));
			Assert.That(_queue.QueueOf(ActorA).Count, Is.EqualTo(1));
			Assert.That(_service.IsSlotFreeFor(SofaSlot, ActorB), Is.True);
			Assert.That(_changes.Single().InterruptReason, Is.EqualTo(QueueInterruptReason.ExplicitReplace));
		}

		[Test]
		public void InvalidArguments_AreRejected()
		{
			Assert.Throws<System.ArgumentNullException>(() => new ActionQueueService(null, _characters, _ => true, 0));
			Assert.Throws<System.ArgumentNullException>(() => new ActionQueueService(_service, null, _ => true, 0));
			Assert.Throws<System.ArgumentNullException>(() => new ActionQueueService(_service, _characters, null, 0));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new ActionQueueService(_service, _characters, _ => true, -1));
			Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => _queue.QueueOf("actor.ghost"));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => _queue.SetMode(ActorA, (AutonomyMode)9));
		}

		[Test]
		public void Enqueue_RejectsUnknownActorOrActionWithoutChangingTheQueue()
		{
			EnqueueResult ghostActor = _queue.Enqueue(SitCommand("actor.ghost"));
			EnqueueResult ghostAction = _queue.Enqueue(new ActionCommand(ActorA, "sofa_basic", SofaSlot, "ghost"));

			Assert.That(ghostActor.Accepted, Is.False);
			Assert.That(ghostActor.Failure, Is.EqualTo(ActionFailure.UnknownActor));
			Assert.That(ghostAction.Accepted, Is.False);
			Assert.That(ghostAction.Failure, Is.EqualTo(ActionFailure.UnknownAction));
			Assert.That(_queue.QueueOf(ActorA), Is.Empty);
			Assert.That(_changes, Is.Empty);
		}

		[Test]
		public void Replace_RejectsAnInvalidReplacementAndKeepsTheOriginalItem()
		{
			int item = _queue.Enqueue(SitCommand(ActorA)).ItemId;

			Assert.That(_queue.Replace(ActorA, item, new ActionCommand(ActorA, "bed_basic", BedSlot, "ghost")), Is.False);
			Assert.That(_queue.QueueOf(ActorA).Single().Command.ActionId, Is.EqualTo("sit"));
		}

		[Test]
		public void Enqueue_AcceptsABusySlotBecauseItIsCheckedAgainWhenTheItemStarts()
		{
			_service.Submit(SitCommand(ActorB));

			EnqueueResult result = _queue.Enqueue(SitCommand(ActorA));

			Assert.That(result.Accepted, Is.True);
			Assert.That(_queue.QueueOf(ActorA).Count, Is.EqualTo(1));
		}

		private static ActionService CreateService(CharacterRegistry characters)
		{
			ActionDefinition sit = new ActionDefinition("sit", ShortTicks, "none", "", "", "none", "seat", "", EditionAvailability.AllEditions, ContentStatus.Implemented);
			ActionDefinition sleep = new ActionDefinition("sleep", SleepTicks, "none", "", "", "none", "bed", "", EditionAvailability.AllEditions, ContentStatus.Implemented);
			ActionDefinition takeFood = new ActionDefinition("take_food", ShortTicks, "none", "", "", "none", "fridge", "", EditionAvailability.AllEditions, ContentStatus.Implemented);

			return new ActionService(ActionTestWorld.Catalog(sit, sleep, takeFood), characters, ActionTestWorld.Objects(("bed_basic", BedSlot), ("sofa_basic", SofaSlot), ("fridge_basic", FridgeSlot)), GameEdition.Full, ApproachTimeout);
		}

		private static void Arrive(ActionService service, string actor)
		{
			service.NotifyArrived(service.CurrentOf(actor).ExecutionId);
		}

		private void Perform(string actor, int ticks)
		{
			Arrive(_service, actor);
			_service.Advance(ticks);
		}

		private NeedsState NeedsOf(string actor)
		{
			return _characters.Get(actor).Needs;
		}

		private bool Choose(string actor, NeedSuggestion suggestion, out ActionCommand command)
		{
			if (!_chooserAvailable)
			{
				command = default;

				return false;
			}

			command = suggestion == NeedSuggestion.Sleep ? SleepCommand(actor) : TakeFoodCommand(actor);

			return true;
		}

		private static ActionCommand SitCommand(string actor)
		{
			return new ActionCommand(actor, "sofa_basic", SofaSlot, "sit");
		}

		private static ActionCommand SleepCommand(string actor)
		{
			return new ActionCommand(actor, "bed_basic", BedSlot, "sleep");
		}

		private static ActionCommand TakeFoodCommand(string actor)
		{
			return new ActionCommand(actor, "fridge_basic", FridgeSlot, "take_food");
		}
	}
}
