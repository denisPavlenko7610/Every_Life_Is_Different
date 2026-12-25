using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.World;

namespace LifeSim.Application.Actions
{
	public sealed class KitchenMenu
	{
		public const string GrocerySellerId = "external.grocery";

		private const string IngredientKind = "ingredient";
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

		public IReadOnlyList<PurchaseOption> Purchases(string actorId, string storageId)
		{
			List<PurchaseOption> options = new List<PurchaseOption>();

			if (!_session.Characters.TryGet(actorId, out Gameplay.Characters.Character actor))
			{
				return options;
			}

			HashSet<string> ingredients = UsableIngredients();

			foreach (FoodDefinition food in _session.Catalog.AllFood)
			{
				bool isEdible = food.Hunger > 0m && food.Kind != IngredientKind;

				if (food.PriceMinorUnits <= 0 || !isEdible && !ingredients.Contains(food.Id))
				{
					continue;
				}

				BuyStatus status = _session.Kitchen.CanBuy(actor.AccountId, storageId, food.Id, PurchaseQuantity, _session.Settings.Edition);

				if (status != BuyStatus.NotInEdition)
				{
					options.Add(new PurchaseOption(food.Id, Money.FromMinorUnits(food.PriceMinorUnits),
						_session.Kitchen.AvailableOf(storageId, food.Id), status));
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
			return new ActionCommand(command.ActorId, command.Reservations, command.ActionId,
				new FoodPurchaseRequest(GrocerySellerId, command.TargetId, foodId, PurchaseQuantity));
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
		public PurchaseOption(string foodId, Money price, int stored, BuyStatus status)
		{
			FoodId = foodId;
			Price = price;
			Stored = stored;
			Status = status;
		}

		public string FoodId { get; }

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
