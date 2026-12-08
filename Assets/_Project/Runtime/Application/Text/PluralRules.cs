using System;

namespace LifeSim.Application.Text
{
	public static class PluralRules
	{
		public const string One = "one";
		public const string Few = "few";
		public const string Many = "many";
		public const string Other = "other";

		private const long MillionDivisor = 1_000_000;
		private const long HundredDivisor = 100;
		private const long TenDivisor = 10;
		private const int FewFrom = 2;
		private const int FewTo = 4;
		private const int TeensFrom = 11;
		private const int TeensTo = 14;

		public static string Select(string locale, long count)
		{
			long value = count < 0 ? -count : count;

			switch (locale)
			{
				case LocaleCodes.English:
				case LocaleCodes.German:
				case LocaleCodes.Turkish:
					return value == 1 ? One : Other;
				case LocaleCodes.Spanish:
					return SelectRomance(value, value == 1);
				case LocaleCodes.PortugueseBrazil:
				case LocaleCodes.French:
					return SelectRomance(value, value <= 1);
				case LocaleCodes.Russian:
				case LocaleCodes.Ukrainian:
					return SelectEastSlavic(value);
				case LocaleCodes.Polish:
					return SelectPolish(value);
				case LocaleCodes.Japanese:
				case LocaleCodes.Korean:
				case LocaleCodes.ChineseSimplified:
				case LocaleCodes.ChineseTraditional:
					return Other;
				default:
					throw new ArgumentException("Locale '" + locale + "' has no plural rules.", nameof(locale));
			}
		}

		public static string KeyFor(string key, string category)
		{
			return key + "." + category;
		}

		private static string SelectRomance(long value, bool isOne)
		{
			if (isOne)
			{
				return One;
			}

			return value != 0 && value % MillionDivisor == 0 ? Many : Other;
		}

		private static string SelectEastSlavic(long value)
		{
			long lastDigit = value % TenDivisor;
			long lastTwoDigits = value % HundredDivisor;

			if (lastDigit == 1 && lastTwoDigits != TeensFrom)
			{
				return One;
			}

			if (lastDigit >= FewFrom && lastDigit <= FewTo && !IsTeen(lastTwoDigits))
			{
				return Few;
			}

			return Many;
		}

		private static string SelectPolish(long value)
		{
			if (value == 1)
			{
				return One;
			}

			long lastDigit = value % TenDivisor;
			long lastTwoDigits = value % HundredDivisor;

			if (lastDigit >= FewFrom && lastDigit <= FewTo && !IsTeen(lastTwoDigits))
			{
				return Few;
			}

			return Many;
		}

		private static bool IsTeen(long lastTwoDigits)
		{
			return lastTwoDigits >= TeensFrom && lastTwoDigits <= TeensTo;
		}
	}
}
