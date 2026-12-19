using System;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;

namespace LifeSim.Gameplay.Housing
{
	public enum FurnitureMoveFailure
	{
		None,
		UnknownObject,
		ActiveReservation,
		WrongPlacement,
		PlacementNotFound,
		InvalidPlacement
	}

	public sealed class FurnitureMoveService
	{
		private readonly RoomFurnitureLayout _layout;
		private readonly WorldObjectRegistry _objects;
		private readonly ActionService _actions;

		public FurnitureMoveService(RoomFurnitureLayout layout, WorldObjectRegistry objects, ActionService actions)
		{
			_layout = layout ?? throw new ArgumentNullException(nameof(layout));
			_objects = objects ?? throw new ArgumentNullException(nameof(objects));
			_actions = actions ?? throw new ArgumentNullException(nameof(actions));
		}

		public bool TryMove(
			string instanceId,
			FurniturePlacement currentPlacement,
			FurniturePlacement replacement,
			WorldPosition approachPosition,
			out FurnitureMoveFailure failure)
		{
			if (currentPlacement == null)
			{
				throw new ArgumentNullException(nameof(currentPlacement));
			}

			if (replacement == null)
			{
				throw new ArgumentNullException(nameof(replacement));
			}

			if (!_objects.TryGet(instanceId, out WorldObject worldObject))
			{
				failure = FurnitureMoveFailure.UnknownObject;

				return false;
			}

			if (!string.Equals(worldObject.InstanceId, instanceId, StringComparison.Ordinal)
				|| !string.Equals(currentPlacement.InstanceId, instanceId, StringComparison.Ordinal)
				|| !string.Equals(replacement.InstanceId, instanceId, StringComparison.Ordinal)
				|| worldObject.DefinitionId != currentPlacement.ItemDefinitionId
				|| currentPlacement.ItemDefinitionId != replacement.ItemDefinitionId)
			{
				failure = FurnitureMoveFailure.WrongPlacement;

				return false;
			}

			foreach (string slotId in worldObject.SlotIds)
			{
				if (_actions.SlotOwnerOf(slotId) != null)
				{
					failure = FurnitureMoveFailure.ActiveReservation;

					return false;
				}
			}

			if (!_layout.TryReplace(currentPlacement, replacement, out RoomFurnitureLayout.PlacementRejectionReason placementRejection))
			{
				failure = placementRejection == RoomFurnitureLayout.PlacementRejectionReason.PlacementNotFound
					? FurnitureMoveFailure.PlacementNotFound
					: FurnitureMoveFailure.InvalidPlacement;

				return false;
			}

			if (!_objects.TryUpdateApproachPosition(instanceId, approachPosition))
			{
				if (!_layout.TryReplace(replacement, currentPlacement, out RoomFurnitureLayout.PlacementRejectionReason _))
				{
					throw new InvalidOperationException("Furniture move rollback failed.");
				}

				failure = FurnitureMoveFailure.UnknownObject;

				return false;
			}

			failure = FurnitureMoveFailure.None;

			return true;
		}
	}
}