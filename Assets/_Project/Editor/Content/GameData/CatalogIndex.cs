using System.Collections.Generic;

namespace LifeSim.Editor.Content
{
	internal sealed class CatalogIndex
	{
		private readonly Dictionary<string, Dictionary<string, string>> _editionsByCatalog = new Dictionary<string, Dictionary<string, string>>();

		public CatalogIndex(GameDataSet set)
		{
			foreach (string catalog in GameDataSchema.Catalogs)
			{
				CsvTable table = set.Get(catalog);
				string[] keyColumns = GameDataSchema.KeyColumnsOf(catalog);

				if (table == null || keyColumns.Length != 1 || !table.HasColumn(keyColumns[0]))
				{
					continue;
				}

				Dictionary<string, string> editions = new Dictionary<string, string>();

				foreach (CsvRow row in table.Rows)
				{
					string id = row.Get(keyColumns[0]);

					if (id.Length > 0 && !editions.ContainsKey(id))
					{
						editions.Add(id, row.Get(GameDataSchema.EditionColumn));
					}
				}

				_editionsByCatalog.Add(catalog, editions);
			}
		}

		public bool Has(string catalog)
		{
			return _editionsByCatalog.ContainsKey(catalog);
		}

		public bool Contains(string catalog, string id)
		{
			return _editionsByCatalog.TryGetValue(catalog, out Dictionary<string, string> editions) && editions.ContainsKey(id);
		}

		public string EditionOf(string catalog, string id)
		{
			if (_editionsByCatalog.TryGetValue(catalog, out Dictionary<string, string> editions) && editions.TryGetValue(id, out string edition))
			{
				return edition;
			}

			return string.Empty;
		}
	}
}
