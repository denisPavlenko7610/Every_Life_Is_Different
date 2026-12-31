using System;

namespace LifeSim.Gameplay.Actions
{
	public sealed class ConversationPartners
	{
		private static readonly string[] InterruptibleActionIds = { "relax", "sit", "read", "watch_tv", "play_game" };

		private readonly ActionService _actions;
		private readonly Func<string, QueueSource> _sourceOf;

		internal ConversationPartners(ActionService actions, Func<string, QueueSource> sourceOf)
		{
			_actions = actions;
			_sourceOf = sourceOf;
		}

		public bool IsBusy(string actorId, string initiatorId)
		{
			return !_actions.IsSlotFreeFor(SocialActionHandler.ConversationSlotId(actorId), initiatorId)
				|| _actions.CurrentOf(actorId) != null && !IsInterruptible(actorId);
		}

		public bool IsInterruptible(string actorId)
		{
			ActionExecution current = _actions.CurrentOf(actorId);

			return current != null && _sourceOf(actorId) == QueueSource.Autonomy
				&& Array.IndexOf(InterruptibleActionIds, current.Command.ActionId) >= 0;
		}

		internal void Release(ActionCommand command)
		{
			if (command.SocialRequest == null || !SocialActionHandler.IsConversationActionId(command.ActionId))
			{
				return;
			}

			foreach (string targetActorId in command.SocialRequest.TargetActorIds)
			{
				if (IsBusy(targetActorId, command.ActorId))
				{
					return;
				}
			}

			foreach (string targetActorId in command.SocialRequest.TargetActorIds)
			{
				if (IsInterruptible(targetActorId))
				{
					_actions.Cancel(targetActorId);
				}
			}
		}
	}
}
