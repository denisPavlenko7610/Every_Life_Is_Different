using System.Collections.Generic;
using System.IO;

namespace LifeSim.Editor.Content
{
	public sealed class GameDataSet
	{
		public const string CsvExtension = ".csv";
		public const string CatalogIndexFileName = "CATALOG_INDEX.md";

		private readonly Dictionary<string, CsvTable> _tables = new Dictionary<string, CsvTable>();
		private readonly Dictionary<string, CsvTable> _textTables = new Dictionary<string, CsvTable>();

		private GameDataSet(string catalogIndexText)
		{
			CatalogIndexText = catalogIndexText;
		}

		public string CatalogIndexText { get; }

		public IReadOnlyCollection<string> CatalogNames => _tables.Keys;

		public IReadOnlyCollection<string> TextCatalogNames => _textTables.Keys;

		public CsvTable Get(string catalog)
		{
			_tables.TryGetValue(catalog, out CsvTable table);

			return table;
		}

		public CsvTable GetTexts(string catalog)
		{
			_textTables.TryGetValue(catalog, out CsvTable table);

			return table;
		}

		public static GameDataSet LoadFromDirectory(string directory)
		{
			string indexPath = Path.Combine(directory, CatalogIndexFileName);
			GameDataSet set = new GameDataSet(File.Exists(indexPath) ? File.ReadAllText(indexPath) : null);

			foreach (string path in Directory.GetFiles(directory, "*" + CsvExtension))
			{
				string catalog = Path.GetFileNameWithoutExtension(path);
				set._tables[catalog] = CsvTable.Parse(catalog + CsvExtension, File.ReadAllText(path));
			}

			string textDirectory = Path.Combine(directory, TextSchema.DirectoryName);

			if (Directory.Exists(textDirectory))
			{
				foreach (string path in Directory.GetFiles(textDirectory, "*" + CsvExtension))
				{
					string catalog = Path.GetFileNameWithoutExtension(path);
					set._textTables[catalog] = CsvTable.Parse(TextSchema.DirectoryName + "/" + catalog + CsvExtension, File.ReadAllText(path));
				}
			}

			return set;
		}

		public static GameDataSet FromTexts(IReadOnlyDictionary<string, string> csvByCatalog, string catalogIndexText)
		{
			return FromTexts(csvByCatalog, null, catalogIndexText);
		}

		public static GameDataSet FromTexts(IReadOnlyDictionary<string, string> csvByCatalog, IReadOnlyDictionary<string, string> textsByCatalog, string catalogIndexText)
		{
			GameDataSet set = new GameDataSet(catalogIndexText);

			if (textsByCatalog != null)
			{
				foreach (KeyValuePair<string, string> pair in textsByCatalog)
				{
					set._textTables[pair.Key] = CsvTable.Parse(TextSchema.DirectoryName + "/" + pair.Key + CsvExtension, pair.Value);
				}
			}

			foreach (KeyValuePair<string, string> pair in csvByCatalog)
			{
				set._tables[pair.Key] = CsvTable.Parse(pair.Key + CsvExtension, pair.Value);
			}

			return set;
		}
	}
}
