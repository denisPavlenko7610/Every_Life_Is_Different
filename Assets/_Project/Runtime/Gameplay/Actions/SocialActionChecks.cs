using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Knowledge;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.World;
using static LifeSim.Gameplay.Actions.SocialActionHandler;
using static LifeSim.Gameplay.Actions.SocialQueries;

namespace LifeSim.Gameplay.Actions
{
	internal sealed class SocialActionChecks
	{
		private readonly GameDataCatalog _catalog;
		private readonly CharacterRegistry _characters;
		private readonly WorldObjectRegistry _objects;
		private readonly WorldFactRegistry _facts;
		private readonly KnowledgeService _knowledge;
		private readonly SocialMemory _memory;
		private readonly Func<long> _currentTick;

		internal SocialActionChecks(
			GameDataCatalog catalog,
			CharacterRegistry characters,
			WorldObjectRegistry objects,
			WorldFactRegistry facts,
			KnowledgeService knowledge,
			SocialMemory memory,
			Func<long> currentTick)
		{
			_catalog = catalog;
			_characters = characters;
			_objects = objects;
			_facts = facts;
			_knowledge = knowledge;
			_memory = memory;
			_currentTick = currentTick;
		}

		internal bool HasExpectedPayload(string actionId, SocialActionRequest request)
		{
			if (actionId != ApologizeActionId && actionId != SendMessageActionId && request.FactId != null)
			{
				return false;
			}

			if (actionId != FlirtActionId && request.ConsentFactId != null)
			{
				return false;
			}

			if (actionId != SendMessageActionId && request.PhoneInstanceId != null)
			{
				return false;
			}

			if (actionId != HelpActionId && (request.HelpNeed.HasValue || request.HelpResourceId != null))
			{
				return false;
			}

			if (actionId != InviteActionId && (request.InvitationLocationId != null || request.InvitationTick.HasValue))
			{
				return false;
			}

			if (actionId == HelpActionId && (!request.HelpNeed.HasValue || request.HelpResourceId != TimeResourceId))
			{
				return false;
			}

			if (actionId == InviteActionId && (request.InvitationLocationId == null || !request.InvitationTick.HasValue))
			{
				return false;
			}

			if (actionId == ApologizeActionId && request.FactId == null)
			{
				return false;
			}

			if (actionId == SendMessageActionId && (request.FactId == null || request.PhoneInstanceId == null))
			{
				return false;
			}

			return true;
		}

		internal bool HasExpectedReservations(ActionCommand command, SocialActionRequest request)
		{
			if (IsConversationActionId(command.ActionId))
			{
				if (command.TargetId != request.TargetActorIds[0] || command.Reservations.Count != request.TargetActorIds.Count + 1)
				{
					return false;
				}

				foreach (string targetActorId in request.TargetActorIds)
				{
					if (!HasReservation(command, targetActorId, ConversationSlotId(targetActorId)))
					{
						return false;
					}
				}

				return HasReservation(command, command.ActorId, ConversationSlotId(command.ActorId));
			}

			return command.ActionId == SendMessageActionId
				&& command.TargetId == request.PhoneInstanceId
				&& command.Reservations.Count == 1
				&& command.Reservations[0].TargetId == request.PhoneInstanceId;
		}

		internal bool HasValidResponseScope(SocialActionRequest request, Character actor)
		{
			bool hasPlayerTarget = false;

			foreach (string targetActorId in request.TargetActorIds)
			{
				if (!_characters.TryGet(targetActorId, out Character target))
				{
					return false;
				}

				hasPlayerTarget |= target.Control == CharacterControl.Player;
			}

			return hasPlayerTarget
				? request.Response != SocialActionResponse.Unspecified
				: request.Response == SocialActionResponse.Unspecified;
		}

		internal bool HasRequiredContact(string actionId, Character actor, IReadOnlyList<Character> targets)
		{
			if (actionId == GreetActionId || actionId == IntroduceActionId)
			{
				return true;
			}

			return _memory.HasContact(actor.Id, targets[0].Id);
		}

		internal bool HasValidActionContext(
			string actionId,
			Character actor,
			IReadOnlyList<Character> targets,
			SocialActionRequest request,
			int remainingDurationTicks)
		{
			Character target = targets[0];
			long currentTick = _currentTick();

			if (IsConversationActionId(actionId) && !IsAvailableForDuration(actor, currentTick, remainingDurationTicks))
			{
				return false;
			}

			foreach (Character participant in targets)
			{
				if (IsConversationActionId(actionId) && !IsAvailableForDuration(participant, currentTick, remainingDurationTicks))
				{
					return false;
				}
			}

			if (actionId == InviteActionId)
			{
				bool invitationInFuture = request.InvitationTick.Value > currentTick
					&& request.InvitationTick.Value - currentTick >= remainingDurationTicks;

				return invitationInFuture
					&& (request.InvitationLocationId == actor.State.HomeId || request.InvitationLocationId == target.State.HomeId)
					&& IsAvailableAtInvitationTick(actor, request.InvitationTick.Value)
					&& IsAvailableAtInvitationTick(target, request.InvitationTick.Value);
			}

			if (actionId == HelpActionId)
			{
				return request.HelpNeed.HasValue
					&& target.Needs.PointsOf(request.HelpNeed.Value) < NeedsRules.MaximumPoints;
			}

			if (actionId == ApologizeActionId)
			{
				return _memory.IsKnownConflict(request.FactId, actor.Id, target.Id)
					&& _memory.HasTensionBetween(actor.Id, target.Id);
			}

			if (actionId == FlirtActionId)
			{
				return actor.Definition.AgeGroup == CharacterAgeGroup.Adult
					&& target.Definition.AgeGroup == CharacterAgeGroup.Adult;
			}

			if (actionId == SendMessageActionId)
			{
				return IsValidMessageRequest(commandTargetId: request.PhoneInstanceId, actor, target, request);
			}

			return true;
		}

		private bool IsValidMessageRequest(string commandTargetId, Character actor, Character target, SocialActionRequest request)
		{
			if (commandTargetId != request.PhoneInstanceId || !_objects.TryGet(commandTargetId, out WorldObject phone)
				|| !phone.IsAccessible || phone.DefinitionId != PhoneDefinitionId
				|| !_catalog.TryGetItem(phone.DefinitionId, out ItemDefinition item)
				|| !HasAction(item, SendMessageActionId)
				|| !_facts.TryGet(request.FactId, out WorldFact fact)
				|| (fact.Shareability & KnowledgeShareability.DirectMessage) == 0
				|| !_knowledge.Knows(actor.Id, fact.Id) || _knowledge.Knows(target.Id, fact.Id))
			{
				return false;
			}

			return true;
		}

		private static bool IsAvailableAtInvitationTick(Character character, long invitationTick)
		{
			return !character.State.HasNextObligation || invitationTick < character.State.NextObligationTick;
		}

		private static bool IsAvailableForDuration(Character character, long currentTick, int durationTicks)
		{
			return !character.State.HasNextObligation
				|| character.State.NextObligationTick > currentTick
				&& character.State.NextObligationTick - currentTick > durationTicks;
		}
	}
}
