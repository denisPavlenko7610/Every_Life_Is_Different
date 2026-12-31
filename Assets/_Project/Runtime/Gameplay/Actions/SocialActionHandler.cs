using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Knowledge;
using LifeSim.Gameplay.Relationships;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;

namespace LifeSim.Gameplay.Actions
{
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

		private readonly CharacterRegistry _characters;
		private readonly GameEdition _edition;
		private readonly SocialActionChecks _checks;
		private readonly SocialAcceptance _acceptance;
		private readonly SocialOutcomes _outcomes;
		private readonly SocialCandidates _candidates;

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
			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			_characters = characters ?? throw new ArgumentNullException(nameof(characters));

			if (objects == null)
			{
				throw new ArgumentNullException(nameof(objects));
			}

			if (relationships == null)
			{
				throw new ArgumentNullException(nameof(relationships));
			}

			if (facts == null)
			{
				throw new ArgumentNullException(nameof(facts));
			}

			if (knowledge == null)
			{
				throw new ArgumentNullException(nameof(knowledge));
			}

			if (currentTick == null)
			{
				throw new ArgumentNullException(nameof(currentTick));
			}

			if (!Enum.IsDefined(typeof(GameEdition), edition))
			{
				throw new ArgumentOutOfRangeException(nameof(edition), "Unknown game edition.");
			}

			_edition = edition;

			SocialMemory memory = new SocialMemory(relationships, facts, knowledge);
			_checks = new SocialActionChecks(catalog, characters, objects, facts, knowledge, memory, currentTick);
			_acceptance = new SocialAcceptance(relationships, memory);
			_outcomes = new SocialOutcomes(characters, relationships, facts, knowledge, currentTick);
			_candidates = new SocialCandidates(catalog, characters, objects, facts, knowledge, memory, edition, currentTick);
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

			if (request.TargetActorIds.Count != expectedTargetCount || !_checks.HasExpectedPayload(command.ActionId, request)
				|| !_checks.HasExpectedReservations(command, request) || !_checks.HasValidResponseScope(request, actor))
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

			if (!_checks.HasRequiredContact(command.ActionId, actor, targets)
				|| !_checks.HasValidActionContext(command.ActionId, actor, targets, request, remainingDurationTicks))
			{
				return false;
			}

			if (!TryCreateEffects(definition, out effects))
			{
				return false;
			}

			plan = new SocialActionPlan(command, _acceptance.Accepts(command.ActionId, actor, targets, request));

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

			return _acceptance.Accepts(command.ActionId, actor, targets, command.SocialRequest) ? 1m : -1m;
		}

		public IReadOnlyList<ActionCommand> CreateAutonomousCandidates(string actorId)
		{
			return _candidates.Create(actorId);
		}

		public IReadOnlyList<ActionCommand> CreatePlayerChoices(string actorId, string targetActorId)
		{
			return _candidates.CreateForPlayer(actorId, targetActorId);
		}

		internal SocialActionResult Commit(SocialActionPlan plan, string executionId)
		{
			return _outcomes.Commit(plan, executionId);
		}

		public bool CompleteHelp(string helperActorId, string offerFactId, bool completed, long currentTick)
		{
			return _outcomes.CompleteHelp(helperActorId, offerFactId, completed, currentTick);
		}

		public bool TryRecordFlirtWelcome(string recipientActorId, string initiatorActorId, long currentTick, out string factId)
		{
			return _outcomes.TryRecordFlirtWelcome(recipientActorId, initiatorActorId, currentTick, out factId);
		}

		private static bool SetPosition(WorldPosition value, out WorldPosition position)
		{
			position = value;

			return true;
		}
	}
}
