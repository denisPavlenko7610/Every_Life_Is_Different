using System;
using System.Collections.Generic;
using System.Globalization;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Knowledge;
using LifeSim.Gameplay.Relationships;
using LifeSim.Gameplay.World;
using static LifeSim.Gameplay.Actions.SocialActionHandler;
using static LifeSim.Gameplay.Actions.SocialQueries;

namespace LifeSim.Gameplay.Actions
{
	internal sealed class SocialOutcomes
	{
		private readonly CharacterRegistry _characters;
		private readonly RelationshipService _relationships;
		private readonly WorldFactRegistry _facts;
		private readonly KnowledgeService _knowledge;
		private readonly Func<long> _currentTick;

		internal SocialOutcomes(
			CharacterRegistry characters,
			RelationshipService relationships,
			WorldFactRegistry facts,
			KnowledgeService knowledge,
			Func<long> currentTick)
		{
			_characters = characters;
			_relationships = relationships;
			_facts = facts;
			_knowledge = knowledge;
			_currentTick = currentTick;
		}

		internal SocialActionResult Commit(SocialActionPlan plan, string executionId)
		{
			long gameTick = _currentTick();

			if (plan == null || string.IsNullOrWhiteSpace(executionId) || gameTick < 0)
			{
				throw new ArgumentException("A valid completed social action is required.");
			}

			ActionCommand command = plan.Command;
			SocialActionRequest request = command.SocialRequest;
			string factId = executionId + ".social";

			if (_facts.Contains(factId))
			{
				return null;
			}

			bool accepted = plan.Accepted;

			if (accepted && command.ActionId == SendMessageActionId
				&& !_knowledge.TryDeliverByDirectMessage(command.ActorId, request.TargetActorIds[0], request.FactId, gameTick))
			{
				accepted = false;
			}

			string factType = FactTypeOf(command.ActionId, accepted);
			WorldFact resultFact = new WorldFact(
				factId,
				factType,
				PayloadOf(command.ActionId, request),
				gameTick,
				ParticipantsOf(command),
				WorldFactVisibility.Private,
				KnowledgeShareability.None);
			_facts.Register(resultFact);

			foreach (string participantActorId in resultFact.ParticipantActorIds)
			{
				_knowledge.LearnFromParticipation(participantActorId, factId, gameTick);
			}

			if (accepted)
			{
				ApplyAcceptedOutcome(command, gameTick);
			}

			return new SocialActionResult(
				command.ActionId,
				command.ActorId,
				request.TargetActorIds,
				accepted ? SocialActionResponse.Accepted : SocialActionResponse.Declined,
				factId,
				gameTick);
		}

		public bool CompleteHelp(string helperActorId, string offerFactId, bool completed, long currentTick)
		{
			if (string.IsNullOrWhiteSpace(helperActorId) || string.IsNullOrWhiteSpace(offerFactId)
				|| currentTick < 0 || !_facts.TryGet(offerFactId, out WorldFact offer)
				|| offer.Type != "social.help.pending" || offer.ParticipantActorIds.Count != 2
				|| offer.ParticipantActorIds[0] != helperActorId || currentTick < offer.GameTick
				|| !_characters.Contains(helperActorId))
			{
				return false;
			}

			string resultFactId = offerFactId + ".result";

			if (_facts.Contains(resultFactId))
			{
				return false;
			}

			WorldFact result = new WorldFact(
				resultFactId,
				completed ? "social.help.completed" : "social.help.failed",
				offer.Payload,
				currentTick,
				offer.ParticipantActorIds,
				WorldFactVisibility.Private,
				KnowledgeShareability.None);
			_facts.Register(result);

			foreach (string participantActorId in result.ParticipantActorIds)
			{
				_knowledge.LearnFromParticipation(participantActorId, resultFactId, currentTick);
			}

			if (completed)
			{
				_relationships.ApplyInteraction(
					helperActorId,
					offer.ParticipantActorIds[1],
					HelpActionId,
					currentTick,
					new RelationshipChange(0, 1, 0, 0, 0));
			}

			return true;
		}

		public bool TryRecordFlirtWelcome(string recipientActorId, string initiatorActorId, long currentTick, out string factId)
		{
			factId = null;

			if (string.IsNullOrWhiteSpace(recipientActorId) || string.IsNullOrWhiteSpace(initiatorActorId)
				|| recipientActorId == initiatorActorId || currentTick < 0
				|| !_characters.TryGet(recipientActorId, out Character recipient)
				|| !_characters.TryGet(initiatorActorId, out Character initiator)
				|| recipient.Definition.AgeGroup != CharacterAgeGroup.Adult
				|| initiator.Definition.AgeGroup != CharacterAgeGroup.Adult)
			{
				return false;
			}

			factId = FlirtWelcomeFactType + "|" + recipientActorId + "|" + initiatorActorId + "|" + currentTick.ToString(CultureInfo.InvariantCulture);

			if (_facts.TryGet(factId, out WorldFact existing))
			{
				return existing.Type == FlirtWelcomeFactType && existing.Payload == initiatorActorId
					&& HasParticipant(existing, recipientActorId) && HasParticipant(existing, initiatorActorId);
			}

			WorldFact welcome = new WorldFact(
				factId,
				FlirtWelcomeFactType,
				initiatorActorId,
				currentTick,
				new[] { recipientActorId, initiatorActorId },
				WorldFactVisibility.Private,
				KnowledgeShareability.None);
			_facts.Register(welcome);
			_knowledge.LearnFromParticipation(recipientActorId, factId, currentTick);
			_knowledge.LearnFromParticipation(initiatorActorId, factId, currentTick);

			return true;
		}

		private void ApplyAcceptedOutcome(ActionCommand command, long gameTick)
		{
			SocialActionRequest request = command.SocialRequest;

			if (command.ActionId == GreetActionId)
			{
				_relationships.ApplyInteraction(command.ActorId, request.TargetActorIds[0], GreetActionId, gameTick, new RelationshipChange(0, 0, 0, 0, 0));
			}
			else if (command.ActionId == ChatActionId)
			{
				_relationships.ApplyInteraction(command.ActorId, request.TargetActorIds[0], ChatActionId, gameTick, new RelationshipChange(1, 0, 0, 0, 0));
			}
			else if (command.ActionId == IntroduceActionId)
			{
				ApplyContact(command.ActorId, request.TargetActorIds[0], gameTick);
				ApplyContact(command.ActorId, request.TargetActorIds[1], gameTick);
				ApplyContact(request.TargetActorIds[0], request.TargetActorIds[1], gameTick);
				ApplyContact(request.TargetActorIds[1], request.TargetActorIds[0], gameTick);
			}
			else if (command.ActionId == ApologizeActionId)
			{
				_relationships.ApplyInteraction(command.ActorId, request.TargetActorIds[0], ApologizeActionId, gameTick, new RelationshipChange(0, 0, 0, 0, -1));
			}
			else if (command.ActionId == FlirtActionId)
			{
				_relationships.ApplyInteraction(command.ActorId, request.TargetActorIds[0], FlirtActionId, gameTick, new RelationshipChange(0, 0, 0, 1, 0));
			}
		}

		private void ApplyContact(string sourceActorId, string targetActorId, long gameTick)
		{
			_relationships.ApplyInteraction(sourceActorId, targetActorId, IntroduceActionId, gameTick, new RelationshipChange(0, 0, 0, 0, 0));
		}

		private static string FactTypeOf(string actionId, bool accepted)
		{
			string suffix = accepted ? "accepted" : "declined";

			if (actionId == InviteActionId)
			{
				return accepted ? "social.invitation.pending" : "social.invitation.declined";
			}

			if (actionId == HelpActionId)
			{
				return accepted ? "social.help.pending" : "social.help.declined";
			}

			if (actionId == FlirtActionId)
			{
				return accepted ? FlirtWelcomeFactType : "social.flirt.declined";
			}

			if (actionId == SendMessageActionId)
			{
				return accepted ? "social.message.sent" : "social.message.not_delivered";
			}

			return "social." + actionId + "." + suffix;
		}

		private static string PayloadOf(string actionId, SocialActionRequest request)
		{
			if (actionId == InviteActionId)
			{
				return request.InvitationLocationId + "|" + request.InvitationTick.Value.ToString(CultureInfo.InvariantCulture);
			}

			if (actionId == HelpActionId)
			{
				return request.HelpResourceId + "|" + request.HelpNeed.Value.ToString();
			}

			if (actionId == ApologizeActionId || actionId == SendMessageActionId)
			{
				return request.FactId;
			}

			if (actionId == FlirtActionId)
			{
				return request.FactId ?? request.ConsentFactId ?? request.TargetActorIds[0];
			}

			return actionId;
		}

		private static IReadOnlyList<string> ParticipantsOf(ActionCommand command)
		{
			List<string> participants = new List<string> { command.ActorId };

			foreach (string targetActorId in command.SocialRequest.TargetActorIds)
			{
				participants.Add(targetActorId);
			}

			return participants.AsReadOnly();
		}
	}
}
