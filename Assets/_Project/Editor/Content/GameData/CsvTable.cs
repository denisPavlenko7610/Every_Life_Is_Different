using System;
using System.Collections.Generic;
using RD.Csv;

namespace LifeSim.Editor.Content
{
	public sealed class CsvIssue
	{
		public int Line { get; }
		public string Message { get; }

		public CsvIssue(int line, string message)
		{
			Line = line;
			Message = message;
		}
	}

	public sealed class CsvRow
	{
		private readonly RD.Csv.CsvRow _row;

		public int Line => _row.Line;

		internal CsvRow(RD.Csv.CsvRow row)
		{
			_row = row;
		}

		public string Get(string column)
		{
			return _row.TryGetValue(column, out string value) ? value : string.Empty;
		}
	}

	public sealed class CsvTable
	{
		private readonly CsvDocument _document;

		public string Name { get; }
		public IReadOnlyList<string> Header { get; }
		public IReadOnlyList<CsvRow> Rows { get; }
		public IReadOnlyList<CsvIssue> Issues { get; }

		private CsvTable(string name, CsvDocument document, IReadOnlyList<string> header, IReadOnlyList<CsvRow> rows, IReadOnlyList<CsvIssue> issues)
		{
			Name = name;
			_document = document;
			Header = header;
			Rows = rows;
			Issues = issues;
		}

		public static CsvTable Parse(string name, string text)
		{
			if (string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("A CSV table name is required.", nameof(name));
			}

			if (text == null)
			{
				throw new ArgumentNullException(nameof(text));
			}

			try
			{
				CsvDocument document = CsvReader.Parse(text);
				List<CsvRow> rows = new List<CsvRow>();

				foreach (RD.Csv.CsvRow row in document.Rows)
				{
					rows.Add(new CsvRow(row));
				}

				return new CsvTable(name, document, document.Headers, rows.AsReadOnly(), Array.Empty<CsvIssue>());
			}
			catch (CsvException exception)
			{
				CsvIssue[] issues = { new CsvIssue(exception.Line, exception.Message) };

				return new CsvTable(name, null, Array.Empty<string>(), Array.Empty<CsvRow>(), Array.AsReadOnly(issues));
			}
		}

		public bool HasColumn(string column)
		{
			if (_document == null || string.IsNullOrEmpty(column))
			{
				return false;
			}

			foreach (string header in Header)
			{
				if (header == column)
				{
					return true;
				}
			}

			return false;
		}
	}
}