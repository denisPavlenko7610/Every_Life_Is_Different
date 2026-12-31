using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.World;

namespace LifeSim.Application.Actions
{
	public sealed class KitchenMenu
	{
		public const string GrocerySellerId = FoodPurchaseRequest.GrocerySellerId;
		public const string GroceryCounterTargetId = "town_willowbrook.market.grocery_counter";
		public const string GroceryCounterSlotId = "town_willowbrook.market.grocery_counter.slot";

		private const string IngredientKind = "ingredient";
		private const string FridgeDefinitionId = "fridge_basic";
		private const string GroceryCounterDefinitionId = "counter_basic";
		private const int PurchaseQuantity = 1;

		private readonly GameSession _session;

		public KitchenMenu(GameSession session)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
		}

		public static bool IsChoiceAction(string actionId)
		{
			return actionId == FoodPurchaseRequest.ActionId || FoodActionHandler.IsRecipePreparationActionId(actionId);
		}

		public IReadOnlyList<PurchaseOption> Purchases(string actorId, string targetId)
		{
			List<PurchaseOption> options = new List<PurchaseOption>();

			if (!_session.Characters.TryGet(actorId, out Character actor))
			{
				return options;
			}

			string storageId = PurchaseStorageId(actor, targetId);
			HashSet<string> ingredients = UsableIngredients();

			foreach (FoodDefinition food in _session.Catalog.AllFood)
			{
				bool isEdible = food.Hunger > 0m && food.Kind != IngredientKind;

				if (food.PriceMinorUnits <= 0 || !isEdible && !ingredients.Contains(food.Id))
				{
					continue;
				}

				BuyStatus status = storageId == null
					? BuyStatus.UnknownStorage
					: _session.Kitchen.CanBuy(actor.AccountId, storageId, food.Id, PurchaseQuantity, _session.Settings.Edition);

				if (status != BuyStatus.NotInEdition)
				{
					int stored = storageId == null ? 0 : _session.Kitchen.AvailableOf(storageId, food.Id);
					options.Add(new PurchaseOption(food.Id, storageId, Money.FromMinorUnits(food.PriceMinorUnits), stored, status));
				}
			}

			options.Sort((left, right) => left.Price != right.Price
				? left.Price.CompareTo(right.Price)
				: string.CompareOrdinal(left.FoodId, right.FoodId));

			return options;
		}

		public IReadOnlyList<RecipeOption> Recipes(ActionCommand command)
		{
			List<RecipeOption> options = new List<RecipeOption>();

			if (!_session.Objects.TryGet(command.TargetId, out WorldObject target))
			{
				return options;
			}

			foreach (RecipeDefinition recipe in _session.Catalog.AllRecipes)
			{
				if (recipe.ActionId == command.ActionId && recipe.IsPlayableIn(_session.Settings.Edition) && Uses(recipe, target.DefinitionId))
				{
					options.Add(new RecipeOption(recipe, _session.Actions.CookFailureOf(Cook(command, recipe.Id))));
				}
			}

			options.Sort((left, right) => string.CompareOrdinal(left.Recipe.Id, right.Recipe.Id));

			return options;
		}

		public static ActionCommand Buy(ActionCommand command, string foodId)
		{
			return Buy(command, foodId, command.TargetId);
		}

		public static ActionCommand Buy(ActionCommand command, string foodId, string storageId)
		{
			return new ActionCommand(command.ActorId, command.Reservations, command.ActionId,
				new FoodPurchaseRequest(GrocerySellerId, storageId, foodId, PurchaseQuantity));
		}

		public static ActionCommand Cook(ActionCommand command, string recipeId)
		{
			return new ActionCommand(command.ActorId, command.Reservations, command.ActionId, null, null, recipeId);
		}

		private HashSet<string> UsableIngredients()
		{
			HashSet<string> ingredients = new HashSet<string>(StringComparer.Ordinal);

			foreach (RecipeDefinition recipe in _session.Catalog.AllRecipes)
			{
				if (!recipe.IsPlayableIn(_session.Settings.Edition))
				{
					continue;
				}

				foreach (RecipeIngredient ingredient in recipe.Ingredients)
				{
					ingredients.Add(ingredient.FoodId);
				}
			}

			return ingredients;
		}

		private string PurchaseStorageId(Character actor, string targetId)
		{
			if (!_session.Objects.TryGet(targetId, out WorldObject target) || !target.IsAccessible)
			{
				return null;
			}

			if (target.DefinitionId == FridgeDefinitionId && IsStorageAvailable(actor, target, targetId))
			{
				return target.InstanceId;
			}

			if (target.DefinitionId != GroceryCounterDefinitionId || string.IsNullOrWhiteSpace(actor.State.HomeId))
			{
				return null;
			}

			foreach (WorldObject storage in _session.Objects.All)
			{
				if (IsStorageAvailable(actor, storage, targetId))
				{
					return storage.InstanceId;
				}
			}

			return null;
		}

		private bool IsStorageAvailable(Character actor, WorldObject storage, string targetId)
		{
			if (storage.DefinitionId != FridgeDefinitionId || !storage.IsAccessible || !_session.Pantry.Contains(storage.InstanceId))
			{
				return false;
			}

			if (storage.InstanceId == targetId)
			{
				return storage.HomeId == WorldObject.NoHome || storage.HomeId == actor.State.HomeId;
			}

			return !string.IsNullOrWhiteSpace(actor.State.HomeId) && storage.HomeId == actor.State.HomeId;
		}

		private static bool Uses(RecipeDefinition recipe, string equipmentId)
		{
			foreach (string candidate in recipe.EquipmentIds)
			{
				if (candidate == equipmentId)
				{
					return true;
				}
			}

			return false;
		}
	}

	public readonly struct PurchaseOption
	{
		public PurchaseOption(string foodId, string storageId, Money price, int stored, BuyStatus status)
		{
			FoodId = foodId;
			StorageId = storageId;
			Price = price;
			Stored = stored;
			Status = status;
		}

		public string FoodId { get; }

		public string StorageId { get; }

		public Money Price { get; }

		public int Stored { get; }

		public BuyStatus Status { get; }
	}

	public readonly struct RecipeOption
	{
		public RecipeOption(RecipeDefinition recipe, CookFailure failure)
		{
			Recipe = recipe;
			Failure = failure;
		}

		public RecipeDefinition Recipe { get; }

		public CookFailure Failure { get; }
	}
}
