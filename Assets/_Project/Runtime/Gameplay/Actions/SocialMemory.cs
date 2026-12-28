using LifeSim.Gameplay.Knowledge;
using LifeSim.Gameplay.Relationships;
using LifeSim.Gameplay.World;
using static LifeSim.Gameplay.Actions.SocialActionHandler;
using static LifeSim.Gameplay.Actions.SocialQueries;

namespace LifeSim.Gameplay.Actions
{
	internal sealed class SocialMemory
	{
		private readonly RelationshipService _relationships;
		private readonly WorldFactRegistry _facts;
		private readonly KnowledgeService _knowledge;

		internal SocialMemory(RelationshipService relationships, WorldFactRegistry facts, KnowledgeService knowledge)
		{
			_relationships = relationships;
			_facts = facts;
			_knowledge = knowledge;
		}

		internal bool HasFlirtWelcome(string recipientActorId, string initiatorActorId, string factId)
		{
			return factId != null
				&& _facts.TryGet(factId, out WorldFact fact)
				&& fact.Type == FlirtWelcomeFactType
				&& fact.Payload == initiatorActorId
				&& HasParticipant(fact, recipientActorId)
				&& HasParticipant(fact, initiatorActorId)
				&& _knowledge.Knows(recipientActorId, factId);
		}

		internal bool IsKnownConflict(string factId, string actorId, string targetActorId)
		{
			return factId != null
				&& _facts.TryGet(factId, out WorldFact fact)
				&& fact.Type == "conflict"
				&& HasParticipant(fact, actorId)
				&& HasParticipant(fact, targetActorId)
				&& _knowledge.Knows(actorId, factId)
				&& _knowledge.Knows(targetActorId, factId);
		}

		internal bool HasTensionBetween(string firstActorId, string secondActorId)
		{
			return _relationships.TryGet(firstActorId, secondActorId, out RelationshipEdge first) && first.Tension > 0
				|| _relationships.TryGet(secondActorId, firstActorId, out RelationshipEdge second) && second.Tension > 0;
		}

		internal bool HasContact(string firstActorId, string secondActorId)
		{
			return _relationships.TryGet(firstActorId, secondActorId, out RelationshipEdge _)
				|| _relationships.TryGet(secondActorId, firstActorId, out RelationshipEdge _);
		}

		internal bool TryFindKnownConflict(string firstActorId, string secondActorId, out WorldFact conflict)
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

		internal bool TryFindFlirtWelcome(string initiatorActorId, string recipientActorId, out WorldFact welcome)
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
	}
}
