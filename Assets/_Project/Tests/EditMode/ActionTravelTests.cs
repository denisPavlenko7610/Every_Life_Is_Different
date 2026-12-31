using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class ActionTravelTests
	{
		private const string ActorId = "actor.travel";
		private const string BedId = "object.bed";
		private const string SlotId = "slot.bed";
		private static readonly WorldPosition Origin = new WorldPosition(0f, 0f, 0f);
		private static readonly WorldPosition Corner = new WorldPosition(0f, 0f, 2f);
		private static readonly WorldPosition Destination = new WorldPosition(3f, 0f, 2f);

		[Test]
		public void ActionAutomaticallyArrivesAfterNavMeshTravelTicksAndPreservesProgressPosition()
		{
			CreateWorld(out GameDataCatalog catalog, out CharacterRegistry characters, out WorldObjectRegistry objects);
			FixedTravelRouteProvider routeProvider = new FixedTravelRouteProvider(Corner, 2f);
			ActionService service = new ActionService(catalog, characters, objects, GameEdition.Full, 1, travelRouteProvider: routeProvider);
			SubmitResult submitted = service.Submit(new ActionCommand(ActorId, BedId, SlotId, "sleep"));

			Assert.That(submitted.Started, Is.True);
			Assert.That(submitted.Execution.Stage, Is.EqualTo(ActionStage.Approach));
			Assert.That(submitted.Execution.Route.DurationTicks, Is.EqualTo(3));
			Assert.That(submitted.Execution.ApproachTimeoutTicks, Is.EqualTo(4));
			Assert.That(service.NotifyArrived(submitted.Execution.ExecutionId), Is.False);

			service.Advance(1);

			Assert.That(characters.Get(ActorId).State.Position, Is.EqualTo(Corner));
			Assert.That(submitted.Execution.Stage, Is.EqualTo(ActionStage.Approach));
			ActionServiceSnapshot snapshot = JsonUtility.FromJson<ActionServiceSnapshot>(JsonUtility.ToJson(service.CaptureSnapshot()));
			ActionService restored = new ActionService(catalog, characters, objects, GameEdition.Full, 1, travelRouteProvider: routeProvider);

			Assert.That(restored.TryRestoreSnapshot(snapshot), Is.True);
			ActionExecution restoredExecution = restored.CurrentOf(ActorId);
			Assert.That(restoredExecution.Route, Is.Not.Null);
			Assert.That(restoredExecution.StageTicks, Is.EqualTo(1));
			Assert.That(restoredExecution.Route.PositionAtTick(restoredExecution.StageTicks), Is.EqualTo(Corner));

			restored.Advance(2);

			Assert.That(characters.Get(ActorId).State.Position, Is.EqualTo(Destination));
			Assert.That(restoredExecution.Stage, Is.EqualTo(ActionStage.Perform));
			Assert.That(restoredExecution.PerformProgress, Is.Zero);

			restored.Advance(restoredExecution.DurationTicks);

			Assert.That(restoredExecution.Outcome, Is.EqualTo(ActionOutcome.Completed));
			Assert.That(restored.CurrentOf(ActorId), Is.Null);
		}

		[Test]
		public void MissingNavMeshRouteFailsBeforeReplacingCurrentAction()
		{
			CreateWorld(out GameDataCatalog catalog, out CharacterRegistry characters, out WorldObjectRegistry objects);
			ActionService service = new ActionService(
				catalog,
				characters,
				objects,
				GameEdition.Full,
				travelRouteProvider: new MissingTravelRouteProvider());

			SubmitResult result = service.Submit(new ActionCommand(ActorId, BedId, SlotId, "sleep"));

			Assert.That(result.Started, Is.False);
			Assert.That(result.Failure, Is.EqualTo(ActionFailure.Unreachable));
			Assert.That(service.CurrentOf(ActorId), Is.Null);
			Assert.That(service.SlotOwnerOf(SlotId), Is.Null);
		}

		[Test]
		public void CancelledTravelReleasesSlotAndRejectsStaleArrival()
		{
			CreateWorld(out GameDataCatalog catalog, out CharacterRegistry characters, out WorldObjectRegistry objects);
			ActionService service = new ActionService(
				catalog,
				characters,
				objects,
				GameEdition.Full,
				travelRouteProvider: new FixedTravelRouteProvider(Corner, 2f));
			SubmitResult submitted = service.Submit(new ActionCommand(ActorId, BedId, SlotId, "sleep"));

			service.Advance(1);

			Assert.That(characters.Get(ActorId).State.Position, Is.EqualTo(Corner));
			Assert.That(service.Cancel(ActorId), Is.True);
			Assert.That(service.NotifyArrived(submitted.Execution.ExecutionId), Is.False);
			Assert.That(service.CurrentOf(ActorId), Is.Null);
			Assert.That(service.SlotOwnerOf(SlotId), Is.Null);
			Assert.That(characters.Get(ActorId).State.Position, Is.EqualTo(Corner));
		}

		private static void CreateWorld(out GameDataCatalog catalog, out CharacterRegistry characters, out WorldObjectRegistry objects)
		{
			ActionDefinition sleep = new ActionDefinition(
				"sleep",
				2,
				"none",
				string.Empty,
				string.Empty,
				"none",
				"bed",
				string.Empty,
				EditionAvailability.AllEditions,
				ContentStatus.Implemented);
			ItemDefinition bed = new ItemDefinition(
				"bed_basic",
				"furniture",
				0,
				1,
				0,
				1m,
				1m,
				"floor",
				new[] { "sleep" },
				EditionAvailability.AllEditions);
			catalog = new GameDataCatalog(
				new[] { bed },
				new FoodDefinition[0],
				new RecipeDefinition[0],
				new[] { sleep },
				new ParameterDefinition[0]);
			characters = ActionTestWorld.Characters(ActorId);
			characters.Get(ActorId).State.SetPosition(Origin);
			objects = new WorldObjectRegistry(catalog);
			objects.Register(BedId, bed.Id, new[] { SlotId }, approachPosition: Destination);
		}

		[Test]
		public void StopShort_EndsBeforeDestinationAcrossCornersAndNeverPassesOrigin()
		{
			TravelRoute route = new TravelRoute(new[]
			{
				new WorldPosition(0f, 0f, 0f),
				new WorldPosition(4f, 0f, 0f),
				new WorldPosition(4f, 0f, 1f)
			}, 1f);

			Assert.That(route.StopShort(0.5f).Destination, Is.EqualTo(new WorldPosition(4f, 0f, 0.5f)));
			Assert.That(route.StopShort(2f).Destination, Is.EqualTo(new WorldPosition(3f, 0f, 0f)));
			Assert.That(route.StopShort(10f).Destination, Is.EqualTo(route.Origin));
			Assert.That(route.StopShort(10f).DurationTicks, Is.Zero);
		}

		private sealed class FixedTravelRouteProvider : ITravelRouteProvider
		{
			private readonly WorldPosition _corner;
			private readonly float _speed;

			public FixedTravelRouteProvider(WorldPosition corner, float speed)
			{
				_corner = corner;
				_speed = speed;
			}

			public bool TryCreateRoute(string actorId, WorldPosition origin, WorldPosition destination, out TravelRoute route)
			{
				route = new TravelRoute(new[] { origin, _corner, destination }, _speed);

				return true;
			}
		}

		private sealed class MissingTravelRouteProvider : ITravelRouteProvider
		{
			public bool TryCreateRoute(string actorId, WorldPosition origin, WorldPosition destination, out TravelRoute route)
			{
				route = null;

				return false;
			}
		}
	}
}