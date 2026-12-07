using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LifeSim.Editor.Content
{
	internal static class AssetBindingChecks
	{
		private const string BindingsCatalog = "AssetBindings";
		private const string KeyColumn = "logical_id";

		private static readonly string[] BoundCatalogs = { "Items", "Food", "Clothing" };
		private static readonly string[] RequiredBoundCatalogs = { "Items", "Food" };
		private static readonly Regex GuidPattern = new Regex("^[0-9a-f]{32}$");

		public static void Run(GameDataSet set, CatalogIndex index, GameDataValidationOptions options, ValidationReport report)
		{
			CsvTable bindings = set.Get(BindingsCatalog);

			if (bindings == null || !bindings.HasColumn(KeyColumn))
			{
				return;
			}

			HashSet<string> bound = new HashSet<string>();

			foreach (CsvRow row in bindings.Rows)
			{
				string owner = CheckRow(bindings, row, index, options, report);

				if (owner != null)
				{
					bound.Add(BindingKey(owner, row.Get(KeyColumn)));
				}
			}

			foreach (string catalog in RequiredBoundCatalogs)
			{
				ReportUnbound(set.Get(catalog), catalog, bound, report);
			}
		}

		private static void ReportUnbound(CsvTable table, string catalog, HashSet<string> bound, ValidationReport report)
		{
			if (table == null || !table.HasColumn("id"))
			{
				return;
			}

			foreach (CsvRow row in table.Rows)
			{
				string id = row.Get("id");

				if (id.Length > 0 && !bound.Contains(BindingKey(catalog, id)))
				{
					report.Add(ValidationSeverity.Error, "GD040", table.Name, row.Line, "id", "'" + id + "' has no row in " + BindingsCatalog + GameDataSet.CsvExtension, "Add one binding row with status UNVERIFIED");
				}
			}
		}

		private static string CheckRow(CsvTable table, CsvRow row, CatalogIndex index, GameDataValidationOptions options, ValidationReport report)
		{
			string id = row.Get(KeyColumn);
			string owner = FindOwner(index, id, row.Get("definition_catalog"));

			if (id.Length > 0 && owner == null)
			{
				report.Add(ValidationSeverity.Error, "GD041", table.Name, row.Line, KeyColumn, "'" + id + "' is neither an item, food nor clothing", "Remove the row or add the definition");
			}
			else if (owner != null)
			{
				CheckOwner(table, row, index, id, owner, report);
			}

			CheckStatus(table, row, options, report);

			return owner;
		}

		private static string FindOwner(CatalogIndex index, string id, string declared)
		{
			foreach (string catalog in BoundCatalogs)
			{
				if (declared == catalog + GameDataSet.CsvExtension && index.Contains(catalog, id))
				{
					return catalog;
				}
			}

			foreach (string catalog in BoundCatalogs)
			{
				if (index.Contains(catalog, id))
				{
					return catalog;
				}
			}

			return null;
		}

		private static string BindingKey(string catalog, string id)
		{
			return catalog + "|" + id;
		}

		private static void CheckOwner(CsvTable table, CsvRow row, CatalogIndex index, string id, string owner, ValidationReport report)
		{
			string declared = row.Get("definition_catalog");

			if (declared.Length > 0 && declared != owner + GameDataSet.CsvExtension)
			{
				report.Add(ValidationSeverity.Error, "GD042", table.Name, row.Line, "definition_catalog", "'" + id + "' is declared in " + declared + " but defined in " + owner + GameDataSet.CsvExtension, "Fix definition_catalog");
			}

			string edition = row.Get(GameDataSchema.EditionColumn);
			string definitionEdition = index.EditionOf(owner, id);

			if (edition.Length > 0 && definitionEdition.Length > 0 && edition != definitionEdition)
			{
				report.Add(ValidationSeverity.Warning, "GD048", table.Name, row.Line, GameDataSchema.EditionColumn, "Binding edition '" + edition + "' differs from the definition edition '" + definitionEdition + "'", "Align the editions");
			}
		}

		private static void CheckStatus(CsvTable table, CsvRow row, GameDataValidationOptions options, ValidationReport report)
		{
			string status = row.Get("status");
			string guid = row.Get("prefab_guid");

			if (status != GameDataSchema.VerifiedStatus && status != GameDataSchema.UnverifiedStatus)
			{
				report.Add(ValidationSeverity.Warning, "GD043", table.Name, row.Line, "status", "Unknown status '" + status + "'", "Use UNVERIFIED or VERIFIED");
			}

			if (guid.Length > 0 && !GuidPattern.IsMatch(guid))
			{
				report.Add(ValidationSeverity.Error, "GD045", table.Name, row.Line, "prefab_guid", "'" + guid + "' is not a 32-character lowercase hex GUID", "Copy the GUID from the asset .meta file");
			}
			else if (status == GameDataSchema.VerifiedStatus)
			{
				CheckVerified(table, row, guid, options, report);
			}
			else if (guid.Length > 0)
			{
				report.Add(ValidationSeverity.Warning, "GD047", table.Name, row.Line, "prefab_guid", "GUID is set but status is '" + status + "'", "Do not treat the prefab as confirmed until the status is VERIFIED");
			}
		}

		private static void CheckVerified(CsvTable table, CsvRow row, string guid, GameDataValidationOptions options, ValidationReport report)
		{
			if (guid.Length == 0 || row.Get("license_record").Length == 0)
			{
				report.Add(ValidationSeverity.Error, "GD044", table.Name, row.Line, "status", "VERIFIED needs both prefab_guid and license_record", "Fill them or set UNVERIFIED");

				return;
			}

			if (options.GuidExists != null && !options.GuidExists(guid))
			{
				report.Add(ValidationSeverity.Error, "GD046", table.Name, row.Line, "prefab_guid", "GUID " + guid + " is not an asset in this project", "Fix the GUID or import the asset");
			}
		}
	}
}
