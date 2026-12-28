using System;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.World;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class WorldObjectTests
	{
		private const string BedDefinition = "bed_basic";
		private const string SofaDefinition = "sofa_basic";
		private const string FirstBed = "object.bed.1";
		private const string SecondBed = "object.bed.2";
		private const string Sofa = "object.sofa.1";
		private const string FirstBedSlot = "object.bed.1.slot0";
		private const string SecondBedSlot = "object.bed.2.slot0";
		private const string SofaSlot = "object.sofa.1.slot0";
		private const string ActorA = "actor.a";
		private const string ActorB = "actor.b";
		private const string SleepId = "sleep";
		private const int SleepTicks = 60;
		private const int ApproachTimeout = 300;

		private WorldObjectRegistry _objects;

		[SetUp]
		public void CreateRegistry()
		{
			_objects = new WorldObjectRegistry(ActionTestWorld.ItemCatalog(BedDefinition, SofaDefinition));
		}

		[Test]
		public void Register_StoresDefinitionAndSlotsUnderAStableInstanceId()
		{
			WorldObject bed = _objects.Register(FirstBed, BedDefinition, new[] { FirstBedSlot });

			Assert.That(bed.InstanceId, Is.EqualTo(FirstBed));
			Assert.That(bed.DefinitionId, Is.EqualTo(BedDefinition));
			Assert.That(bed.SlotIds, Is.EqualTo(new[] { FirstBedSlot }));
			Assert.That(bed.HasSlot(FirstBedSlot), Is.True);
			Assert.That(bed.HasSlot(SecondBedSlot), Is.False);
			Assert.That(bed.HasSlot(null), Is.False);
			Assert.That(_objects.Contains(FirstBed), Is.True);
			Assert.That(_objects.Get(FirstBed), Is.SameAs(bed));
			Assert.That(_objects.TryGetOwnerOfSlot(FirstBedSlot, out WorldObject owner), Is.True);
			Assert.That(owner, Is.SameAs(bed));
		}

		[TestCase("town.h01.home", "town.h02.home", true)]
		[TestCase("town.h01.home", "town.h01.home", false)]
		[TestCase("town.h01.home", null, false)]
		[TestCase("", "town.h02.home", false)]
		public void IsForeignTo_RefusesOnlyAnotherResidentsHome(string objectHome, string actorHome, bool expected)
		{
			_objects.Register("bed", BedDefinition, new[] { "bed.slot" }, homeId: objectHome);

			Assert.That(_objects.Get("bed").IsForeignTo(actorHome), Is.EqualTo(expected));
		}

		[Test]
		public void Register_KeepsTheHomeThroughSaving()
		{
			WorldObject bed = _objects.Register(FirstBed, BedDefinition, new[] { FirstBedSlot }, homeId: "town.h01.home");
			WorldObject sofa = _objects.Register(Sofa, SofaDefinition, new[] { SofaSlot });

			Assert.That(bed.HomeId, Is.EqualTo("town.h01.home"));
			Assert.That(sofa.HomeId, Is.EqualTo(WorldObject.NoHome));

			WorldObjectRegistry restored = new WorldObjectRegistry(ActionTestWorld.ItemCatalog(BedDefinition, SofaDefinition));

			Assert.That(restored.TryRestoreSnapshot(_objects.CaptureSnapshot()), Is.True);
			Assert.That(restored.Get(FirstBed).HomeId, Is.EqualTo("town.h01.home"));
			Assert.That(restored.Get(Sofa).HomeId, Is.EqualTo(WorldObject.NoHome));
			Assert.Throws<ArgumentException>(() => _objects.Register(SecondBed, BedDefinition, new[] { SecondBedSlot }, homeId: " "));
		}

		[Test]
		public void TwoObjectsOfOneDefinitionHaveDifferentInstancesAndSlots()
		{
			WorldObject first = _objects.Register(FirstBed, BedDefinition, new[] { FirstBedSlot });
			WorldObject second = _objects.Register(SecondBed, BedDefinition, new[] { SecondBedSlot });

			Assert.That(second, Is.Not.SameAs(first));
			Assert.That(second.DefinitionId, Is.EqualTo(first.DefinitionId));
			Assert.That(second.InstanceId, Is.Not.EqualTo(first.InstanceId));
			Assert.That(second.SlotIds.Intersect(first.SlotIds), Is.Empty);
			Assert.That(_objects.TryGetOwnerOfSlot(SecondBedSlot, out WorldObject owner) && owner == second, Is.True);
		}

		[Test]
		public void All_IsOrderedByInstanceIdRegardlessOfRegistrationOrder()
		{
			_objects.Register(Sofa, SofaDefinition, new[] { SofaSlot });
			_objects.Register(SecondBed, BedDefinition, new[] { SecondBedSlot });
			_objects.Register(FirstBed, BedDefinition, new[] { FirstBedSlot });

			Assert.That(_objects.All.Select(item => item.InstanceId), Is.EqualTo(new[] { FirstBed, SecondBed, Sofa }));
		}

		[Test]
		public void DuplicateInstanceId_IsDiagnosedAndChangesNothing()
		{
			_objects.Register(FirstBed, BedDefinition, new[] { FirstBedSlot });

			InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => _objects.Register(FirstBed, SofaDefinition, new[] { SofaSlot }));

			Assert.That(error.Message, Does.Contain(FirstBed));
			Assert.That(_objects.All.Count, Is.EqualTo(1));
			Assert.That(_objects.Get(FirstBed).DefinitionId, Is.EqualTo(BedDefinition));
			Assert.That(_objects.TryGetOwnerOfSlot(SofaSlot, out WorldObject _), Is.False);
		}

		[Test]
		public void DuplicateSlotId_IsDiagnosedAndRegistersNothing()
		{
			_objects.Register(FirstBed, BedDefinition, new[] { FirstBedSlot });

			InvalidOperationException other = Assert.Throws<InvalidOperationException>(() => _objects.Register(SecondBed, BedDefinition, new[] { SecondBedSlot, FirstBedSlot }));
			InvalidOperationException same = Assert.Throws<InvalidOperationException>(() => _objects.Register(SecondBed, BedDefinition, new[] { SecondBedSlot, SecondBedSlot }));

			Assert.That(other.Message, Does.Contain(FirstBedSlot));
			Assert.That(same.Message, Does.Contain(SecondBedSlot));
			Assert.That(_objects.Contains(SecondBed), Is.False);
			Assert.That(_objects.TryGetOwnerOfSlot(SecondBedSlot, out WorldObject _), Is.False);
		}

		[Test]
		public void Register_RejectsInvalidArguments()
		{
			Assert.Throws<ArgumentException>(() => _objects.Register(" ", BedDefinition, new[] { FirstBedSlot }));
			Assert.Throws<ArgumentException>(() => _objects.Register("Bed 1", BedDefinition, new[] { FirstBedSlot }));
			Assert.Throws<ArgumentException>(() => _objects.Register(FirstBed, "", new[] { FirstBedSlot }));
			Assert.Throws<ArgumentException>(() => _objects.Register(FirstBed, "ghost_item", new[] { FirstBedSlot }));
			Assert.Throws<ArgumentException>(() => _objects.Register(FirstBed, BedDefinition, new[] { "" }));
			Assert.Throws<ArgumentNullException>(() => _objects.Register(FirstBed, BedDefinition, null));
			Assert.Throws<ArgumentNullException>(() => new WorldObjectRegistry(null));
			Assert.That(_objects.All, Is.Empty);
		}

		[Test]
		public void Queries_DoNotCreateOrThrowForUnknownIds()
		{
			Assert.That(_objects.Contains(null), Is.False);
			Assert.That(_objects.Contains(FirstBed), Is.False);
			Assert.That(_objects.TryGet(FirstBed, out WorldObject _), Is.False);
			Assert.That(_objects.TryGetOwnerOfSlot(null, out WorldObject _), Is.False);
			Assert.Throws<KeyNotFoundException>(() => _objects.Get(FirstBed));
			Assert.That(_objects.All, Is.Empty);
		}

		[Test]
		public void Remove_ForgetsTheObjectItsSlotsAndFreesTheIdsForReuse()
		{
			_objects.Register(FirstBed, BedDefinition, new[] { FirstBedSlot });
			List<string> removed = new List<string>();
			_objects.Removed += item => removed.Add(item.InstanceId);

			Assert.That(_objects.Remove(FirstBed), Is.True);
			Assert.That(_objects.Remove(FirstBed), Is.False);
			Assert.That(removed, Is.EqualTo(new[] { FirstBed }));
			Assert.That(_objects.Contains(FirstBed), Is.False);
			Assert.That(_objects.TryGetOwnerOfSlot(FirstBedSlot, out WorldObject _), Is.False);
			Assert.DoesNotThrow(() => _objects.Register(FirstBed, BedDefinition, new[] { FirstBedSlot }));
		}

		[Test]
		public void TwoBedsOfOneDefinitionCanBeUsedByTwoActorsAtOnce()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			RegisterBothBeds();

			SubmitResult first = service.Submit(SleepOn(ActorA, FirstBed, FirstBedSlot));
			SubmitResult second = service.Submit(SleepOn(ActorB, SecondBed, SecondBedSlot));

			Assert.That(first.Started && second.Started, Is.True);
			Assert.That(service.SlotOwnerOf(FirstBedSlot), Is.EqualTo(first.Execution.ExecutionId));
			Assert.That(service.SlotOwnerOf(SecondBedSlot), Is.EqualTo(second.Execution.ExecutionId));
			Assert.That(service.IsSlotFreeFor(FirstBedSlot, ActorB), Is.False);
			Assert.That(service.IsSlotFreeFor(SecondBedSlot, ActorA), Is.False);
		}

		[Test]
		public void OneBedStaysOccupiedForOthersAndFreeingItLeavesTheOtherBedAlone()
		{
			ActionService service = CreateService(out CharacterRegistry characters);
			RegisterBothBeds();
			characters.Register("actor.c", CharacterControl.Npc, "account.actor.c");
			service.Submit(SleepOn(ActorA, FirstBed, FirstBedSlot));
			service.Submit(SleepOn(ActorB, SecondBed, SecondBedSlot));

			Assert.That(service.Submit(SleepOn("actor.c", FirstBed, FirstBedSlot)).Failure, Is.EqualTo(ActionFailure.SlotOccupied));

			service.Cancel(ActorA);

			Assert.That(service.SlotOwnerOf(FirstBedSlot), Is.Null);
			Assert.That(service.SlotOwnerOf(SecondBedSlot), Is.Not.Null);
			Assert.That(service.CurrentOf(ActorB), Is.Not.Null);
			Assert.That(service.Submit(SleepOn("actor.c", FirstBed, FirstBedSlot)).Started, Is.True);
		}

		[Test]
		public void Submit_RefusesUnknownTargetsAndSlotsThatBelongToAnotherObject()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			RegisterBothBeds();

			Assert.That(service.Submit(SleepOn(ActorA, "object.bed.9", FirstBedSlot)).Failure, Is.EqualTo(ActionFailure.UnknownTarget));
			Assert.That(service.Submit(SleepOn(ActorA, FirstBed, "object.bed.9.slot0")).Failure, Is.EqualTo(ActionFailure.UnknownSlot));
			Assert.That(service.Submit(SleepOn(ActorA, FirstBed, SecondBedSlot)).Failure, Is.EqualTo(ActionFailure.UnknownSlot));
			Assert.That(service.Validate(SleepOn(ActorA, FirstBed, SecondBedSlot)), Is.EqualTo(ActionFailure.UnknownSlot));
			Assert.That(service.ActiveCount, Is.EqualTo(0));
			Assert.That(service.SlotOwnerOf(SecondBedSlot), Is.Null);
		}

		[Test]
		public void RemovingAnObjectCancelsOnlyTheExecutionsOnIt()
		{
			ActionService service = CreateService(out CharacterRegistry _);
			RegisterBothBeds();
			ActionExecution onFirst = service.Submit(SleepOn(ActorA, FirstBed, FirstBedSlot)).Execution;
			ActionExecution onSecond = service.Submit(SleepOn(ActorB, SecondBed, SecondBedSlot)).Execution;
			service.NotifyArrived(onFirst.ExecutionId);

			_objects.Remove(FirstBed);

			Assert.That(onFirst.Stage, Is.EqualTo(ActionStage.Finished));
			Assert.That(onFirst.Outcome, Is.EqualTo(ActionOutcome.Cancelled));
			Assert.That(service.CurrentOf(ActorA), Is.Null);
			Assert.That(service.SlotOwnerOf(FirstBedSlot), Is.Null);
			Assert.That(onSecond.Stage, Is.EqualTo(ActionStage.Approach));
			Assert.That(service.SlotOwnerOf(SecondBedSlot), Is.EqualTo(onSecond.ExecutionId));
			Assert.That(service.Submit(SleepOn(ActorA, FirstBed, FirstBedSlot)).Failure, Is.EqualTo(ActionFailure.UnknownTarget));
		}

		[Test]
		public void QueueRejectsUnknownTargetsAndSkipsItemsWhoseObjectWasRemoved()
		{
			CharacterRegistry characters = ActionTestWorld.Characters(ActorA);
			ActionService service = new ActionService(ActionTestWorld.Catalog(Sleep()), characters, _objects, GameEdition.Full, ApproachTimeout);
			ActionQueueService queue = new ActionQueueService(service, characters, command => _objects.Contains(command.TargetId), 0);
			RegisterBothBeds();
			List<QueueChange> changes = new List<QueueChange>();
			queue.Changed += changes.Add;

			Assert.That(queue.Enqueue(SleepOn(ActorA, "object.bed.9", FirstBedSlot)).Failure, Is.EqualTo(ActionFailure.UnknownTarget));
			Assert.That(queue.Enqueue(SleepOn(ActorA, FirstBed, FirstBedSlot)).Accepted, Is.True);

			_objects.Remove(FirstBed);
			queue.Advance(1);

			Assert.That(service.CurrentOf(ActorA), Is.Null);
			Assert.That(queue.QueueOf(ActorA), Is.Empty);
			Assert.That(changes.Any(change => change.Kind == QueueChangeKind.Skipped && change.SkipReason == QueueSkipReason.TargetUnavailable), Is.True);
		}

		private ActionService CreateService(out CharacterRegistry characters)
		{
			characters = ActionTestWorld.Characters(ActorA, ActorB);

			return new ActionService(ActionTestWorld.Catalog(Sleep()), characters, _objects, GameEdition.Full, ApproachTimeout);
		}

		private void RegisterBothBeds()
		{
			_objects.Register(FirstBed, BedDefinition, new[] { FirstBedSlot });
			_objects.Register(SecondBed, BedDefinition, new[] { SecondBedSlot });
		}

		private static ActionDefinition Sleep()
		{
			return new ActionDefinition(SleepId, SleepTicks, "none", "", "", "none", "bed", "", EditionAvailability.AllEditions, ContentStatus.Implemented);
		}

		private static ActionCommand SleepOn(string actor, string target, string slot)
		{
			return new ActionCommand(actor, target, slot, SleepId);
		}
	}
}
