using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LifeSim.Editor.Content
{
	internal static class ReferenceChecks
	{
		private const string TraitsCatalog = "Traits";
		private const string ConflictsColumn = "conflicts";
		private const string AdditionalConflictsColumn = "additional_conflicts";

		private static readonly Regex TokenPattern = new Regex("^[a-z0-9][a-z0-9_.\\-]*$");

		public static void Run(GameDataSet set, CatalogIndex index, ValidationReport report)
		{
			foreach (ReferenceRule rule in GameDataSchema.References)
			{
				CsvTable table = set.Get(rule.Catalog);

				if (table == null || !table.HasColumn(rule.Column) || !index.Has(rule.Target))
				{
					continue;
				}

				foreach (CsvRow row in table.Rows)
				{
					CheckCell(table, row, rule, index, report);
				}
			}

			CheckTraitSymmetry(set.Get(TraitsCatalog), report);
		}

		private static void CheckCell(CsvTable table, CsvRow row, ReferenceRule rule, CatalogIndex index, ValidationReport report)
		{
			string cell = row.Get(rule.Column);

			if (cell.Length == 0)
			{
				return;
			}

			string rowEdition = row.Get(GameDataSchema.EditionColumn);

			foreach (string token in cell.Split(GameDataSchema.ListSeparator[0]))
			{
				string id = token;

				if (rule.Quantity)
				{
					if (!TrySplitQuantity(token, out id, out string quantityProblem))
					{
						report.Add(ValidationSeverity.Error, "GD022", table.Name, row.Line, rule.Column, "'" + token + "': " + quantityProblem, "Write references as id:count");

						continue;
					}
				}

				if (!TokenPattern.IsMatch(id))
				{
					report.Add(ValidationSeverity.Error, "GD021", table.Name, row.Line, rule.Column, "'" + token + "' is not a valid list item", "Separate items with ';' and use plain IDs");

					continue;
				}

				if (!index.Contains(rule.Target, id))
				{
					report.Add(ValidationSeverity.Error, "GD020", table.Name, row.Line, rule.Column, "'" + id + "' is not in " + rule.Target + GameDataSet.CsvExtension, "Add the definition or fix the ID");

					continue;
				}

				if (rule.ChecksEditionLeak && rowEdition == GameDataSchema.DemoEdition && index.EditionOf(rule.Target, id) == GameDataSchema.FullEdition)
				{
					report.Add(ValidationSeverity.Warning, "GD024", table.Name, row.Line, rule.Column, "demo row references full-only '" + id + "' in " + rule.Target + GameDataSet.CsvExtension, "Hide or skip the full-only reference in the demo import");
				}
			}
		}

		private static bool TrySplitQuantity(string token, out string id, out string problem)
		{
			int separator = token.IndexOf(GameDataSchema.QuantitySeparator[0]);
			id = token;
			problem = null;

			if (separator < 0)
			{
				problem = "quantity is missing";

				return false;
			}

			id = token.Substring(0, separator);

			if (!int.TryParse(token.Substring(separator + 1), out int quantity) || quantity <= 0)
			{
				problem = "quantity must be a positive whole number";

				return false;
			}

			return true;
		}

		private static void CheckTraitSymmetry(CsvTable table, ValidationReport report)
		{
			if (table == null || !table.HasColumn("id") || (!table.HasColumn(ConflictsColumn) && !table.HasColumn(AdditionalConflictsColumn)))
			{
				return;
			}

			Dictionary<string, HashSet<string>> conflicts = new Dictionary<string, HashSet<string>>();

			foreach (CsvRow row in table.Rows)
			{
				string conflictIds = row.Get(ConflictsColumn);

				if (table.HasColumn(AdditionalConflictsColumn) && row.Get(AdditionalConflictsColumn).Length > 0)
				{
					conflictIds = conflictIds.Length == 0
						? row.Get(AdditionalConflictsColumn)
						: conflictIds + GameDataSchema.ListSeparator + row.Get(AdditionalConflictsColumn);
				}

				conflicts[row.Get("id")] = new HashSet<string>(conflictIds.Split(GameDataSchema.ListSeparator[0]));
			}

			foreach (CsvRow row in table.Rows)
			{
				string id = row.Get("id");

				foreach (string other in conflicts[id])
				{
					if (other.Length == 0)
					{
						continue;
					}

					if (other == id)
					{
						report.Add(ValidationSeverity.Error, "GD023", table.Name, row.Line, ConflictsColumn, "Trait '" + id + "' conflicts with itself", "Remove the self reference");
					}
					else if (conflicts.TryGetValue(other, out HashSet<string> reverse) && !reverse.Contains(id))
					{
						report.Add(ValidationSeverity.Error, "GD023", table.Name, row.Line, ConflictsColumn, "'" + id + "' lists '" + other + "' but '" + other + "' does not list '" + id + "'", "Add the reverse conflict or remove the one-sided reference");
					}
				}
			}
		}
	}
}
