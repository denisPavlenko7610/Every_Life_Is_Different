using System.Collections.Generic;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Housing;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class FurnitureMoveTests
	{
		private const string ActorId = "actor.furniture.move";
		private const string BedId = "object.furniture.bed";
		private const string SecondBedId = "object.furniture.bed.second";
		private const string SofaId = "object.furniture.sofa";
		private const string BedSlotId = "slot.furniture.bed";
		private const string SecondBedSlotId = "slot.furniture.bed.second";
		private const string SofaSlotId = "slot.furniture.sofa";
		private static readonly WorldPosition BedStart = new WorldPosition(1f, 0f, 0f);
		private static readonly WorldPosition SecondBedStart = new WorldPosition(8f, 0f, 0f);
		private static readonly WorldPosition BedMoved = new WorldPosition(3f, 0f, 0f);
		private static readonly WorldPosition SofaStart = new WorldPosition(5f, 0f, 0f);

		[Test]
		public void WorldPosition_RejectsNonFiniteCoordinates()
		{
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new WorldPosition(float.NaN, 0f, 0f));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new WorldPosition(0f, float.PositiveInfinity, 0f));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new WorldPosition(0f, 0f, float.NegativeInfinity));
		}

		[Test]
		public void WorldPosition_DistanceRejectsOverflowAndReturnsFiniteDistance()
		{
			WorldPosition origin = new WorldPosition(0f, 0f, 0f);
			Assert.That(origin.DistanceTo(new WorldPosition(3f, 4f, 0f)), Is.EqualTo(5f));

			WorldPosition maximum = new WorldPosition(float.MaxValue, 0f, 0f);
			WorldPosition negativeMaximum = new WorldPosition(-float.MaxValue, 0f, 0f);
			Assert.Throws<System.ArgumentOutOfRangeException>(() => maximum.DistanceTo(negativeMaximum));
		}

		[Test]
		public void WorldPosition_LerpClampsToEndpointsAndInterpolatesBetweenThem()
		{
			WorldPosition from = new WorldPosition(0f, 2f, 4f);
			WorldPosition to = new WorldPosition(10f, 12f, 14f);

			Assert.That(WorldPosition.Lerp(from, to, -1f), Is.EqualTo(from));
			Assert.That(WorldPosition.Lerp(from, to, 0.5f), Is.EqualTo(new WorldPosition(5f, 7f, 9f)));
			Assert.That(WorldPosition.Lerp(from, to, 2f), Is.EqualTo(to));
		}

		private GameDataCatalog _catalog;
		private CharacterRegistry _characters;
		private WorldObjectRegistry _objects;
		private ActionService _actions;
		private ActionQueueService _queue;
		private RoomFurnitureLayout _layout;
		private FurniturePlacement _bedPlacement;
		private FurniturePlacement _secondBedPlacement;
		private FurniturePlacement _sofaPlacement;
		private FurnitureMoveService _moveService;
		private CapturingTravelRouteProvider _routeProvider;

		[SetUp]
		public void CreateFixture()
		{
			ItemDefinition[] items =
			{
				new ItemDefinition("bed_basic", "furniture", 0, 1, 0, 1m, 1m, "floor", new[] { "sleep" }, EditionAvailability.AllEditions),
				new ItemDefinition("sofa_basic", "furniture", 0, 1, 0, 2m, 1m, "floor", new[] { "sit" }, EditionAvailability.AllEditions)
			};
			ActionDefinition[] actions =
			{
				new ActionDefinition("sleep", 10, "none", string.Empty, string.Empty, "none", "bed", string.Empty, EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition("sit", 10, "none", string.Empty, string.Empty, "none", "seat", string.Empty, EditionAvailability.AllEditions, ContentStatus.Implemented)
			};
			_catalog = new GameDataCatalog(items, new FoodDefinition[0], new RecipeDefinition[0], actions, new ParameterDefinition[0]);
			_characters = ActionTestWorld.Characters(ActorId);
			_characters.Get(ActorId).State.SetInitialPosition(new WorldPosition(0f, 0f, 0f));
			_objects = new WorldObjectRegistry(_catalog);
			_objects.Register(BedId, "bed_basic", new[] { BedSlotId }, WorldObjectAccess.Accessible, BedStart);
			_objects.Register(SecondBedId, "bed_basic", new[] { SecondBedSlotId }, WorldObjectAccess.Accessible, SecondBedStart);
			_objects.Register(SofaId, "sofa_basic", new[] { SofaSlotId }, WorldObjectAccess.Accessible, SofaStart);
			_routeProvider = new CapturingTravelRouteProvider();
			_actions = new ActionService(_catalog, _characters, _objects, GameEdition.Full, travelRouteProvider: _routeProvider);
			_queue = new ActionQueueService(_actions, _characters, command => _objects.Contains(command.TargetId), ActionService.DefaultApproachTimeoutTicks);
			_layout = new RoomFurnitureLayout(10, 4, 1m);
			_bedPlacement = _layout.CreatePlacement(BedId, items[0], 0, 0, 0);
			_secondBedPlacement = _layout.CreatePlacement(SecondBedId, items[0], 8, 0, 0);
			_sofaPlacement = _layout.CreatePlacement(SofaId, items[1], 5, 0, 0);
			_layout.Place(_bedPlacement);
			_layout.Place(_secondBedPlacement);
			_layout.Place(_sofaPlacement);
			_moveService = new FurnitureMoveService(_layout, _objects, _actions);
		}

		[Test]
		public void FurnitureMoveService_ConstructorRejectsNullDependencies()
		{
			Assert.Throws<System.ArgumentNullException>(() => new FurnitureMoveService(null, _objects, _actions));
			Assert.Throws<System.ArgumentNullException>(() => new FurnitureMoveService(_layout, null, _actions));
			Assert.Throws<System.ArgumentNullException>(() => new FurnitureMoveService(_layout, _objects, null));
		}

		[Test]
		public void TryMove_RejectsNullPlacements()
		{
			Assert.Throws<System.ArgumentNullException>(() => _moveService.TryMove(BedId, null, _bedPlacement, BedMoved, out FurnitureMoveFailure _));
			Assert.Throws<System.ArgumentNullException>(() => _moveService.TryMove(BedId, _bedPlacement, null, BedMoved, out FurnitureMoveFailure _));
		}

		[Test]
		public void TryMove_RejectsActiveReservationWithoutChangingPlacementOrApproachPoint()
		{
			SubmitResult submitted = _actions.Submit(new ActionCommand(ActorId, BedId, BedSlotId, "sleep"));
			FurniturePlacement movedPlacement = _layout.CreatePlacement(BedId, GetItem("bed_basic"), 2, 0, 0);

			Assert.That(submitted.Started, Is.True);
			Assert.That(_moveService.TryMove(BedId, _bedPlacement, movedPlacement, BedMoved, out FurnitureMoveFailure failure), Is.False);

			Assert.That(failure, Is.EqualTo(FurnitureMoveFailure.ActiveReservation));
			Assert.That(_objects.Get(BedId).ApproachPosition, Is.EqualTo(BedStart));
			Assert.That(_layout.Placements[0], Is.SameAs(_bedPlacement));
		}

		[Test]
		public void TryMove_RejectsVisualExitReservationUntilItIsReleased()
		{
			SubmitResult submitted = _actions.Submit(new ActionCommand(ActorId, BedId, BedSlotId, "sleep"));
			_actions.Advance(1);
			ActionExecution execution = _actions.CurrentOf(ActorId);
			FurniturePlacement movedPlacement = _layout.CreatePlacement(BedId, GetItem("bed_basic"), 2, 0, 0);

			Assert.That(submitted.Started, Is.True);
			Assert.That(execution.Stage, Is.EqualTo(ActionStage.Perform));
			Assert.That(_actions.RequestVisualExitReservation(execution.ExecutionId), Is.True);
			Assert.That(_actions.Cancel(ActorId), Is.True);
			Assert.That(_actions.CurrentOf(ActorId), Is.Null);
			Assert.That(_actions.SlotOwnerOf(BedSlotId), Is.EqualTo(execution.ExecutionId));
			Assert.That(_moveService.TryMove(BedId, _bedPlacement, movedPlacement, BedMoved, out FurnitureMoveFailure failure), Is.False);
			Assert.That(failure, Is.EqualTo(FurnitureMoveFailure.ActiveReservation));

			Assert.That(_actions.CompleteVisualExit(execution.ExecutionId), Is.True);
			Assert.That(_actions.SlotOwnerOf(BedSlotId), Is.Null);
			Assert.That(_moveService.TryMove(BedId, _bedPlacement, movedPlacement, BedMoved, out failure), Is.True);
		}

		[Test]
		public void TryMove_PreservesQueuedIntentAndStartsItAtTheNewApproachPoint()
		{
			Assert.That(_queue.Enqueue(new ActionCommand(ActorId, SofaId, SofaSlotId, "sit")).Accepted, Is.True);
			_queue.Advance(1);
			Assert.That(_actions.CurrentOf(ActorId).Command.TargetId, Is.EqualTo(SofaId));
			Assert.That(_queue.Enqueue(new ActionCommand(ActorId, BedId, BedSlotId, "sleep")).Accepted, Is.True);
			FurniturePlacement movedPlacement = _layout.CreatePlacement(BedId, GetItem("bed_basic"), 2, 0, 0);

			Assert.That(_queue.QueueOf(ActorId), Has.Count.EqualTo(1));
			Assert.That(_moveService.TryMove(BedId, _bedPlacement, movedPlacement, BedMoved, out FurnitureMoveFailure failure), Is.True);

			Assert.That(failure, Is.EqualTo(FurnitureMoveFailure.None));
			Assert.That(_objects.Get(BedId).ApproachPosition, Is.EqualTo(BedMoved));
			Assert.That(_layout.Placements[0], Is.SameAs(movedPlacement));
			Assert.That(_queue.QueueOf(ActorId)[0].Command.TargetId, Is.EqualTo(BedId));

			_queue.CancelCurrent(ActorId);
			_queue.Advance(1);

			Assert.That(_actions.CurrentOf(ActorId).Command.TargetId, Is.EqualTo(BedId));
			Assert.That(_routeProvider.Destinations[_routeProvider.Destinations.Count - 1], Is.EqualTo(BedMoved));
		}

		[Test]
		public void TryMove_PersistsUpdatedApproachPointInRegistrySnapshot()
		{
			FurniturePlacement movedPlacement = _layout.CreatePlacement(BedId, GetItem("bed_basic"), 2, 0, 0);

			Assert.That(_moveService.TryMove(BedId, _bedPlacement, movedPlacement, BedMoved, out FurnitureMoveFailure failure), Is.True);
			WorldObjectRegistry restored = new WorldObjectRegistry(_catalog);

			Assert.That(restored.TryRestoreSnapshot(_objects.CaptureSnapshot()), Is.True);
			Assert.That(restored.Get(BedId).ApproachPosition, Is.EqualTo(BedMoved));
			Assert.That(restored.Get(BedId).SlotIds, Is.EqualTo(new[] { BedSlotId }));
			Assert.That(_objects.TryGetOwnerOfSlot(BedSlotId, out WorldObject owner), Is.True);
			Assert.That(owner, Is.SameAs(_objects.Get(BedId)));
			Assert.That(failure, Is.EqualTo(FurnitureMoveFailure.None));
		}

		[Test]
		public void TryMove_PreservesOtherActiveReservationsAcrossRegistryAndActionSnapshots()
		{
			SubmitResult submitted = _actions.Submit(new ActionCommand(ActorId, SofaId, SofaSlotId, "sit"));
			FurniturePlacement movedPlacement = _layout.CreatePlacement(BedId, GetItem("bed_basic"), 2, 0, 0);

			Assert.That(submitted.Started, Is.True);
			Assert.That(_moveService.TryMove(BedId, _bedPlacement, movedPlacement, BedMoved, out FurnitureMoveFailure failure), Is.True);

			WorldObjectRegistry restoredObjects = new WorldObjectRegistry(_catalog);
			Assert.That(restoredObjects.TryRestoreSnapshot(_objects.CaptureSnapshot()), Is.True);
			ActionService restoredActions = new ActionService(_catalog, _characters, restoredObjects, GameEdition.Full);

			Assert.That(restoredActions.TryRestoreSnapshot(_actions.CaptureSnapshot()), Is.True);
			Assert.That(restoredObjects.Get(BedId).ApproachPosition, Is.EqualTo(BedMoved));
			Assert.That(restoredActions.SlotOwnerOf(SofaSlotId), Is.EqualTo(submitted.Execution.ExecutionId));
			Assert.That(restoredObjects.TryGetOwnerOfSlot(SofaSlotId, out WorldObject owner), Is.True);
			Assert.That(owner, Is.SameAs(restoredObjects.Get(SofaId)));
			Assert.That(failure, Is.EqualTo(FurnitureMoveFailure.None));
		}

		[Test]
		public void TryMove_RejectsOverlappingPlacementWithoutChangingWorldState()
		{
			FurniturePlacement overlappingPlacement = _layout.CreatePlacement(BedId, GetItem("bed_basic"), 5, 0, 0);

			Assert.That(_moveService.TryMove(BedId, _bedPlacement, overlappingPlacement, BedMoved, out FurnitureMoveFailure failure), Is.False);

			Assert.That(failure, Is.EqualTo(FurnitureMoveFailure.InvalidPlacement));
			Assert.That(_objects.Get(BedId).ApproachPosition, Is.EqualTo(BedStart));
			Assert.That(_layout.Placements[0], Is.SameAs(_bedPlacement));
			Assert.That(_layout.Placements[1], Is.SameAs(_secondBedPlacement));
			Assert.That(_layout.Placements[2], Is.SameAs(_sofaPlacement));
		}

		[Test]
		public void TryMove_DoesNotMoveAnotherInstanceOfTheSameDefinition()
		{
			FurniturePlacement replacement = _layout.CreatePlacement(BedId, GetItem("bed_basic"), 2, 0, 0);

			Assert.That(_moveService.TryMove(BedId, _secondBedPlacement, replacement, BedMoved, out FurnitureMoveFailure failure), Is.False);

			Assert.That(failure, Is.EqualTo(FurnitureMoveFailure.WrongPlacement));
			Assert.That(_objects.Get(BedId).ApproachPosition, Is.EqualTo(BedStart));
			Assert.That(_objects.Get(SecondBedId).ApproachPosition, Is.EqualTo(SecondBedStart));
			Assert.That(_layout.Placements[0], Is.SameAs(_bedPlacement));
			Assert.That(_layout.Placements[1], Is.SameAs(_secondBedPlacement));
		}

		private ItemDefinition GetItem(string definitionId)
		{
			_catalog.TryGetItem(definitionId, out ItemDefinition item);

			return item;
		}

		private sealed class CapturingTravelRouteProvider : ITravelRouteProvider
		{
			public List<WorldPosition> Destinations { get; } = new List<WorldPosition>();

			public bool TryCreateRoute(string actorId, WorldPosition origin, WorldPosition destination, out TravelRoute route)
			{
				Destinations.Add(destination);
				route = new TravelRoute(new[] { origin, destination }, 1f);

				return true;
			}
		}
	}
}