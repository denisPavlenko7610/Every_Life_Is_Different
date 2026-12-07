using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LifeSim.Editor.Content
{
	internal static class TextChecks
	{
		private static readonly Regex PlaceholderNamePattern = new Regex("^[A-Za-z_][A-Za-z0-9_]*$");

		public static void Run(GameDataSet set, ValidationReport report)
		{
			CheckTable(set.Get("UIStrings"), new[] { new[] { "en", "ru" } }, null, report);
			CheckTable(set.Get("DialogueTemplates"), new[] { new[] { "en", "ru" } }, "arguments", report);
			CheckTable(set.Get("NewsTemplates"), new[] { new[] { "title_en", "title_ru" }, new[] { "body_en", "body_ru" } }, "arguments", report);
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

		private static void CheckTable(CsvTable table, string[][] languagePairs, string argumentsColumn, ValidationReport report)
		{
			if (table == null)
			{
				return;
			}

			foreach (CsvRow row in table.Rows)
			{
				HashSet<string> used = new HashSet<string>();

				foreach (string[] pair in languagePairs)
				{
					HashSet<string> english = new HashSet<string>();
					HashSet<string> russian = new HashSet<string>();
					bool englishValid = ExtractOrReport(table, row, pair[0], english, report);
					bool russianValid = ExtractOrReport(table, row, pair[1], russian, report);

					if (englishValid && russianValid && !english.SetEquals(russian))
					{
						report.Add(ValidationSeverity.Error, "GD031", table.Name, row.Line, pair[1], "Placeholders differ: " + pair[0] + " {" + string.Join(",", english) + "} and " + pair[1] + " {" + string.Join(",", russian) + "}", "Make both languages use the same placeholders");
					}

					used.UnionWith(english);
					used.UnionWith(russian);
				}

				if (argumentsColumn != null && table.HasColumn(argumentsColumn))
				{
					CheckArguments(table, row, argumentsColumn, used, report);
				}
			}
		}

		private static bool ExtractOrReport(CsvTable table, CsvRow row, string column, HashSet<string> names, ValidationReport report)
		{
			if (!table.HasColumn(column))
			{
				return false;
			}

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
