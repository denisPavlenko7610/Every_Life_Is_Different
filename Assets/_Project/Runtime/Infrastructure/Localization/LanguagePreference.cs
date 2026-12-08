using LifeSim.Application.Text;
using UnityEngine;

namespace LifeSim.Infrastructure.Localization
{
	public sealed class LanguagePreference
	{
		public const string StorageKey = "lifesim.language";

		public bool TryLoad(out string language)
		{
			language = PlayerPrefs.GetString(StorageKey, string.Empty);

			return LocaleCodes.IsSupported(language);
		}

		public void Save(string language)
		{
			if (!LocaleCodes.IsSupported(language))
			{
				return;
			}

			PlayerPrefs.SetString(StorageKey, language);
			PlayerPrefs.Save();
		}
	}
}
