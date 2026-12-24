namespace LifeSim.Editor.Content
{
	internal sealed class TextSource
	{
		public TextSource(string catalog, string prefix, params string[] fields)
		{
			Catalog = catalog;
			Prefix = prefix;
			Fields = fields;
		}

		public string Catalog { get; }

		public string Prefix { get; }

		public string[] Fields { get; }
	}

	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	internal static class TextSchema
	{
		public const string DirectoryName = "Texts";
		public const string KeyColumn = "key";
		public const string UiStringsCatalog = "UIStrings";
		public const string ArgumentsColumn = "arguments";
		public const string DefaultLocale = "en";

		public static readonly string[] Locales = { "en", "ru", "uk", "zh_cn", "es", "pt_br", "de", "fr", "ja", "pl", "ko", "tr", "zh_tw" };

		public static readonly TextSource[] Sources =
		{
			new TextSource("Items", "item", "name", "description"),
			new TextSource("Food", "food", "name", "description"),
			new TextSource("Recipes", "recipe", "name"),
			new TextSource("Actions", "action", "name"),
			new TextSource("SocialActions", "social", "name"),
			new TextSource("Careers", "career", "name", "description"),
			new TextSource("Projects", "project", "name", "description"),
			new TextSource("Skills", "skill", "name", "description"),
			new TextSource("Traits", "trait", "name", "description"),
			new TextSource("Values", "value", "name", "description"),
			new TextSource("Interests", "interest", "name"),
			new TextSource("Housing", "housing", "name", "description"),
			new TextSource("Goals", "goal", "name"),
			new TextSource("Trends", "trend", "name"),
			new TextSource("EventRules", "event_rule", "name"),
			new TextSource("Emotions", "emotion", "name"),
			new TextSource("DialogueTemplates", "dialogue", "text"),
			new TextSource("NewsTemplates", "news", "title", "body"),
			new TextSource("StartingConditions", "start", "name"),
			new TextSource("Names", "name_pool", "name"),
			new TextSource("BusinessTypes", "business", "name"),
			new TextSource("Parameters", "parameter", "name"),
			new TextSource("AssetBindings", "asset", "name"),
			new TextSource("Clothing", "clothing", "name"),
			new TextSource("Employers", "employer", "name"),
			new TextSource("Services", "service", "name"),
			new TextSource("Activities", "activity", "name")
		};

		public static string KeyOf(TextSource source, CsvRow row, string field)
		{
			string owner;

			if (source.Catalog == "Parameters")
			{
				owner = row.Get("system") + "." + row.Get("key");
			}
			else if (source.Catalog == "AssetBindings")
			{
				string catalog = row.Get("definition_catalog");
				string stem = catalog.EndsWith(GameDataSet.CsvExtension) ? catalog.Substring(0, catalog.Length - GameDataSet.CsvExtension.Length) : catalog;
				owner = stem.ToLowerInvariant() + "." + row.Get("logical_id");
			}
			else
			{
				owner = row.Get("id");
			}

			return source.Prefix + "." + owner + "." + field;
		}

		public static bool HasArguments(string catalog)
		{
			return catalog == "DialogueTemplates" || catalog == "NewsTemplates";
		}
	}
}
