using System.Collections.Generic;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Knowledge;
using LifeSim.Gameplay.World;

namespace LifeSim.Gameplay.Actions
{
	internal static class SocialQueries
	{
		internal static bool HasReservation(ActionCommand command, string targetId, string slotId)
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

		internal static bool HasAction(ItemDefinition item, string actionId)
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

		internal static bool HasParticipant(WorldFact fact, string actorId)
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

		internal static bool HasTrait(Character character, string traitId)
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

		internal static bool Contains(IReadOnlyList<string> values, string value)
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
	}
}
