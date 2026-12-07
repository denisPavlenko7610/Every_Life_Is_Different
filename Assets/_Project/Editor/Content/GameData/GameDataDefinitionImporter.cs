using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LifeSim.Infrastructure.Content;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.Content
{
	public sealed class GameDataDefinitionImportPlan
	{
		private readonly IReadOnlyList<GameDataDefinitionRow> _rows;

		internal GameDataDefinitionImportPlan(
			GameDataDefinitionsAsset existingAsset,
			IReadOnlyList<GameDataDefinitionRow> rows,
			ValidationReport validation,
			int added,
			int updated,
			int unchanged,
			int retained)
		{
			ExistingAsset = existingAsset;
			_rows = rows;
			Validation = validation;
			Added = added;
			Updated = updated;
			Unchanged = unchanged;
			Retained = retained;
		}

		public GameDataDefinitionsAsset ExistingAsset { get; }

		public IReadOnlyList<GameDataDefinitionRow> Rows => _rows;

		public ValidationReport Validation { get; }

		public int Added { get; }

		public int Updated { get; }

		public int Unchanged { get; }

		public int Retained { get; }

		public bool CanApply => !Validation.HasErrors;

		public string ToText()
		{
			StringBuilder builder = new StringBuilder();
			builder.Append("GameData definitions import: ")
				.Append(Added).Append(" added, ")
				.Append(Updated).Append(" updated, ")
				.Append(Unchanged).Append(" unchanged, ")
				.Append(Retained).Append(" retained; automatic deletion is disabled.")
				.AppendLine();
			builder.Append("Validation: ")
				.Append(Validation.ErrorCount).Append(" errors, ")
				.Append(Validation.WarningCount).Append(" warnings, ")
				.Append(Validation.InfoCount).Append(" info.")
				.AppendLine();

			if (Validation.Findings.Count > 0)
			{
				builder.AppendLine(Validation.ToText(0));
			}

			return builder.ToString();
		}
	}

	public sealed class GameDataDefinitionUpsertPlan
	{
		internal GameDataDefinitionUpsertPlan(IReadOnlyList<GameDataDefinitionRow> rows, int added, int updated, int unchanged, int retained)
		{
			Rows = rows;
			Added = added;
			Updated = updated;
			Unchanged = unchanged;
			Retained = retained;
		}

		public IReadOnlyList<GameDataDefinitionRow> Rows { get; }

		public int Added { get; }

		public int Updated { get; }

		public int Unchanged { get; }

		public int Retained { get; }
	}

	public static class GameDataDefinitionImporter
	{
		public const string DefaultDirectory = "Docs/Docs/GameData";
		public const string AssetPath = "Assets/_Project/Content/Definitions/GameDataDefinitions.asset";
		public const string DryRunMenuPath = "LifeSim/Content/Import Definitions (Dry Run)";
		public const string ImportMenuPath = "LifeSim/Content/Import Definitions...";

		private static readonly string[] ImportedCatalogs = { "Items", "Food", "Recipes", "Actions", "Parameters" };

		[MenuItem(DryRunMenuPath)]
		private static void DryRunFromMenu()
		{
			GameDataDefinitionImportPlan plan = CreateProjectPlan();
			Debug.Log(plan.ToText());
		}

		[MenuItem(ImportMenuPath)]
		private static void ImportFromMenu()
		{
			GameDataDefinitionImportPlan plan = CreateProjectPlan();

			if (!plan.CanApply)
			{
				EditorUtility.DisplayDialog("GameData import blocked", plan.ToText(), "OK");

				return;
			}

			bool confirmed = EditorUtility.DisplayDialog(
				"Import GameData definitions",
				plan.ToText() + "\nThe existing catalog asset will be updated in place. Definitions missing from CSV will be retained.",
				"Import",
				"Cancel");

			if (!confirmed)
			{
				return;
			}

			Apply(plan);
		}

		public static GameDataDefinitionImportPlan CreateProjectPlan()
		{
			string projectRoot = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
			string directory = Path.GetFullPath(Path.Combine(projectRoot, DefaultDirectory));

			if (!Directory.Exists(directory))
			{
				throw new DirectoryNotFoundException("GameData directory does not exist: " + directory);
			}

			GameDataSet set = GameDataSet.LoadFromDirectory(directory);
			GameDataDefinitionsAsset existingAsset = AssetDatabase.LoadAssetAtPath<GameDataDefinitionsAsset>(AssetPath);

			return CreatePlan(set, existingAsset);
		}

		public static GameDataDefinitionImportPlan CreatePlan(GameDataSet set, GameDataDefinitionsAsset existingAsset)
		{
			if (set == null)
			{
				throw new ArgumentNullException(nameof(set));
			}

			GameDataValidationOptions options = new GameDataValidationOptions();
			options.GuidExists = guid => !string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid));
			ValidationReport validation = GameDataValidator.Validate(set, options);

			if (existingAsset != null && existingAsset.Rows.Count > 0 && !existingAsset.IsUntouchedImportedAsset)
			{
				validation.Add(
					ValidationSeverity.Error,
					"IMP001",
					AssetPath,
					0,
					"generatedFingerprint",
					"Catalog asset differs from the last importer-generated content.",
					"Review or restore manual changes before importing");
			}

			List<GameDataDefinitionRow> incomingRows = MapRows(set, validation);
			GameDataDefinitionUpsertPlan upsert;

			try
			{
				upsert = BuildUpsertPlan(existingAsset == null ? new List<GameDataDefinitionRow>() : existingAsset.Rows, incomingRows);
			}
			catch (ArgumentException exception)
			{
				validation.Add(ValidationSeverity.Error, "IMP002", AssetPath, 0, "id", exception.Message, "Repair duplicate definitions in the asset");
				upsert = new GameDataDefinitionUpsertPlan(new List<GameDataDefinitionRow>().AsReadOnly(), 0, 0, 0, 0);
			}

			ValidateRuntimeCompatibility(set, upsert.Rows, validation);

			return new GameDataDefinitionImportPlan(
				existingAsset,
				upsert.Rows,
				validation,
				upsert.Added,
				upsert.Updated,
				upsert.Unchanged,
				upsert.Retained);
		}

		public static GameDataDefinitionUpsertPlan BuildUpsertPlan(
			IReadOnlyList<GameDataDefinitionRow> existingRows,
			IReadOnlyList<GameDataDefinitionRow> incomingRows)
		{
			if (existingRows == null)
			{
				throw new ArgumentNullException(nameof(existingRows));
			}

			if (incomingRows == null)
			{
				throw new ArgumentNullException(nameof(incomingRows));
			}

			Dictionary<string, GameDataDefinitionRow> merged = new Dictionary<string, GameDataDefinitionRow>(StringComparer.Ordinal);

			foreach (GameDataDefinitionRow existing in existingRows)
			{
				AddUnique(merged, existing);
			}

			int added = 0;
			int updated = 0;
			int unchanged = 0;
			HashSet<string> incomingIdentities = new HashSet<string>(StringComparer.Ordinal);

			foreach (GameDataDefinitionRow incoming in incomingRows)
			{
				string identity = Identity(incoming);

				if (!incomingIdentities.Add(identity))
				{
					throw new ArgumentException("Duplicate incoming row identity '" + identity + "'.");
				}

				if (merged.TryGetValue(identity, out GameDataDefinitionRow existing))
				{
					if (existing.HasSameContent(incoming))
					{
						unchanged++;
					}
					else
					{
						merged[identity] = incoming;
						updated++;
					}
				}
				else
				{
					merged.Add(identity, incoming);
					added++;
				}
			}

			List<GameDataDefinitionRow> result = new List<GameDataDefinitionRow>(merged.Values);
			result.Sort(CompareRows);
			int retained = result.Count - added - updated - unchanged;

			return new GameDataDefinitionUpsertPlan(result.AsReadOnly(), added, updated, unchanged, retained);
		}

		public static void Apply(GameDataDefinitionImportPlan plan)
		{
			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			if (!plan.CanApply)
			{
				throw new InvalidOperationException("Import cannot be applied while validation errors remain.\n" + plan.ToText());
			}

			GameDataDefinitionsAsset current = AssetDatabase.LoadAssetAtPath<GameDataDefinitionsAsset>(AssetPath);

			if (current != plan.ExistingAsset)
			{
				throw new InvalidOperationException("The catalog asset changed after the import plan was created. Run dry-run again.");
			}

			if (current != null && current.Rows.Count > 0 && !current.IsUntouchedImportedAsset)
			{
				throw new InvalidOperationException("The catalog asset has hand-edited content. Import was not applied.");
			}

			string previousGuid = current == null ? string.Empty : AssetDatabase.AssetPathToGUID(AssetPath);

			if (current == null)
			{
				EnsureAssetFolders();
				current = ScriptableObject.CreateInstance<GameDataDefinitionsAsset>();
				current.ReplaceImportedRows(plan.Rows);
				AssetDatabase.CreateAsset(current, AssetPath);
			}
			else
			{
				Undo.RecordObject(current, "Import GameData definitions");
				current.ReplaceImportedRows(plan.Rows);
				EditorUtility.SetDirty(current);
			}

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();

			string currentGuid = AssetDatabase.AssetPathToGUID(AssetPath);

			if (previousGuid.Length > 0 && previousGuid != currentGuid)
			{
				throw new InvalidOperationException("Catalog asset GUID changed during import.");
			}

			Debug.Log("Imported GameData definitions at " + AssetPath + " (GUID " + currentGuid + ").\n" + plan.ToText());
		}

		private static List<GameDataDefinitionRow> MapRows(GameDataSet set, ValidationReport validation)
		{
			List<GameDataDefinitionRow> rows = new List<GameDataDefinitionRow>();

			foreach (string catalogName in ImportedCatalogs)
			{
				CsvTable table = set.Get(catalogName);

				if (table == null)
				{
					continue;
				}

				GameDataCatalogKind catalog = (GameDataCatalogKind)Enum.Parse(typeof(GameDataCatalogKind), catalogName);

				foreach (CsvRow csvRow in table.Rows)
				{
					string id = catalogName == "Parameters"
						? ParameterIdentity(csvRow.Get("system").Trim(), csvRow.Get("key").Trim())
						: csvRow.Get("id").Trim();
					List<GameDataDefinitionField> fields = new List<GameDataDefinitionField>();

					foreach (string column in table.Header)
					{
						if (column == "id")
						{
							continue;
						}

						fields.Add(new GameDataDefinitionField(column, csvRow.Get(column)));
					}

					try
					{
						rows.Add(new GameDataDefinitionRow(catalog, id, fields));
					}
					catch (ArgumentException exception)
					{
						validation.Add(ValidationSeverity.Error, "IMP003", catalogName + ".csv", csvRow.Line, "id", exception.Message, "Provide one unique stable ID");
					}
				}
			}

			return rows;
		}

		private static void ValidateRuntimeCompatibility(GameDataSet source, IReadOnlyList<GameDataDefinitionRow> rows, ValidationReport validation)
		{
			GameDataDefinitionsAsset validationAsset = ScriptableObject.CreateInstance<GameDataDefinitionsAsset>();

			try
			{
				validationAsset.ReplaceImportedRows(rows);
				GameDataDefinitionLoader.Load(validationAsset);
			}
			catch (FormatException exception)
			{
				AddRuntimeFinding(source, validation, exception.Message);
			}
			catch (ArgumentException exception)
			{
				validation.Add(ValidationSeverity.Error, "IMP005", AssetPath, 0, "references", exception.Message, "Resolve all definition references");
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(validationAsset);
			}
		}

		private static void AddRuntimeFinding(GameDataSet source, ValidationReport validation, string message)
		{
			foreach (string catalogName in ImportedCatalogs)
			{
				string prefix = catalogName + ".csv [";

				if (!message.StartsWith(prefix, StringComparison.Ordinal))
				{
					continue;
				}

				int idStart = prefix.Length;
				int idEnd = message.IndexOf(']', idStart);

				if (idEnd < 0)
				{
					break;
				}

				string id = message.Substring(idStart, idEnd - idStart);
				string field = ReadFieldName(message);
				CsvTable table = source.Get(catalogName);
				int line = FindRowLine(table, catalogName, id);

				validation.Add(
					ValidationSeverity.Error,
					"IMP004",
					catalogName + ".csv",
					line,
					field,
					message.Substring(idEnd + 2),
					"Fix this value before importing");

				return;
			}

			validation.Add(ValidationSeverity.Error, "IMP004", AssetPath, 0, "definition", message, "Fix the definition before importing");
		}

		private static string ReadFieldName(string message)
		{
			const string Marker = "Field '";
			int start = message.IndexOf(Marker, StringComparison.Ordinal);

			if (start < 0)
			{
				return "definition";
			}

			start += Marker.Length;
			int end = message.IndexOf('\'', start);

			return end > start ? message.Substring(start, end - start) : "definition";
		}

		private static int FindRowLine(CsvTable table, string catalogName, string id)
		{
			if (table == null)
			{
				return 0;
			}

			foreach (CsvRow row in table.Rows)
			{
				string rowId = catalogName == "Parameters"
					? ParameterIdentity(row.Get("system").Trim(), row.Get("key").Trim())
					: row.Get("id").Trim();

				if (rowId == id)
				{
					return row.Line;
				}
			}

			return 0;
		}

		private static string ParameterIdentity(string system, string key)
		{
			return system.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + system + key;
		}

		private static void EnsureAssetFolders()
		{
			if (!AssetDatabase.IsValidFolder("Assets/_Project/Content"))
			{
				AssetDatabase.CreateFolder("Assets/_Project", "Content");
			}

			if (!AssetDatabase.IsValidFolder("Assets/_Project/Content/Definitions"))
			{
				AssetDatabase.CreateFolder("Assets/_Project/Content", "Definitions");
			}
		}

		private static void AddUnique(Dictionary<string, GameDataDefinitionRow> rows, GameDataDefinitionRow row)
		{
			if (row == null)
			{
				throw new ArgumentException("Existing catalog contains a null row.");
			}

			string identity = Identity(row);

			if (!rows.ContainsKey(identity))
			{
				rows.Add(identity, row);

				return;
			}

			throw new ArgumentException("Duplicate row identity '" + identity + "'.");
		}

		private static string Identity(GameDataDefinitionRow row)
		{
			return ((int)row.Catalog).ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + row.Id;
		}

		private static int CompareRows(GameDataDefinitionRow left, GameDataDefinitionRow right)
		{
			int catalogComparison = left.Catalog.CompareTo(right.Catalog);

			return catalogComparison != 0 ? catalogComparison : string.CompareOrdinal(left.Id, right.Id);
		}
	}
}
