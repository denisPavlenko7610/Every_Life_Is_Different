using System.Collections.Generic;

namespace LifeSim.Editor.Content
{
	internal sealed class NumberRule
	{
		public NumberRule(string catalog, string column, double min, double max, bool integer)
		{
			Catalog = catalog;
			Column = column;
			Min = min;
			Max = max;
			Integer = integer;
		}

		public string Catalog { get; }

		public string Column { get; }

		public double Min { get; }

		public double Max { get; }

		public bool Integer { get; }
	}

	internal sealed class PairRule
	{
		public PairRule(string catalog, string lowColumn, string highColumn)
		{
			Catalog = catalog;
			LowColumn = lowColumn;
			HighColumn = highColumn;
		}

		public string Catalog { get; }

		public string LowColumn { get; }

		public string HighColumn { get; }
	}

	internal sealed class ReferenceRule
	{
		public ReferenceRule(string catalog, string column, string target, bool quantity, bool checksEditionLeak)
		{
			Catalog = catalog;
			Column = column;
			Target = target;
			Quantity = quantity;
			ChecksEditionLeak = checksEditionLeak;
		}

		public string Catalog { get; }

		public string Column { get; }

		public string Target { get; }

		public bool Quantity { get; }

		public bool ChecksEditionLeak { get; }
	}

	internal static class GameDataSchema
	{
		public const string EditionColumn = "edition";
		public const string DemoEdition = "demo";
		public const string FullEdition = "full";
		public const string ListSeparator = ";";
		public const string QuantitySeparator = ":";
		public const string VerifiedStatus = "VERIFIED";
		public const string UnverifiedStatus = "UNVERIFIED";

		private const double NoLimit = double.PositiveInfinity;
		private const double MaxSkillLevel = 10;
		private const double MaxQuality = 3;
		private const double MaxComfort = 20;
		private const double MaxHunger = 100;
		private const double MaxHoursPerDay = 24;
		private const double DaysPerWeek = 7;
		private const double MaxEmotionMagnitude = 100;

		public static readonly string[] Catalogs =
		{
			"Items", "Food", "Recipes", "Actions", "SocialActions", "Careers", "Projects", "Skills", "Traits", "Values",
			"Interests", "Housing", "Goals", "Trends", "EventRules", "Emotions", "DialogueTemplates", "NewsTemplates", "UIStrings", "StartingConditions",
			"Names", "BusinessTypes", "Parameters", "AssetBindings", "Clothing", "Employers", "Services", "Activities"
		};

		public static readonly IReadOnlyDictionary<string, string[]> KeyColumns = new Dictionary<string, string[]>
		{
			{ "Parameters", new[] { "system", "key" } },
			{ "AssetBindings", new[] { "definition_catalog", "logical_id" } },
			{ "UIStrings", new[] { "key" } }
		};

		public static readonly IReadOnlyDictionary<string, string[]> RequiredColumns = new Dictionary<string, string[]>
		{
			{ "Items", new[] { "id", "name_en", "name_ru", "category", "price", "quality", "comfort", "footprint_w_m", "footprint_d_m", "placement", "edition" } },
			{ "Food", new[] { "id", "name_en", "name_ru", "kind", "price", "hunger", "edition" } },
			{ "Recipes", new[] { "id", "name_en", "name_ru", "ingredients", "output", "skill_min", "minutes", "edition" } },
			{ "Actions", new[] { "id", "name_en", "name_ru", "minutes", "edition" } },
			{ "SocialActions", new[] { "id", "name_en", "name_ru", "minutes", "edition" } },
			{ "Careers", new[] { "id", "name_en", "name_ru", "skill", "level_min", "pay_hour", "shift_hours", "days_per_week", "edition" } },
			{ "Projects", new[] { "id", "name_en", "name_ru", "skill", "skill_min", "pay_min", "pay_max", "edition" } },
			{ "Skills", new[] { "id", "name_en", "name_ru", "edition" } },
			{ "Traits", new[] { "id", "name_en", "name_ru", "edition" } },
			{ "Values", new[] { "id", "name_en", "name_ru", "edition" } },
			{ "Interests", new[] { "id", "name_en", "name_ru", "edition" } },
			{ "Housing", new[] { "id", "name_en", "name_ru", "weekly_rent", "purchase_price", "capacity", "edition" } },
			{ "Goals", new[] { "id", "name_en", "name_ru", "value", "edition" } },
			{ "Trends", new[] { "id", "name_en", "name_ru", "edition" } },
			{ "EventRules", new[] { "id", "fact_type", "visibility", "edition" } },
			{ "Emotions", new[] { "id", "name_en", "name_ru", "edition" } },
			{ "DialogueTemplates", new[] { "id", "intent", "arguments", "en", "ru", "edition" } },
			{ "NewsTemplates", new[] { "id", "fact_type", "visibility", "arguments", "title_en", "title_ru", "body_en", "body_ru", "edition" } },
			{ "UIStrings", new[] { "key", "en", "ru" } },
			{ "StartingConditions", new[] { "id", "name_en", "name_ru", "cash", "edition" } },
			{ "Names", new[] { "id", "given", "family", "group" } },
			{ "BusinessTypes", new[] { "id", "name_en", "name_ru", "edition" } },
			{ "Parameters", new[] { "system", "key", "value" } },
			{ "AssetBindings", new[] { "logical_id", "prefab_guid", "license_record", "status", "definition_catalog", "edition" } },
			{ "Clothing", new[] { "id", "name_en", "name_ru", "slot", "price", "edition" } },
			{ "Employers", new[] { "id", "name_en", "name_ru", "edition" } },
			{ "Services", new[] { "id", "name_en", "name_ru", "price", "edition" } },
			{ "Activities", new[] { "id", "name_en", "name_ru", "edition" } }
		};

		public static readonly string[] EmptyAllowedRequired = { "prefab_guid", "license_record", "arguments", "given", "family" };

		public static readonly NumberRule[] Numbers =
		{
			new NumberRule("Items", "price", 0, NoLimit, false),
			new NumberRule("Items", "quality", 1, MaxQuality, true),
			new NumberRule("Items", "comfort", 0, MaxComfort, true),
			new NumberRule("Items", "footprint_w_m", 0, NoLimit, false),
			new NumberRule("Items", "footprint_d_m", 0, NoLimit, false),
			new NumberRule("Food", "price", 0, NoLimit, false),
			new NumberRule("Food", "hunger", 0, MaxHunger, false),
			new NumberRule("Food", "shelf_days", 0, NoLimit, false),
			new NumberRule("Recipes", "skill_min", 0, MaxSkillLevel, true),
			new NumberRule("Recipes", "minutes", 0, NoLimit, false),
			new NumberRule("Actions", "minutes", 0, NoLimit, true),
			new NumberRule("SocialActions", "minutes", 0, NoLimit, true),
			new NumberRule("SocialActions", "cooldown_hours", 0, NoLimit, false),
			new NumberRule("Careers", "level_min", 0, MaxSkillLevel, true),
			new NumberRule("Careers", "pay_hour", 0, NoLimit, false),
			new NumberRule("Careers", "shift_hours", 0, MaxHoursPerDay, false),
			new NumberRule("Careers", "days_per_week", 1, DaysPerWeek, true),
			new NumberRule("Projects", "skill_min", 0, MaxSkillLevel, true),
			new NumberRule("Projects", "work_hours", 0, NoLimit, false),
			new NumberRule("Projects", "cost", 0, NoLimit, false),
			new NumberRule("Projects", "pay_min", 0, NoLimit, false),
			new NumberRule("Projects", "pay_max", 0, NoLimit, false),
			new NumberRule("Projects", "deadline_days", 0, NoLimit, false),
			new NumberRule("Skills", "level_min", 0, MaxSkillLevel, true),
			new NumberRule("Skills", "level_max", 0, MaxSkillLevel, true),
			new NumberRule("Housing", "weekly_rent", 0, NoLimit, false),
			new NumberRule("Housing", "purchase_price", 0, NoLimit, false),
			new NumberRule("Housing", "deposit", 0, NoLimit, false),
			new NumberRule("Housing", "capacity", 1, NoLimit, true),
			new NumberRule("Services", "price", 0, NoLimit, false),
			new NumberRule("Services", "duration_minutes", 0, NoLimit, false),
			new NumberRule("Clothing", "price", 0, NoLimit, false),
			new NumberRule("StartingConditions", "cash", 0, NoLimit, false),
			new NumberRule("StartingConditions", "rent_multiplier", 0, NoLimit, false),
			new NumberRule("BusinessTypes", "purchase_price", 0, NoLimit, false),
			new NumberRule("BusinessTypes", "weekly_rent", 0, NoLimit, false),
			new NumberRule("BusinessTypes", "daily_utilities", 0, NoLimit, false),
			new NumberRule("BusinessTypes", "markup", 0, NoLimit, false),
			new NumberRule("BusinessTypes", "staff_min", 0, NoLimit, true),
			new NumberRule("BusinessTypes", "staff_max", 0, NoLimit, true),
			new NumberRule("Activities", "min_people", 1, NoLimit, true),
			new NumberRule("Activities", "max_people", 1, NoLimit, true),
			new NumberRule("Activities", "duration_minutes", 0, NoLimit, false),
			new NumberRule("Activities", "cost_per_host", 0, NoLimit, false),
			new NumberRule("Emotions", "magnitude", -MaxEmotionMagnitude, MaxEmotionMagnitude, false),
			new NumberRule("Emotions", "duration_hours", 0, NoLimit, false),
			new NumberRule("Employers", "initial_filled_fraction", 0, 1, false),
			new NumberRule("EventRules", "cooldown_days", 0, NoLimit, false),
			new NumberRule("Trends", "duration_days", 0, NoLimit, false),
			new NumberRule("Trends", "cooldown_days", 0, NoLimit, false),
			new NumberRule("Parameters", "value", double.NegativeInfinity, NoLimit, false),
			new NumberRule("AssetBindings", "footprint_w_m", 0, NoLimit, false),
			new NumberRule("AssetBindings", "footprint_d_m", 0, NoLimit, false)
		};

		public static readonly PairRule[] Pairs =
		{
			new PairRule("Projects", "pay_min", "pay_max"),
			new PairRule("BusinessTypes", "staff_min", "staff_max"),
			new PairRule("Activities", "min_people", "max_people"),
			new PairRule("Skills", "level_min", "level_max")
		};

		public static readonly ReferenceRule[] References =
		{
			new ReferenceRule("Items", "actions", "Actions", false, false),
			new ReferenceRule("Recipes", "ingredients", "Food", true, true),
			new ReferenceRule("Recipes", "output", "Food", true, true),
			new ReferenceRule("Recipes", "equipment", "Items", false, true),
			new ReferenceRule("Careers", "skill", "Skills", false, true),
			new ReferenceRule("Projects", "skill", "Skills", false, true),
			new ReferenceRule("Goals", "value", "Values", false, true),
			new ReferenceRule("Traits", "conflicts", "Traits", false, false),
			new ReferenceRule("Traits", "additional_conflicts", "Traits", false, false)
		};

		public static string[] KeyColumnsOf(string catalog)
		{
			return KeyColumns.TryGetValue(catalog, out string[] columns) ? columns : new[] { "id" };
		}

		public static bool HasEdition(string catalog)
		{
			return catalog != "UIStrings" && catalog != "Names" && catalog != "Parameters";
		}
	}
}
