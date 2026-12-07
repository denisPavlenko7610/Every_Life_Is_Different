using System;
using System.Collections.Generic;
using LifeSim.Domain.Content;
using LifeSim.Domain.Economy;

namespace LifeSim.Domain.Kitchen
{
	public sealed class KitchenService
	{
		public const string GroceriesCategory = "groceries";

		private readonly GameDataCatalog _catalog;
		private readonly Ledger _ledger;
		private readonly Pantry _pantry;
		private readonly Dictionary<string, string> _carried = new Dictionary<string, string>(StringComparer.Ordinal);
		private readonly HashSet<string> _usedRunIds = new HashSet<string>(StringComparer.Ordinal);

		public KitchenService(GameDataCatalog catalog, Ledger ledger, Pantry pantry)
		{
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
			_pantry = pantry ?? throw new ArgumentNullException(nameof(pantry));
		}

		public Pantry Pantry => _pantry;

		public void AddStartingStock(string storageId, IEnumerable<KeyValuePair<string, int>> stock)
		{
			if (stock == null)
			{
				throw new ArgumentNullException(nameof(stock));
			}

			List<KeyValuePair<string, int>> items = new List<KeyValuePair<string, int>>(stock);

			foreach (KeyValuePair<string, int> item in items)
			{
				if (!_catalog.TryGetFood(item.Key, out FoodDefinition _))
				{
					throw new ArgumentException("Starting stock references unknown food '" + item.Key + "'.", nameof(stock));
				}
			}

			FoodStock target = _pantry.StockOf(storageId);

			foreach (KeyValuePair<string, int> item in items)
			{
				target.Add(item.Key, item.Value);
			}
		}

		public string CarriedFoodOf(string actorId)
		{
			return actorId != null && _carried.TryGetValue(actorId, out string foodId) ? foodId : null;
		}

		public TakeFoodStatus TakeFood(string actorId, string storageId, string foodId)
		{
			if (string.IsNullOrWhiteSpace(actorId))
			{
				throw new ArgumentException("Actor id must not be empty.", nameof(actorId));
			}

			if (!_catalog.TryGetFood(foodId, out FoodDefinition _))
			{
				return TakeFoodStatus.UnknownFood;
			}

			if (_carried.ContainsKey(actorId))
			{
				return TakeFoodStatus.HandsFull;
			}

			if (!_pantry.StockOf(storageId).TryRemove(foodId, 1))
			{
				return TakeFoodStatus.NotInStock;
			}

			_carried.Add(actorId, foodId);

			return TakeFoodStatus.Taken;
		}

		public FoodDefinition ConsumeCarried(string actorId)
		{
			if (actorId == null || !_carried.TryGetValue(actorId, out string foodId))
			{
				return null;
			}

			_carried.Remove(actorId);
			_catalog.TryGetFood(foodId, out FoodDefinition food);

			return food;
		}

		public void PutBackCarried(string actorId, string storageId)
		{
			if (actorId != null && _carried.TryGetValue(actorId, out string foodId))
			{
				_carried.Remove(actorId);
				_pantry.StockOf(storageId).Add(foodId, 1);
			}
		}

		public BuyStatus Buy(string transactionId, string buyerAccountId, string sellerId, string storageId, string foodId, int quantity, long time, GameEdition edition)
		{
			if (quantity <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
			}

			DefinitionValidation.RequireGameEdition(edition, nameof(edition));

			if (!_catalog.TryGetFood(foodId, out FoodDefinition food))
			{
				return BuyStatus.UnknownFood;
			}

			if (food.Edition == EditionAvailability.FullOnly && edition == GameEdition.Demo)
			{
				return BuyStatus.NotInEdition;
			}

			if (food.PriceMinorUnits <= 0)
			{
				return BuyStatus.NotForSale;
			}

			Transaction payment = new Transaction(
				transactionId,
				Party.ForAccount(buyerAccountId),
				Party.ForExternal(sellerId),
				Money.FromMinorUnits((long)food.PriceMinorUnits * quantity),
				GroceriesCategory,
				time,
				"buy " + quantity + " " + foodId);
			PostResult result = _ledger.Post(payment);

			switch (result.Status)
			{
				case PostStatus.Posted:
					_pantry.StockOf(storageId).Add(foodId, quantity);

					return BuyStatus.Bought;
				case PostStatus.AlreadyPosted:
					return BuyStatus.AlreadyBought;
				case PostStatus.InsufficientFunds:
					return BuyStatus.InsufficientFunds;
				case PostStatus.UnknownAccount:
					return BuyStatus.UnknownAccount;
				case PostStatus.IdConflict:
					return BuyStatus.IdConflict;
				default:
					return BuyStatus.LimitExceeded;
			}
		}

		public FoodAssessment Assess(string storageId, string carrierActorId, string buyerAccountId, GameEdition edition)
		{
			DefinitionValidation.RequireGameEdition(edition, nameof(edition));

			if (CarriedFoodOf(carrierActorId) != null || HasEdible(_pantry.StockOf(storageId)))
			{
				return new FoodAssessment(FoodSituation.HasFood, null);
			}

			Money balance = _ledger.BalanceOf(buyerAccountId);
			FoodDefinition cheapest = null;

			foreach (FoodDefinition food in _catalog.AllFood)
			{
				if (food.Hunger <= 0m || food.PriceMinorUnits <= 0 || (food.Edition == EditionAvailability.FullOnly && edition == GameEdition.Demo))
				{
					continue;
				}

				if (Money.FromMinorUnits(food.PriceMinorUnits) > balance)
				{
					continue;
				}

				if (cheapest == null || food.PriceMinorUnits < cheapest.PriceMinorUnits || (food.PriceMinorUnits == cheapest.PriceMinorUnits && food.Hunger > cheapest.Hunger))
				{
					cheapest = food;
				}
			}

			return cheapest == null
				? new FoodAssessment(FoodSituation.NoFoodNoMoney, null)
				: new FoodAssessment(FoodSituation.CanBuyCheap, cheapest.Id);
		}

		public CookStartResult BeginCook(string runId, string recipeId, string storageId, int skillLevel, IReadOnlyCollection<string> equipment, GameEdition edition)
		{
			if (string.IsNullOrWhiteSpace(runId))
			{
				throw new ArgumentException("Run id must not be empty.", nameof(runId));
			}

			DefinitionValidation.RequireGameEdition(edition, nameof(edition));

			if (!_catalog.TryGetRecipe(recipeId, out RecipeDefinition recipe))
			{
				return Fail(CookFailure.UnknownRecipe);
			}

			if (recipe.Edition == EditionAvailability.FullOnly && edition == GameEdition.Demo)
			{
				return Fail(CookFailure.NotInEdition);
			}

			if (skillLevel < recipe.MinimumSkillLevel)
			{
				return Fail(CookFailure.SkillTooLow);
			}

			foreach (string required in recipe.EquipmentIds)
			{
				if (equipment == null || !Contains(equipment, required))
				{
					return Fail(CookFailure.MissingEquipment);
				}
			}

			if (!HasIngredients(recipe, _pantry.StockOf(storageId)))
			{
				return Fail(CookFailure.MissingIngredients);
			}

			if (recipe.Minutes != decimal.Truncate(recipe.Minutes) || recipe.Minutes <= 0m)
			{
				throw new FormatException("Recipe '" + recipe.Id + "' must last a positive whole number of minutes.");
			}

			if (!_usedRunIds.Add(runId))
			{
				return Fail(CookFailure.DuplicateRun);
			}

			return new CookStartResult(CookFailure.None, new CookingRun(runId, recipe, storageId, (int)recipe.Minutes));
		}

		public CookCommitStatus CommitCook(CookingRun run)
		{
			if (run == null)
			{
				throw new ArgumentNullException(nameof(run));
			}

			if (run.State == CookingRunState.Committed)
			{
				return CookCommitStatus.AlreadyCommitted;
			}

			if (run.State != CookingRunState.Running)
			{
				return CookCommitStatus.NotRunning;
			}

			FoodStock stock = _pantry.StockOf(run.StorageId);

			if (!HasIngredients(run.Recipe, stock))
			{
				return CookCommitStatus.MissingIngredients;
			}

			foreach (RecipeIngredient ingredient in run.Recipe.Ingredients)
			{
				stock.TryRemove(ingredient.FoodId, ingredient.Quantity);
			}

			foreach (RecipeIngredient output in run.Recipe.Outputs)
			{
				stock.Add(output.FoodId, output.Quantity);
			}

			run.State = CookingRunState.Committed;

			return CookCommitStatus.Committed;
		}

		public void CancelCook(CookingRun run)
		{
			if (run == null)
			{
				throw new ArgumentNullException(nameof(run));
			}

			if (run.State == CookingRunState.Running)
			{
				run.State = CookingRunState.Cancelled;
			}
		}

		private bool HasEdible(FoodStock stock)
		{
			foreach (KeyValuePair<string, int> item in stock.Items)
			{
				if (_catalog.TryGetFood(item.Key, out FoodDefinition food) && food.Hunger > 0m)
				{
					return true;
				}
			}

			return false;
		}

		private static bool HasIngredients(RecipeDefinition recipe, FoodStock stock)
		{
			foreach (RecipeIngredient ingredient in recipe.Ingredients)
			{
				if (stock.QuantityOf(ingredient.FoodId) < ingredient.Quantity)
				{
					return false;
				}
			}

			return true;
		}

		private static bool Contains(IReadOnlyCollection<string> equipment, string required)
		{
			foreach (string item in equipment)
			{
				if (string.Equals(item, required, StringComparison.Ordinal))
				{
					return true;
				}
			}

			return false;
		}

		private static CookStartResult Fail(CookFailure failure)
		{
			return new CookStartResult(failure, null);
		}
	}
}
