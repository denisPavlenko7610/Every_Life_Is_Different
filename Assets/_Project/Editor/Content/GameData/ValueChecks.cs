using System.Globalization;

namespace LifeSim.Editor.Content
{
	internal static class ValueChecks
	{
		private const string ZeroDurationCatalog = "Actions";
		private const string DerivedDurationSuffixDefined = "_defined";
		private const string DerivedDurationSuffixCommand = "_command";

		public static void Run(GameDataSet set, ValidationReport report)
		{
			foreach (NumberRule rule in GameDataSchema.Numbers)
			{
				CheckNumber(set.Get(rule.Catalog), rule, report);
			}

			foreach (PairRule rule in GameDataSchema.Pairs)
			{
				CheckPair(set.Get(rule.Catalog), rule, report);
			}

			CheckZeroDurations(set.Get(ZeroDurationCatalog), report);
		}

		public static bool TryParse(string text, out double value)
		{
			return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
		}

		private static void CheckNumber(CsvTable table, NumberRule rule, ValidationReport report)
		{
			if (table == null || !table.HasColumn(rule.Column))
			{
				return;
			}

			foreach (CsvRow row in table.Rows)
			{
				string text = row.Get(rule.Column);

				if (text.Length == 0)
				{
					continue;
				}

				if (!TryParse(text, out double value))
				{
					report.Add(ValidationSeverity.Error, "GD010", table.Name, row.Line, rule.Column, "'" + text + "' is not a number", "Use digits with '.' as the decimal separator");

					continue;
				}

				if (rule.Integer && value != System.Math.Floor(value))
				{
					report.Add(ValidationSeverity.Error, "GD011", table.Name, row.Line, rule.Column, "'" + text + "' must be a whole number", "Round the value");
				}
				else if (value < rule.Min || value > rule.Max)
				{
					report.Add(ValidationSeverity.Error, "GD011", table.Name, row.Line, rule.Column, "'" + text + "' is outside " + Describe(rule), "Change the value or the range in the schema");
				}
			}
		}

		private static void CheckPair(CsvTable table, PairRule rule, ValidationReport report)
		{
			if (table == null || !table.HasColumn(rule.LowColumn) || !table.HasColumn(rule.HighColumn))
			{
				return;
			}

			foreach (CsvRow row in table.Rows)
			{
				if (TryParse(row.Get(rule.LowColumn), out double low) && TryParse(row.Get(rule.HighColumn), out double high) && low > high)
				{
					report.Add(ValidationSeverity.Error, "GD012", table.Name, row.Line, rule.LowColumn + "/" + rule.HighColumn, rule.LowColumn + " " + low.ToString(CultureInfo.InvariantCulture) + " is greater than " + rule.HighColumn + " " + high.ToString(CultureInfo.InvariantCulture), "Swap or correct the values");
				}
			}
		}

		private static void CheckZeroDurations(CsvTable table, ValidationReport report)
		{
			if (table == null || !table.HasColumn("minutes") || !table.HasColumn("effects"))
			{
				return;
			}

			foreach (CsvRow row in table.Rows)
			{
				if (!TryParse(row.Get("minutes"), out double minutes) || minutes != 0)
				{
					continue;
				}

				if (!HasDerivedDurationMarker(row.Get("effects")))
				{
					report.Add(ValidationSeverity.Warning, "GD013", table.Name, row.Line, "minutes", "Zero duration without a derived-duration marker in effects", "Add a '*_defined' or '*_command' effect or set minutes");
				}
			}
		}

		private static bool HasDerivedDurationMarker(string effects)
		{
			foreach (string token in effects.Split(';'))
			{
				if (token.EndsWith(DerivedDurationSuffixDefined, System.StringComparison.Ordinal) || token.EndsWith(DerivedDurationSuffixCommand, System.StringComparison.Ordinal))
				{
					return true;
				}
			}

			return false;
		}

		private static string Describe(NumberRule rule)
		{
			string min = double.IsNegativeInfinity(rule.Min) ? "-inf" : rule.Min.ToString(CultureInfo.InvariantCulture);
			string max = double.IsPositiveInfinity(rule.Max) ? "inf" : rule.Max.ToString(CultureInfo.InvariantCulture);

			return "[" + min + ".." + max + "]";
		}
	}
}
