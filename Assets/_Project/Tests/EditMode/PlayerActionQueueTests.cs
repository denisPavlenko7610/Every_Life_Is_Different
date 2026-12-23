using System.Collections.Generic;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class PlayerActionQueueTests
	{
		private const string ActorId = "actor.player";
		private const string AccountId = "account.player";
		private const string BedInstanceId = "bed.1";
		private const string BedSlotId = "bed.slot";
		private const string SleepActionId = "sleep";

		private static GameSession CreateSession()
		{
			ItemDefinition bed = new ItemDefinition(
				"bed_basic",
				"bed",
				0,
				1,
				0,
				1m,
				1m,
				"floor",
				new[] { SleepActionId },
				EditionAvailability.AllEditions);
			ActionDefinition sleep = new ActionDefinition(
				SleepActionId,
				1,
				"none",
				string.Empty,
				string.Empty,
				"none",
				"bed",
				string.Empty,
				EditionAvailability.AllEditions,
				ContentStatus.Implemented);
			ParameterDefinition[] needsParameters =
			{
				NeedParameter("hunger_decay", 3m),
				NeedParameter("energy_decay", 4m),
				NeedParameter("hygiene_decay", 2.5m),
				NeedParameter("social_decay", 2m),
				NeedParameter("fun_decay", 2.5m),
				NeedParameter("warning_threshold", 30m),
				NeedParameter("critical_threshold", 15m),
				NeedParameter("initial_value", 75m),
				new ParameterDefinition("economy", "minor_units_per_unit", 100m, "minor_units/unit", "PROPOSED_NOT_MEASURED", "int", null, null, "both", "legacy_contract"),
				new ParameterDefinition("economy", "start_cash", 500m, "units", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "legacy_contract")
			};
			GameDataCatalog catalog = new GameDataCatalog(
				new[] { bed },
				new FoodDefinition[0],
				new RecipeDefinition[0],
				new[] { sleep },
				needsParameters);
			GameSessionSettings settings = new GameSessionSettings(ActorId, AccountId, 8, GameEdition.Full, 60, seed: 1);
			GameSession session = GameSession.StartNew(settings, catalog);
			session.Objects.Register(BedInstanceId, bed.Id, new[] { BedSlotId });

			return session;
		}

		private static ParameterDefinition NeedParameter(string key, decimal value)
		{
			return new ParameterDefinition("needs", key, value, "points", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "legacy_contract");
		}

		private static ActionCommand SleepCommand(string actorId)
		{
			return new ActionCommand(actorId, BedInstanceId, BedSlotId, SleepActionId);
		}

		[Test]
		public void RunNowRejectsPausedAndUncontrolledActorsThenStartsQueuedPlayerAction()
		{
			using (GameSession session = CreateSession())
			{
				PlayerActionQueue playerActions = new PlayerActionQueue(session);
				EnqueueResult queued = playerActions.Enqueue(SleepCommand(ActorId));
				Assert.That(queued.Failure, Is.EqualTo(ActionFailure.None));

				session.Clock.RequestPause("dialog");
				SubmitResult paused = playerActions.RunNow(ActorId, queued.ItemId);
				Assert.That(paused.Started, Is.False);
				Assert.That(paused.Failure, Is.EqualTo(ActionFailure.Unavailable));
				Assert.That(session.Queue.QueueOf(ActorId), Has.Count.EqualTo(1));
				session.Clock.ReleasePause("dialog");

				SubmitResult uncontrolled = playerActions.RunNow("actor.other", queued.ItemId);
				Assert.That(uncontrolled.Started, Is.False);
				Assert.That(uncontrolled.Failure, Is.EqualTo(ActionFailure.Unavailable));
				Assert.That(session.Queue.QueueOf(ActorId), Has.Count.EqualTo(1));

				SubmitResult result = playerActions.RunNow(ActorId, queued.ItemId);
				Assert.That(result.Started, Is.True);
				Assert.That(session.Actions.CurrentOf(ActorId), Is.SameAs(result.Execution));
			}
		}

		[Test]
		public void ReportStrollUpdatesOnlyTheIdleControlledActor()
		{
			using (GameSession session = CreateSession())
			{
				PlayerActionQueue playerActions = new PlayerActionQueue(session);
				WorldPosition position = new WorldPosition(3f, 0f, 4f);

				Assert.That(playerActions.ReportStroll(ActorId, position), Is.True);
				Assert.That(session.Characters.Get(ActorId).State.Position, Is.EqualTo(position));
				Assert.That(playerActions.ReportStroll("actor.other", new WorldPosition(1f, 0f, 1f)), Is.False);

				EnqueueResult queued = playerActions.Enqueue(SleepCommand(ActorId));
				Assert.That(playerActions.RunNow(ActorId, queued.ItemId).Started, Is.True);
				Assert.That(playerActions.ReportStroll(ActorId, new WorldPosition(1f, 0f, 1f)), Is.False);
				Assert.That(session.Characters.Get(ActorId).State.Position, Is.EqualTo(position));
			}
		}

		[Test]
		public void PendingReturnsPlayerAndAutonomyItemsWithCorrectActions()
		{
			using (GameSession session = CreateSession())
			{
				PlayerActionQueue playerActions = new PlayerActionQueue(session);
				EnqueueResult playerItem = playerActions.Enqueue(SleepCommand(ActorId));
				EnqueueResult autonomyItem = session.Queue.Enqueue(SleepCommand(ActorId), QueueSource.Autonomy);
				IReadOnlyList<ActionQueueEntry> pending = playerActions.Pending();

				Assert.That(pending.Count, Is.EqualTo(2));
				Assert.That(pending[0].ItemId, Is.EqualTo(playerItem.ItemId));
				Assert.That(pending[0].Source, Is.EqualTo(QueueSource.Player));
				Assert.That((pending[0].Allowed & ActionQueueCommands.RunNow), Is.Not.EqualTo(ActionQueueCommands.None));
				Assert.That(pending[1].ItemId, Is.EqualTo(autonomyItem.ItemId));
				Assert.That(pending[1].Source, Is.EqualTo(QueueSource.Autonomy));
				Assert.That((pending[1].Allowed & ActionQueueCommands.RunNow), Is.EqualTo(ActionQueueCommands.None));
			}
		}
	}
}