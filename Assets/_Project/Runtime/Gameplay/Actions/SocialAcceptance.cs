using System.Collections.Generic;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Relationships;
using static LifeSim.Gameplay.Actions.SocialActionHandler;
using static LifeSim.Gameplay.Actions.SocialQueries;

namespace LifeSim.Gameplay.Actions
{
	internal sealed class SocialAcceptance
	{
		private readonly RelationshipService _relationships;
		private readonly SocialMemory _memory;

		internal SocialAcceptance(RelationshipService relationships, SocialMemory memory)
		{
			_relationships = relationships;
			_memory = memory;
		}

		internal bool Accepts(string actionId, Character actor, IReadOnlyList<Character> targets, SocialActionRequest request)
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
				return _memory.HasFlirtWelcome(target.Id, actor.Id, request.ConsentFactId);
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

			return target.Needs.AllowsHeavyActions && CanAcceptConversation(target, actor);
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
	}
}
