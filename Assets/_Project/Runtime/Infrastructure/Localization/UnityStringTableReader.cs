using LifeSim.Application.Text;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace LifeSim.Infrastructure.Localization
{
	public static class UnityStringTableReader
	{
		public const string TableName = "LifeSimStrings";

		public static TemplateCatalog Read(string tableName)
		{
			LocalizationSettings.InitializationOperation.WaitForCompletion();

			TemplateCatalog catalog = new TemplateCatalog();

			foreach (Locale locale in LocalizationSettings.AvailableLocales.Locales)
			{
				string code = locale.Identifier.Code.Replace('-', '_').ToLowerInvariant();
				StringTable table = LocalizationSettings.StringDatabase.GetTable(tableName, locale);

				foreach (StringTableEntry entry in table.Values)
				{
					catalog.Add(code, entry.Key, entry.Value);
				}
			}

			return catalog;
		}
	}
}
