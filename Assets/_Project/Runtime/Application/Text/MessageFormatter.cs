using System;
using System.Globalization;
using System.Text;
using LifeSim.Gameplay.Economy;

namespace LifeSim.Application.Text
{
	public static class MessageFormatter
	{
		public const string GameCurrencySymbol = "$";

		public static string Format(string locale, string template, TextArguments arguments)
		{
			if (template == null)
			{
				throw new ArgumentNullException(nameof(template));
			}

			LocaleFormat format = LocaleFormat.For(locale);
			StringBuilder builder = new StringBuilder(template.Length + 16);

			for (int index = 0; index < template.Length; index++)
			{
				char character = template[index];

				if (character == '}')
				{
					throw new FormatException("Template has a stray '}'.");
				}

				if (character != '{')
				{
					builder.Append(character);

					continue;
				}

				int end = template.IndexOf('}', index + 1);

				if (end < 0)
				{
					throw new FormatException("Template has an unclosed '{'.");
				}

				string name = template.Substring(index + 1, end - index - 1);

				if (arguments == null || !arguments.TryGet(name, out TextArguments.Entry entry))
				{
					throw new FormatException("Template argument '" + name + "' was not supplied.");
				}

				builder.Append(Render(format, entry));
				index = end;
			}

			return builder.ToString();
		}

		private static string Render(LocaleFormat format, TextArguments.Entry entry)
		{
			switch (entry.Kind)
			{
				case TextArguments.EntryKind.Text:
					return entry.Text;
				case TextArguments.EntryKind.Integer:
					return format.Integer(entry.Whole);
				case TextArguments.EntryKind.Money:
					return format.Money(entry.Whole, Money.MinorUnitsPerUnit);
				case TextArguments.EntryKind.Percent:
					return format.Percent(entry.Fraction);
				case TextArguments.EntryKind.ClockTime:
					return format.Time((int)entry.Whole);
				default:
					throw new ArgumentOutOfRangeException(nameof(entry), "Unknown text argument kind.");
			}
		}

		private sealed class LocaleFormat
		{
			private const char NoBreakSpace = '\u00A0';
			private const char NarrowNoBreakSpace = '\u202F';
			private const int GroupSize = 3;
			private const int MinutesPerHour = 60;
			private const int NoonHour = 12;

			private readonly string _groupSeparator;
			private readonly string _decimalSeparator;
			private readonly int _minimumGrouping;
			private readonly string _percentPattern;
			private readonly string _currencyPrefix;
			private readonly string _currencySuffix;
			private readonly bool _twelveHourClock;

			private LocaleFormat(string groupSeparator, string decimalSeparator, int minimumGrouping, string percentPattern, string currencyPrefix, string currencySuffix, bool twelveHourClock)
			{
				_groupSeparator = groupSeparator;
				_decimalSeparator = decimalSeparator;
				_minimumGrouping = minimumGrouping;
				_percentPattern = percentPattern;
				_currencyPrefix = currencyPrefix;
				_currencySuffix = currencySuffix;
				_twelveHourClock = twelveHourClock;
			}

			public static LocaleFormat For(string locale)
			{
				switch (locale)
				{
					case LocaleCodes.English:
						return new LocaleFormat(",", ".", 1, "{0}%", GameCurrencySymbol, string.Empty, true);
					case LocaleCodes.Japanese:
					case LocaleCodes.Korean:
					case LocaleCodes.ChineseSimplified:
					case LocaleCodes.ChineseTraditional:
						return new LocaleFormat(",", ".", 1, "{0}%", GameCurrencySymbol, string.Empty, false);
					case LocaleCodes.Russian:
					case LocaleCodes.Ukrainian:
						return new LocaleFormat(NoBreakSpace.ToString(), ",", 1, "{0}" + NoBreakSpace + "%", string.Empty, NoBreakSpace + GameCurrencySymbol, false);
					case LocaleCodes.Polish:
						return new LocaleFormat(NoBreakSpace.ToString(), ",", 2, "{0}%", string.Empty, NoBreakSpace + GameCurrencySymbol, false);
					case LocaleCodes.German:
						return new LocaleFormat(".", ",", 1, "{0}" + NoBreakSpace + "%", string.Empty, NoBreakSpace + GameCurrencySymbol, false);
					case LocaleCodes.Spanish:
						return new LocaleFormat(".", ",", 2, "{0}" + NoBreakSpace + "%", string.Empty, NoBreakSpace + GameCurrencySymbol, false);
					case LocaleCodes.PortugueseBrazil:
						return new LocaleFormat(".", ",", 1, "{0}%", GameCurrencySymbol + NoBreakSpace, string.Empty, false);
					case LocaleCodes.French:
						return new LocaleFormat(NarrowNoBreakSpace.ToString(), ",", 1, "{0}" + NarrowNoBreakSpace + "%", string.Empty, NoBreakSpace + GameCurrencySymbol, false);
					case LocaleCodes.Turkish:
						return new LocaleFormat(".", ",", 1, "%{0}", GameCurrencySymbol, string.Empty, false);
					default:
						throw new ArgumentException("Locale '" + locale + "' has no number formats.", nameof(locale));
				}
			}

			public string Integer(long value)
			{
				bool negative = value < 0;
				string digits = value == long.MinValue ? "9223372036854775808" : Math.Abs(value).ToString(CultureInfo.InvariantCulture);

				return (negative ? "-" : string.Empty) + Group(digits);
			}

			public string Money(long minorUnits, int minorUnitsPerUnit)
			{
				bool negative = minorUnits < 0;
				long absolute = Math.Abs(minorUnits);
				long units = absolute / minorUnitsPerUnit;
				long minor = absolute % minorUnitsPerUnit;
				string number = Group(units.ToString(CultureInfo.InvariantCulture));

				if (minor != 0)
				{
					number += _decimalSeparator + minor.ToString("00", CultureInfo.InvariantCulture);
				}

				return (negative ? "-" : string.Empty) + _currencyPrefix + number + _currencySuffix;
			}

			public string Percent(decimal percentPoints)
			{
				decimal rounded = Math.Round(percentPoints, 1, MidpointRounding.AwayFromZero);
				bool negative = rounded < 0;
				decimal absolute = Math.Abs(rounded);
				long whole = (long)decimal.Truncate(absolute);
				int tenth = (int)((absolute - whole) * 10m);
				string number = Group(whole.ToString(CultureInfo.InvariantCulture));

				if (tenth != 0)
				{
					number += _decimalSeparator + tenth.ToString(CultureInfo.InvariantCulture);
				}

				return (negative ? "-" : string.Empty) + string.Format(CultureInfo.InvariantCulture, _percentPattern, number);
			}

			public string Time(int minuteOfDay)
			{
				int hour = minuteOfDay / MinutesPerHour;
				int minute = minuteOfDay % MinutesPerHour;
				string minutes = minute.ToString("00", CultureInfo.InvariantCulture);

				if (!_twelveHourClock)
				{
					return hour.ToString("00", CultureInfo.InvariantCulture) + ":" + minutes;
				}

				int displayHour = hour % NoonHour == 0 ? NoonHour : hour % NoonHour;

				return displayHour.ToString(CultureInfo.InvariantCulture) + ":" + minutes + (hour < NoonHour ? " AM" : " PM");
			}

			private string Group(string digits)
			{
				if (digits.Length < GroupSize + _minimumGrouping)
				{
					return digits;
				}

				StringBuilder builder = new StringBuilder(digits.Length + digits.Length / GroupSize);
				int firstGroup = digits.Length % GroupSize;

				if (firstGroup > 0)
				{
					builder.Append(digits, 0, firstGroup);
				}

				for (int index = firstGroup; index < digits.Length; index += GroupSize)
				{
					if (builder.Length > 0)
					{
						builder.Append(_groupSeparator);
					}

					builder.Append(digits, index, GroupSize);
				}

				return builder.ToString();
			}
		}
	}
}
