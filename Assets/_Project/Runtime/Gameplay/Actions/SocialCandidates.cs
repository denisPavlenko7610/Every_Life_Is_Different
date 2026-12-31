using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Knowledge;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
using static LifeSim.Gameplay.Actions.SocialActionHandler;
using static LifeSim.Gameplay.Actions.SocialQueries;

namespace LifeSim.Gameplay.Actions
{
	internal sealed class SocialCandidates
	{
		private const float IntroductionRange = 6f;

		private readonly GameDataCatalog _catalog;
		private readonly CharacterRegistry _characters;
		private readonly WorldObjectRegistry _objects;
		private readonly WorldFactRegistry _facts;
		private readonly KnowledgeService _knowledge;
		private readonly SocialMemory _memory;
		private readonly GameEdition _edition;
		private readonly Func<long> _currentTick;

		internal SocialCandidates(
			GameDataCatalog catalog,
			CharacterRegistry characters,
			WorldObjectRegistry objects,
			WorldFactRegistry facts,
			KnowledgeService knowledge,
			SocialMemory memory,
			GameEdition edition,
			Func<long> currentTick)
		{
			_catalog = catalog;
			_characters = characters;
			_objects = objects;
			_facts = facts;
			_knowledge = knowledge;
			_memory = memory;
			_edition = edition;
			_currentTick = currentTick;
		}

		internal IReadOnlyList<ActionCommand> Create(string actorId)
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

				bool knownContact = _memory.HasContact(actor.Id, target.Id);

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

				if (_memory.TryFindKnownConflict(actor.Id, target.Id, out WorldFact conflict))
				{
					SocialActionRequest apology = new SocialActionRequest(new[] { target.Id }, factId: conflict.Id);
					AddConversationCandidate(candidates, actor.Id, ApologizeActionId, apology);
				}

				if (_memory.TryFindFlirtWelcome(actor.Id, target.Id, out WorldFact welcome))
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

		internal IReadOnlyList<ActionCommand> CreateForPlayer(string actorId, string targetActorId)
		{
			List<ActionCommand> choices = new List<ActionCommand>();

			if (actorId == targetActorId || !_characters.TryGet(actorId, out Character actor) || !_characters.TryGet(targetActorId, out Character target))
			{
				return choices.AsReadOnly();
			}

			SocialActionResponse response = ResponseOf(target);
			string[] targets = { target.Id };
			AddConversationCandidate(choices, actor.Id, GreetActionId, new SocialActionRequest(targets, response: response));

			if (!_memory.HasContact(actor.Id, target.Id))
			{
				return choices.AsReadOnly();
			}

			AddConversationCandidate(choices, actor.Id, ChatActionId, new SocialActionRequest(targets, response: response));

			if (_memory.TryFindKnownConflict(actor.Id, target.Id, out WorldFact conflict))
			{
				AddConversationCandidate(choices, actor.Id, ApologizeActionId, new SocialActionRequest(targets, factId: conflict.Id, response: response));
			}

			if (_memory.TryFindFlirtWelcome(actor.Id, target.Id, out WorldFact welcome))
			{
				AddConversationCandidate(choices, actor.Id, FlirtActionId, new SocialActionRequest(targets, consentFactId: welcome.Id, response: response));
			}

			foreach (Character other in _characters.All)
			{
				if (other.Id != actor.Id && other.Id != target.Id && !_memory.HasContact(target.Id, other.Id) && IsNear(target, other))
				{
					SocialActionResponse shared = response == SocialActionResponse.Accepted ? response : ResponseOf(other);
					AddConversationCandidate(choices, actor.Id, IntroduceActionId, new SocialActionRequest(new[] { target.Id, other.Id }, response: shared));
				}
			}

			return choices.AsReadOnly();
		}

		private static SocialActionResponse ResponseOf(Character target)
		{
			return target.Control == CharacterControl.Player ? SocialActionResponse.Accepted : SocialActionResponse.Unspecified;
		}

		private static bool IsNear(Character first, Character second)
		{
			if (!first.State.HasPosition || !second.State.HasPosition)
			{
				return false;
			}

			float x = first.State.Position.X - second.State.Position.X;
			float y = first.State.Position.Y - second.State.Position.Y;
			float z = first.State.Position.Z - second.State.Position.Z;

			return x * x + y * y + z * z <= IntroductionRange * IntroductionRange;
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

					if (second.Id == actor.Id || second.Control != CharacterControl.Npc || _memory.HasContact(first.Id, second.Id))
					{
						continue;
					}

					SocialActionRequest request = new SocialActionRequest(new[] { first.Id, second.Id });
					candidates.Add(CreateConversationCommand(actor.Id, IntroduceActionId, request));
				}
			}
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
	}
}
