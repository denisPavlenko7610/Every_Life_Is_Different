using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using LifeSim.Editor.Content;
using LifeSim.Editor.Furniture;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Infrastructure.Content;
using LifeSim.Presentation.Housing;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Interaction;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

namespace LifeSim.Editor.Content.Localization
{
	public static class GameDataLocalizationImporter
	{
		public const string TableName = "LifeSimStrings";
		public const string TableDirectory = "Assets/_Project/Content/Localization";
		public const string DryRunMenuPath = "LifeSim/Content/Localization/Dry Run";
		public const string ImportMenuPath = "LifeSim/Content/Localization/Import...";

		private const string LocaleDirectory = TableDirectory + "/Locales";
		private const string StateAssetPath = "Assets/_Project/Editor/Content/Localization/GameDataLocalizationImportState.asset";
		private const string InteractionScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string TextsDirectory = "Texts";
		private const string UiStringsCatalog = "UIStrings";
		private const string ActionsCatalog = "Actions";
		private const string ItemsCatalog = "Items";
		private const string FoodCatalog = "Food";
		private const string RecipesCatalog = "Recipes";

		private static readonly LocalizationLocale[] Locales =
		{
			new LocalizationLocale("en", "en"),
			new LocalizationLocale("ru", "ru"),
			new LocalizationLocale("uk", "uk"),
			new LocalizationLocale("zh_cn", "zh-CN"),
			new LocalizationLocale("es", "es"),
			new LocalizationLocale("pt_br", "pt-BR"),
			new LocalizationLocale("de", "de"),
			new LocalizationLocale("fr", "fr"),
			new LocalizationLocale("ja", "ja"),
			new LocalizationLocale("pl", "pl"),
			new LocalizationLocale("ko", "ko"),
			new LocalizationLocale("tr", "tr"),
			new LocalizationLocale("zh_tw", "zh-TW")
		};

		private static readonly string[] StaticRuntimeKeys =
		{
			"status.approach",
			"common.cancel",
			ActionMessages.SlotOccupiedKey,
			ActionMessages.ApproachTimeoutKey,
			ActionMessages.UnreachableKey
		};

		private static readonly string[] RuntimeActionIds =
		{
			SocialActionHandler.GreetActionId,
			SocialActionHandler.ChatActionId,
			SocialActionHandler.IntroduceActionId,
			SocialActionHandler.InviteActionId,
			SocialActionHandler.HelpActionId,
			SocialActionHandler.ApologizeActionId,
			SocialActionHandler.FlirtActionId,
			SocialActionHandler.SendMessageActionId,
			ActionCommand.ToggleLightActionId
		};

		[MenuItem(DryRunMenuPath)]
		private static void DryRunFromMenu()
		{
			GameDataLocalizationImportPlan plan = CreateProjectPlan();
			Debug.Log(plan.ToText());
		}

		[MenuItem(ImportMenuPath)]
		private static void ImportFromMenu()
		{
			GameDataLocalizationImportPlan plan = CreateProjectPlan();

			if (!plan.CanApply)
			{
				Debug.LogWarning(plan.ToText());
				EditorUtility.DisplayDialog("GameData localization import blocked", plan.ToText(), "OK");

				return;
			}

			if (!EditorUtility.DisplayDialog("Import GameData localization", plan.ToText(), "Import", "Cancel"))
			{

				return;
			}

			try
			{
				Apply(plan);
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
		}

		public static GameDataLocalizationImportPlan CreateProjectPlan()
		{
			string projectRoot = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
			string sourceDirectory = Path.GetFullPath(Path.Combine(projectRoot, GameDataDefinitionImporter.DefaultDirectory));
			List<GameDataLocalizationIssue> issues = new List<GameDataLocalizationIssue>();
			Dictionary<string, string> sourceTexts = ReadSourceTexts(sourceDirectory, issues);
			List<string> runtimeKeys = GetProjectRuntimeKeys(issues);
			GameDataLocalizationImportPlan dataPlan = BuildPlan(sourceTexts, runtimeKeys, issues);
			List<GameDataLocalizationIssue> finalIssues = new List<GameDataLocalizationIssue>(dataPlan.Issues);

			ValidateExistingCollection(dataPlan, finalIssues);

			return new GameDataLocalizationImportPlan(dataPlan.Entries, finalIssues.AsReadOnly(), dataPlan.SourceFingerprint);
		}

		public static GameDataLocalizationImportPlan CreatePlanFromTexts(
			IReadOnlyDictionary<string, string> sourceTexts,
			IEnumerable<string> requiredRuntimeKeys)
		{

			return BuildPlan(sourceTexts, requiredRuntimeKeys, new List<GameDataLocalizationIssue>());
		}

		public static GameDataLocalizationImportPlan CreatePlanForRequiredKeys(IEnumerable<string> requiredRuntimeKeys)
		{
			if (requiredRuntimeKeys == null)
			{
				throw new ArgumentNullException(nameof(requiredRuntimeKeys));
			}

			string projectRoot = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
			string sourceDirectory = Path.GetFullPath(Path.Combine(projectRoot, GameDataDefinitionImporter.DefaultDirectory));
			List<GameDataLocalizationIssue> issues = new List<GameDataLocalizationIssue>();
			Dictionary<string, string> sourceTexts = ReadSourceTexts(sourceDirectory, issues);

			return BuildPlan(sourceTexts, requiredRuntimeKeys, issues);
		}

		public static bool IsGeneratedTableUnmodified(string generatedFingerprint, string currentFingerprint)
		{

			return !string.IsNullOrEmpty(generatedFingerprint)
				&& string.Equals(generatedFingerprint, currentFingerprint, StringComparison.Ordinal);
		}

		public static void Apply(GameDataLocalizationImportPlan plan)
		{
			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			if (!plan.CanApply)
			{
				throw new InvalidOperationException("Localization import cannot be applied while validation errors remain.\n" + plan.ToText());
			}

			GameDataLocalizationImportPlan currentPlan = CreateProjectPlan();

			if (!currentPlan.CanApply)
			{
				throw new InvalidOperationException("Localization import is no longer valid. Run dry-run again.\n" + currentPlan.ToText());
			}

			if (!string.Equals(plan.SourceFingerprint, currentPlan.SourceFingerprint, StringComparison.Ordinal)
				|| !string.Equals(plan.ContentFingerprint, currentPlan.ContentFingerprint, StringComparison.Ordinal))
			{
				throw new InvalidOperationException("Localization sources changed after the import plan was created. Run dry-run again.");
			}

			StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(TableName);
			GameDataLocalizationImportState state = AssetDatabase.LoadAssetAtPath<GameDataLocalizationImportState>(StateAssetPath);

			if (collection != null && state != null)
			{
				string currentFingerprint = ComputeCollectionFingerprint(collection);

				if (IsGeneratedTableUnmodified(state.GeneratedFingerprint, currentFingerprint)
					&& string.Equals(currentFingerprint, plan.ContentFingerprint, StringComparison.Ordinal))
				{
					Debug.Log("GameData localization table is already up to date at " + AssetDatabase.GetAssetPath(collection));

					return;
				}
			}

			List<Locale> locales = EnsureLocales();
			EnsureAssetFolder(TableDirectory);

			if (collection == null)
			{
				collection = LocalizationEditorSettings.CreateStringTableCollection(TableName, TableDirectory, locales);
			}
			else
			{
				List<UnityEngine.Object> undoObjects = new List<UnityEngine.Object> { collection, collection.SharedData };

				foreach (StringTable table in collection.StringTables)
				{
					undoObjects.Add(table);
				}

				Undo.RecordObjects(undoObjects.ToArray(), "Import GameData localization");
				HashSet<string> importedKeys = new HashSet<string>(StringComparer.Ordinal);

				foreach (GameDataLocalizationEntry entry in plan.Entries)
				{
					importedKeys.Add(entry.Key);
				}

				for (int index = collection.SharedData.Entries.Count - 1; index >= 0; index--)
				{
					SharedTableData.SharedTableEntry entry = collection.SharedData.Entries[index];

					if (!importedKeys.Contains(entry.Key))
					{
						collection.RemoveEntry(entry.Id);
					}
				}
			}

			foreach (Locale locale in locales)
			{
				StringTable table = collection.GetTable(locale.Identifier) as StringTable;

				if (table == null)
				{
					throw new InvalidOperationException("String table is missing for locale " + locale.Identifier.Code + ".");
				}

				foreach (GameDataLocalizationEntry entry in plan.Entries)
				{
					GameDataLocalizationValue value = GetValue(entry, locale.Identifier.Code);
					StringTableEntry tableEntry = table.GetEntry(entry.Key) ?? table.AddEntry(entry.Key, value.Value);
					tableEntry.Value = value.Value;
					tableEntry.IsSmart = value.IsSmart;
				}

				EditorUtility.SetDirty(table);
				EditorUtility.SetDirty(table.SharedData);
			}

			collection.RefreshAddressables();
			EditorUtility.SetDirty(collection);
			AssetDatabase.SaveAssets();

			string generatedFingerprint = ComputeCollectionFingerprint(collection);

			if (!string.Equals(generatedFingerprint, plan.ContentFingerprint, StringComparison.Ordinal))
			{
				throw new InvalidOperationException("Generated String Table did not match the validated import plan.");
			}

			if (state == null)
			{
				EnsureAssetFolder("Assets/_Project/Editor/Content/Localization");
				state = ScriptableObject.CreateInstance<GameDataLocalizationImportState>();
				AssetDatabase.CreateAsset(state, StateAssetPath);
			}
			else
			{
				Undo.RecordObject(state, "Update GameData localization import state");
			}

			state.SetGeneratedFingerprint(generatedFingerprint);
			EditorUtility.SetDirty(state);
			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log("Imported GameData localization at " + TableDirectory + ".\n" + plan.ToText());
		}

		private static GameDataLocalizationImportPlan BuildPlan(
			IReadOnlyDictionary<string, string> sourceTexts,
			IEnumerable<string> requiredRuntimeKeys,
			List<GameDataLocalizationIssue> issues)
		{
			Dictionary<string, string> selectedTexts = new Dictionary<string, string>(StringComparer.Ordinal);

			foreach (string catalogName in new[] { UiStringsCatalog, ActionsCatalog, ItemsCatalog, FoodCatalog, RecipesCatalog })
			{
				if (sourceTexts == null || !sourceTexts.TryGetValue(catalogName, out string text))
				{
					AddIssue(issues, "LOC001", catalogName + ".csv", 0, string.Empty, "Required source file is missing.");
					text = string.Empty;
				}

				selectedTexts.Add(catalogName, text ?? string.Empty);
			}

			Dictionary<string, string> rawTexts = new Dictionary<string, string>(selectedTexts, StringComparer.Ordinal);
			GameDataSet source = GameDataSet.FromTexts(selectedTexts, null);
			Dictionary<string, GameDataLocalizationEntry> entries = new Dictionary<string, GameDataLocalizationEntry>(StringComparer.Ordinal);
			HashSet<string> requiredKeys = new HashSet<string>(StringComparer.Ordinal);

			foreach (string key in StaticRuntimeKeys)
			{
				requiredKeys.Add(key);
			}

			if (requiredRuntimeKeys != null)
			{
				foreach (string key in requiredRuntimeKeys)
				{
					if (!string.IsNullOrWhiteSpace(key))
					{
						requiredKeys.Add(key.Trim());
					}
				}
			}

			CsvTable uiStrings = source.Get(UiStringsCatalog);
			CsvTable actions = source.Get(ActionsCatalog);
			CsvTable items = source.Get(ItemsCatalog);
			CsvTable food = source.Get(FoodCatalog);
			CsvTable recipes = source.Get(RecipesCatalog);

			ValidateCsvTable(uiStrings, UiStringsCatalog + ".csv", issues);
			ValidateCsvTable(actions, ActionsCatalog + ".csv", issues);
			ValidateCsvTable(items, ItemsCatalog + ".csv", issues);
			ValidateColumns(uiStrings, UiStringsCatalog + ".csv", "key", string.Empty, issues);
			ValidateColumns(actions, ActionsCatalog + ".csv", "key", string.Empty, issues);
			ValidateColumns(items, ItemsCatalog + ".csv", "key", string.Empty, issues);
			ValidateCsvTable(food, FoodCatalog + ".csv", issues);
			ValidateCsvTable(recipes, RecipesCatalog + ".csv", issues);
			ValidateColumns(food, FoodCatalog + ".csv", "key", string.Empty, issues);
			ValidateColumns(recipes, RecipesCatalog + ".csv", "key", string.Empty, issues);

			HashSet<string> actionKeys = new HashSet<string>(StringComparer.Ordinal);
			HashSet<string> itemKeys = new HashSet<string>(StringComparer.Ordinal);
			HashSet<string> foodKeys = new HashSet<string>(StringComparer.Ordinal);
			HashSet<string> recipeKeys = new HashSet<string>(StringComparer.Ordinal);

			foreach (string key in requiredKeys)
			{
				if (TryGetContentId(key, "action.", ".name", out _))
				{
					actionKeys.Add(key);
				}
				else if (TryGetContentId(key, "item.", ".name", out _) || TryGetContentId(key, "item.", ".description", out _))
				{
					itemKeys.Add(key);
				}
				else if (TryGetContentId(key, "food.", ".name", out _))
				{
					foodKeys.Add(key);
				}
				else if (TryGetContentId(key, "recipe.", ".name", out _))
				{
					recipeKeys.Add(key);
				}
			}

			if (uiStrings != null && uiStrings.HasColumn("key"))
			{
				foreach (CsvRow row in uiStrings.Rows)
				{
					string key = row.Get("key").Trim();

					if (key.Length == 0)
					{
						AddIssue(issues, "LOC004", UiStringsCatalog + ".csv", row.Line, string.Empty, "String key is empty.");
						continue;
					}

					AddEntry(row, key, UiStringsCatalog + ".csv", string.Empty, entries, issues);
				}
			}

			AddContentEntries(actions, ActionsCatalog, actionKeys, entries, issues);
			AddContentEntries(items, ItemsCatalog, itemKeys, entries, issues);
			AddContentEntries(food, FoodCatalog, foodKeys, entries, issues);
			AddContentEntries(recipes, RecipesCatalog, recipeKeys, entries, issues);

			foreach (string key in requiredKeys)
			{
				if (!entries.ContainsKey(key))
				{
					AddIssue(issues, "LOC012", "InteractionPrototype", 0, key, "Required runtime key is not available from approved sources.");
				}
			}

			List<GameDataLocalizationEntry> orderedEntries = new List<GameDataLocalizationEntry>(entries.Values);
			orderedEntries.Sort((left, right) => string.CompareOrdinal(left.Key, right.Key));
			string sourceFingerprint = ComputeSourceFingerprint(rawTexts);

			return new GameDataLocalizationImportPlan(orderedEntries.AsReadOnly(), issues.AsReadOnly(), sourceFingerprint);
		}

		private static void AddContentEntries(
			CsvTable table,
			string catalogName,
			HashSet<string> requiredKeys,
			Dictionary<string, GameDataLocalizationEntry> entries,
			List<GameDataLocalizationIssue> issues)
		{
			if (requiredKeys.Count == 0 || table == null || !table.HasColumn("key"))
			{

				return;
			}

			foreach (CsvRow row in table.Rows)
			{
				string key = row.Get("key").Trim();

				if (requiredKeys.Contains(key))
				{
					AddEntry(row, key, catalogName + ".csv", string.Empty, entries, issues);
				}
			}
		}

		private static void AddEntry(
			CsvRow row,
			string key,
			string source,
			string columnPrefix,
			Dictionary<string, GameDataLocalizationEntry> entries,
			List<GameDataLocalizationIssue> issues)
		{
			if (entries.ContainsKey(key))
			{
				AddIssue(issues, "LOC005", source, row.Line, key, "String key is duplicated across imported sources.");

				return;
			}

			List<string> rawValues = new List<string>(Locales.Length);
			SortedDictionary<string, int> expectedPlaceholders = null;
			bool isSmart = false;

			foreach (LocalizationLocale locale in Locales)
			{
				string column = columnPrefix + locale.CsvCode;
				string value = row.Get(column);
				rawValues.Add(value);

				if (string.IsNullOrWhiteSpace(value))
				{
					AddIssue(issues, "LOC008", source, row.Line, key, "Translation for locale '" + locale.CsvCode + "' is empty.");
					continue;
				}

				if (!TryGetPlaceholders(value, out SortedDictionary<string, int> placeholders))
				{
					AddIssue(issues, "LOC009", source, row.Line, key, "Translation for locale '" + locale.CsvCode + "' has malformed placeholders.");
					continue;
				}

				if (expectedPlaceholders == null)
				{
					expectedPlaceholders = placeholders;
				}
				else if (!SamePlaceholders(expectedPlaceholders, placeholders))
				{
					AddIssue(issues, "LOC010", source, row.Line, key, "Placeholder tokens differ for locale '" + locale.CsvCode + "'.");
				}

				foreach (string placeholder in placeholders.Keys)
				{
					if (!IsNumericPlaceholder(placeholder))
					{
						isSmart = true;
					}
				}
			}

			List<GameDataLocalizationValue> values = new List<GameDataLocalizationValue>(Locales.Length);

			for (int index = 0; index < Locales.Length; index++)
			{
				values.Add(new GameDataLocalizationValue(Locales[index].UnityCode, rawValues[index], isSmart));
			}

			entries.Add(key, new GameDataLocalizationEntry(key, values.AsReadOnly()));
		}

		private static bool TryGetPlaceholders(string text, out SortedDictionary<string, int> placeholders)
		{
			placeholders = new SortedDictionary<string, int>(StringComparer.Ordinal);

			for (int index = 0; index < text.Length; index++)
			{
				if (text[index] == '{')
				{
					if (index + 1 < text.Length && text[index + 1] == '{')
					{
						index++;
						continue;
					}

					int end = text.IndexOf('}', index + 1);
					int nestedStart = text.IndexOf('{', index + 1);

					if (end < 0 || nestedStart >= 0 && nestedStart < end)
					{

						return false;
					}

					string token = text.Substring(index + 1, end - index - 1);
					int formatStart = token.IndexOfAny(new[] { ',', ':' });

					if (formatStart >= 0)
					{
						token = token.Substring(0, formatStart);
					}

					token = token.Trim();

					if (!IsValidPlaceholder(token))
					{

						return false;
					}

					placeholders.TryGetValue(token, out int count);
					placeholders[token] = count + 1;
					index = end;
				}
				else if (text[index] == '}')
				{
					if (index + 1 < text.Length && text[index + 1] == '}')
					{
						index++;
						continue;
					}

					return false;
				}
			}

			return true;
		}

		private static bool IsValidPlaceholder(string token)
		{
			if (token.Length == 0)
			{

				return false;
			}

			if (IsNumericPlaceholder(token))
			{

				return true;
			}

			if (!char.IsLetter(token[0]) && token[0] != '_')
			{

				return false;
			}

			for (int index = 1; index < token.Length; index++)
			{
				if (!char.IsLetterOrDigit(token[index]) && token[index] != '_')
				{

					return false;
				}
			}

			return true;
		}

		private static bool IsNumericPlaceholder(string token)
		{
			if (token.Length == 0)
			{

				return false;
			}

			for (int index = 0; index < token.Length; index++)
			{
				if (!char.IsDigit(token[index]))
				{

					return false;
				}
			}

			return true;
		}

		private static bool SamePlaceholders(SortedDictionary<string, int> left, SortedDictionary<string, int> right)
		{
			if (left.Count != right.Count)
			{

				return false;
			}

			foreach (KeyValuePair<string, int> pair in left)
			{
				if (!right.TryGetValue(pair.Key, out int count) || count != pair.Value)
				{

					return false;
				}
			}

			return true;
		}

		private static bool TryGetContentId(string key, string prefix, string suffix, out string id)
		{
			id = string.Empty;

			if (key == null || !key.StartsWith(prefix, StringComparison.Ordinal) || !key.EndsWith(suffix, StringComparison.Ordinal))
			{

				return false;
			}

			int idLength = key.Length - prefix.Length - suffix.Length;

			if (idLength <= 0)
			{

				return false;
			}

			id = key.Substring(prefix.Length, idLength);

			return true;
		}

		private static void ValidateCsvTable(CsvTable table, string source, List<GameDataLocalizationIssue> issues)
		{
			if (table == null)
			{
				AddIssue(issues, "LOC002", source, 0, string.Empty, "CSV table could not be loaded.");

				return;
			}

			foreach (CsvIssue issue in table.Issues)
			{
				AddIssue(issues, "LOC002", source, issue.Line, string.Empty, issue.Message);
			}
		}

		private static void ValidateColumns(
			CsvTable table,
			string source,
			string identityColumn,
			string localePrefix,
			List<GameDataLocalizationIssue> issues)
		{
			if (table == null)
			{

				return;
			}

			if (!table.HasColumn(identityColumn))
			{
				AddIssue(issues, "LOC003", source, 1, string.Empty, "Required column '" + identityColumn + "' is missing.");
			}

			foreach (LocalizationLocale locale in Locales)
			{
				string column = localePrefix + locale.CsvCode;

				if (!table.HasColumn(column))
				{
					AddIssue(issues, "LOC003", source, 1, string.Empty, "Required locale column '" + column + "' is missing.");
				}
			}
		}

		private static Dictionary<string, string> ReadSourceTexts(string directory, List<GameDataLocalizationIssue> issues)
		{
			Dictionary<string, string> texts = new Dictionary<string, string>(StringComparer.Ordinal);

			foreach (string catalogName in new[] { UiStringsCatalog, ActionsCatalog, ItemsCatalog, FoodCatalog, RecipesCatalog })
			{
				string path = Path.Combine(directory, TextsDirectory, catalogName + GameDataSet.CsvExtension);

				if (!File.Exists(path))
				{
					AddIssue(issues, "LOC001", catalogName + ".csv", 0, string.Empty, "Required source file was not found at " + path + ".");
					texts.Add(catalogName, string.Empty);
					continue;
				}

				try
				{
					texts.Add(catalogName, File.ReadAllText(path));
				}
				catch (IOException exception)
				{
					AddIssue(issues, "LOC001", catalogName + ".csv", 0, string.Empty, exception.Message);
					texts.Add(catalogName, string.Empty);
				}
				catch (UnauthorizedAccessException exception)
				{
					AddIssue(issues, "LOC001", catalogName + ".csv", 0, string.Empty, exception.Message);
					texts.Add(catalogName, string.Empty);
				}
			}

			return texts;
		}

		private static List<string> GetProjectRuntimeKeys(List<GameDataLocalizationIssue> issues)
		{
			SortedSet<string> keys = new SortedSet<string>(StringComparer.Ordinal);

			foreach (string key in StaticRuntimeKeys)
			{
				keys.Add(key);
			}

			Scene scene = SceneManager.GetSceneByPath(InteractionScenePath);
			bool openedScene = false;

			if (!scene.IsValid() || !scene.isLoaded)
			{
				if (AssetDatabase.LoadAssetAtPath<SceneAsset>(InteractionScenePath) == null)
				{
					AddIssue(issues, "LOC020", InteractionScenePath, 0, string.Empty, "Interaction prototype scene is missing.");

					return new List<string>(keys);
				}

				try
				{
					scene = EditorSceneManager.OpenScene(InteractionScenePath, OpenSceneMode.Additive);
					openedScene = true;
				}
				catch (Exception exception)
				{
					AddIssue(issues, "LOC020", InteractionScenePath, 0, string.Empty, exception.Message);

					return new List<string>(keys);
				}
			}

			try
			{
				if (scene.IsValid() && scene.isLoaded)
				{
					foreach (GameObject root in scene.GetRootGameObjects())
					{
						foreach (InteractionPoint point in root.GetComponentsInChildren<InteractionPoint>(true))
						{
							keys.Add(point.LabelKey);

							ActionDefinitionAsset[] actions = point.Actions;

							if (actions == null)
							{
								continue;
							}

							foreach (ActionDefinitionAsset action in actions)
							{
								if (action != null)
								{
									keys.Add(action.LabelKey);
								}
							}
						}
					}
				}
			}
			finally
			{
				if (openedScene)
				{
					EditorSceneManager.CloseScene(scene, true);
				}
			}

			AddHomeCatalogueKeys(keys);
			AddKitchenKeys(keys, issues);
			AddPersonActionKeys(keys);

			return new List<string>(keys);
		}

		private static void AddPersonActionKeys(SortedSet<string> keys)
		{
			foreach (string actionId in RuntimeActionIds)
			{
				keys.Add(ContentTextKeys.Name("action", actionId));
			}
		}

		private static void AddKitchenKeys(SortedSet<string> keys, List<GameDataLocalizationIssue> issues)
		{
			GameDataDefinitionsAsset definitions = AssetDatabase.LoadAssetAtPath<GameDataDefinitionsAsset>(GameDataDefinitionImporter.AssetPath);

			if (definitions == null)
			{
				AddIssue(issues, "LOC020", GameDataDefinitionImporter.AssetPath, 0, string.Empty, "Game data definitions are missing.");

				return;
			}

			GameDataCatalog catalog = GameDataDefinitionLoader.Load(definitions);

			foreach (FoodDefinition food in catalog.AllFood)
			{
				keys.Add(ContentTextKeys.Name("food", food.Id));
			}

			foreach (RecipeDefinition recipe in catalog.AllRecipes)
			{
				if (recipe.Status == ContentStatus.Implemented)
				{
					keys.Add(ContentTextKeys.Name("recipe", recipe.Id));
				}
			}
		}

		private static void AddHomeCatalogueKeys(SortedSet<string> keys)
		{
			HomeGoodsAsset catalogue = AssetDatabase.LoadAssetAtPath<HomeGoodsAsset>(HomeCatalogueBuilder.AssetPath);

			if (catalogue == null)
			{

				return;
			}

			keys.Add(ContentTextKeys.Name("item", PoolLane.DefinitionId));
			keys.Add(catalogue.Swim.LabelKey);

			foreach (HomeGoodsAsset.Entry entry in catalogue.Entries)
			{
				keys.Add(entry.NameKey);
				keys.Add(entry.DescriptionKey);
			}
		}

		private static void ValidateExistingCollection(GameDataLocalizationImportPlan plan, List<GameDataLocalizationIssue> issues)
		{
			StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(TableName);
			GameDataLocalizationImportState state = AssetDatabase.LoadAssetAtPath<GameDataLocalizationImportState>(StateAssetPath);

			if (collection == null && state == null)
			{

				return;
			}

			if (collection == null || state == null)
			{
				AddIssue(issues, "LOC021", StateAssetPath, 0, string.Empty, "Generated table and its import-state marker must either both exist or both be absent.");

				return;
			}

			string collectionPath = AssetDatabase.GetAssetPath(collection);

			if (!collectionPath.StartsWith(TableDirectory + "/", StringComparison.OrdinalIgnoreCase))
			{
				AddIssue(issues, "LOC022", collectionPath, 0, string.Empty, "A table named '" + TableName + "' exists outside the generated localization directory.");

				return;
			}

			string currentFingerprint = ComputeCollectionFingerprint(collection);

			if (!IsGeneratedTableUnmodified(state.GeneratedFingerprint, currentFingerprint)
				&& !CollectionMatchesSourceEntries(collection, plan, currentFingerprint))
			{
				AddIssue(issues, "LOC023", collectionPath, 0, string.Empty, "Generated String Table differs from its last imported fingerprint; manual edits block overwrite.");
			}
		}

		private static bool CollectionMatchesSourceEntries(
			StringTableCollection collection,
			GameDataLocalizationImportPlan plan,
			string currentFingerprint)
		{
			HashSet<string> currentKeys = new HashSet<string>(StringComparer.Ordinal);

			foreach (SharedTableData.SharedTableEntry entry in collection.SharedData.Entries)
			{
				currentKeys.Add(entry.Key);
			}

			List<GameDataLocalizationEntry> matchingEntries = new List<GameDataLocalizationEntry>(currentKeys.Count);

			foreach (GameDataLocalizationEntry entry in plan.Entries)
			{
				if (currentKeys.Contains(entry.Key))
				{
					matchingEntries.Add(entry);
				}
			}

			return matchingEntries.Count == currentKeys.Count &&
				string.Equals(
					GameDataLocalizationFingerprint.Compute(matchingEntries),
					currentFingerprint,
					StringComparison.Ordinal
				);
		}

		private static string ComputeCollectionFingerprint(StringTableCollection collection)
		{
			if (collection.SharedData == null)
			{
				throw new InvalidOperationException("Generated String Table has no shared key data.");
			}

			Dictionary<string, List<GameDataLocalizationValue>> valuesByKey = new Dictionary<string, List<GameDataLocalizationValue>>(StringComparer.Ordinal);

			foreach (SharedTableData.SharedTableEntry sharedEntry in collection.SharedData.Entries)
			{
				if (!valuesByKey.ContainsKey(sharedEntry.Key))
				{
					valuesByKey.Add(sharedEntry.Key, new List<GameDataLocalizationValue>());
				}
			}

			foreach (StringTable table in collection.StringTables)
			{
				foreach (StringTableEntry entry in table.Values)
				{
					if (!valuesByKey.TryGetValue(entry.Key, out List<GameDataLocalizationValue> values))
					{
						values = new List<GameDataLocalizationValue>();
						valuesByKey.Add(entry.Key, values);
					}

					values.Add(new GameDataLocalizationValue(table.LocaleIdentifier.Code, entry.Value, entry.IsSmart));
				}
			}

			List<GameDataLocalizationEntry> entries = new List<GameDataLocalizationEntry>(valuesByKey.Count);

			foreach (KeyValuePair<string, List<GameDataLocalizationValue>> pair in valuesByKey)
			{
				entries.Add(new GameDataLocalizationEntry(pair.Key, pair.Value.AsReadOnly()));
			}

			return GameDataLocalizationFingerprint.Compute(entries);
		}

		private static List<Locale> EnsureLocales()
		{
			List<Locale> locales = new List<Locale>(Locales.Length);
			EnsureAssetFolder(LocaleDirectory);

			foreach (LocalizationLocale localeInfo in Locales)
			{
				Locale locale = FindConfiguredLocale(localeInfo.UnityCode);

				if (locale == null)
				{
					string localePath = LocaleDirectory + "/" + localeInfo.UnityCode + ".asset";
					locale = AssetDatabase.LoadAssetAtPath<Locale>(localePath);

					if (locale != null && !SameLocaleCode(locale.Identifier.Code, localeInfo.UnityCode))
					{
						throw new InvalidOperationException("Locale asset at " + localePath + " has an unexpected identifier.");
					}

					if (locale == null)
					{
						locale = Locale.CreateLocale(new LocaleIdentifier(localeInfo.UnityCode));
						AssetDatabase.CreateAsset(locale, localePath);
					}

					LocalizationEditorSettings.AddLocale(locale);
				}

				locales.Add(locale);
			}

			return locales;
		}

		private static Locale FindConfiguredLocale(string localeCode)
		{
			Locale match = null;

			foreach (Locale candidate in LocalizationEditorSettings.GetLocales())
			{
				if (!SameLocaleCode(candidate.Identifier.Code, localeCode))
				{
					continue;
				}

				if (match != null)
				{
					throw new InvalidOperationException("Multiple configured locales use the identifier " + localeCode + ".");
				}

				match = candidate;
			}

			return match;
		}

		private static bool SameLocaleCode(string left, string right)
		{
			string normalizedLeft = (left ?? string.Empty).Replace('_', '-');
			string normalizedRight = (right ?? string.Empty).Replace('_', '-');

			return string.Equals(normalizedLeft, normalizedRight, StringComparison.OrdinalIgnoreCase);
		}

		private static GameDataLocalizationValue GetValue(GameDataLocalizationEntry entry, string localeCode)
		{
			foreach (GameDataLocalizationValue value in entry.Values)
			{
				if (string.Equals(value.LocaleCode, localeCode, StringComparison.OrdinalIgnoreCase))
				{

					return value;
				}
			}

			throw new InvalidOperationException("Import plan has no value for locale " + localeCode + " and key " + entry.Key + ".");
		}

		private static void EnsureAssetFolder(string assetPath)
		{
			string[] segments = assetPath.Split('/');
			string currentPath = segments[0];

			for (int index = 1; index < segments.Length; index++)
			{
				string nextPath = currentPath + "/" + segments[index];

				if (!AssetDatabase.IsValidFolder(nextPath))
				{
					AssetDatabase.CreateFolder(currentPath, segments[index]);
				}

				currentPath = nextPath;
			}
		}

		private static string ComputeSourceFingerprint(IReadOnlyDictionary<string, string> sourceTexts)
		{
			StringBuilder canonical = new StringBuilder();

			foreach (string catalogName in new[] { UiStringsCatalog, ActionsCatalog, ItemsCatalog, FoodCatalog, RecipesCatalog })
			{
				sourceTexts.TryGetValue(catalogName, out string text);
				Append(canonical, catalogName);
				Append(canonical, text);
			}

			using (SHA256 sha256 = SHA256.Create())
			{
				byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(canonical.ToString()));

				return BitConverter.ToString(hash).Replace("-", string.Empty);
			}
		}

		private static void Append(StringBuilder builder, string value)
		{
			string safeValue = value ?? string.Empty;
			builder.Append(safeValue.Length.ToString(CultureInfo.InvariantCulture))
				.Append(':')
				.Append(safeValue);
		}

		private static void AddIssue(
			List<GameDataLocalizationIssue> issues,
			string code,
			string source,
			int line,
			string key,
			string message)
		{
			issues.Add(new GameDataLocalizationIssue(code, source, line, key, message));
		}

		private readonly struct LocalizationLocale
		{
			public LocalizationLocale(string csvCode, string unityCode)
			{
				CsvCode = csvCode;
				UnityCode = unityCode;
			}

			public string CsvCode { get; }

			public string UnityCode { get; }
		}
	}
}