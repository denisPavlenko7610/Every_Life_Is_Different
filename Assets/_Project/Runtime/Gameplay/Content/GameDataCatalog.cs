using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LifeSim.Gameplay.Content
{
	public sealed class GameDataCatalog
	{
		private readonly IReadOnlyDictionary<string, ItemDefinition> _items;
		private readonly IReadOnlyDictionary<string, FoodDefinition> _food;
		private readonly IReadOnlyDictionary<string, RecipeDefinition> _recipes;
		private readonly IReadOnlyDictionary<string, ActionDefinition> _actions;
		private readonly ParameterSet _parameters;

		public GameDataCatalog(
			IEnumerable<ItemDefinition> items,
			IEnumerable<FoodDefinition> food,
			IEnumerable<RecipeDefinition> recipes,
			IEnumerable<ActionDefinition> actions,
			IEnumerable<ParameterDefinition> parameters)
		{
			Dictionary<string, ItemDefinition> itemMap = Index(items, definition => definition.Id, nameof(items));
			Dictionary<string, FoodDefinition> foodMap = Index(food, definition => definition.Id, nameof(food));
			Dictionary<string, RecipeDefinition> recipeMap = Index(recipes, definition => definition.Id, nameof(recipes));
			Dictionary<string, ActionDefinition> actionMap = Index(actions, definition => definition.Id, nameof(actions));
			_parameters = new ParameterSet(parameters);

			ValidateReferences(itemMap, foodMap, recipeMap, actionMap);

			_items = new ReadOnlyDictionary<string, ItemDefinition>(itemMap);
			_food = new ReadOnlyDictionary<string, FoodDefinition>(foodMap);
			_recipes = new ReadOnlyDictionary<string, RecipeDefinition>(recipeMap);
			_actions = new ReadOnlyDictionary<string, ActionDefinition>(actionMap);
		}

		public IReadOnlyList<FoodDefinition> AllFood
		{
			get
			{
				List<FoodDefinition> food = new List<FoodDefinition>(_food.Values);
				food.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));

				return food.AsReadOnly();
			}
		}

		public IReadOnlyList<RecipeDefinition> AllRecipes
		{
			get
			{
				List<RecipeDefinition> recipes = new List<RecipeDefinition>(_recipes.Values);
				recipes.Sort((left, right) => string.CompareOrdinal(left.Id, right.Id));

				return recipes.AsReadOnly();
			}
		}

		public bool TryGetItem(string id, out ItemDefinition definition)
		{
			return _items.TryGetValue(id, out definition);
		}

		public bool TryGetFood(string id, out FoodDefinition definition)
		{
			return _food.TryGetValue(id, out definition);
		}

		public bool TryGetRecipe(string id, out RecipeDefinition definition)
		{
			return _recipes.TryGetValue(id, out definition);
		}

		public bool TryGetAction(string id, out ActionDefinition definition)
		{
			return _actions.TryGetValue(id, out definition);
		}

		public bool TryGetParameter(string system, string key, out ParameterDefinition definition)
		{
			return _parameters.TryGet(system, key, out definition);
		}

		public IReadOnlyList<ActionDefinition> GetAvailableActionsForItem(string itemId, GameEdition edition)
		{
			DefinitionValidation.RequireGameEdition(edition, nameof(edition));

			if (!_items.TryGetValue(itemId, out ItemDefinition item))
			{
				throw new KeyNotFoundException("Item '" + itemId + "' is not in the catalog.");
			}

			List<ActionDefinition> available = new List<ActionDefinition>();

			foreach (string actionId in item.ActionIds)
			{
				ActionDefinition action = _actions[actionId];

				if (action.IsPlayableIn(edition))
				{
					available.Add(action);
				}
			}

			return available.AsReadOnly();
		}

		private static Dictionary<string, T> Index<T>(IEnumerable<T> definitions, Func<T, string> keySelector, string parameterName) where T : class
		{
			if (definitions == null)
			{
				throw new ArgumentNullException(parameterName);
			}

			Dictionary<string, T> indexed = new Dictionary<string, T>(StringComparer.Ordinal);

			foreach (T definition in definitions)
			{
				if (definition == null)
				{
					throw new ArgumentException("Definitions must not contain null values.", parameterName);
				}

				string key = keySelector(definition);

				if (indexed.ContainsKey(key))
				{
					throw new ArgumentException("Duplicate definition ID '" + key + "'.", parameterName);
				}

				indexed.Add(key, definition);
			}

			return indexed;
		}

		private static void ValidateReferences(
			IReadOnlyDictionary<string, ItemDefinition> items,
			IReadOnlyDictionary<string, FoodDefinition> food,
			IReadOnlyDictionary<string, RecipeDefinition> recipes,
			IReadOnlyDictionary<string, ActionDefinition> actions)
		{
			foreach (ItemDefinition item in items.Values)
			{
				foreach (string actionId in item.ActionIds)
				{
					RequireReference(actions, actionId, "Item '" + item.Id + "' action");
				}
			}

			foreach (RecipeDefinition recipe in recipes.Values)
			{
				foreach (RecipeIngredient ingredient in recipe.Ingredients)
				{
					RequireReference(food, ingredient.FoodId, "Recipe '" + recipe.Id + "' ingredient");
				}

				foreach (RecipeIngredient output in recipe.Outputs)
				{
					RequireReference(food, output.FoodId, "Recipe '" + recipe.Id + "' output");
				}

				foreach (string equipmentId in recipe.EquipmentIds)
				{
					RequireReference(items, equipmentId, "Recipe '" + recipe.Id + "' equipment");
				}
			}
		}

		private static void RequireReference<T>(IReadOnlyDictionary<string, T> definitions, string id, string context)
		{
			if (!definitions.ContainsKey(id))
			{
				throw new ArgumentException(context + " references missing definition '" + id + "'.");
			}
		}
	}
}
