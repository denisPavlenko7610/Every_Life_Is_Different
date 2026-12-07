using System.Collections.Generic;
using System.IO;

namespace LifeSim.Editor.Content
{
	public sealed class GameDataSet
	{
		public const string CsvExtension = ".csv";
		public const string CatalogIndexFileName = "CATALOG_INDEX.md";

		private readonly Dictionary<string, CsvTable> _tables = new Dictionary<string, CsvTable>();

		private GameDataSet(string catalogIndexText)
		{
			CatalogIndexText = catalogIndexText;
		}

		public string CatalogIndexText { get; }

		public IReadOnlyCollection<string> CatalogNames => _tables.Keys;

		public CsvTable Get(string catalog)
		{
			_tables.TryGetValue(catalog, out CsvTable table);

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

			return set;
		}

		public static GameDataSet FromTexts(IReadOnlyDictionary<string, string> csvByCatalog, string catalogIndexText)
		{
			GameDataSet set = new GameDataSet(catalogIndexText);

			foreach (KeyValuePair<string, string> pair in csvByCatalog)
			{
				set._tables[pair.Key] = CsvTable.Parse(pair.Key + CsvExtension, pair.Value);
			}

			return set;
		}
	}
}
