using System;
using LifeSim.Infrastructure.Localization;
using RD.Foundation;

namespace LifeSim.Infrastructure.Settings
{
	public sealed class SettingsKeyValueStore : IKeyValueStore
	{
		public const string Prefix = "lifesim.settings.";

		private readonly IKeyValueStore _inner;
		private readonly LanguagePreference _language;
		private readonly string _languageKey;

		public SettingsKeyValueStore(string languageKey)
			: this(new PlayerPrefsKeyValueStore(Prefix), new LanguagePreference(), languageKey)
		{
		}

		public SettingsKeyValueStore(IKeyValueStore inner, LanguagePreference language, string languageKey)
		{
			_inner = inner ?? throw new ArgumentNullException(nameof(inner));
			_language = language ?? throw new ArgumentNullException(nameof(language));
			_languageKey = string.IsNullOrWhiteSpace(languageKey) ? throw new ArgumentException("Language key must not be empty.", nameof(languageKey)) : languageKey;
		}

		public bool TryRead(string key, out string value)
		{
			if (key == _languageKey)
			{
				return _language.TryLoad(out value);
			}

			return _inner.TryRead(key, out value);
		}

		public void Write(string key, string value)
		{
			if (key == _languageKey)
			{
				_language.Save(value);

				return;
			}

			_inner.Write(key, value);
		}

		public void Delete(string key)
		{
			if (key != _languageKey)
			{
				_inner.Delete(key);
			}
		}

		public void Flush()
		{
			_inner.Flush();
		}
	}
}
