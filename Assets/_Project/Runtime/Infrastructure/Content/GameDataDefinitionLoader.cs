using System;
using System.Collections.Generic;
using System.Globalization;
using LifeSim.Gameplay.Content;

namespace LifeSim.Infrastructure.Content
{
	public static class GameDataDefinitionLoader
	{
		public const string StatusField = "implementation_status";
		public const string ImplementedStatus = "implemented";
		public const string EffortColumn = "effort";
		public const string LightEffort = "light";
		public const string HeavyEffort = "heavy";

		private const decimal MinorUnitsPerDataUnit = 100m;

		public static GameDataCatalog Load(GameDataDefinitionsAsset asset, ItemDefinition sceneItem = null, ActionDefinition sceneAction = null)
		{
			return LoadWithSceneDefinitions(asset, sceneItem, sceneAction == null ? null : new[] { sceneAction });
		}

		public static GameDataCatalog LoadWithSceneDefinitions(GameDataDefinitionsAsset asset, ItemDefinition sceneItem, params ActionDefinition[] sceneActions)
		{
			if (asset == null)
			{
				throw new ArgumentNullException(nameof(asset));
			}

			List<ItemDefinition> items = new List<ItemDefinition>();
			List<FoodDefinition> food = new List<FoodDefinition>();
			List<RecipeDefinition> recipes = new List<RecipeDefinition>();
			List<ActionDefinition> actions = new List<ActionDefinition>();
			List<ParameterDefinition> parameters = new List<ParameterDefinition>();

			foreach (GameDataDefinitionRow row in asset.Rows)
			{
				try
				{
					switch (row.Catalog)
					{
						case GameDataCatalogKind.Items:
							items.Add(LoadItem(row));
							break;
						case GameDataCatalogKind.Food:
							food.Add(LoadFood(row));
							break;
						case GameDataCatalogKind.Recipes:
							recipes.Add(LoadRecipe(row));
							break;
						case GameDataCatalogKind.Actions:
							actions.Add(LoadAction(row));
							break;
						case GameDataCatalogKind.Parameters:
							parameters.Add(LoadParameter(row));
							break;
						default:
							throw new FormatException("Catalog kind is not supported.");
					}
				}
				catch (Exception exception) when (exception is FormatException || exception is ArgumentException || exception is OverflowException)
				{
					throw new FormatException(row.Catalog + ".csv [" + row.Id + "]: " + exception.Message, exception);
				}
			}

			if (sceneItem != null)
			{
				items.Add(sceneItem);
			}

			if (sceneActions != null)
			{
				actions.AddRange(sceneActions);
			}

			return new GameDataCatalog(items, food, recipes, actions, parameters);
		}

		private static ItemDefinition LoadItem(GameDataDefinitionRow row)
		{
			return new ItemDefinition(
				row.Id,
				Required(row, "category"),
				ParsePriceMinorUnits(row, "price"),
				ParseInt(row, "quality"),
				ParseInt(row, "comfort"),
				ParseDecimal(row, "footprint_w_m"),
				ParseDecimal(row, "footprint_d_m"),
				Required(row, "placement"),
				ParseIds(Optional(row, "actions")),
				ParseEdition(Required(row, "edition")));
		}

		private static FoodDefinition LoadFood(GameDataDefinitionRow row)
		{
			string shelfDaysText = Optional(row, "shelf_days");
			decimal? shelfDays = shelfDaysText.Length == 0 ? (decimal?)null : ParseDecimal(row, "shelf_days");

			return new FoodDefinition(
				row.Id,
				Required(row, "kind"),
				ParsePriceMinorUnits(row, "price"),
				ParseDecimal(row, "hunger"),
				shelfDays,
				ParseEdition(Required(row, "edition")));
		}

		private static RecipeDefinition LoadRecipe(GameDataDefinitionRow row)
		{
			return new RecipeDefinition(
				row.Id,
				ParseIngredients(Required(row, "ingredients")),
				ParseIngredients(Required(row, "output")),
				ParseInt(row, "skill_min"),
				ParseDecimal(row, "minutes"),
				ParseIds(Optional(row, "equipment")),
				ParseEdition(Required(row, "edition")),
				ParseStatus(row),
				Optional(row, "action_id"));
		}

		private static ActionDefinition LoadAction(GameDataDefinitionRow row)
		{
			return new ActionDefinition(
				row.Id,
				ParseInt(row, "minutes"),
				Optional(row, "effects"),
				Optional(row, "requirements"),
				Optional(row, "condition_hint"),
				Optional(row, "skill"),
				Optional(row, "target"),
				Optional(row, "animation_hint"),
				ParseEdition(Required(row, "edition")),
				ParseStatus(row),
				ParseOptionalLong(row, "required_funds_minor_units"),
				Optional(row, "preferred_trait"),
				ParseIsHeavy(row));
		}

		private static bool ParseIsHeavy(GameDataDefinitionRow row)
		{
			string effort = Optional(row, EffortColumn);

			switch (effort)
			{
				case "":
				case LightEffort:
					return false;
				case HeavyEffort:
					return true;
				default:
					throw new FormatException("Field '" + EffortColumn + "' must be '" + LightEffort + "' or '" + HeavyEffort + "', got '" + effort + "'.");
			}
		}

		private static ParameterDefinition LoadParameter(GameDataDefinitionRow row)
		{
			string minimumText = Optional(row, "min_value");
			string maximumText = Optional(row, "max_value");
			decimal? minimum = minimumText.Length == 0 ? (decimal?)null : ParseDecimal(row, "min_value");
			decimal? maximum = maximumText.Length == 0 ? (decimal?)null : ParseDecimal(row, "max_value");

			return new ParameterDefinition(
				Required(row, "system"),
				Required(row, "key"),
				ParseDecimal(row, "value"),
				Optional(row, "unit"),
				Optional(row, "status"),
				Optional(row, "value_type"),
				minimum,
				maximum,
				Optional(row, "edition"),
				Optional(row, "integration_status"));
		}

		private static List<RecipeIngredient> ParseIngredients(string text)
		{
			List<RecipeIngredient> ingredients = new List<RecipeIngredient>();

			if (text.Length == 0)
			{
				return ingredients;
			}

			foreach (string token in text.Split(';'))
			{
				ingredients.Add(ParseIngredient(token));
			}

			return ingredients;
		}

		private static RecipeIngredient ParseIngredient(string token)
		{
			int separator = token.IndexOf(':');

			if (separator <= 0 || separator == token.Length - 1)
			{
				throw new FormatException("Ingredient '" + token + "' must use id:count.");
			}

			string id = token.Substring(0, separator);
			string quantityText = token.Substring(separator + 1);

			if (!int.TryParse(quantityText, NumberStyles.None, CultureInfo.InvariantCulture, out int quantity) || quantity <= 0)
			{
				throw new FormatException("Ingredient '" + token + "' must have a positive whole-number quantity.");
			}

			return new RecipeIngredient(id, quantity);
		}

		private static List<string> ParseIds(string text)
		{
			List<string> ids = new List<string>();

			if (text.Length == 0)
			{
				return ids;
			}

			foreach (string token in text.Split(';'))
			{
				if (string.IsNullOrWhiteSpace(token))
				{
					throw new FormatException("List contains an empty ID.");
				}

				ids.Add(token);
			}

			return ids;
		}

		private static int ParsePriceMinorUnits(GameDataDefinitionRow row, string field)
		{
			decimal price = ParseDecimal(row, field);
			decimal minorUnits = price * MinorUnitsPerDataUnit;

			if (minorUnits != decimal.Truncate(minorUnits) || minorUnits > int.MaxValue)
			{
				throw new FormatException("Field '" + field + "' must be representable as whole minor currency units.");
			}

			return decimal.ToInt32(minorUnits);
		}

		private static int ParseInt(GameDataDefinitionRow row, string field)
		{
			string value = Required(row, field);

			if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
			{
				throw new FormatException("Field '" + field + "' is not a whole number.");
			}

			return parsed;
		}

		private static long ParseOptionalLong(GameDataDefinitionRow row, string field)
		{
			string value = Optional(row, field);

			if (value.Length == 0)
			{
				return 0;
			}

			if (!long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out long parsed) || parsed < 0)
			{
				throw new FormatException("Field '" + field + "' must be a non-negative whole number.");
			}

			return parsed;
		}

		private static decimal ParseDecimal(GameDataDefinitionRow row, string field)
		{
			string value = Required(row, field);

			if (!decimal.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal parsed))
			{
				throw new FormatException("Field '" + field + "' is not an invariant-culture decimal.");
			}

			return parsed;
		}

		private static EditionAvailability ParseEdition(string value)
		{
			switch (value)
			{
				case "demo":
					return EditionAvailability.AllEditions;
				case "full":
					return EditionAvailability.FullOnly;
				default:
					throw new FormatException("Edition must be 'demo' or 'full'.");
			}
		}

		private static ContentStatus ParseStatus(GameDataDefinitionRow row)
		{
			return Optional(row, StatusField).Trim() == ImplementedStatus ? ContentStatus.Implemented : ContentStatus.Draft;
		}

		private static string Required(GameDataDefinitionRow row, string field)
		{
			if (!row.TryGetField(field, out string value) || string.IsNullOrWhiteSpace(value))
			{
				throw new FormatException("Required field '" + field + "' is missing.");
			}

			return value;
		}

		private static string Optional(GameDataDefinitionRow row, string field)
		{
			row.TryGetField(field, out string value);

			return value ?? string.Empty;
		}
	}
}
