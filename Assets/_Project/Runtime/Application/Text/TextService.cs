using System;
using System.Collections.Generic;
using System.Text;

namespace LifeSim.Application.Text
{
	public enum TextMode
	{
		Development,
		Release
	}

	public sealed class TextService
	{
		private const string CountArgumentName = "count";
		private const string DevelopmentMarkerOpen = "[";
		private const string DevelopmentMarkerClose = "]";

		private const double PseudoExpansionRatio = 0.35;
		private const string PseudoPlain = "AaBbCcDdEeFfGgHhIiJjKkLlMmNnOoPpQqRrSsTtUuVvWwXxYyZz";
		private const string PseudoAccented = "ÀàßƀÇçĐďÉéƑƒĜĝĤĥÎîĴĵĶķĹŀḾḿŃńÖöÞþǪǫŔŕŠšŤťÛûṼṽŴŵẊẋÝýŽž";

		private readonly TemplateCatalog _source;
		private readonly TextMode _mode;
		private readonly Action<string, string, string> _log;
		private readonly HashSet<string> _reported = new HashSet<string>(StringComparer.Ordinal);

		private string _language;

		public TextService(TemplateCatalog source, TextMode mode, Action<string, string, string> log, string language)
		{
			_source = source ?? throw new ArgumentNullException(nameof(source));
			_mode = mode;
			_log = log;
			RequireLanguage(language);
			_language = language;
		}

		public event Action<string> LanguageChanged;

		public string Language => _language;

		public void SetLanguage(string language)
		{
			RequireLanguage(language);

			if (language == _language)
			{
				return;
			}

			_language = language;
			LanguageChanged?.Invoke(language);
		}

		public string Get(string key)
		{
			return Resolve(key, out string template) ? template : Unavailable(key);
		}

		public string Format(string key, TextArguments arguments)
		{
			if (!Resolve(key, out string template))
			{
				return Unavailable(key);
			}

			return FormatTemplate(key, template, arguments);
		}

		public string FormatValue(string argumentName, TextArguments arguments)
		{
			return FormatTemplate(argumentName, "{" + argumentName + "}", arguments);
		}

		public string Plural(string key, long count, TextArguments arguments)
		{
			string category = PluralRules.Select(FormatLocale(), count);
			string variantKey = PluralRules.KeyFor(key, category);

			if (!Resolve(variantKey, out string template))
			{
				string otherKey = PluralRules.KeyFor(key, PluralRules.Other);

				if (category == PluralRules.Other || !Resolve(otherKey, out template))
				{
					return Unavailable(variantKey);
				}

				variantKey = otherKey;
			}

			TextArguments withCount = arguments ?? new TextArguments();

			if (!withCount.Contains(CountArgumentName))
			{
				withCount.Integer(CountArgumentName, count);
			}

			return FormatTemplate(variantKey, template, withCount);
		}

		private string FormatTemplate(string key, string template, TextArguments arguments)
		{
			try
			{
				return MessageFormatter.Format(FormatLocale(), template, arguments);
			}
			catch (FormatException exception)
			{
				Report(_language, key, "invalid format: " + exception.Message);

				return Unavailable(key);
			}
		}

		private bool Resolve(string key, out string template)
		{
			if (string.IsNullOrWhiteSpace(key))
			{
				throw new ArgumentException("Text key must not be empty.", nameof(key));
			}

			if (_language == LocaleCodes.Pseudo)
			{
				return ResolvePseudo(key, out template);
			}

			if (_source.TryGet(_language, key, out template))
			{
				return true;
			}

			Report(_language, key, "missing translation");

			if (_mode == TextMode.Development && _language != LocaleCodes.English && _source.TryGet(LocaleCodes.English, key, out template))
			{
				return true;
			}

			template = null;

			return false;
		}

		private bool ResolvePseudo(string key, out string template)
		{
			if (_source.TryGet(LocaleCodes.English, key, out string english))
			{
				template = ToPseudo(english);

				return true;
			}

			Report(LocaleCodes.English, key, "missing source text for pseudo-localization");
			template = null;

			return false;
		}

		private string FormatLocale()
		{
			return _language == LocaleCodes.Pseudo ? LocaleCodes.English : _language;
		}

		private string Unavailable(string key)
		{
			return _mode == TextMode.Development ? DevelopmentMarkerOpen + key + DevelopmentMarkerClose : string.Empty;
		}

		private void Report(string locale, string key, string reason)
		{
			if (_log != null && _reported.Add(locale + "\u001F" + key + "\u001F" + reason))
			{
				_log(locale, key, reason);
			}
		}

		public static string ToPseudo(string template)
		{
			if (template == null)
			{
				throw new ArgumentNullException(nameof(template));
			}

			StringBuilder builder = new StringBuilder(template.Length * 2);
			int visibleLength = 0;
			bool insidePlaceholder = false;

			builder.Append('[');

			foreach (char character in template)
			{
				insidePlaceholder |= character == '{';

				if (insidePlaceholder)
				{
					builder.Append(character);
				}
				else
				{
					int position = PseudoPlain.IndexOf(character);
					builder.Append(position >= 0 ? PseudoAccented[position] : character);
					visibleLength++;
				}

				insidePlaceholder &= character != '}';
			}

			builder.Append('~', (int)Math.Ceiling(visibleLength * PseudoExpansionRatio));
			builder.Append(']');

			return builder.ToString();
		}

		private static void RequireLanguage(string language)
		{
			if (language != LocaleCodes.Pseudo && !LocaleCodes.IsSupported(language))
			{
				throw new ArgumentException("Language '" + language + "' is not supported.", nameof(language));
			}
		}
	}
}
