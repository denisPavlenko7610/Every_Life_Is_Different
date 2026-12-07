using System.Collections.Generic;
using System.Text;

namespace LifeSim.Editor.Content
{
	public enum ValidationSeverity
	{
		Error,
		Warning,
		Info
	}

	public sealed class ValidationFinding
	{
		public ValidationFinding(ValidationSeverity severity, string rule, string file, int line, string field, string message, string suggestion)
		{
			Severity = severity;
			Rule = rule;
			File = file;
			Line = line;
			Field = field;
			Message = message;
			Suggestion = suggestion;
		}

		public ValidationSeverity Severity { get; }

		public string Rule { get; }

		public string File { get; }

		public int Line { get; }

		public string Field { get; }

		public string Message { get; }

		public string Suggestion { get; }

		public override string ToString()
		{
			StringBuilder builder = new StringBuilder();
			builder.Append(Severity.ToString().ToUpperInvariant()).Append(' ').Append(Rule).Append(' ').Append(File);

			if (Line > 0)
			{
				builder.Append(':').Append(Line);
			}

			if (!string.IsNullOrEmpty(Field))
			{
				builder.Append(" [").Append(Field).Append(']');
			}

			builder.Append(' ').Append(Message);

			if (!string.IsNullOrEmpty(Suggestion))
			{
				builder.Append(" -> ").Append(Suggestion);
			}

			return builder.ToString();
		}
	}

	public sealed class ValidationReport
	{
		private readonly List<ValidationFinding> _findings = new List<ValidationFinding>();

		public IReadOnlyList<ValidationFinding> Findings => _findings;

		public int ErrorCount => Count(ValidationSeverity.Error);

		public int WarningCount => Count(ValidationSeverity.Warning);

		public int InfoCount => Count(ValidationSeverity.Info);

		public bool HasErrors => ErrorCount > 0;

		public void Add(ValidationSeverity severity, string rule, string file, int line, string field, string message, string suggestion)
		{
			_findings.Add(new ValidationFinding(severity, rule, file, line, field, message, suggestion));
		}

		public int CountOf(string rule)
		{
			int count = 0;

			foreach (ValidationFinding finding in _findings)
			{
				if (finding.Rule == rule)
				{
					count++;
				}
			}

			return count;
		}

		public string ToText(int maxDetailsPerRule)
		{
			StringBuilder builder = new StringBuilder();
			builder.Append("GameData validation: ").Append(ErrorCount).Append(" errors, ").Append(WarningCount).Append(" warnings, ").Append(InfoCount).Append(" info").AppendLine();

			SortedDictionary<string, int> totals = new SortedDictionary<string, int>();
			Dictionary<string, int> printed = new Dictionary<string, int>();

			foreach (ValidationFinding finding in _findings)
			{
				totals.TryGetValue(finding.Rule, out int total);
				totals[finding.Rule] = total + 1;
			}

			foreach (KeyValuePair<string, int> pair in totals)
			{
				builder.Append("  ").Append(pair.Key).Append(": ").Append(pair.Value).AppendLine();
			}

			foreach (ValidationSeverity severity in new[] { ValidationSeverity.Error, ValidationSeverity.Warning, ValidationSeverity.Info })
			{
				foreach (ValidationFinding finding in _findings)
				{
					if (finding.Severity != severity)
					{
						continue;
					}

					printed.TryGetValue(finding.Rule, out int shown);

					if (maxDetailsPerRule > 0 && shown >= maxDetailsPerRule)
					{
						if (shown == maxDetailsPerRule)
						{
							builder.Append("  ... ").Append(finding.Rule).Append(": ").Append(totals[finding.Rule] - maxDetailsPerRule).Append(" more in the full report").AppendLine();
							printed[finding.Rule] = shown + 1;
						}

						continue;
					}

					builder.AppendLine(finding.ToString());
					printed[finding.Rule] = shown + 1;
				}
			}

			return builder.ToString();
		}

		private int Count(ValidationSeverity severity)
		{
			int count = 0;

			foreach (ValidationFinding finding in _findings)
			{
				if (finding.Severity == severity)
				{
					count++;
				}
			}

			return count;
		}
	}
}
