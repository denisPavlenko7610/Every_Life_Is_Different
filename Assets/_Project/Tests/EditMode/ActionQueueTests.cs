using System.Collections.Generic;
using System.Linq;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.World;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class ActionQueueTests
	{
		private const string ActorA = "actor.a";
		private const string ActorB = "actor.b";
		private const string ActorC = "actor.c";
		private const string BedSlot = "bed.slot";
		private const string SofaSlot = "sofa.slot";
		private const string FridgeSlot = "fridge.slot";
		private const string FirstSofaSeat = "sofa.seat.0";
		private const string SecondSofaSeat = "sofa.seat.1";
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
		public void RunPendingNow_StartsPlayerItemAndRemovesItFromQueue()
		{
			int itemId = _queue.Enqueue(SitCommand(ActorA)).ItemId;
			SubmitResult result = _queue.RunPendingNow(ActorA, itemId);

			Assert.That(result.Started, Is.True);
			Assert.That(result.Failure, Is.EqualTo(ActionFailure.None));
			Assert.That(_service.CurrentOf(ActorA), Is.SameAs(result.Execution));
			Assert.That(_queue.QueueOf(ActorA), Is.Empty);
		}

		[Test]
		public void RunPendingNow_RejectsMissingAndAutonomyItemsWithoutChangingQueue()
		{
			int autonomyItemId = _queue.Enqueue(SleepCommand(ActorA), QueueSource.Autonomy).ItemId;
			_changes.Clear();

			SubmitResult missingItem = _queue.RunPendingNow(ActorA, autonomyItemId + 1);
			SubmitResult autonomyItem = _queue.RunPendingNow(ActorA, autonomyItemId);

			Assert.That(missingItem.Started, Is.False);
			Assert.That(missingItem.Failure, Is.EqualTo(ActionFailure.Unavailable));
			Assert.That(autonomyItem.Started, Is.False);
			Assert.That(autonomyItem.Failure, Is.EqualTo(ActionFailure.Unavailable));
			Assert.That(_queue.QueueOf(ActorA).Select(item => item.Id), Is.EqualTo(new[] { autonomyItemId }));
			Assert.That(_service.CurrentOf(ActorA), Is.Null);
			Assert.That(_changes, Is.Empty);
		}

		[Test]
		public void PlayerAndAutonomyUseTheSameCommandLifecycleAndEffects()
		{
			NeedsOf(ActorA).SetPoints(NeedKind.Energy, 5m);
			Assert.That(_queue.Enqueue(SleepCommand(ActorA), QueueSource.Player).Accepted, Is.True);
			_queue.Advance(1);
			ActionExecution playerExecution = _service.CurrentOf(ActorA);
			Assert.That(playerExecution, Is.Not.Null);
			_service.NotifyArrived(playerExecution.ExecutionId);
			_service.Advance(SleepTicks);
			decimal playerEnergy = NeedsOf(ActorA).PointsOf(NeedKind.Energy);

			CharacterRegistry autonomyCharacters = ActionTestWorld.Characters(ActorA);
			NeedsState autonomyNeeds = autonomyCharacters.Get(ActorA).Needs;
			autonomyNeeds.SetPoints(NeedKind.Energy, 5m);
			ActionService autonomyService = CreateService(autonomyCharacters);
			ActionQueueService autonomyQueue = new ActionQueueService(autonomyService, autonomyCharacters, _ => true, CooldownTicks, Choose);
			autonomyQueue.SetMode(ActorA, AutonomyMode.BasicNeeds);
			autonomyQueue.Advance(1);
			ActionExecution autonomyExecution = autonomyService.CurrentOf(ActorA);
			Assert.That(autonomyExecution, Is.Not.Null);
			autonomyService.NotifyArrived(autonomyExecution.ExecutionId);
			autonomyService.Advance(SleepTicks);

			Assert.That(autonomyExecution.Outcome, Is.EqualTo(ActionOutcome.Completed));
			Assert.That(autonomyExecution.Command.ActorId, Is.EqualTo(playerExecution.Command.ActorId));
			Assert.That(autonomyExecution.Command.TargetId, Is.EqualTo(playerExecution.Command.TargetId));
			Assert.That(autonomyExecution.Command.SlotId, Is.EqualTo(playerExecution.Command.SlotId));
			Assert.That(autonomyExecution.Command.ActionId, Is.EqualTo(playerExecution.Command.ActionId));
			Assert.That(autonomyNeeds.PointsOf(NeedKind.Energy), Is.EqualTo(playerEnergy));
		}

		[Test]
		public void QueueSnapshot_PreservesGroupedReservationsAndReadsLegacySingleSlot()
		{
			ActionCommand grouped = new ActionCommand(ActorA, new[]
			{
				new ActionReservation("bed_basic", BedSlot),
				new ActionReservation("sofa_basic", SofaSlot)
			}, "sleep");
			_queue.Enqueue(grouped);
			ActionQueueSnapshot snapshot = _queue.CaptureSnapshot();
			ActionQueueService restored = new ActionQueueService(_service, _characters, _ => true, CooldownTicks);

			Assert.That(restored.TryRestoreSnapshot(snapshot), Is.True);
			Assert.That(restored.QueueOf(ActorA)[0].Command.Reservations.Count, Is.EqualTo(2));

			snapshot.Actors[0].Items[0].Reservations = null;
			ActionQueueService legacy = new ActionQueueService(_service, _characters, _ => true, CooldownTicks);

			Assert.That(legacy.TryRestoreSnapshot(snapshot), Is.True);
			Assert.That(legacy.QueueOf(ActorA)[0].Command.Reservations.Count, Is.EqualTo(1));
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
		public void OccupiedSlot_WaitsWithoutDroppingTheItemAndStartsAfterRelease()
		{
			_service.Submit(SitCommand(ActorB));
			int sitItemId = _queue.Enqueue(SitCommand(ActorA)).ItemId;
			_queue.Enqueue(TakeFoodCommand(ActorA));
			_changes.Clear();

			_queue.Advance(1);

			Assert.That(_queue.QueueOf(ActorA).Select(item => item.Id).ToArray(), Is.EqualTo(new[] { sitItemId, sitItemId + 1 }));
			Assert.That(_service.CurrentOf(ActorA), Is.Null);
			Assert.That(_changes.Any(change => change.Kind == QueueChangeKind.Skipped), Is.False);

			_service.Cancel(ActorB);
			_queue.Advance(1);

			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("sit"));
			Assert.That(_queue.QueueOf(ActorA).Single().Command.ActionId, Is.EqualTo("take_food"));
		}

		[Test]
		public void OccupiedSlotWait_ExpiresAtApproachTimeoutAndContinuesQueue()
		{
			_service.Submit(SitCommand(ActorB));
			int sitItemId = _queue.Enqueue(SitCommand(ActorA)).ItemId;
			_queue.Enqueue(TakeFoodCommand(ActorA));
			_changes.Clear();

			_queue.Advance(1);
			_queue.Advance(ApproachTimeout - 1);

			Assert.That(_queue.QueueOf(ActorA), Has.Count.EqualTo(2));
			Assert.That(_queue.QueueOf(ActorA)[0].SlotWaitStartedAtTick, Is.EqualTo(1));

			_queue.Advance(1);

			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("take_food"));
			Assert.That(_queue.QueueOf(ActorA), Is.Empty);
			Assert.That(_changes.Single(change => change.Kind == QueueChangeKind.Skipped).ItemId, Is.EqualTo(sitItemId));
			Assert.That(_changes.Single(change => change.Kind == QueueChangeKind.Skipped).SkipReason, Is.EqualTo(QueueSkipReason.SlotOccupied));
		}

		[Test]
		public void QueueSnapshot_PreservesOccupiedSlotWaitDeadline()
		{
			_service.Submit(SitCommand(ActorB));
			_queue.Enqueue(SitCommand(ActorA));
			_queue.Advance(1);
			ActionQueueSnapshot snapshot = _queue.CaptureSnapshot();
			ActionQueueService restored = new ActionQueueService(_service, _characters, command => !_missingTargets.Contains(command.TargetId), CooldownTicks);

			Assert.That(restored.TryRestoreSnapshot(snapshot), Is.True);
			Assert.That(restored.QueueOf(ActorA).Single().SlotWaitStartedAtTick, Is.EqualTo(1));

			restored.Advance(ApproachTimeout - 1);

			Assert.That(restored.QueueOf(ActorA), Has.Count.EqualTo(1));

			restored.Advance(1);

			Assert.That(restored.QueueOf(ActorA), Is.Empty);
		}

		[Test]
		public void AutonomousQueue_ReplansToAnAvailableAlternativeAfterSlotConflict()
		{
			_service.Submit(SitCommand(ActorB));
			int replanCount = 0;
			AutonomousActionChooser chooser = (string actorId, long queueTick, out ActionCommand command, out long gameTick) =>
			{
				replanCount++;
				command = TakeFoodCommand(actorId);
				gameTick = queueTick;

				return true;
			};
			ActionQueueService queue = new ActionQueueService(
				_service,
				_characters,
				command => !_missingTargets.Contains(command.TargetId),
				CooldownTicks,
				autonomousChooser: chooser);
			queue.Enqueue(SitCommand(ActorA), QueueSource.Autonomy);

			queue.Advance(1);

			Assert.That(replanCount, Is.EqualTo(1));
			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("take_food"));
			Assert.That(queue.QueueOf(ActorA), Is.Empty);
		}

		[Test]
		public void ThreeActors_UseTwoSlotsWithoutBlockingEachOther()
		{
			CharacterRegistry characters = ActionTestWorld.Characters(ActorA, ActorB, ActorC);
			WorldObjectRegistry objects = new WorldObjectRegistry(ActionTestWorld.ItemCatalog("sofa_basic"));
			objects.Register("sofa.multi", "sofa_basic", new[] { FirstSofaSeat, SecondSofaSeat });
			ActionService service = CreateMultiSeatService(characters, objects);
			ActionQueueService queue = new ActionQueueService(service, characters, command => objects.Contains(command.TargetId), CooldownTicks);
			queue.Enqueue(SitOnSeat(ActorA, FirstSofaSeat));
			queue.Enqueue(SitOnSeat(ActorB, SecondSofaSeat));
			queue.Enqueue(SitOnSeat(ActorC, FirstSofaSeat));

			queue.Advance(1);

			Assert.That(service.CurrentOf(ActorA), Is.Not.Null);
			Assert.That(service.CurrentOf(ActorB), Is.Not.Null);
			Assert.That(service.CurrentOf(ActorC), Is.Null);
			Assert.That(queue.QueueOf(ActorC), Has.Count.EqualTo(1));
			Assert.That(service.SlotOwnerOf(FirstSofaSeat), Is.EqualTo(service.CurrentOf(ActorA).ExecutionId));
			Assert.That(service.SlotOwnerOf(SecondSofaSeat), Is.EqualTo(service.CurrentOf(ActorB).ExecutionId));

			service.Cancel(ActorA);
			queue.Advance(1);

			Assert.That(service.CurrentOf(ActorC), Is.Not.Null);
			Assert.That(service.SlotOwnerOf(FirstSofaSeat), Is.EqualTo(service.CurrentOf(ActorC).ExecutionId));
		}

		[Test]
		public void SlotConflictPriority_IsStableByActorIdAndNotQueueSource()
		{
			int playerItem = _queue.Enqueue(SitCommand(ActorB), QueueSource.Player).ItemId;
			_queue.Enqueue(SitCommand(ActorA), QueueSource.Autonomy);

			_queue.Advance(1);

			Assert.That(_service.CurrentOf(ActorA), Is.Not.Null);
			Assert.That(_service.CurrentOf(ActorB), Is.Null);
			Assert.That(_queue.QueueOf(ActorB).Single().Id, Is.EqualTo(playerItem));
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
		public void CriticalNeedAutomaticallyInterruptsOptionalAutonomy()
		{
			_queue.SetMode(ActorA, AutonomyMode.BasicNeeds);
			Assert.That(_queue.Enqueue(SitCommand(ActorA), QueueSource.Autonomy).Accepted, Is.True);
			_queue.Advance(1);
			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("sit"));

			NeedsOf(ActorA).SetPoints(NeedKind.Energy, 5m);
			_queue.Advance(1);

			ActionExecution current = _service.CurrentOf(ActorA);

			Assert.That(current.Command.ActionId, Is.EqualTo("sleep"));
			Assert.That(_queue.CurrentSourceOf(ActorA), Is.EqualTo(QueueSource.Autonomy));
			Assert.That(_queue.CurrentItemIdOf(ActorA, current.ExecutionId), Is.EqualTo(0));
			Assert.That(_changes.Any(change => change.Kind == QueueChangeKind.Started && change.Source == QueueSource.Autonomy && change.ItemId == 0), Is.True);
			Assert.That(_changes.Single(change => change.Kind == QueueChangeKind.CurrentInterrupted).InterruptReason, Is.EqualTo(QueueInterruptReason.CriticalNeed));
		}

		[Test]
		public void CriticalNeedDoesNotAutomaticallyInterruptPlayerActions()
		{
			_queue.SetMode(ActorA, AutonomyMode.BasicNeeds);
			_queue.Enqueue(SitCommand(ActorA));
			_queue.Advance(1);
			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("sit"));

			NeedsOf(ActorA).SetPoints(NeedKind.Energy, 5m);
			_queue.Advance(1);

			Assert.That(_service.CurrentOf(ActorA).Command.ActionId, Is.EqualTo("sit"));
			Assert.That(_changes.Any(change => change.Kind == QueueChangeKind.CurrentInterrupted), Is.False);
		}

		[Test]
		public void CriticalNeedDoesNotRestartTheSameAutonomousAction()
		{
			_queue.SetMode(ActorA, AutonomyMode.BasicNeeds);
			NeedsOf(ActorA).SetPoints(NeedKind.Energy, 5m);
			_queue.Advance(1);
			ActionExecution firstExecution = _service.CurrentOf(ActorA);

			_queue.Advance(1);

			Assert.That(_service.CurrentOf(ActorA).ExecutionId, Is.EqualTo(firstExecution.ExecutionId));
			Assert.That(_changes.Any(change => change.Kind == QueueChangeKind.CurrentInterrupted), Is.False);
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
			ActionDefinition sleep = new ActionDefinition("sleep", SleepTicks, "energy:+85", "", "", "none", "bed", "", EditionAvailability.AllEditions, ContentStatus.Implemented);
			ActionDefinition takeFood = new ActionDefinition("take_food", ShortTicks, "none", "", "", "none", "fridge", "", EditionAvailability.AllEditions, ContentStatus.Implemented);

			return new ActionService(ActionTestWorld.Catalog(sit, sleep, takeFood), characters, ActionTestWorld.Objects(("bed_basic", BedSlot), ("sofa_basic", SofaSlot), ("fridge_basic", FridgeSlot)), GameEdition.Full, ApproachTimeout);
		}

		private static ActionService CreateMultiSeatService(CharacterRegistry characters, WorldObjectRegistry objects)
		{
			ActionDefinition sit = new ActionDefinition("sit", ShortTicks, "none", "", "", "none", "seat", "", EditionAvailability.AllEditions, ContentStatus.Implemented);
			return new ActionService(ActionTestWorld.Catalog(sit), characters, objects, GameEdition.Full, ApproachTimeout);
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

		private static ActionCommand SitOnSeat(string actor, string slotId)
		{
			return new ActionCommand(actor, "sofa.multi", slotId, "sit");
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
