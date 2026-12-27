using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.World;

namespace LifeSim.Gameplay.Actions
{
	public sealed class FoodActionHandler
	{
		public const string BuyFoodActionId = FoodPurchaseRequest.ActionId;
		public const string TakeFoodActionId = "take_food";
		public const string EatActionId = "eat";
		public const string CookActionId = "cook";
		public const string PrepareFoodActionId = "prepare_food";
		public const string StoreFoodActionId = "store_food";
		public const string WashDishesActionId = "wash_dishes";
		public const string LeftoversFoodId = "leftovers";
		public const int BuyFoodDurationTicks = 1;

		private const string FridgeDefinitionId = "fridge_basic";
		private const string GroceryCounterDefinitionId = "counter_basic";

		private readonly GameDataCatalog _catalog;
		private readonly KitchenService _kitchen;
		private readonly CharacterRegistry _characters;
		private readonly WorldObjectRegistry _objects;
		private readonly GameEdition _edition;
		private readonly Func<long> _gameTick;

		public FoodActionHandler(
			GameDataCatalog catalog,
			KitchenService kitchen,
			CharacterRegistry characters,
			WorldObjectRegistry objects,
			GameEdition edition,
			Func<long> gameTick)
		{
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_kitchen = kitchen ?? throw new ArgumentNullException(nameof(kitchen));
			_characters = characters ?? throw new ArgumentNullException(nameof(characters));
			_objects = objects ?? throw new ArgumentNullException(nameof(objects));
			DefinitionValidation.RequireGameEdition(edition, nameof(edition));
			_edition = edition;
			_gameTick = gameTick ?? throw new ArgumentNullException(nameof(gameTick));
		}

		public static bool IsFoodActionId(string actionId)
		{
			return actionId == BuyFoodActionId || actionId == TakeFoodActionId || actionId == EatActionId
				|| actionId == StoreFoodActionId || actionId == WashDishesActionId || IsRecipePreparationActionId(actionId);
		}

		public static ActionDefinition CreateBuyFoodActionDefinition()
		{
			return new ActionDefinition(
				BuyFoodActionId,
				BuyFoodDurationTicks,
				"none",
				string.Empty,
				string.Empty,
				"none",
				"pantry",
				"interact",
				EditionAvailability.AllEditions,
				ContentStatus.Implemented);
		}

		public static bool IsRecipePreparationActionId(string actionId)
		{
			return actionId == CookActionId || actionId == PrepareFoodActionId;
		}

		public bool TryCreatePlan(ActionCommand command, out FoodActionPlan plan)
		{
			plan = null;

			if (!_characters.TryGet(command.ActorId, out Character actor)
				|| !_objects.TryGet(command.TargetId, out WorldObject target)
				|| !target.IsAccessible
				|| !_catalog.TryGetAction(command.ActionId, out ActionDefinition action)
				|| !action.IsPlayableIn(_edition))
			{
				return false;
			}

			if (command.PurchaseRequest != null && command.ActionId != BuyFoodActionId)
			{
				return false;
			}

			if (command.ActionId == BuyFoodActionId)
			{
				return TryCreateBuyFoodPlan(command, action, actor, target, out plan);
			}

			if (command.ActionId == TakeFoodActionId)
			{
				return TryCreateTakeFoodPlan(command, action, actor, out plan);
			}

			if (command.ActionId == EatActionId)
			{
				return TryCreateEatPlan(command, action, out plan);
			}

			if (command.ActionId == StoreFoodActionId)
			{
				return TryCreateStoreFoodPlan(command, action, target, out plan);
			}

			if (command.ActionId == WashDishesActionId)
			{
				return TryCreateWashDishesPlan(command, action, target, out plan);
			}

			if (IsRecipePreparationActionId(command.ActionId))
			{
				return TryCreateRecipePlan(command, action, actor, target, out plan);
			}

			return false;
		}

		public IReadOnlyList<ActionEffect> EffectsFor(FoodActionPlan plan)
		{
			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			if (plan.Kind != FoodActionKind.Eat || !_catalog.TryGetFood(plan.FoodId, out FoodDefinition food))
			{
				return ActionEffectParser.Parse("none");
			}

			return ActionEffectParser.Parse("hunger:food_value", food.Hunger);
		}

		public IReadOnlyList<ActionEffect> UtilityEffectsOf(ActionCommand command)
		{
			if (!TryCreatePlan(command, out FoodActionPlan plan))
			{
				return null;
			}

			decimal hungerValue = PotentialHunger(plan);

			return hungerValue <= 0m
				? ActionEffectParser.Parse("none")
				: ActionEffectParser.Parse("hunger:food_value", hungerValue);
		}

		public decimal? EffectValueOf(ActionCommand command)
		{
			return command.ActionId == EatActionId && TryCreatePlan(command, out FoodActionPlan plan)
				&& _catalog.TryGetFood(plan.FoodId, out FoodDefinition food)
				? food.Hunger
				: (decimal?)null;
		}

		public int? DurationOf(ActionCommand command)
		{
			return TryCreatePlan(command, out FoodActionPlan plan) ? plan.DurationTicks : (int?)null;
		}

		public bool Begin(string executionId, ActionCommand command, FoodActionPlan plan)
		{
			if (plan == null || plan.ActionId != command.ActionId)
			{
				return false;
			}

			if (plan.Kind != FoodActionKind.PrepareRecipe)
			{
				return true;
			}

			CookStartResult result = _kitchen.BeginCook(
				executionId,
				plan.RecipeId,
				plan.StorageId,
				plan.SkillLevel,
				plan.EquipmentIds,
				_edition);

			return result.Started;
		}

		public void Advance(FoodActionPlan plan, string executionId, int performedTicks)
		{
			if (plan != null && plan.Kind == FoodActionKind.PrepareRecipe
				&& _kitchen.TryGetActiveRun(executionId, out CookingRun run))
			{
				run.AdvanceTo(performedTicks);
			}
		}

		public bool ValidateActive(FoodActionPlan plan, ActionCommand command, string executionId, int performedTicks)
		{
			if (plan == null || plan.ActionId != command.ActionId)
			{
				return false;
			}

			if (plan.Kind == FoodActionKind.PrepareRecipe)
			{
				return _kitchen.TryGetActiveRun(executionId, out CookingRun run)
					&& run.Recipe.Id == plan.RecipeId
					&& run.StorageId == plan.StorageId
					&& run.DurationTicks == plan.DurationTicks
					&& run.PerformedTicks == performedTicks;
			}

			return TryCreatePlan(command, out FoodActionPlan currentPlan)
				&& currentPlan.Kind == plan.Kind
				&& currentPlan.FoodId == plan.FoodId
				&& currentPlan.RecipeId == plan.RecipeId
				&& currentPlan.StorageId == plan.StorageId
				&& currentPlan.DurationTicks == plan.DurationTicks
				&& (plan.PurchaseRequest == null || plan.PurchaseRequest.Matches(currentPlan.PurchaseRequest));
		}

		public bool CanCommit(FoodActionPlan plan, ActionCommand command, string executionId, int performedTicks)
		{
			if (!ValidateActive(plan, command, executionId, performedTicks))
			{
				return false;
			}

			if (plan.Kind == FoodActionKind.PrepareRecipe)
			{
				return _kitchen.TryGetActiveRun(executionId, out CookingRun run) && run.PerformedTicks >= run.DurationTicks;
			}

			return true;
		}

		public bool Commit(FoodActionPlan plan, ActionCommand command, string executionId, int performedTicks)
		{
			if (!CanCommit(plan, command, executionId, performedTicks))
			{
				return false;
			}

			switch (plan.Kind)
			{
				case FoodActionKind.TakeFood:
					return TakeFood(command.ActorId, plan) == TakeFoodStatus.Taken;
				case FoodActionKind.Eat:
					FoodDefinition consumed = _kitchen.ConsumeCarried(command.ActorId, HomeOf(command));

					return consumed != null && consumed.Id == plan.FoodId;
				case FoodActionKind.PrepareRecipe:
					return _kitchen.TryGetActiveRun(executionId, out CookingRun run)
						&& _kitchen.CommitCook(run, performedTicks) == CookCommitStatus.Committed;
				case FoodActionKind.BuyFood:
					return CommitBuyFood(plan, command, executionId);
				case FoodActionKind.StoreFood:
					return _kitchen.PutBackCarried(command.ActorId, plan.StorageId) == PutBackStatus.PutBack;
				case FoodActionKind.WashDishes:
					return _kitchen.WashDishes(HomeOf(command));
				default:
					return false;
			}
		}

		private string HomeOf(ActionCommand command)
		{
			return _objects.Get(command.TargetId).HomeId;
		}

		private TakeFoodStatus TakeFood(string actorId, FoodActionPlan plan)
		{
			return plan.FoodId == LeftoversFoodId && _kitchen.AvailableOf(plan.StorageId, plan.FoodId) <= 0
				? _kitchen.TakeLeftovers(actorId, plan.StorageId, plan.FoodId)
				: _kitchen.TakeFood(actorId, plan.StorageId, plan.FoodId);
		}

		private bool CommitBuyFood(FoodActionPlan plan, ActionCommand command, string executionId)
		{
			FoodPurchaseRequest request = plan.PurchaseRequest;
			long gameTick = _gameTick();

			return request != null
				&& gameTick >= 0
				&& _kitchen.Buy(
					executionId,
					_characters.Get(command.ActorId).AccountId,
					request.SellerId,
					request.StorageId,
					request.FoodId,
					request.Quantity,
					gameTick,
					_edition) == BuyStatus.Bought;
		}

		public void Cancel(FoodActionPlan plan, string executionId)
		{
			if (plan != null && plan.Kind == FoodActionKind.PrepareRecipe && _kitchen.TryGetActiveRun(executionId, out CookingRun run))
			{
				_kitchen.CancelCook(run);
			}
		}

		public bool TryRestorePlan(
			FoodActionPlanSnapshot snapshot,
			ActionCommand command,
			string executionId,
			int performedTicks,
			out FoodActionPlan plan)
		{
			plan = null;

			if (snapshot == null || !snapshot.Configured || snapshot.EquipmentIds == null || !Enum.IsDefined(typeof(FoodActionKind), snapshot.Kind)
				|| snapshot.ActionId != command.ActionId || !MatchesKind(snapshot.Kind, snapshot.ActionId)
				|| snapshot.DurationTicks <= 0 || snapshot.SkillLevel < 0)
			{
				return false;
			}

			try
			{
				FoodActionPlan restored = new FoodActionPlan(
					snapshot.Kind,
					snapshot.ActionId,
					snapshot.FoodId,
					snapshot.RecipeId,
					snapshot.StorageId,
					snapshot.DurationTicks,
					snapshot.SkillLevel,
					snapshot.EquipmentIds,
					command.PurchaseRequest);

				if (restored.Kind == FoodActionKind.PrepareRecipe)
				{
					if (!_kitchen.TryGetActiveRun(executionId, out CookingRun run)
						|| run.Recipe.Id != restored.RecipeId
						|| run.StorageId != restored.StorageId
						|| run.DurationTicks != restored.DurationTicks
						|| run.PerformedTicks != performedTicks)
					{
						return false;
					}
				}
				else if (!ValidateActive(restored, command, executionId, performedTicks))
				{
					return false;
				}

				plan = restored;

				return true;
			}
			catch (ArgumentException)
			{
				return false;
			}
		}

		private bool TryCreateTakeFoodPlan(ActionCommand command, ActionDefinition action, Character actor, out FoodActionPlan plan)
		{
			plan = null;

			if (_kitchen.CarriedFoodOf(command.ActorId) != null || !_kitchen.Pantry.Contains(command.TargetId))
			{
				return false;
			}

			if (action.Minutes <= 0)
			{
				return false;
			}

			FoodDefinition selected = null;

			foreach (KeyValuePair<string, int> item in _kitchen.Pantry.StockOf(command.TargetId).Items)
			{
				if (item.Value <= 0 || _kitchen.AvailableOf(command.TargetId, item.Key) <= 0
					|| !_catalog.TryGetFood(item.Key, out FoodDefinition food) || food.Hunger <= 0m || food.Kind == "ingredient")
				{
					continue;
				}

				if (selected == null || food.Hunger > selected.Hunger
					|| (food.Hunger == selected.Hunger && food.PriceMinorUnits < selected.PriceMinorUnits)
					|| (food.Hunger == selected.Hunger && food.PriceMinorUnits == selected.PriceMinorUnits && string.CompareOrdinal(food.Id, selected.Id) < 0))
				{
					selected = food;
				}
			}

			if (selected == null && actor.Needs.IsStarving)
			{
				_catalog.TryGetFood(LeftoversFoodId, out selected);
			}

			if (selected == null)
			{
				return false;
			}

			plan = new FoodActionPlan(FoodActionKind.TakeFood, action.Id, selected.Id, string.Empty, command.TargetId, action.Minutes, 0, new string[0]);

			return action.Minutes > 0;
		}

		private bool TryCreateBuyFoodPlan(ActionCommand command, ActionDefinition action, Character actor, WorldObject target, out FoodActionPlan plan)
		{
			plan = null;
			FoodPurchaseRequest request = command.PurchaseRequest;

			if (action.Minutes <= 0 || request == null || !HasValidPurchaseStorage(command, actor, target, request.StorageId)
				|| _kitchen.CanBuy(actor.AccountId, request.StorageId, request.FoodId, request.Quantity, _edition) != BuyStatus.Bought)
			{
				return false;
			}

			plan = new FoodActionPlan(
				FoodActionKind.BuyFood,
				action.Id,
				request.FoodId,
				string.Empty,
				request.StorageId,
				action.Minutes,
				0,
				new string[0],
				request);

			return true;
		}

		private bool HasValidPurchaseStorage(ActionCommand command, Character actor, WorldObject target, string storageId)
		{
			if (!_objects.TryGet(storageId, out WorldObject storage) || !storage.IsAccessible || storage.DefinitionId != FridgeDefinitionId
				|| !_kitchen.Pantry.Contains(storageId))
			{
				return false;
			}

			if (command.TargetId == storageId)
			{
				return target.DefinitionId == FridgeDefinitionId
					&& (storage.HomeId == WorldObject.NoHome || storage.HomeId == actor.State.HomeId);
			}

			return target.DefinitionId == GroceryCounterDefinitionId
				&& !string.IsNullOrWhiteSpace(actor.State.HomeId)
				&& storage.HomeId == actor.State.HomeId;
		}

		private bool TryCreateEatPlan(ActionCommand command, ActionDefinition action, out FoodActionPlan plan)
		{
			plan = null;
			string foodId = _kitchen.CarriedFoodOf(command.ActorId);

			if (action.Minutes <= 0 || foodId == null || !_catalog.TryGetFood(foodId, out FoodDefinition food) || food.Hunger <= 0m)
			{
				return false;
			}

			plan = new FoodActionPlan(FoodActionKind.Eat, action.Id, foodId, string.Empty, string.Empty, action.Minutes, 0, new string[0]);

			return true;
		}

		private bool TryCreateStoreFoodPlan(ActionCommand command, ActionDefinition action, WorldObject target, out FoodActionPlan plan)
		{
			plan = null;
			string foodId = _kitchen.CarriedFoodOf(command.ActorId);

			if (action.Minutes <= 0 || foodId == null || !_catalog.TryGetItem(target.DefinitionId, out ItemDefinition item)
				|| !Contains(item.ActionIds, action.Id) || !_kitchen.CanPutBackCarried(command.ActorId, command.TargetId))
			{
				return false;
			}

			plan = new FoodActionPlan(FoodActionKind.StoreFood, action.Id, foodId, string.Empty, command.TargetId, action.Minutes, 0, new string[0]);

			return true;
		}

		private bool TryCreateWashDishesPlan(ActionCommand command, ActionDefinition action, WorldObject target, out FoodActionPlan plan)
		{
			plan = null;

			if (action.Minutes <= 0 || !_kitchen.HasDirtyDishes(target.HomeId) || !_catalog.TryGetItem(target.DefinitionId, out ItemDefinition item)
				|| !Contains(item.ActionIds, action.Id))
			{
				return false;
			}

			plan = new FoodActionPlan(FoodActionKind.WashDishes, action.Id, string.Empty, string.Empty, string.Empty, action.Minutes, 0, new string[0]);

			return true;
		}

		public CookFailure CookFailureOf(ActionCommand command)
		{
			if (!IsRecipePreparationActionId(command.ActionId) || command.RecipeId == null
				|| !_characters.TryGet(command.ActorId, out Character actor)
				|| !_objects.TryGet(command.TargetId, out WorldObject target)
				|| !_catalog.TryGetAction(command.ActionId, out ActionDefinition action)
				|| !_catalog.TryGetRecipe(command.RecipeId, out RecipeDefinition recipe)
				|| recipe.ActionId != action.Id || !Contains(recipe.EquipmentIds, target.DefinitionId))
			{
				return CookFailure.UnknownRecipe;
			}

			List<string> equipmentIds = EquipmentOf(target);
			int skillLevel = SkillLevelOf(actor, action);
			CookFailure result = CookFailure.UnknownStorage;

			foreach (string storageId in StoragesOf(target))
			{
				CookFailure failure = _kitchen.CanBeginCook(recipe.Id, storageId, skillLevel, equipmentIds, _edition);

				if (failure == CookFailure.None)
				{
					return failure;
				}

				result = failure;
			}

			return result;
		}

		private List<string> EquipmentOf(WorldObject target)
		{
			List<string> equipmentIds = new List<string>();

			foreach (WorldObject worldObject in _objects.All)
			{
				if (worldObject.IsAccessible && worldObject.HomeId == target.HomeId && !equipmentIds.Contains(worldObject.DefinitionId))
				{
					equipmentIds.Add(worldObject.DefinitionId);
				}
			}

			equipmentIds.Sort(StringComparer.Ordinal);

			return equipmentIds;
		}

		private IEnumerable<string> StoragesOf(WorldObject target)
		{
			foreach (string storageId in _kitchen.Pantry.StorageIds)
			{
				if (_objects.TryGet(storageId, out WorldObject storage) && storage.HomeId == target.HomeId)
				{
					yield return storageId;
				}
			}
		}

		private static int SkillLevelOf(Character actor, ActionDefinition action)
		{
			return string.IsNullOrEmpty(action.SkillId) || !actor.State.SkillLevels.TryGetValue(action.SkillId, out int level) ? 0 : level;
		}

		private bool TryCreateRecipePlan(ActionCommand command, ActionDefinition action, Character actor, WorldObject target, out FoodActionPlan plan)
		{
			plan = null;

			List<string> equipmentIds = EquipmentOf(target);
			int skillLevel = SkillLevelOf(actor, action);
			RecipeDefinition selectedRecipe = null;
			string selectedStorageId = null;
			decimal selectedHungerValue = decimal.MinValue;
			List<string> storageIds = new List<string>(StoragesOf(target));

			foreach (RecipeDefinition recipe in _catalog.AllRecipes)
			{
				if (command.RecipeId != null && recipe.Id != command.RecipeId
					|| !recipe.IsPlayableIn(_edition) || recipe.ActionId != action.Id || !Contains(recipe.EquipmentIds, target.DefinitionId)
					|| recipe.Minutes != decimal.Truncate(recipe.Minutes) || recipe.Minutes <= 0m || recipe.Minutes > int.MaxValue)
				{
					continue;
				}

				decimal hungerValue = OutputHunger(recipe);

				if (hungerValue <= 0m)
				{
					continue;
				}

				foreach (string storageId in storageIds)
				{
					CookFailure failure;

					try
					{
						failure = _kitchen.CanBeginCook(recipe.Id, storageId, skillLevel, equipmentIds, _edition);
					}
					catch (FormatException)
					{
						continue;
					}

					if (failure != CookFailure.None)
					{
						continue;
					}

					if (selectedRecipe == null || hungerValue > selectedHungerValue
						|| (hungerValue == selectedHungerValue && recipe.Minutes < selectedRecipe.Minutes)
						|| (hungerValue == selectedHungerValue && recipe.Minutes == selectedRecipe.Minutes && string.CompareOrdinal(recipe.Id, selectedRecipe.Id) < 0))
					{
						selectedRecipe = recipe;
						selectedStorageId = storageId;
						selectedHungerValue = hungerValue;
					}

					break;
				}
			}

			if (selectedRecipe == null)
			{
				return false;
			}

			plan = new FoodActionPlan(
				FoodActionKind.PrepareRecipe,
				action.Id,
				string.Empty,
				selectedRecipe.Id,
				selectedStorageId,
				(int)selectedRecipe.Minutes,
				skillLevel,
				equipmentIds);

			return true;
		}

		private decimal PotentialHunger(FoodActionPlan plan)
		{
			if (plan.Kind == FoodActionKind.StoreFood || plan.Kind == FoodActionKind.WashDishes)
			{
				return 0m;
			}

			if (plan.Kind == FoodActionKind.PrepareRecipe)
			{
				return _catalog.TryGetRecipe(plan.RecipeId, out RecipeDefinition recipe) ? OutputHunger(recipe) : 0m;
			}

			return _catalog.TryGetFood(plan.FoodId, out FoodDefinition food) ? food.Hunger : 0m;
		}

		private decimal OutputHunger(RecipeDefinition recipe)
		{
			decimal value = 0m;

			foreach (RecipeIngredient output in recipe.Outputs)
			{
				if (_catalog.TryGetFood(output.FoodId, out FoodDefinition food))
				{
					value += food.Hunger * output.Quantity;
				}
			}

			return value;
		}

		private static bool Contains(IReadOnlyList<string> ids, string id)
		{
			foreach (string candidate in ids)
			{
				if (candidate == id)
				{
					return true;
				}
			}

			return false;
		}

		private static bool MatchesKind(FoodActionKind kind, string actionId)
		{
			return kind == FoodActionKind.BuyFood && actionId == BuyFoodActionId
				|| kind == FoodActionKind.TakeFood && actionId == TakeFoodActionId
				|| kind == FoodActionKind.Eat && actionId == EatActionId
				|| kind == FoodActionKind.StoreFood && actionId == StoreFoodActionId
				|| kind == FoodActionKind.WashDishes && actionId == WashDishesActionId
				|| kind == FoodActionKind.PrepareRecipe && IsRecipePreparationActionId(actionId);
		}
	}
}