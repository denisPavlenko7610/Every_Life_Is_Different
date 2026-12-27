using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.World;

namespace LifeSim.Gameplay.Actions
{
	public sealed class HouseholdActionHandler
	{
		private readonly GameDataCatalog _catalog;
		private readonly WorldObjectRegistry _objects;

		public HouseholdActionHandler(GameDataCatalog catalog, WorldObjectRegistry objects)
		{
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_objects = objects ?? throw new ArgumentNullException(nameof(objects));
		}

		public bool Handles(string actionId)
		{
			return actionId == "nap"
				|| actionId == "relax"
				|| actionId == "shower"
				|| actionId == "use_toilet"
				|| actionId == "wash_hands"
				|| actionId == "play_game"
				|| actionId == "watch_tv"
				|| actionId == "read"
				|| actionId == "swim";
		}

		public bool TryCreateEffects(ActionCommand command, ActionDefinition action, out IReadOnlyList<ActionEffect> effects)
		{
			effects = null;

			if (command.ActionId != action.Id || !Handles(action.Id)
				|| !_objects.TryGet(command.TargetId, out WorldObject target)
				|| !_catalog.TryGetItem(target.DefinitionId, out ItemDefinition item)
				|| !SupportsAction(item, action.Id))
			{
				return false;
			}

			if (!HasRequiredTarget(command, action.Id, item))
			{
				return false;
			}

			return ActionEffectParser.TryParse(action.EffectHint, null, out effects);
		}

		private bool HasRequiredTarget(ActionCommand command, string actionId, ItemDefinition primary)
		{
			switch (actionId)
			{
				case "relax":
					return primary.Category == "seat";
				case "play_game":
					return HasSeatTarget(command);
				case "watch_tv":
					return primary.Category == "seat"
						? HasTargetAction(command, actionId)
						: HasSeatTarget(command);
				case "nap":
				case "shower":
				case "use_toilet":
				case "wash_hands":
				case "swim":
					return true;
				case "read":
					return primary.Category == "seat"
						? HasTargetAction(command, actionId)
						: HasSeatTarget(command);
				default:
					return false;
			}
		}

		private bool HasTargetAction(ActionCommand command, string actionId)
		{
			foreach (ActionReservation reservation in command.Reservations)
			{
				if (reservation.TargetId != command.TargetId
					&& _objects.TryGet(reservation.TargetId, out WorldObject target)
					&& _catalog.TryGetItem(target.DefinitionId, out ItemDefinition item)
					&& SupportsAction(item, actionId))
				{
					return true;
				}
			}

			return false;
		}

		private bool HasSeatTarget(ActionCommand command)
		{
			foreach (ActionReservation reservation in command.Reservations)
			{
				if (reservation.TargetId != command.TargetId
					&& _objects.TryGet(reservation.TargetId, out WorldObject target)
					&& _catalog.TryGetItem(target.DefinitionId, out ItemDefinition item)
					&& item.Category == "seat")
				{
					return true;
				}
			}

			return false;
		}

		private static bool SupportsAction(ItemDefinition item, string actionId)
		{
			foreach (string candidate in item.ActionIds)
			{
				if (candidate == actionId)
				{
					return true;
				}
			}

			return false;
		}
	}
}