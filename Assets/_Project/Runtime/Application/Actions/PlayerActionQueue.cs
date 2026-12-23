using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Application.World;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;

namespace LifeSim.Application.Actions
{
	public sealed class PlayerActionQueue
	{
		private readonly GameSession _session;
		private readonly TownVisits _town;

		public PlayerActionQueue(GameSession session, TownVisits town = null)
		{
			_session = session;
			_town = town;
		}

		public string ActorId => _session.ControlledActorId;

		public bool CanRunNow => !_session.Clock.IsPaused;

		public EnqueueResult Enqueue(ActionCommand command)
		{
			return IsControlled(command.ActorId)
				? _session.Queue.Enqueue(command)
				: new EnqueueResult(0, ActionFailure.Unavailable);
		}

		public bool Cancel(string actorId, string executionId)
		{
			return IsControlled(actorId) && executionId != null
				&& _session.Actions.CurrentOf(actorId)?.ExecutionId == executionId
				&& _session.Queue.CancelCurrent(actorId);
		}

		public bool Remove(string actorId, int itemId)
		{
			return IsControlled(actorId) && _session.Queue.Remove(actorId, itemId);
		}

		public bool Move(string actorId, int itemId, int destinationItemId)
		{
			if (!IsControlled(actorId))
			{
				return false;
			}

			IReadOnlyList<QueuedAction> pending = _session.Queue.QueueOf(actorId);
			int from = IndexOf(pending, itemId);
			int to = IndexOf(pending, destinationItemId);

			return from >= 0 && to >= 0 && pending[from].Source == pending[to].Source
				&& _session.Queue.Move(actorId, itemId, to);
		}

		public bool Clear(string actorId, IReadOnlyList<int> expected)
		{
			if (!IsControlled(actorId))
			{
				return false;
			}

			IReadOnlyList<QueuedAction> pending = _session.Queue.QueueOf(actorId);

			if (pending.Count != expected.Count || pending.Count == 0)
			{
				return false;
			}

			for (int index = 0; index < pending.Count; index++)
			{
				if (pending[index].Id != expected[index])
				{
					return false;
				}
			}

			return _session.Queue.Clear(actorId) != 0;
		}

		public SubmitResult RunNow(string actorId, int itemId)
		{
			if (!IsControlled(actorId) || !CanRunNow)
			{
				return new SubmitResult(null, ActionFailure.Unavailable);
			}

			return _session.Queue.RunPendingNow(actorId, itemId);
		}

		public bool ReportStroll(string actorId, WorldPosition position)
		{
			if (!IsControlled(actorId) || _session.Actions.CurrentOf(actorId) != null)
			{
				return false;
			}

			_session.Characters.Get(actorId).State.SetPosition(position);

			return true;
		}

		public IReadOnlyList<ActionQueueEntry> Pending()
		{
			IReadOnlyList<QueuedAction> pending = _session.Queue.QueueOf(ActorId);
			ActionQueueEntry[] entries = new ActionQueueEntry[pending.Count];

			for (int index = 0; index < pending.Count; index++)
			{
				QueuedAction item = pending[index];
				bool previous = index > 0 && pending[index - 1].Source == item.Source;
				bool next = index < pending.Count - 1 && pending[index + 1].Source == item.Source;
				ActionQueueCommands allowed = ActionQueueCommands.Remove;
				allowed |= previous ? ActionQueueCommands.Earlier : ActionQueueCommands.None;
				allowed |= next ? ActionQueueCommands.Later : ActionQueueCommands.None;
				allowed |= CanRunNow && item.Source == QueueSource.Player ? ActionQueueCommands.RunNow : ActionQueueCommands.None;
				ActionFailure failure = !_session.Objects.Contains(item.Command.TargetId) ? ActionFailure.UnknownTarget
					: item.SlotWaitStartedAtTick > 0 ? ActionFailure.SlotOccupied : ActionFailure.None;
				entries[index] = Entry(item.Command, item.Id, null, item.Source, null, default, failure, 0f, allowed);
			}

			return entries;
		}

		public ActionQueueEntry Describe(ActionExecution execution)
		{
			ActionCommand command = execution.Command;
			int itemId = _session.Queue.CurrentItemIdOf(command.ActorId, execution.ExecutionId);
			ActionQueueCommands allowed = execution.Stage == ActionStage.Finished ? ActionQueueCommands.None : ActionQueueCommands.Cancel;

			return Entry(command, itemId, execution.ExecutionId, _session.Queue.CurrentSourceOf(command.ActorId),
				execution.Stage, execution.Outcome, execution.Failure, execution.PerformProgress, allowed);
		}

		private ActionQueueEntry Entry(ActionCommand command, int itemId, string executionId, QueueSource source,
			ActionStage? stage, ActionOutcome outcome, ActionFailure failure, float progress, ActionQueueCommands allowed)
		{
			string actionKey = ContentTextKeys.Name("action", command.ActionId);
			string targetKey = _town?.TargetLabelKey(command.TargetId);

			if (targetKey == null && _session.Objects.TryGet(command.TargetId, out WorldObject target)
				&& _session.Catalog.TryGetItem(target.DefinitionId, out ItemDefinition definition))
			{
				targetKey = definition.NameKey;
			}

			return new ActionQueueEntry(command.ActorId, executionId, itemId, command.ActionId, actionKey, command.TargetId, targetKey,
				source, stage, outcome, failure, progress, allowed);
		}

		private bool IsControlled(string actorId)
		{
			return !_session.IsDisposed && actorId == ActorId;
		}

		private static int IndexOf(IReadOnlyList<QueuedAction> pending, int id)
		{
			for (int index = 0; index < pending.Count; index++)
			{
				if (pending[index].Id == id)
				{
					return index;
				}
			}

			return -1;
		}
	}

	[Flags]
	public enum ActionQueueCommands
	{
		None = 0,
		Remove = 1,
		Earlier = 2,
		Later = 4,
		RunNow = 8,
		Cancel = 16
	}

	public readonly struct ActionQueueEntry
	{
		public ActionQueueEntry(string actorId, string executionId, int itemId, string actionId, string actionKey, string targetId,
			string targetKey, QueueSource source, ActionStage? stage, ActionOutcome outcome, ActionFailure failure,
			float progress, ActionQueueCommands allowed)
		{
			ActorId = actorId;
			ExecutionId = executionId;
			ItemId = itemId;
			ActionId = actionId;
			ActionKey = actionKey;
			TargetId = targetId;
			TargetKey = targetKey;
			Source = source;
			Stage = stage;
			Outcome = outcome;
			Failure = failure;
			Progress = progress;
			Allowed = allowed;
		}

		public string ActorId { get; }
		public string ExecutionId { get; }
		public int ItemId { get; }
		public string ActionId { get; }
		public string ActionKey { get; }
		public string TargetId { get; }
		public string TargetKey { get; }
		public QueueSource Source { get; }
		public ActionStage? Stage { get; }
		public ActionOutcome Outcome { get; }
		public ActionFailure Failure { get; }
		public float Progress { get; }
		public ActionQueueCommands Allowed { get; }
	}
}
