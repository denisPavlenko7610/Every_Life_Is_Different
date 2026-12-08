using System;
using System.Collections.Generic;

namespace LifeSim.Application.Text
{
	public sealed class TemplateCatalog
	{
		private readonly Dictionary<string, string> _templates = new Dictionary<string, string>(StringComparer.Ordinal);

		public int Count => _templates.Count;

		public TemplateCatalog Add(string locale, string key, string template)
		{
			if (!LocaleCodes.IsSupported(locale))
			{
				throw new ArgumentException("Locale '" + locale + "' is not supported.", nameof(locale));
			}

			if (string.IsNullOrWhiteSpace(key))
			{
				throw new ArgumentException("Text key must not be empty.", nameof(key));
			}

			if (string.IsNullOrEmpty(template))
			{
				throw new ArgumentException("Template for '" + key + "' (" + locale + ") must not be empty.", nameof(template));
			}

			if (!_templates.TryAdd(Compose(locale, key), template))
			{
				throw new ArgumentException("Template for '" + key + "' (" + locale + ") is already defined.", nameof(key));
			}

			return this;
		}

		public bool TryGet(string locale, string key, out string template)
		{
			return _templates.TryGetValue(Compose(locale, key), out template);
		}

		private static string Compose(string locale, string key)
		{
			return locale + "\u001F" + key;
		}
	}
}
