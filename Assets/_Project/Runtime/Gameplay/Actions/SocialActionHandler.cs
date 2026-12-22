using System;
using System.Collections.Generic;
using System.Globalization;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Knowledge;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Relationships;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;

namespace LifeSim.Gameplay.Actions
{
	public sealed class SocialActionResult
	{
		private readonly IReadOnlyList<string> _targetActorIds;

		internal SocialActionResult(string actionId, string actorId, IEnumerable<string> targetActorIds, SocialActionResponse response, string factId, long gameTick)
		{
			ActionId = actionId;
			ActorId = actorId;
			_targetActorIds = Array.AsReadOnly(new List<string>(targetActorIds).ToArray());
			Response = response;
			FactId = factId;
			GameTick = gameTick;
		}

		public string ActionId { get; }

		public string ActorId { get; }

		public IReadOnlyList<string> TargetActorIds => _targetActorIds;

		public SocialActionResponse Response { get; }

		public string FactId { get; }

		public long GameTick { get; }
	}

	public sealed class SocialActionHandler
	{
		public const string GreetActionId = "greet";
		public const string ChatActionId = "chat";
		public const string IntroduceActionId = "introduce";
		public const string InviteActionId = "invite";
		public const string HelpActionId = "help";
		public const string ApologizeActionId = "apologize";
		public const string FlirtActionId = "flirt";
		public const string SendMessageActionId = "send_message";
		public const string PhoneDefinitionId = "phone_basic";
		public const string TimeResourceId = "time";
		public const string FlirtWelcomeFactType = "social.flirt.welcome";

		private readonly GameDataCatalog _catalog;
		private readonly CharacterRegistry _characters;
		private readonly WorldObjectRegistry _objects;
		private readonly RelationshipService _relationships;
		private readonly WorldFactRegistry _facts;
		private readonly KnowledgeService _knowledge;
		private readonly GameEdition _edition;
		private readonly Func<long> _currentTick;

		public SocialActionHandler(
			GameDataCatalog catalog,
			CharacterRegistry characters,
			WorldObjectRegistry objects,
			RelationshipService relationships,
			WorldFactRegistry facts,
			KnowledgeService knowledge,
			GameEdition edition,
			Func<long> currentTick)
		{
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_characters = characters ?? throw new ArgumentNullException(nameof(characters));
			_objects = objects ?? throw new ArgumentNullException(nameof(objects));
			_relationships = relationships ?? throw new ArgumentNullException(nameof(relationships));
			_facts = facts ?? throw new ArgumentNullException(nameof(facts));
			_knowledge = knowledge ?? throw new ArgumentNullException(nameof(knowledge));
			_currentTick = currentTick ?? throw new ArgumentNullException(nameof(currentTick));

			if (!Enum.IsDefined(typeof(GameEdition), edition))
			{
				throw new ArgumentOutOfRangeException(nameof(edition), "Unknown game edition.");
			}

			_edition = edition;
		}

		public static bool IsSocialActionId(string actionId)
		{
			return actionId == GreetActionId || actionId == ChatActionId || actionId == IntroduceActionId
				|| actionId == InviteActionId || actionId == HelpActionId || actionId == ApologizeActionId
				|| actionId == FlirtActionId || actionId == SendMessageActionId;
		}

		public static bool IsConversationActionId(string actionId)
		{
			return IsSocialActionId(actionId) && actionId != SendMessageActionId;
		}

		public static string ConversationSlotId(string actorId)
		{
			if (string.IsNullOrWhiteSpace(actorId))
			{
				throw new ArgumentException("Actor id must not be empty.", nameof(actorId));
			}

			return "social.conversation/" + actorId;
		}

		public static bool SupportsDefinition(string actionId, string effectHint)
		{
			if (actionId == GreetActionId || actionId == ChatActionId)
			{
				return ActionEffectParser.IsSupported(effectHint);
			}

			if (actionId == IntroduceActionId)
			{
				return effectHint == "new_contact_if_accepted";
			}

			if (actionId == InviteActionId)
			{
				return effectHint == "invitation_command";
			}

			if (actionId == HelpActionId)
			{
				return effectHint == "agreement_command";
			}

			if (actionId == ApologizeActionId)
			{
				return effectHint == "social_command";
			}

			if (actionId == FlirtActionId)
			{
				return effectHint == "consent_gated_social";
			}

			if (actionId == SendMessageActionId)
			{
				return effectHint == "message_command";
			}

			return false;
		}

		public static ActionCommand CreateConversationCommand(string actorId, string actionId, SocialActionRequest request)
		{
			if (request == null)
			{
				throw new ArgumentNullException(nameof(request));
			}

			if (!IsConversationActionId(actionId))
			{
				throw new ArgumentException("A conversation command requires a social conversation action.", nameof(actionId));
			}

			List<ActionReservation> reservations = new List<ActionReservation>();

			foreach (string targetActorId in request.TargetActorIds)
			{
				reservations.Add(new ActionReservation(targetActorId, ConversationSlotId(targetActorId)));
			}

			reservations.Add(new ActionReservation(actorId, ConversationSlotId(actorId)));

			return ActionCommand.CreateSocial(actorId, reservations, actionId, request);
		}

		public static ActionCommand CreateMessageCommand(string actorId, string slotId, SocialActionRequest request)
		{
			if (request == null)
			{
				throw new ArgumentNullException(nameof(request));
			}

			if (request.PhoneInstanceId == null)
			{
				throw new ArgumentException("A message request requires a phone instance.", nameof(request));
			}

			return ActionCommand.CreateSocial(
				actorId,
				new[] { new ActionReservation(request.PhoneInstanceId, slotId) },
				SendMessageActionId,
				request);
		}

		internal bool TryPrepare(
			ActionCommand command,
			ActionDefinition definition,
			out IReadOnlyList<ActionEffect> effects,
			out SocialActionPlan plan,
			int remainingDurationTicks)
		{
			effects = null;
			plan = null;

			if (definition == null || command.ActionId != definition.Id || !definition.IsPlayableIn(_edition)
				|| definition.Minutes <= 0 || !SupportsDefinition(definition.Id, definition.EffectHint)
				|| remainingDurationTicks <= 0 || command.SocialRequest == null || !_characters.TryGet(command.ActorId, out Character actor))
			{
				return false;
			}

			SocialActionRequest request = command.SocialRequest;
			int expectedTargetCount = command.ActionId == IntroduceActionId ? 2 : 1;

			if (request.TargetActorIds.Count != expectedTargetCount || !HasExpectedPayload(command.ActionId, request)
				|| !HasExpectedReservations(command, request) || !HasValidResponseScope(request, actor))
			{
				return false;
			}

			List<Character> targets = new List<Character>(request.TargetActorIds.Count);

			foreach (string targetActorId in request.TargetActorIds)
			{
				if (targetActorId == actor.Id || !_characters.TryGet(targetActorId, out Character target))
				{
					return false;
				}

				targets.Add(target);
			}

			if (!HasRequiredContact(command.ActionId, actor, targets)
				|| !HasValidActionContext(command.ActionId, actor, targets, request, remainingDurationTicks))
			{
				return false;
			}

			if (!TryCreateEffects(definition, out effects))
			{
				return false;
			}

			plan = new SocialActionPlan(command, EvaluateAcceptance(command.ActionId, actor, targets, request));

			return true;
		}

		public bool TryCreateEffects(ActionDefinition definition, out IReadOnlyList<ActionEffect> effects)
		{
			if (ActionEffectParser.TryParse(definition.EffectHint, null, out effects))
			{
				return true;
			}

			if (SupportsDefinition(definition.Id, definition.EffectHint))
			{
				effects = Array.Empty<ActionEffect>();

				return true;
			}

			effects = null;

			return false;
		}

		public bool TryGetConversationTargetPosition(ActionCommand command, out WorldPosition position)
		{
			position = default;

			return IsConversationActionId(command.ActionId)
				&& command.SocialRequest != null
				&& command.SocialRequest.TargetActorIds.Count > 0
				&& _characters.TryGet(command.SocialRequest.TargetActorIds[0], out Character target)
				&& target.State.HasPosition
				&& SetPosition(target.State.Position, out position);
		}

		public decimal SocialFitOf(ActionCommand command)
		{
			if (command.SocialRequest == null || !_characters.TryGet(command.ActorId, out Character actor))
			{
				return 0m;
			}

			List<Character> targets = new List<Character>();

			foreach (string targetActorId in command.SocialRequest.TargetActorIds)
			{
				if (!_characters.TryGet(targetActorId, out Character target))
				{
					return 0m;
				}

				targets.Add(target);
			}

			return EvaluateAcceptance(command.ActionId, actor, targets, command.SocialRequest) ? 1m : -1m;
		}

		public IReadOnlyList<ActionCommand> CreateAutonomousCandidates(string actorId)
		{
			if (!_characters.TryGet(actorId, out Character actor) || actor.Control != CharacterControl.Npc)
			{
				return Array.Empty<ActionCommand>();
			}

			long currentTick = _currentTick();
			List<ActionCommand> candidates = new List<ActionCommand>();

			foreach (Character target in _characters.All)
			{
				if (target.Id == actor.Id || target.Control != CharacterControl.Npc)
				{
					continue;
				}

				bool knownContact = HasContact(actor.Id, target.Id);

				if (!knownContact)
				{
					AddConversationCandidate(candidates, actor.Id, GreetActionId, new SocialActionRequest(new[] { target.Id }));
					continue;
				}

				AddConversationCandidate(candidates, actor.Id, ChatActionId, new SocialActionRequest(new[] { target.Id }));

				if (!string.IsNullOrWhiteSpace(target.State.HomeId)
					&& TryInvitationTick(currentTick, InviteActionId, out long invitationTick))
				{
					SocialActionRequest invitation = new SocialActionRequest(
						new[] { target.Id },
						invitationLocationId: target.State.HomeId,
						invitationTick: invitationTick);
					AddConversationCandidate(candidates, actor.Id, InviteActionId, invitation);
				}

				if (TryLowestNeed(target, out NeedKind helpNeed))
				{
					SocialActionRequest help = new SocialActionRequest(
						new[] { target.Id },
						helpNeed: helpNeed,
						helpResourceId: TimeResourceId);
					AddConversationCandidate(candidates, actor.Id, HelpActionId, help);
				}

				if (TryFindKnownConflict(actor.Id, target.Id, out WorldFact conflict))
				{
					SocialActionRequest apology = new SocialActionRequest(new[] { target.Id }, factId: conflict.Id);
					AddConversationCandidate(candidates, actor.Id, ApologizeActionId, apology);
				}

				if (TryFindFlirtWelcome(actor.Id, target.Id, out WorldFact welcome))
				{
					SocialActionRequest flirt = new SocialActionRequest(new[] { target.Id }, consentFactId: welcome.Id);
					AddConversationCandidate(candidates, actor.Id, FlirtActionId, flirt);
				}

				AddMessageCandidate(candidates, actor, target);
			}

			AddIntroductionCandidates(candidates, actor);
			candidates.Sort(CompareCommands);

			return candidates.AsReadOnly();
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

		private bool HasExpectedPayload(string actionId, SocialActionRequest request)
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

		private bool HasExpectedReservations(ActionCommand command, SocialActionRequest request)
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

		private bool HasValidResponseScope(SocialActionRequest request, Character actor)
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

		private bool HasRequiredContact(string actionId, Character actor, IReadOnlyList<Character> targets)
		{
			if (actionId == GreetActionId || actionId == IntroduceActionId)
			{
				return true;
			}

			return HasContact(actor.Id, targets[0].Id);
		}

		private bool HasValidActionContext(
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
				return IsKnownConflict(request.FactId, actor.Id, target.Id)
					&& HasTensionBetween(actor.Id, target.Id);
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

		private bool EvaluateAcceptance(string actionId, Character actor, IReadOnlyList<Character> targets, SocialActionRequest request)
		{
			if (request.Response == SocialActionResponse.Declined)
			{
				return false;
			}

			if (actionId == SendMessageActionId || actionId == GreetActionId)
			{
				return true;
			}

			if (actionId == IntroduceActionId)
			{
				for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
				{
					if (targets[targetIndex].Control == CharacterControl.Player)
					{
						continue;
					}

					for (int otherIndex = 0; otherIndex < targets.Count; otherIndex++)
					{
						if (targetIndex != otherIndex && !CanAcceptConversation(targets[targetIndex], targets[otherIndex]))
						{
							return false;
						}
					}
				}

				return true;
			}

			Character target = targets[0];

			if (target.Control == CharacterControl.Player)
			{
				return request.Response == SocialActionResponse.Accepted;
			}

			if (actionId == FlirtActionId)
			{
				return HasFlirtWelcome(target.Id, actor.Id, request.ConsentFactId);
			}

			if (actionId == ApologizeActionId)
			{
				return IsWillingToForgive(target, actor);
			}

			if (actionId == HelpActionId)
			{
				return target.Needs.PointsOf(request.HelpNeed.Value) < NeedsRules.MaximumPoints
					&& CanAcceptConversation(target, actor);
			}

			return CanAcceptConversation(target, actor);
		}

		private bool CanAcceptConversation(Character recipient, Character initiator)
		{
			if (_relationships.TryGet(recipient.Id, initiator.Id, out RelationshipEdge relationship))
			{
				return relationship.Tension < 80 && (relationship.Liking >= -40 || HasTrait(recipient, "sociable"));
			}

			return CompatibilityScore(recipient, initiator) >= 0;
		}

		private bool IsWillingToForgive(Character recipient, Character initiator)
		{
			if (_relationships.TryGet(recipient.Id, initiator.Id, out RelationshipEdge relationship))
			{
				return relationship.Tension > 0 && (relationship.Liking >= -50 || HasTrait(recipient, "forgiving"));
			}

			return HasTrait(recipient, "forgiving");
		}

		private int CompatibilityScore(Character first, Character second)
		{
			int score = 0;

			foreach (string firstInterest in first.Definition.Interests)
			{
				if (Contains(second.Definition.Interests, firstInterest))
				{
					score++;
				}
			}

			if (HasTrait(first, "sociable") || HasTrait(second, "sociable"))
			{
				score++;
			}

			if (HasTrait(first, "shy") && score == 0)
			{
				score--;
			}

			return score;
		}

		private bool HasFlirtWelcome(string recipientActorId, string initiatorActorId, string factId)
		{
			return factId != null
				&& _facts.TryGet(factId, out WorldFact fact)
				&& fact.Type == FlirtWelcomeFactType
				&& fact.Payload == initiatorActorId
				&& HasParticipant(fact, recipientActorId)
				&& HasParticipant(fact, initiatorActorId)
				&& _knowledge.Knows(recipientActorId, factId);
		}

		private bool IsKnownConflict(string factId, string actorId, string targetActorId)
		{
			return factId != null
				&& _facts.TryGet(factId, out WorldFact fact)
				&& fact.Type == "conflict"
				&& HasParticipant(fact, actorId)
				&& HasParticipant(fact, targetActorId)
				&& _knowledge.Knows(actorId, factId)
				&& _knowledge.Knows(targetActorId, factId);
		}

		private bool HasTensionBetween(string firstActorId, string secondActorId)
		{
			return _relationships.TryGet(firstActorId, secondActorId, out RelationshipEdge first) && first.Tension > 0
				|| _relationships.TryGet(secondActorId, firstActorId, out RelationshipEdge second) && second.Tension > 0;
		}

		private bool HasContact(string firstActorId, string secondActorId)
		{
			return _relationships.TryGet(firstActorId, secondActorId, out RelationshipEdge _)
				|| _relationships.TryGet(secondActorId, firstActorId, out RelationshipEdge _);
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

		private bool TryFindKnownConflict(string firstActorId, string secondActorId, out WorldFact conflict)
		{
			foreach (WorldFact fact in _facts.All)
			{
				if (fact.Type == "conflict" && HasParticipant(fact, firstActorId) && HasParticipant(fact, secondActorId)
					&& _knowledge.Knows(firstActorId, fact.Id) && _knowledge.Knows(secondActorId, fact.Id)
					&& HasTensionBetween(firstActorId, secondActorId))
				{
					conflict = fact;

					return true;
				}
			}

			conflict = null;

			return false;
		}

		private bool TryFindFlirtWelcome(string initiatorActorId, string recipientActorId, out WorldFact welcome)
		{
			foreach (WorldFact fact in _facts.All)
			{
				if (fact.Type == FlirtWelcomeFactType && fact.Payload == initiatorActorId
					&& HasParticipant(fact, recipientActorId) && _knowledge.Knows(recipientActorId, fact.Id))
				{
					welcome = fact;

					return true;
				}
			}

			welcome = null;

			return false;
		}

		private bool TryLowestNeed(Character target, out NeedKind need)
		{
			need = NeedKind.Hunger;
			decimal lowest = NeedsRules.MaximumPoints;

			for (int index = 0; index < NeedKinds.Count; index++)
			{
				NeedKind candidate = (NeedKind)index;
				decimal points = target.Needs.PointsOf(candidate);

				if (points < lowest)
				{
					lowest = points;
					need = candidate;
				}
			}

			return lowest < NeedsRules.MaximumPoints;
		}

		private bool TryInvitationTick(long currentTick, string actionId, out long invitationTick)
		{
			invitationTick = 0;

			if (!_catalog.TryGetAction(actionId, out ActionDefinition definition)
				|| currentTick > long.MaxValue - definition.Minutes - 1L)
			{
				return false;
			}

			invitationTick = currentTick + definition.Minutes + 1L;

			return true;
		}

		private void AddConversationCandidate(List<ActionCommand> candidates, string actorId, string actionId, SocialActionRequest request)
		{
			if (!_catalog.TryGetAction(actionId, out ActionDefinition definition)
				|| !definition.IsPlayableIn(_edition) || !SupportsDefinition(actionId, definition.EffectHint))
			{
				return;
			}

			candidates.Add(CreateConversationCommand(actorId, actionId, request));
		}

		private void AddMessageCandidate(List<ActionCommand> candidates, Character actor, Character target)
		{
			if (!_catalog.TryGetAction(SendMessageActionId, out ActionDefinition definition)
				|| !definition.IsPlayableIn(_edition) || !SupportsDefinition(SendMessageActionId, definition.EffectHint))
			{
				return;
			}

			foreach (WorldObject phone in _objects.All)
			{
				if (phone.DefinitionId != PhoneDefinitionId || !phone.IsAccessible
					|| !_catalog.TryGetItem(phone.DefinitionId, out ItemDefinition item)
					|| !HasAction(item, SendMessageActionId) || phone.SlotIds.Count == 0)
				{
					continue;
				}

				foreach (WorldFact fact in _facts.All)
				{
					if (!_knowledge.Knows(actor.Id, fact.Id) || _knowledge.Knows(target.Id, fact.Id)
						|| (fact.Shareability & KnowledgeShareability.DirectMessage) == 0)
					{
						continue;
					}

					SocialActionRequest request = new SocialActionRequest(
						new[] { target.Id },
						factId: fact.Id,
						phoneInstanceId: phone.InstanceId);
					candidates.Add(CreateMessageCommand(actor.Id, phone.SlotIds[0], request));

					return;
				}
			}
		}

		private void AddIntroductionCandidates(List<ActionCommand> candidates, Character actor)
		{
			if (!_catalog.TryGetAction(IntroduceActionId, out ActionDefinition definition)
				|| !definition.IsPlayableIn(_edition) || !SupportsDefinition(IntroduceActionId, definition.EffectHint))
			{
				return;
			}

			for (int firstIndex = 0; firstIndex < _characters.All.Count; firstIndex++)
			{
				Character first = _characters.All[firstIndex];

				if (first.Id == actor.Id || first.Control != CharacterControl.Npc)
				{
					continue;
				}

				for (int secondIndex = firstIndex + 1; secondIndex < _characters.All.Count; secondIndex++)
				{
					Character second = _characters.All[secondIndex];

					if (second.Id == actor.Id || second.Control != CharacterControl.Npc || HasContact(first.Id, second.Id))
					{
						continue;
					}

					SocialActionRequest request = new SocialActionRequest(new[] { first.Id, second.Id });
					candidates.Add(CreateConversationCommand(actor.Id, IntroduceActionId, request));
				}
			}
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

		private static bool HasReservation(ActionCommand command, string targetId, string slotId)
		{
			foreach (ActionReservation reservation in command.Reservations)
			{
				if (reservation.TargetId == targetId && reservation.SlotId == slotId)
				{
					return true;
				}
			}

			return false;
		}

		private static bool HasAction(ItemDefinition item, string actionId)
		{
			foreach (string itemActionId in item.ActionIds)
			{
				if (itemActionId == actionId)
				{
					return true;
				}
			}

			return false;
		}

		private static bool HasParticipant(WorldFact fact, string actorId)
		{
			foreach (string participantActorId in fact.ParticipantActorIds)
			{
				if (participantActorId == actorId)
				{
					return true;
				}
			}

			return false;
		}

		private static bool HasTrait(Character character, string traitId)
		{
			foreach (string characterTraitId in character.Definition.Traits)
			{
				if (characterTraitId == traitId)
				{
					return true;
				}
			}

			return false;
		}

		private static bool Contains(IReadOnlyList<string> values, string value)
		{
			foreach (string item in values)
			{
				if (item == value)
				{
					return true;
				}
			}

			return false;
		}

		private static bool SetPosition(WorldPosition value, out WorldPosition position)
		{
			position = value;

			return true;
		}

		private static int CompareCommands(ActionCommand left, ActionCommand right)
		{
			int comparison = string.CompareOrdinal(left.ActionId, right.ActionId);

			if (comparison == 0)
			{
				comparison = string.CompareOrdinal(left.TargetId, right.TargetId);
			}

			if (comparison == 0)
			{
				comparison = string.CompareOrdinal(left.SlotId, right.SlotId);
			}

			return comparison;
		}

		private static bool TryInvitationTick(long currentTick, int durationTicks, out long invitationTick)
		{
			invitationTick = 0;

			if (durationTicks <= 0 || currentTick > long.MaxValue - durationTicks - 1L)
			{
				return false;
			}

			invitationTick = currentTick + durationTicks + 1L;

			return true;
		}
	}

	internal sealed class SocialActionPlan
	{
		public SocialActionPlan(ActionCommand command, bool accepted)
		{
			Command = command;
			Accepted = accepted;
		}

		public ActionCommand Command { get; }

		public bool Accepted { get; }
	}
}