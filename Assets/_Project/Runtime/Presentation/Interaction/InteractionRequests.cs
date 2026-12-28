using System.Collections.Generic;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
using LifeSim.Presentation.Navigation;
using UnityEngine;

namespace LifeSim.Presentation.Interaction
{
	public static class InteractionRequests
	{
		public static void Register(IEnumerable<InteractionPoint> points, InteractionPointRegistry registry, WorldObjectRegistry objects)
		{
			foreach (InteractionPoint point in points)
			{
				Vector3 approach = point.ApproachPosition;
				registry.Register(point);

				if (!objects.Contains(point.TargetId))
				{
					objects.Register(point.TargetId, point.DefinitionId, new[] { point.SlotId },
						approachPosition: new WorldPosition(approach.x, approach.y, approach.z));
				}
			}
		}

		public static ActionCommand Command(string actorId, InteractionPoint point, ActionDefinitionAsset action)
		{
			InteractionPoint[] additional = point.AdditionalReservations;
			int additionalCount = additional == null ? 0 : additional.Length;
			ActionReservation[] reservations = new ActionReservation[additionalCount + 1];
			reservations[0] = new ActionReservation(point.TargetId, point.SlotId);

			for (int index = 0; index < additionalCount; index++)
			{
				reservations[index + 1] = new ActionReservation(additional[index].TargetId, additional[index].SlotId);
			}

			return new ActionCommand(actorId, reservations, action.Id);
		}

		public static ActionAvailability Availability(GameSession session, string actorId, CharacterMover mover, InteractionPoint point, ActionDefinitionAsset action)
		{
			ActionAvailability availability = ActionAvailability.Evaluate(
				session.Actions.IsContentAvailable(action.Id),
				session.Actions.IsSlotFreeFor(point.SlotId, actorId),
				mover.CanReach(point.ApproachPosition),
				action.Cost,
				session.Ledger.BalanceOf(session.Characters.Get(actorId).AccountId));

			return availability.IsAvailable && !KitchenMenu.IsChoiceAction(action.Id)
				? ActionAvailability.For(session.Actions.Validate(Command(actorId, point, action)))
				: availability;
		}
	}
}
