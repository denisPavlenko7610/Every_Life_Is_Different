using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LifeSim.Editor.Content
{
	internal static class TextChecks
	{
		private static readonly Regex PlaceholderNamePattern = new Regex("^[A-Za-z_][A-Za-z0-9_]*$");

		public static void Run(GameDataSet set, ValidationReport report)
		{
			foreach (TextSource source in TextSchema.Sources)
			{
				CsvTable data = set.Get(source.Catalog);

				if (data == null)
				{
					continue;
				}

				CsvTable texts = set.GetTexts(source.Catalog);

				if (texts == null)
				{
					report.Add(ValidationSeverity.Error, "GD040", TextSchema.DirectoryName + "/" + source.Catalog + GameDataSet.CsvExtension, 0, null, "Text file for catalog " + source.Catalog + " is missing", "Create the file with the key column and all locale columns");

					continue;
				}

				CheckSource(source, data, texts, report);
			}

			CsvTable uiStrings = set.GetTexts(TextSchema.UiStringsCatalog);

			if (uiStrings != null)
			{
				CheckTexts(uiStrings, report);
			}

			CheckUnknownFiles(set, report);
		}

		public static bool TryExtract(string text, HashSet<string> names, out string problem)
		{
			problem = null;

			for (int index = 0; index < text.Length; index++)
			{
				if (text[index] == '}')
				{
					problem = "stray '}'";

					return false;
				}

				if (text[index] != '{')
				{
					continue;
				}

				int end = text.IndexOf('}', index + 1);

				if (end < 0)
				{
					problem = "unclosed '{'";

					return false;
				}

				string name = text.Substring(index + 1, end - index - 1);

				if (!PlaceholderNamePattern.IsMatch(name))
				{
					problem = "invalid placeholder '{" + name + "}'";

					return false;
				}

				names.Add(name);
				index = end;
			}

			return true;
		}

		private static void CheckUnknownFiles(GameDataSet set, ValidationReport report)
		{
			foreach (string catalog in set.TextCatalogNames)
			{
				bool known = catalog == TextSchema.UiStringsCatalog;

				foreach (TextSource source in TextSchema.Sources)
				{
					known |= source.Catalog == catalog;
				}

				if (!known)
				{
					report.Add(ValidationSeverity.Warning, "GD046", TextSchema.DirectoryName + "/" + catalog + GameDataSet.CsvExtension, 0, null, "Text file is not in the known catalog list", "Add it to the text schema or remove it");
				}
			}
		}

		private static void CheckSource(TextSource source, CsvTable data, CsvTable texts, ValidationReport report)
		{
			Dictionary<string, CsvRow> byKey = CheckTexts(texts, report);
			HashSet<string> expected = new HashSet<string>();

			foreach (CsvRow row in data.Rows)
			{
				HashSet<string> used = new HashSet<string>();

				foreach (string field in source.Fields)
				{
					string key = TextSchema.KeyOf(source, row, field);
					expected.Add(key);

					if (!byKey.TryGetValue(key, out CsvRow textRow))
					{
						report.Add(ValidationSeverity.Error, "GD042", data.Name, row.Line, field, "Text '" + key + "' is missing in " + texts.Name, "Add the key with all " + TextSchema.Locales.Length + " locales");

						continue;
					}

					foreach (string locale in TextSchema.Locales)
					{
						if (string.IsNullOrWhiteSpace(textRow.Get(locale)))
						{
							report.Add(ValidationSeverity.Error, "GD043", texts.Name, textRow.Line, locale, "Translation of '" + key + "' is empty", "Provide the text for locale " + locale);
						}
					}

					TryExtract(textRow.Get(TextSchema.DefaultLocale), used, out _);
				}

				if (TextSchema.HasArguments(source.Catalog) && data.HasColumn(TextSchema.ArgumentsColumn))
				{
					CheckArguments(data, row, TextSchema.ArgumentsColumn, used, report);
				}
			}

			foreach (KeyValuePair<string, CsvRow> pair in byKey)
			{
				if (!expected.Contains(pair.Key))
				{
					report.Add(ValidationSeverity.Warning, "GD044", texts.Name, pair.Value.Line, TextSchema.KeyColumn, "Text '" + pair.Key + "' has no row in " + data.Name, "Remove it or add the row to the catalog");
				}
			}
		}

		private static Dictionary<string, CsvRow> CheckTexts(CsvTable texts, ValidationReport report)
		{
			Dictionary<string, CsvRow> byKey = new Dictionary<string, CsvRow>();

			if (!texts.HasColumn(TextSchema.KeyColumn))
			{
				report.Add(ValidationSeverity.Error, "GD041", texts.Name, 1, TextSchema.KeyColumn, "Key column is missing", "Add the key column to the header");

				return byKey;
			}

			bool localesPresent = true;

			foreach (string locale in TextSchema.Locales)
			{
				if (!texts.HasColumn(locale))
				{
					localesPresent = false;
					report.Add(ValidationSeverity.Error, "GD041", texts.Name, 1, locale, "Locale column is missing", "Add the column to the header");
				}
			}

			foreach (CsvRow row in texts.Rows)
			{
				string key = row.Get(TextSchema.KeyColumn);

				if (key.Length == 0)
				{
					report.Add(ValidationSeverity.Error, "GD041", texts.Name, row.Line, TextSchema.KeyColumn, "Key is empty", "Provide a stable key");

					continue;
				}

				if (!byKey.TryAdd(key, row))
				{
					report.Add(ValidationSeverity.Error, "GD045", texts.Name, row.Line, TextSchema.KeyColumn, "Key '" + key + "' is repeated", "Keys must be unique");

					continue;
				}

				if (localesPresent)
				{
					CheckPlaceholders(texts, row, report);
				}
			}

			return byKey;
		}

		private static void CheckPlaceholders(CsvTable texts, CsvRow row, ValidationReport report)
		{
			HashSet<string> reference = new HashSet<string>();
			bool referenceValid = ExtractOrReport(texts, row, TextSchema.DefaultLocale, reference, report);

			foreach (string locale in TextSchema.Locales)
			{
				if (locale == TextSchema.DefaultLocale)
				{
					continue;
				}

				HashSet<string> names = new HashSet<string>();
				bool valid = ExtractOrReport(texts, row, locale, names, report);

				if (valid && referenceValid && !reference.SetEquals(names))
				{
					report.Add(ValidationSeverity.Error, "GD031", texts.Name, row.Line, locale, "Placeholders differ: " + TextSchema.DefaultLocale + " {" + string.Join(",", reference) + "} and " + locale + " {" + string.Join(",", names) + "}", "Make every locale use the same placeholders");
				}
			}
		}

		private static bool ExtractOrReport(CsvTable table, CsvRow row, string column, HashSet<string> names, ValidationReport report)
		{
			if (TryExtract(row.Get(column), names, out string problem))
			{
				return true;
			}

			report.Add(ValidationSeverity.Error, "GD030", table.Name, row.Line, column, "Malformed placeholder: " + problem, "Use {name} with letters, digits and '_'");

			return false;
		}

		private static void CheckArguments(CsvTable table, CsvRow row, string argumentsColumn, HashSet<string> used, ValidationReport report)
		{
			string cell = row.Get(argumentsColumn);
			HashSet<string> declared = new HashSet<string>();

			if (cell.Length > 0)
			{
				declared.UnionWith(cell.Split(GameDataSchema.ListSeparator[0]));
			}

			foreach (string name in used)
			{
				if (!declared.Contains(name))
				{
					report.Add(ValidationSeverity.Error, "GD032", table.Name, row.Line, argumentsColumn, "Placeholder {" + name + "} is used but not declared", "Add '" + name + "' to " + argumentsColumn);
				}
			}

			foreach (string name in declared)
			{
				if (!used.Contains(name))
				{
					report.Add(ValidationSeverity.Info, "GD033", table.Name, row.Line, argumentsColumn, "Argument '" + name + "' is declared but not used", "Remove it or use it in the text");
				}
			}
		}
	}
}
