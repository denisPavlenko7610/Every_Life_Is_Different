using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace LifeSim.Editor.Content.Localization
{
	public readonly struct GameDataLocalizationValue
	{
		public GameDataLocalizationValue(string localeCode, string value, bool isSmart)
		{
			LocaleCode = localeCode;
			Value = value;
			IsSmart = isSmart;
		}

		public string LocaleCode { get; }

		public string Value { get; }

		public bool IsSmart { get; }
	}

	public sealed class GameDataLocalizationEntry
	{
		private readonly IReadOnlyList<GameDataLocalizationValue> _values;

		public GameDataLocalizationEntry(string key, IReadOnlyList<GameDataLocalizationValue> values)
		{
			Key = key;
			_values = values ?? throw new ArgumentNullException(nameof(values));
		}

		public string Key { get; }

		public IReadOnlyList<GameDataLocalizationValue> Values => _values;
	}

	public sealed class GameDataLocalizationIssue
	{
		public GameDataLocalizationIssue(string code, string source, int line, string key, string message)
		{
			Code = code;
			Source = source;
			Line = line;
			Key = key;
			Message = message;
		}

		public string Code { get; }

		public string Source { get; }

		public int Line { get; }

		public string Key { get; }

		public string Message { get; }
	}

	public sealed class GameDataLocalizationImportPlan
	{
		private readonly IReadOnlyList<GameDataLocalizationEntry> _entries;
		private readonly IReadOnlyList<GameDataLocalizationIssue> _issues;

		internal GameDataLocalizationImportPlan(
			IReadOnlyList<GameDataLocalizationEntry> entries,
			IReadOnlyList<GameDataLocalizationIssue> issues,
			string sourceFingerprint)
		{
			_entries = entries ?? throw new ArgumentNullException(nameof(entries));
			_issues = issues ?? throw new ArgumentNullException(nameof(issues));
			SourceFingerprint = sourceFingerprint ?? string.Empty;
			ContentFingerprint = GameDataLocalizationFingerprint.Compute(entries);
		}

		public IReadOnlyList<GameDataLocalizationEntry> Entries => _entries;

		public IReadOnlyList<GameDataLocalizationIssue> Issues => _issues;

		public string SourceFingerprint { get; }

		public string ContentFingerprint { get; }

		public bool CanApply => _issues.Count == 0;

		public string ToText()
		{
			StringBuilder builder = new StringBuilder();
			builder.Append("GameData localization import: ")
				.Append(_entries.Count.ToString(CultureInfo.InvariantCulture))
				.Append(" keys across 13 locales; ")
				.Append(CanApply ? "ready" : "blocked")
				.Append(".")
				.AppendLine();

			foreach (GameDataLocalizationIssue issue in _issues)
			{
				builder.Append(issue.Code).Append(' ')
					.Append(issue.Source);

				if (issue.Line > 0)
				{
					builder.Append(':').Append(issue.Line.ToString(CultureInfo.InvariantCulture));
				}

				if (!string.IsNullOrEmpty(issue.Key))
				{
					builder.Append(" [").Append(issue.Key).Append(']');
				}

				builder.Append(": ").Append(issue.Message).AppendLine();
			}

			return builder.ToString();
		}
	}

	public static class GameDataLocalizationFingerprint
	{
		public static string Compute(IReadOnlyList<GameDataLocalizationEntry> entries)
		{
			if (entries == null)
			{
				throw new ArgumentNullException(nameof(entries));
			}

			List<GameDataLocalizationEntry> orderedEntries = new List<GameDataLocalizationEntry>(entries);
			orderedEntries.Sort((left, right) => string.CompareOrdinal(left.Key, right.Key));
			StringBuilder canonical = new StringBuilder();

			foreach (GameDataLocalizationEntry entry in orderedEntries)
			{
				Append(canonical, entry.Key);
				List<GameDataLocalizationValue> orderedValues = new List<GameDataLocalizationValue>(entry.Values);
				orderedValues.Sort((left, right) => string.CompareOrdinal(left.LocaleCode, right.LocaleCode));

				foreach (GameDataLocalizationValue value in orderedValues)
				{
					Append(canonical, value.LocaleCode);
					Append(canonical, value.Value);
					Append(canonical, value.IsSmart ? "1" : "0");
				}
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
	}
}