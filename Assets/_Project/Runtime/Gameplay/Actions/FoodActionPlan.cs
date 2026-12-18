using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using LifeSim.Gameplay.Content;

namespace LifeSim.Gameplay.Actions
{
	public enum FoodActionKind
	{
		TakeFood,
		Eat,
		PrepareRecipe,
		BuyFood,
		StoreFood,
		WashDishes
	}

	public sealed class FoodActionPlan
	{
		public FoodActionPlan(
			FoodActionKind kind,
			string actionId,
			string foodId,
			string recipeId,
			string storageId,
			int durationTicks,
			int skillLevel,
			IEnumerable<string> equipmentIds,
			FoodPurchaseRequest purchaseRequest = null)
		{
			if (!Enum.IsDefined(typeof(FoodActionKind), kind))
			{
				throw new ArgumentOutOfRangeException(nameof(kind), "Unknown food action kind.");
			}

			if (string.IsNullOrWhiteSpace(actionId) || durationTicks <= 0 || skillLevel < 0)
			{
				throw new ArgumentException("Food action plan values are invalid.");
			}

			DefinitionValidation.RequireId(actionId, nameof(actionId));

			if (kind != FoodActionKind.BuyFood && purchaseRequest != null)
			{
				throw new ArgumentException("Only food purchase plans can carry a purchase request.", nameof(purchaseRequest));
			}

			switch (kind)
			{
				case FoodActionKind.TakeFood:
					DefinitionValidation.RequireId(foodId, nameof(foodId));
					DefinitionValidation.RequireId(storageId, nameof(storageId));
					break;
				case FoodActionKind.Eat:
					DefinitionValidation.RequireId(foodId, nameof(foodId));
					break;
				case FoodActionKind.PrepareRecipe:
					DefinitionValidation.RequireId(recipeId, nameof(recipeId));
					DefinitionValidation.RequireId(storageId, nameof(storageId));
					break;
				case FoodActionKind.BuyFood:
					if (purchaseRequest == null)
					{
						throw new ArgumentNullException(nameof(purchaseRequest));
					}

					break;
				case FoodActionKind.StoreFood:
					DefinitionValidation.RequireId(foodId, nameof(foodId));
					DefinitionValidation.RequireId(storageId, nameof(storageId));
					break;
				case FoodActionKind.WashDishes:
					break;
			}

			Kind = kind;
			ActionId = actionId;
			FoodId = foodId ?? string.Empty;
			RecipeId = recipeId ?? string.Empty;
			StorageId = storageId ?? string.Empty;
			DurationTicks = durationTicks;
			SkillLevel = skillLevel;
			EquipmentIds = new ReadOnlyCollection<string>(DefinitionValidation.CopyIds(equipmentIds, nameof(equipmentIds)));
			PurchaseRequest = purchaseRequest;
		}

		public FoodActionKind Kind { get; }

		public string ActionId { get; }

		public string FoodId { get; }

		public string RecipeId { get; }

		public string StorageId { get; }

		public int DurationTicks { get; }

		public int SkillLevel { get; }

		public IReadOnlyList<string> EquipmentIds { get; }

		public FoodPurchaseRequest PurchaseRequest { get; }

		public FoodActionPlanSnapshot CaptureSnapshot()
		{
			string[] equipmentIds = new string[EquipmentIds.Count];

			for (int index = 0; index < EquipmentIds.Count; index++)
			{
				equipmentIds[index] = EquipmentIds[index];
			}

			return new FoodActionPlanSnapshot
			{
				Configured = true,
				Kind = Kind,
				ActionId = ActionId,
				FoodId = FoodId,
				RecipeId = RecipeId,
				StorageId = StorageId,
				DurationTicks = DurationTicks,
				SkillLevel = SkillLevel,
				EquipmentIds = equipmentIds
			};
		}
	}

	[Serializable]
	public sealed class FoodActionPlanSnapshot
	{
		public bool Configured;
		public FoodActionKind Kind;
		public string ActionId;
		public string FoodId;
		public string RecipeId;
		public string StorageId;
		public int DurationTicks;
		public int SkillLevel;
		public string[] EquipmentIds;
	}
}