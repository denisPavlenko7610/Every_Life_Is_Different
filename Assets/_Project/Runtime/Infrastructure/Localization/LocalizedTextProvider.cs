using System;
using System.Collections.Generic;
using System.Globalization;
using LifeSim.Application.Text;

namespace LifeSim.Infrastructure.Localization
{
	public sealed class LocalizedTextProvider : ITextProvider
	{
		public const string RussianCode = "ru";
		public const string EnglishCode = "en";

		private readonly Dictionary<string, string> _texts = new Dictionary<string, string>();

		public LocalizedTextProvider(StringTable table, string languageCode)
		{
			if (table == null)
			{
				throw new ArgumentNullException(nameof(table));
			}

			LanguageCode = languageCode == RussianCode ? RussianCode : EnglishCode;

			foreach (StringTable.Entry entry in table.Entries)
			{
				string text = LanguageCode == RussianCode ? entry.Russian : entry.English;
				_texts[entry.Key] = string.IsNullOrEmpty(text) ? entry.English : text;
			}
		}

		public string LanguageCode { get; }

		public string Get(string key)
		{
			return _texts.TryGetValue(key, out string text) ? text : "[" + key + "]";
		}

		public string Format(string key, params object[] arguments)
		{
			return string.Format(CultureInfo.CurrentCulture, Get(key), arguments);
		}
	}
}
