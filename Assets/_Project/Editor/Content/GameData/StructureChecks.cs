using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LifeSim.Editor.Content
{
	internal static class StructureChecks
	{
		private const string NamesCatalog = "Names";

		private static readonly Regex IdPattern = new Regex("^[a-z0-9][a-z0-9_.\\-]*$");
		private static readonly Regex IndexRowPattern = new Regex("\\|\\s*(Texts/)?([A-Za-z]+)\\.csv\\s*\\|\\s*(\\d+)\\s*\\|");

		public static void Run(GameDataSet set, ValidationReport report)
		{
			CheckFilePresence(set, report);

			foreach (string catalog in GameDataSchema.Catalogs)
			{
				CsvTable table = set.Get(catalog);

				if (table == null)
				{
					continue;
				}

				ReportParseIssues(table, report);
				CheckRequiredColumns(catalog, table, report);
				CheckKeys(catalog, table, report);
				CheckEditions(catalog, table, report);
			}

			CheckNameGroups(set.Get(NamesCatalog), report);

			CheckCatalogIndex(set, report);
		}

		private static void CheckFilePresence(GameDataSet set, ValidationReport report)
		{
			foreach (string catalog in GameDataSchema.Catalogs)
			{
				if (set.Get(catalog) == null)
				{
					report.Add(ValidationSeverity.Error, "GD001", catalog + GameDataSet.CsvExtension, 0, null, "Catalog file is missing", "Restore the file in the GameData folder");
				}
			}

			foreach (string catalog in set.CatalogNames)
			{
				if (System.Array.IndexOf(GameDataSchema.Catalogs, catalog) < 0)
				{
					report.Add(ValidationSeverity.Warning, "GD002", catalog + GameDataSet.CsvExtension, 0, null, "File is not in the known catalog list", "Add it to the schema or move it out of the GameData folder");
				}
			}
		}

		private static void ReportParseIssues(CsvTable table, ValidationReport report)
		{
			foreach (CsvIssue issue in table.Issues)
			{
				report.Add(ValidationSeverity.Error, "GD003", table.Name, issue.Line, null, issue.Message, "Fix the CSV structure (UTF-8, comma separator, quoted fields)");
			}
		}

		private static void CheckRequiredColumns(string catalog, CsvTable table, ValidationReport report)
		{
			if (!GameDataSchema.RequiredColumns.TryGetValue(catalog, out string[] required))
			{
				return;
			}

			foreach (string column in required)
			{
				if (!table.HasColumn(column))
				{
					report.Add(ValidationSeverity.Error, "GD004", table.Name, 1, column, "Required column is missing", "Add the column to the header");

					continue;
				}

				if (System.Array.IndexOf(GameDataSchema.EmptyAllowedRequired, column) >= 0)
				{
					continue;
				}

				foreach (CsvRow row in table.Rows)
				{
					if (string.IsNullOrWhiteSpace(row.Get(column)))
					{
						report.Add(ValidationSeverity.Error, "GD005", table.Name, row.Line, column, "Required value is empty", "Fill the field");
					}
				}
			}
		}

		private static void CheckKeys(string catalog, CsvTable table, ValidationReport report)
		{
			string[] keyColumns = GameDataSchema.KeyColumnsOf(catalog);

			foreach (string column in keyColumns)
			{
				if (!table.HasColumn(column))
				{
					return;
				}
			}

			Dictionary<string, int> firstLines = new Dictionary<string, int>();

			foreach (CsvRow row in table.Rows)
			{
				string key = BuildKey(row, keyColumns);

				if (key == null)
				{
					continue;
				}

				if (firstLines.TryGetValue(key, out int firstLine))
				{
					report.Add(ValidationSeverity.Error, "GD006", table.Name, row.Line, string.Join("+", keyColumns), "Duplicate key '" + key + "' (first at line " + firstLine + ")", "Give the row a unique stable ID");

					continue;
				}

				firstLines.Add(key, row.Line);

				if (keyColumns.Length == 1 && !IdPattern.IsMatch(key))
				{
					report.Add(ValidationSeverity.Error, "GD007", table.Name, row.Line, keyColumns[0], "ID '" + key + "' does not match [a-z0-9][a-z0-9_.-]*", "Use lowercase letters, digits, '_', '.' or '-'");
				}
			}
		}

		private static string BuildKey(CsvRow row, string[] keyColumns)
		{
			string[] parts = new string[keyColumns.Length];

			for (int index = 0; index < keyColumns.Length; index++)
			{
				parts[index] = row.Get(keyColumns[index]);

				if (string.IsNullOrWhiteSpace(parts[index]))
				{
					return null;
				}
			}

			return string.Join("|", parts);
		}

		private static void CheckEditions(string catalog, CsvTable table, ValidationReport report)
		{
			if (!GameDataSchema.HasEdition(catalog) || !table.HasColumn(GameDataSchema.EditionColumn))
			{
				return;
			}

			foreach (CsvRow row in table.Rows)
			{
				string edition = row.Get(GameDataSchema.EditionColumn);

				if (edition.Length > 0 && edition != GameDataSchema.DemoEdition && edition != GameDataSchema.FullEdition)
				{
					report.Add(ValidationSeverity.Error, "GD008", table.Name, row.Line, GameDataSchema.EditionColumn, "Edition '" + edition + "' is not 'demo' or 'full'", "Use 'demo' (both editions) or 'full'");
				}
			}
		}

		private static void CheckNameGroups(CsvTable table, ValidationReport report)
		{
			if (table == null || !table.HasColumn("group") || !table.HasColumn("given") || !table.HasColumn("family"))
			{
				return;
			}

			foreach (CsvRow row in table.Rows)
			{
				string group = row.Get("group");

				if (group != "given" && group != "family")
				{
					report.Add(ValidationSeverity.Error, "GD014", table.Name, row.Line, "group", "Group '" + group + "' is not 'given' or 'family'", "Use 'given' or 'family'");
				}
				else if (string.IsNullOrWhiteSpace(row.Get(group)))
				{
					report.Add(ValidationSeverity.Error, "GD005", table.Name, row.Line, group, "Required value is empty for a '" + group + "' row", "Fill the field");
				}
			}
		}

		private static void CheckCatalogIndex(GameDataSet set, ValidationReport report)
		{
			if (set.CatalogIndexText == null)
			{
				return;
			}

			foreach (Match match in IndexRowPattern.Matches(set.CatalogIndexText))
			{
				bool isText = match.Groups[1].Success;
				CsvTable table = isText ? set.GetTexts(match.Groups[2].Value) : set.Get(match.Groups[2].Value);

				if (table == null)
				{
					continue;
				}

				int listed = int.Parse(match.Groups[3].Value);

				if (listed != table.Rows.Count)
				{
					report.Add(ValidationSeverity.Info, "GD009", GameDataSet.CatalogIndexFileName, 0, table.Name, "Index lists " + listed + " rows, file has " + table.Rows.Count, "Update " + GameDataSet.CatalogIndexFileName);
				}
			}
		}
	}
}
