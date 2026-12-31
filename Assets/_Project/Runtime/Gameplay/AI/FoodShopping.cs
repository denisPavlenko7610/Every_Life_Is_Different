using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.World;

namespace LifeSim.Gameplay.AI
{
	public sealed class FoodShopping
	{
		public const decimal DailyHungerPerResident = 48m;
		public const int RestockBelowDays = 1;
		public const int RestockToDays = 3;

		private const string MealKind = "meal";
		private const string IngredientKind = "ingredient";
		private const string FridgeDefinitionId = "fridge_basic";
		private const string GroceryCounterDefinitionId = "counter_basic";

		private readonly GameDataCatalog _catalog;
		private readonly KitchenService _kitchen;
		private readonly CharacterRegistry _characters;
		private readonly WorldObjectRegistry _objects;
		private readonly ActionService _actions;
		private readonly Ledger _ledger;
		private readonly GameEdition _edition;

		public FoodShopping(
			GameDataCatalog catalog,
			KitchenService kitchen,
			CharacterRegistry characters,
			WorldObjectRegistry objects,
			ActionService actions,
			Ledger ledger,
			GameEdition edition)
		{
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_kitchen = kitchen ?? throw new ArgumentNullException(nameof(kitchen));
			_characters = characters ?? throw new ArgumentNullException(nameof(characters));
			_objects = objects ?? throw new ArgumentNullException(nameof(objects));
			_actions = actions ?? throw new ArgumentNullException(nameof(actions));
			_ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
			DefinitionValidation.RequireGameEdition(edition, nameof(edition));
			_edition = edition;
		}

		public IReadOnlyList<ActionCommand> CommandsFor(Character actor)
		{
			if (actor == null)
			{
				throw new ArgumentNullException(nameof(actor));
			}

			List<ActionCommand> commands = new List<ActionCommand>();
			FoodPurchaseRequest request = null;

			foreach (WorldObject counter in _objects.All)
			{
				if (counter.DefinitionId != GroceryCounterDefinitionId || counter.HomeId != WorldObject.NoHome)
				{
					continue;
				}

				if (request == null && !TryPlanPurchase(actor, out request))
				{
					return commands;
				}

				foreach (string slotId in counter.SlotIds)
				{
					commands.Add(new ActionCommand(actor.Id, counter.InstanceId, slotId, FoodPurchaseRequest.ActionId, request));
				}
			}

			return commands;
		}

		private bool TryPlanPurchase(Character actor, out FoodPurchaseRequest request)
		{
			request = null;
			string homeId = actor.State.HomeId;

			if (string.IsNullOrWhiteSpace(homeId))
			{
				return false;
			}

			string storageId = null;
			decimal storedHunger = 0m;

			foreach (WorldObject storage in _objects.All)
			{
				if (storage.HomeId != homeId || storage.DefinitionId != FridgeDefinitionId || !storage.IsAccessible
					|| !_kitchen.Pantry.Contains(storage.InstanceId))
				{
					continue;
				}

				storageId ??= storage.InstanceId;
				storedHunger += ReadyHungerIn(storage.InstanceId);
			}

			if (storageId == null)
			{
				return false;
			}

			int residentCount = 0;

			foreach (Character resident in _characters.All)
			{
				if (resident.State.HomeId != homeId)
				{
					continue;
				}

				residentCount++;
				ActionExecution current = _actions.CurrentOf(resident.Id);

				if (resident.Id != actor.Id && current != null && current.Command.ActionId == FoodPurchaseRequest.ActionId)
				{
					return false;
				}
			}

			decimal dailyHunger = residentCount * DailyHungerPerResident;

			if (storedHunger >= dailyHunger * RestockBelowDays)
			{
				return false;
			}

			return TryChooseMeal(actor.AccountId, storageId, dailyHunger * RestockToDays - storedHunger, out request);
		}

		private decimal ReadyHungerIn(string storageId)
		{
			decimal hunger = 0m;

			foreach (KeyValuePair<string, int> item in _kitchen.Pantry.StockOf(storageId).Items)
			{
				if (_catalog.TryGetFood(item.Key, out FoodDefinition food) && food.Kind != IngredientKind && food.Hunger > 0m)
				{
					hunger += food.Hunger * _kitchen.AvailableOf(storageId, item.Key);
				}
			}

			return hunger;
		}

		private bool TryChooseMeal(string accountId, string storageId, decimal missingHunger, out FoodPurchaseRequest request)
		{
			request = null;

			if (!_ledger.HasAccount(accountId))
			{
				return false;
			}

			long balance = _ledger.BalanceOf(accountId).MinorUnits;
			FoodDefinition selected = null;
			int selectedStored = 0;

			foreach (FoodDefinition food in _catalog.AllFood)
			{
				if (food.Kind != MealKind || food.Hunger <= 0m || food.PriceMinorUnits <= 0
					|| _kitchen.CanBuy(accountId, storageId, food.Id, 1, _edition) != BuyStatus.Bought)
				{
					continue;
				}

				int stored = _kitchen.AvailableOf(storageId, food.Id);

				if (selected == null || stored < selectedStored || stored == selectedStored && IsBetterValue(food, selected))
				{
					selected = food;
					selectedStored = stored;
				}
			}

			if (selected == null)
			{
				return false;
			}

			long neededQuantity = (long)decimal.Ceiling(missingHunger / selected.Hunger);
			int quantity = (int)Math.Min(neededQuantity, balance / selected.PriceMinorUnits);

			if (_kitchen.CanBuy(accountId, storageId, selected.Id, quantity, _edition) != BuyStatus.Bought)
			{
				quantity = 1;
			}

			request = new FoodPurchaseRequest(FoodPurchaseRequest.GrocerySellerId, storageId, selected.Id, quantity);

			return true;
		}

		private static bool IsBetterValue(FoodDefinition food, FoodDefinition other)
		{
			decimal value = food.Hunger * other.PriceMinorUnits;
			decimal otherValue = other.Hunger * food.PriceMinorUnits;

			return value > otherValue || value == otherValue && string.CompareOrdinal(food.Id, other.Id) < 0;
		}
	}
}
