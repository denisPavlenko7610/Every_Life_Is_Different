using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.World;

namespace LifeSim.Gameplay.Kitchen
{
	public sealed class KitchenService
	{
		public const string GroceriesCategory = "groceries";

		private readonly GameDataCatalog _catalog;
		private readonly Ledger _ledger;
		private readonly Pantry _pantry;
		private readonly Dictionary<string, string> _carried = new Dictionary<string, string>(StringComparer.Ordinal);
		private readonly HashSet<string> _usedRunIds = new HashSet<string>(StringComparer.Ordinal);
		private readonly Dictionary<string, Dictionary<string, int>> _reserved = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
		private readonly Dictionary<string, CookingRun> _activeRuns = new Dictionary<string, CookingRun>(StringComparer.Ordinal);
		private readonly SortedSet<string> _dirtyHomes = new SortedSet<string>(StringComparer.Ordinal);

		public KitchenService(GameDataCatalog catalog, Ledger ledger, Pantry pantry)
		{
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
			_pantry = pantry ?? throw new ArgumentNullException(nameof(pantry));
		}

		public Pantry Pantry => _pantry;

		public bool HasDirtyDishes(string homeId)
		{
			return _dirtyHomes.Contains(homeId ?? WorldObject.NoHome);
		}

		public bool TryGetActiveRun(string runId, out CookingRun run)
		{
			run = null;

			return runId != null && _activeRuns.TryGetValue(runId, out run);
		}

		public void CancelAllActiveRuns()
		{
			List<CookingRun> activeRuns = new List<CookingRun>(_activeRuns.Values);

			foreach (CookingRun run in activeRuns)
			{
				CancelCook(run);
			}
		}

		public KitchenServiceSnapshot CaptureSnapshot()
		{
			List<string> actorIds = new List<string>(_carried.Keys);
			actorIds.Sort(StringComparer.Ordinal);
			List<CarriedFoodSnapshot> carried = new List<CarriedFoodSnapshot>();

			foreach (string actorId in actorIds)
			{
				carried.Add(new CarriedFoodSnapshot { ActorId = actorId, FoodId = _carried[actorId] });
			}

			List<string> runIds = new List<string>(_usedRunIds);
			runIds.Sort(StringComparer.Ordinal);
			List<string> activeRunIds = new List<string>(_activeRuns.Keys);
			activeRunIds.Sort(StringComparer.Ordinal);
			List<CookingRunSnapshot> activeRuns = new List<CookingRunSnapshot>();

			foreach (string runId in activeRunIds)
			{
				CookingRun run = _activeRuns[runId];
				activeRuns.Add(new CookingRunSnapshot
				{
					RunId = run.RunId,
					RecipeId = run.Recipe.Id,
					StorageId = run.StorageId,
					DurationTicks = run.DurationTicks,
					PerformedTicks = run.PerformedTicks
				});
			}

			string[] dirtyHomes = new string[_dirtyHomes.Count];
			_dirtyHomes.CopyTo(dirtyHomes);

			return new KitchenServiceSnapshot
			{
				Carried = carried.ToArray(),
				UsedRunIds = runIds.ToArray(),
				ActiveRuns = activeRuns.ToArray(),
				DirtyHomes = dirtyHomes
			};
		}

		public bool TryRestoreSnapshot(KitchenServiceSnapshot snapshot, GameEdition edition)
		{
			if (snapshot == null || snapshot.Carried == null || snapshot.UsedRunIds == null || snapshot.ActiveRuns == null || snapshot.DirtyHomes == null
				|| !Enum.IsDefined(typeof(GameEdition), edition)
				|| _carried.Count > 0 || _usedRunIds.Count > 0 || _reserved.Count > 0 || _activeRuns.Count > 0 || _dirtyHomes.Count > 0)
			{
				return false;
			}

			KitchenService restored = new KitchenService(_catalog, _ledger, _pantry);

			try
			{
				foreach (string runId in snapshot.UsedRunIds)
				{
					if (string.IsNullOrWhiteSpace(runId) || !restored._usedRunIds.Add(runId))
					{
						return false;
					}
				}

				foreach (CarriedFoodSnapshot item in snapshot.Carried)
				{
					if (item == null || string.IsNullOrWhiteSpace(item.ActorId) || !_catalog.TryGetFood(item.FoodId, out FoodDefinition _)
						|| restored._carried.ContainsKey(item.ActorId))
					{
						return false;
					}

					restored._carried.Add(item.ActorId, item.FoodId);
				}

				foreach (string homeId in snapshot.DirtyHomes)
				{
					if (homeId == null || !restored._dirtyHomes.Add(homeId))
					{
						return false;
					}
				}

				HashSet<string> activeRunIds = new HashSet<string>(StringComparer.Ordinal);

				foreach (CookingRunSnapshot saved in snapshot.ActiveRuns)
				{
					if (saved == null || !activeRunIds.Add(saved.RunId) || !restored._usedRunIds.Contains(saved.RunId)
						|| !_catalog.TryGetRecipe(saved.RecipeId, out RecipeDefinition recipe)
						|| recipe.Status != ContentStatus.Implemented
						|| (recipe.Edition == EditionAvailability.FullOnly && edition == GameEdition.Demo)
						|| recipe.Minutes != decimal.Truncate(recipe.Minutes) || recipe.Minutes <= 0m
						|| saved.DurationTicks != (int)recipe.Minutes || saved.PerformedTicks < 0 || saved.PerformedTicks > saved.DurationTicks
						|| !_pantry.TryGet(saved.StorageId, out FoodStock stock))
					{
						return false;
					}

					List<KeyValuePair<string, int>> ingredients = Aggregate(recipe.Ingredients);
					List<KeyValuePair<string, int>> outputs = Aggregate(recipe.Outputs);

					foreach (KeyValuePair<string, int> ingredient in ingredients)
					{
						if (restored.AvailableIn(saved.StorageId, stock, ingredient.Key) < ingredient.Value)
						{
							return false;
						}
					}

					if (!stock.CanApply(ingredients, outputs))
					{
						return false;
					}

					restored.Reserve(saved.StorageId, ingredients);
					CookingRun run = new CookingRun(this, saved.RunId, recipe, saved.StorageId, saved.DurationTicks, ingredients, outputs);
					run.AdvanceTo(saved.PerformedTicks);
					restored._activeRuns.Add(run.RunId, run);
				}
			}
			catch (ArgumentException)
			{
				return false;
			}
			catch (InvalidOperationException)
			{
				return false;
			}
			catch (OverflowException)
			{
				return false;
			}

			foreach (KeyValuePair<string, string> item in restored._carried)
			{
				_carried.Add(item.Key, item.Value);
			}

			foreach (string runId in restored._usedRunIds)
			{
				_usedRunIds.Add(runId);
			}

			foreach (KeyValuePair<string, Dictionary<string, int>> storage in restored._reserved)
			{
				_reserved.Add(storage.Key, storage.Value);
			}

			foreach (KeyValuePair<string, CookingRun> run in restored._activeRuns)
			{
				_activeRuns.Add(run.Key, run.Value);
			}

			_dirtyHomes.UnionWith(restored._dirtyHomes);

			return true;
		}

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

				if (item.Value <= 0)
				{
					throw new ArgumentOutOfRangeException(nameof(stock), "Starting stock quantity must be positive.");
				}
			}

			FoodStock target = _pantry.StockOf(storageId);
			List<KeyValuePair<string, int>> additions = Aggregate(items);

			if (!target.TryApply(new KeyValuePair<string, int>[0], additions))
			{
				throw new InvalidOperationException("Starting stock does not fit into storage '" + storageId + "'.");
			}
		}

		public string CarriedFoodOf(string actorId)
		{
			return actorId != null && _carried.TryGetValue(actorId, out string foodId) ? foodId : null;
		}

		public int AvailableOf(string storageId, string foodId)
		{
			if (!_pantry.TryGet(storageId, out FoodStock stock))
			{
				return 0;
			}

			return AvailableIn(storageId, stock, foodId);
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

			if (!_pantry.TryGet(storageId, out FoodStock stock))
			{
				return TakeFoodStatus.UnknownStorage;
			}

			if (_carried.ContainsKey(actorId))
			{
				return TakeFoodStatus.HandsFull;
			}

			if (AvailableIn(storageId, stock, foodId) < 1 || !stock.TryRemove(foodId, 1))
			{
				return TakeFoodStatus.NotInStock;
			}

			_carried.Add(actorId, foodId);

			return TakeFoodStatus.Taken;
		}

		public TakeFoodStatus TakeLeftovers(string actorId, string storageId, string foodId)
		{
			if (string.IsNullOrWhiteSpace(actorId))
			{
				throw new ArgumentException("Actor id must not be empty.", nameof(actorId));
			}

			if (!_catalog.TryGetFood(foodId, out FoodDefinition food) || food.PriceMinorUnits != 0)
			{
				return TakeFoodStatus.UnknownFood;
			}

			if (!_pantry.Contains(storageId))
			{
				return TakeFoodStatus.UnknownStorage;
			}

			if (_carried.ContainsKey(actorId))
			{
				return TakeFoodStatus.HandsFull;
			}

			_carried.Add(actorId, foodId);

			return TakeFoodStatus.Taken;
		}

		public FoodDefinition ConsumeCarried(string actorId, string homeId)
		{
			if (actorId == null || !_carried.TryGetValue(actorId, out string foodId))
			{
				return null;
			}

			_carried.Remove(actorId);
			_catalog.TryGetFood(foodId, out FoodDefinition food);

			if (food != null && food.Kind == "meal")
			{
				_dirtyHomes.Add(homeId ?? WorldObject.NoHome);
			}

			return food;
		}

		public bool CanPutBackCarried(string actorId, string storageId)
		{
			return actorId != null
				&& _carried.TryGetValue(actorId, out string foodId)
				&& _pantry.TryGet(storageId, out FoodStock stock)
				&& stock.CanAdd(foodId, 1);
		}

		public PutBackStatus PutBackCarried(string actorId, string storageId)
		{
			if (actorId == null || !_carried.TryGetValue(actorId, out string foodId))
			{
				return PutBackStatus.NothingCarried;
			}

			if (!_pantry.TryGet(storageId, out FoodStock stock))
			{
				return PutBackStatus.UnknownStorage;
			}

			if (!stock.CanAdd(foodId, 1))
			{
				return PutBackStatus.StorageFull;
			}

			stock.Add(foodId, 1);
			_carried.Remove(actorId);

			return PutBackStatus.PutBack;
		}

		public bool WashDishes(string homeId)
		{
			return _dirtyHomes.Remove(homeId ?? WorldObject.NoHome);
		}

		public BuyStatus Buy(string transactionId, string buyerAccountId, string sellerId, string storageId, string foodId, int quantity, long time, GameEdition edition)
		{
			BuyStatus validation = ValidatePurchaseBasics(foodId, quantity, edition, out FoodDefinition food, out Money total);

			if (validation != BuyStatus.Bought)
			{
				return validation;
			}

			Transaction payment = new Transaction(
				transactionId,
				Party.ForAccount(buyerAccountId),
				Party.ForExternal(sellerId),
				total,
				GroceriesCategory,
				time,
				"buy " + quantity + " " + foodId + " into " + storageId);
			Transaction existing = _ledger.FindTransaction(transactionId);

			if (existing != null)
			{
				return existing.HasSameContent(payment) ? BuyStatus.AlreadyBought : BuyStatus.IdConflict;
			}

			if (!_ledger.HasAccount(buyerAccountId))
			{
				return BuyStatus.UnknownAccount;
			}

			if (!_pantry.TryGet(storageId, out FoodStock stock))
			{
				return BuyStatus.UnknownStorage;
			}

			if (!stock.CanAdd(foodId, quantity))
			{
				return BuyStatus.StorageFull;
			}

			PostResult result = _ledger.Post(payment);

			switch (result.Status)
			{
				case PostStatus.Posted:
					stock.Add(foodId, quantity);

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

		public BuyStatus CanBuy(string buyerAccountId, string storageId, string foodId, int quantity, GameEdition edition)
		{
			BuyStatus validation = ValidatePurchaseBasics(foodId, quantity, edition, out FoodDefinition _, out Money total);

			if (validation != BuyStatus.Bought)
			{
				return validation;
			}

			if (!_ledger.HasAccount(buyerAccountId))
			{
				return BuyStatus.UnknownAccount;
			}

			if (!_pantry.TryGet(storageId, out FoodStock stock))
			{
				return BuyStatus.UnknownStorage;
			}

			if (!stock.CanAdd(foodId, quantity))
			{
				return BuyStatus.StorageFull;
			}

			return _ledger.BalanceOf(buyerAccountId) < total ? BuyStatus.InsufficientFunds : BuyStatus.Bought;
		}

		public FoodAssessment Assess(string storageId, string carrierActorId, string buyerAccountId, GameEdition edition)
		{
			DefinitionValidation.RequireGameEdition(edition, nameof(edition));

			if (CarriedFoodOf(carrierActorId) != null || HasEdible(storageId))
			{
				return new FoodAssessment(FoodSituation.HasFood, null);
			}

			Money balance = _ledger.HasAccount(buyerAccountId) ? _ledger.BalanceOf(buyerAccountId) : Money.Zero;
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

		public CookFailure CanBeginCook(string recipeId, string storageId, int skillLevel, IReadOnlyCollection<string> equipment, GameEdition edition)
		{
			DefinitionValidation.RequireGameEdition(edition, nameof(edition));

			if (!_catalog.TryGetRecipe(recipeId, out RecipeDefinition recipe))
			{
				return CookFailure.UnknownRecipe;
			}

			if (recipe.Status != ContentStatus.Implemented)
			{
				return CookFailure.Unavailable;
			}

			if (recipe.Edition == EditionAvailability.FullOnly && edition == GameEdition.Demo)
			{
				return CookFailure.NotInEdition;
			}

			if (skillLevel < recipe.MinimumSkillLevel)
			{
				return CookFailure.SkillTooLow;
			}

			foreach (string required in recipe.EquipmentIds)
			{
				if (equipment == null || !Contains(equipment, required))
				{
					return CookFailure.MissingEquipment;
				}
			}

			if (!_pantry.TryGet(storageId, out FoodStock stock))
			{
				return CookFailure.UnknownStorage;
			}

			if (recipe.Minutes != decimal.Truncate(recipe.Minutes) || recipe.Minutes <= 0m)
			{
				throw new FormatException("Recipe '" + recipe.Id + "' must last a positive whole number of minutes.");
			}

			List<KeyValuePair<string, int>> ingredients = Aggregate(recipe.Ingredients);
			List<KeyValuePair<string, int>> outputs = Aggregate(recipe.Outputs);

			foreach (KeyValuePair<string, int> ingredient in ingredients)
			{
				if (AvailableIn(storageId, stock, ingredient.Key) < ingredient.Value)
				{
					return CookFailure.MissingIngredients;
				}
			}

			if (!stock.CanApply(ingredients, outputs))
			{
				return CookFailure.NoRoomForOutput;
			}

			return CookFailure.None;
		}

		public CookStartResult BeginCook(string runId, string recipeId, string storageId, int skillLevel, IReadOnlyCollection<string> equipment, GameEdition edition)
		{
			if (string.IsNullOrWhiteSpace(runId))
			{
				throw new ArgumentException("Run id must not be empty.", nameof(runId));
			}

			if (_usedRunIds.Contains(runId))
			{
				return Fail(CookFailure.DuplicateRun);
			}

			CookFailure failure = CanBeginCook(recipeId, storageId, skillLevel, equipment, edition);

			if (failure != CookFailure.None)
			{
				return Fail(failure);
			}

			RecipeDefinition recipe = _catalog.TryGetRecipe(recipeId, out RecipeDefinition foundRecipe) ? foundRecipe : null;
			_usedRunIds.Add(runId);
			List<KeyValuePair<string, int>> ingredients = Aggregate(recipe.Ingredients);
			List<KeyValuePair<string, int>> outputs = Aggregate(recipe.Outputs);
			Reserve(storageId, ingredients);
			CookingRun run = new CookingRun(this, runId, recipe, storageId, (int)recipe.Minutes, ingredients, outputs);
			_activeRuns.Add(runId, run);

			return new CookStartResult(CookFailure.None, run);
		}

		public CookCommitStatus CommitCook(CookingRun run, int performedTicks)
		{
			if (run == null)
			{
				throw new ArgumentNullException(nameof(run));
			}

			if (!run.IsOwnedBy(this))
			{
				return CookCommitStatus.UnknownRun;
			}

			if (run.State == CookingRunState.Committed)
			{
				return CookCommitStatus.AlreadyCommitted;
			}

			if (run.State != CookingRunState.Running)
			{
				return CookCommitStatus.NotRunning;
			}

			if (performedTicks < 0)
			{
				return CookCommitStatus.TooEarly;
			}

			run.AdvanceTo(performedTicks);

			if (run.PerformedTicks < run.DurationTicks)
			{
				return CookCommitStatus.TooEarly;
			}

			FoodStock stock = _pantry.StockOf(run.StorageId);

			if (!stock.HasAll(run.Ingredients))
			{
				return CookCommitStatus.MissingIngredients;
			}

			if (!stock.TryApply(run.Ingredients, run.Outputs))
			{
				return CookCommitStatus.NoRoomForOutput;
			}

			Release(run.StorageId, run.Ingredients);
			run.State = CookingRunState.Committed;
			_activeRuns.Remove(run.RunId);

			return CookCommitStatus.Committed;
		}

		public void CancelCook(CookingRun run)
		{
			if (run == null)
			{
				throw new ArgumentNullException(nameof(run));
			}

			if (run.IsOwnedBy(this) && run.State == CookingRunState.Running)
			{
				Release(run.StorageId, run.Ingredients);
				run.State = CookingRunState.Cancelled;
				_activeRuns.Remove(run.RunId);
			}
		}

		private int AvailableIn(string storageId, FoodStock stock, string foodId)
		{
			int reserved = _reserved.TryGetValue(storageId, out Dictionary<string, int> byFood) && byFood.TryGetValue(foodId, out int amount) ? amount : 0;

			return Math.Max(0, stock.QuantityOf(foodId) - reserved);
		}

		private void Reserve(string storageId, IReadOnlyCollection<KeyValuePair<string, int>> ingredients)
		{
			if (!_reserved.TryGetValue(storageId, out Dictionary<string, int> byFood))
			{
				byFood = new Dictionary<string, int>(StringComparer.Ordinal);
				_reserved.Add(storageId, byFood);
			}

			foreach (KeyValuePair<string, int> ingredient in ingredients)
			{
				byFood[ingredient.Key] = (byFood.TryGetValue(ingredient.Key, out int current) ? current : 0) + ingredient.Value;
			}
		}

		private void Release(string storageId, IReadOnlyCollection<KeyValuePair<string, int>> ingredients)
		{
			if (!_reserved.TryGetValue(storageId, out Dictionary<string, int> byFood))
			{
				return;
			}

			foreach (KeyValuePair<string, int> ingredient in ingredients)
			{
				int remaining = (byFood.TryGetValue(ingredient.Key, out int current) ? current : 0) - ingredient.Value;

				if (remaining > 0)
				{
					byFood[ingredient.Key] = remaining;
				}
				else
				{
					byFood.Remove(ingredient.Key);
				}
			}

			if (byFood.Count == 0)
			{
				_reserved.Remove(storageId);
			}
		}

		private bool HasEdible(string storageId)
		{
			if (!_pantry.TryGet(storageId, out FoodStock stock))
			{
				return false;
			}

			foreach (KeyValuePair<string, int> item in stock.Items)
			{
				if (_catalog.TryGetFood(item.Key, out FoodDefinition food) && food.Hunger > 0m && AvailableIn(storageId, stock, item.Key) > 0)
				{
					return true;
				}
			}

			return false;
		}

		private static List<KeyValuePair<string, int>> Aggregate(IEnumerable<RecipeIngredient> ingredients)
		{
			List<KeyValuePair<string, int>> pairs = new List<KeyValuePair<string, int>>();

			foreach (RecipeIngredient ingredient in ingredients)
			{
				pairs.Add(new KeyValuePair<string, int>(ingredient.FoodId, ingredient.Quantity));
			}

			return Aggregate(pairs);
		}

		private static List<KeyValuePair<string, int>> Aggregate(IEnumerable<KeyValuePair<string, int>> pairs)
		{
			SortedDictionary<string, int> sums = new SortedDictionary<string, int>(StringComparer.Ordinal);

			foreach (KeyValuePair<string, int> pair in pairs)
			{
				sums[pair.Key] = checked((sums.TryGetValue(pair.Key, out int current) ? current : 0) + pair.Value);
			}

			return new List<KeyValuePair<string, int>>(sums);
		}

		private BuyStatus ValidatePurchaseBasics(string foodId, int quantity, GameEdition edition, out FoodDefinition food, out Money total)
		{
			food = null;
			total = Money.Zero;

			if (quantity <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
			}

			DefinitionValidation.RequireGameEdition(edition, nameof(edition));

			if (!_catalog.TryGetFood(foodId, out food))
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

			try
			{
				total = Money.FromMinorUnits((long)food.PriceMinorUnits * quantity);
			}
			catch (OverflowException)
			{
				return BuyStatus.LimitExceeded;
			}

			return BuyStatus.Bought;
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

	[Serializable]
	public sealed class KitchenServiceSnapshot
	{
		public CarriedFoodSnapshot[] Carried;
		public string[] UsedRunIds;
		public CookingRunSnapshot[] ActiveRuns;
		public string[] DirtyHomes;
		public bool DishesDirty;
	}

	[Serializable]
	public sealed class CarriedFoodSnapshot
	{
		public string ActorId;
		public string FoodId;
	}

	[Serializable]
	public sealed class CookingRunSnapshot
	{
		public string RunId;
		public string RecipeId;
		public string StorageId;
		public int DurationTicks;
		public int PerformedTicks;
	}
}
