using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Needs;

namespace LifeSim.Presentation.Characters
{
	public static class ConversationRules
	{
		public const string TalkKey = "talk";
		public const string ListenKey = "listen";
		public const string WaveKey = "wave";
		public const string RefuseKey = "refuse";
		public const int TurnTicks = 4;

		public static string SpeakerOf(ActionExecution conversation)
		{
			ActionCommand command = conversation.Command;
			IReadOnlyList<string> targets = command.SocialRequest.TargetActorIds;
			int turn = conversation.StageTicks / TurnTicks % (targets.Count + 1);

			return turn == 0 ? command.ActorId : targets[turn - 1];
		}

		public static string GestureOf(ActionExecution conversation, string actorId)
		{
			if (conversation.Command.ActionId == SocialActionHandler.GreetActionId)
			{
				return WaveKey;
			}

			return SpeakerOf(conversation) == actorId ? TalkKey : ListenKey;
		}

		public static bool IsRefusedBy(SocialActionResult result, string actorId)
		{
			return result.Response == SocialActionResponse.Declined
				&& SocialActionHandler.IsConversationActionId(result.ActionId)
				&& result.TargetActorIds[0] == actorId;
		}

		public static bool MentionsNeed(ActionExecution conversation)
		{
			if (conversation.Command.ActionId != SocialActionHandler.ChatActionId)
			{
				return false;
			}

			int round = conversation.StageTicks / TurnTicks / (conversation.Command.SocialRequest.TargetActorIds.Count + 1);

			return round % 2 == 1;
		}

		public static NeedKind LowestNeed(NeedsState needs)
		{
			if (needs == null)
			{
				throw new ArgumentNullException(nameof(needs));
			}

			NeedKind lowest = NeedKind.Hunger;

			for (int index = 1; index < NeedKinds.Count; index++)
			{
				if (needs.PointsOf((NeedKind)index) < needs.PointsOf(lowest))
				{
					lowest = (NeedKind)index;
				}
			}

			return lowest;
		}
	}
}
