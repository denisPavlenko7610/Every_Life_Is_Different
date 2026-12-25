using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Kitchen;

namespace LifeSim.Presentation.UI.Interaction
{
	public static class KitchenReasons
	{
		public const string StorageFullKey = "kitchen.storage_full";
		public const string SkillTooLowKey = "kitchen.skill_too_low";
		public const string NoEquipmentKey = "kitchen.no_equipment";
		public const string NoFridgeKey = "kitchen.no_fridge";
		public const string MissingIngredientsKey = "recipe.missing";

		public static ActionAvailability For(BuyStatus status)
		{
			switch (status)
			{
				case BuyStatus.Bought:
					return ActionAvailability.Available;
				case BuyStatus.InsufficientFunds:
					return new ActionAvailability(ActionAvailability.MoneyReasonKey, ActionAvailability.MoneyHintKey);
				case BuyStatus.StorageFull:
					return new ActionAvailability(StorageFullKey, null);
				case BuyStatus.UnknownStorage:
					return new ActionAvailability(NoFridgeKey, null);
				default:
					return new ActionAvailability(ActionAvailability.UnavailableReasonKey, null);
			}
		}

		public static ActionAvailability For(CookFailure failure)
		{
			switch (failure)
			{
				case CookFailure.None:
					return ActionAvailability.Available;
				case CookFailure.MissingIngredients:
					return new ActionAvailability(MissingIngredientsKey, null);
				case CookFailure.NoRoomForOutput:
					return new ActionAvailability(StorageFullKey, null);
				case CookFailure.SkillTooLow:
					return new ActionAvailability(SkillTooLowKey, null);
				case CookFailure.MissingEquipment:
					return new ActionAvailability(NoEquipmentKey, null);
				case CookFailure.UnknownStorage:
					return new ActionAvailability(NoFridgeKey, null);
				default:
					return new ActionAvailability(ActionAvailability.UnavailableReasonKey, null);
			}
		}
	}
}
