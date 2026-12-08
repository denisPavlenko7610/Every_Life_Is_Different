using LifeSim.Application.Text;
using LifeSim.Infrastructure.Localization;
using UnityEngine;

namespace LifeSim.Bootstrap
{
	public static class TextServiceFactory
	{
		public static TextService Create()
		{
			TextMode mode = UnityEngine.Application.isEditor || Debug.isDebugBuild ? TextMode.Development : TextMode.Release;

			LanguagePreference preference = new LanguagePreference();
			string language = preference.TryLoad(out string stored) ? stored : LanguageOf(UnityEngine.Application.systemLanguage);
			TextService service = new TextService(UnityStringTableReader.Read(UnityStringTableReader.TableName), mode, LogMissingText, language);
			service.LanguageChanged += preference.Save;

			return service;
		}

		private static string LanguageOf(SystemLanguage language)
		{
			switch (language)
			{
				case SystemLanguage.Russian:
					return LocaleCodes.Russian;
				case SystemLanguage.Ukrainian:
					return LocaleCodes.Ukrainian;
				case SystemLanguage.ChineseSimplified:
				case SystemLanguage.Chinese:
					return LocaleCodes.ChineseSimplified;
				case SystemLanguage.ChineseTraditional:
					return LocaleCodes.ChineseTraditional;
				case SystemLanguage.Spanish:
					return LocaleCodes.Spanish;
				case SystemLanguage.Portuguese:
					return LocaleCodes.PortugueseBrazil;
				case SystemLanguage.German:
					return LocaleCodes.German;
				case SystemLanguage.French:
					return LocaleCodes.French;
				case SystemLanguage.Japanese:
					return LocaleCodes.Japanese;
				case SystemLanguage.Polish:
					return LocaleCodes.Polish;
				case SystemLanguage.Korean:
					return LocaleCodes.Korean;
				case SystemLanguage.Turkish:
					return LocaleCodes.Turkish;
				default:
					return LocaleCodes.English;
			}
		}

		private static void LogMissingText(string locale, string key, string reason)
		{
			Debug.LogWarning("Text '" + key + "' (" + locale + "): " + reason);
		}
	}
}
