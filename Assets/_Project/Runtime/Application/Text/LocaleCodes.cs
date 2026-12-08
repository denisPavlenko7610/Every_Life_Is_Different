using System;
using System.Collections.Generic;

namespace LifeSim.Application.Text
{
	public static class LocaleCodes
	{
		public const string English = "en";
		public const string Russian = "ru";
		public const string Ukrainian = "uk";
		public const string ChineseSimplified = "zh_cn";
		public const string Spanish = "es";
		public const string PortugueseBrazil = "pt_br";
		public const string German = "de";
		public const string French = "fr";
		public const string Japanese = "ja";
		public const string Polish = "pl";
		public const string Korean = "ko";
		public const string Turkish = "tr";
		public const string ChineseTraditional = "zh_tw";
		public const string Pseudo = "pseudo";

		private static readonly string[] SupportedCodes =
		{
			English, Russian, Ukrainian, ChineseSimplified, Spanish, PortugueseBrazil, German, French, Japanese, Polish, Korean, Turkish, ChineseTraditional
		};

		public static IReadOnlyList<string> Supported => SupportedCodes;

		public static bool IsSupported(string code)
		{
			return Array.IndexOf(SupportedCodes, code) >= 0;
		}
	}
}
