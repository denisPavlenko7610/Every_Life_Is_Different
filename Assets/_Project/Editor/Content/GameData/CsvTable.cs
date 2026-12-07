using System.Collections.Generic;
using System.Text;

namespace LifeSim.Editor.Content
{
	public sealed class CsvRow
	{
		private readonly string[] _cells;
		private readonly IReadOnlyDictionary<string, int> _columns;

		public CsvRow(int line, string[] cells, IReadOnlyDictionary<string, int> columns)
		{
			Line = line;
			_cells = cells;
			_columns = columns;
		}

		public int Line { get; }

		public string Get(string column)
		{
			if (_columns.TryGetValue(column, out int index) && index < _cells.Length)
			{
				return _cells[index];
			}

			return string.Empty;
		}
	}

	public readonly struct CsvIssue
	{
		public CsvIssue(int line, string message)
		{
			Line = line;
			Message = message;
		}

		public int Line { get; }

		public string Message { get; }
	}

	public sealed class CsvTable
	{
		private const char BomCharacter = '﻿';
		private const char Separator = ',';
		private const char Quote = '"';

		private readonly Dictionary<string, int> _columns = new Dictionary<string, int>();
		private readonly List<string> _header = new List<string>();
		private readonly List<CsvRow> _rows = new List<CsvRow>();
		private readonly List<CsvIssue> _issues = new List<CsvIssue>();

		private CsvTable(string name)
		{
			Name = name;
		}

		public string Name { get; }

		public IReadOnlyList<string> Header => _header;

		public IReadOnlyList<CsvRow> Rows => _rows;

		public IReadOnlyList<CsvIssue> Issues => _issues;

		public bool HasColumn(string column)
		{
			return _columns.ContainsKey(column);
		}

		public static CsvTable Parse(string name, string text)
		{
			CsvTable table = new CsvTable(name);
			List<KeyValuePair<int, List<string>>> records = ReadRecords(text, table._issues);

			if (records.Count == 0)
			{
				table._issues.Add(new CsvIssue(1, "File has no header row"));

				return table;
			}

			table.ReadHeader(records[0]);

			for (int index = 1; index < records.Count; index++)
			{
				table.ReadRow(records[index]);
			}

			return table;
		}

		private void ReadHeader(KeyValuePair<int, List<string>> record)
		{
			for (int index = 0; index < record.Value.Count; index++)
			{
				string column = record.Value[index].Trim();

				if (column.Length == 0)
				{
					_issues.Add(new CsvIssue(record.Key, "Header column " + (index + 1) + " has no name"));
				}
				else if (_columns.ContainsKey(column))
				{
					_issues.Add(new CsvIssue(record.Key, "Header column '" + column + "' is repeated"));
				}
				else
				{
					_columns.Add(column, index);
				}

				_header.Add(column);
			}
		}

		private void ReadRow(KeyValuePair<int, List<string>> record)
		{
			if (record.Value.Count != _header.Count)
			{
				_issues.Add(new CsvIssue(record.Key, "Row has " + record.Value.Count + " fields, header has " + _header.Count));
			}

			_rows.Add(new CsvRow(record.Key, record.Value.ToArray(), _columns));
		}

		private static List<KeyValuePair<int, List<string>>> ReadRecords(string text, List<CsvIssue> issues)
		{
			List<KeyValuePair<int, List<string>>> records = new List<KeyValuePair<int, List<string>>>();
			StringBuilder field = new StringBuilder();
			List<string> cells = new List<string>();
			bool inQuotes = false;
			int line = 1;
			int recordLine = 1;
			int start = text.Length > 0 && text[0] == BomCharacter ? 1 : 0;

			for (int index = start; index < text.Length; index++)
			{
				char character = text[index];

				if (inQuotes)
				{
					if (character == Quote && index + 1 < text.Length && text[index + 1] == Quote)
					{
						field.Append(Quote);
						index++;
					}
					else if (character == Quote)
					{
						inQuotes = false;
					}
					else
					{
						if (character == '\n')
						{
							line++;
						}

						field.Append(character);
					}

					continue;
				}

				if (character == Quote && field.Length == 0)
				{
					inQuotes = true;
				}
				else if (character == Separator)
				{
					cells.Add(field.ToString());
					field.Clear();
				}
				else if (character == '\n')
				{
					cells.Add(field.ToString());
					field.Clear();
					AddRecord(records, recordLine, cells);
					cells = new List<string>();
					line++;
					recordLine = line;
				}
				else if (character != '\r')
				{
					field.Append(character);
				}
			}

			if (inQuotes)
			{
				issues.Add(new CsvIssue(recordLine, "Quoted field is not closed"));
			}

			if (field.Length > 0 || cells.Count > 0)
			{
				cells.Add(field.ToString());
				AddRecord(records, recordLine, cells);
			}

			return records;
		}

		private static void AddRecord(List<KeyValuePair<int, List<string>>> records, int line, List<string> cells)
		{
			if (cells.Count == 1 && cells[0].Length == 0)
			{
				return;
			}

			records.Add(new KeyValuePair<int, List<string>>(line, cells));
		}
	}
}
