using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using LifeSim.Application.Text;
using LifeSim.Editor.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Simulation.Clock;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class LocalizationTests
	{
		private const string UiStringsPath = "Docs/Docs/GameData/Texts/UIStrings.csv";
		private const char NoBreakSpace = ' ';
		private const char NarrowNoBreakSpace = ' ';

		private sealed class RecordingLog
		{
			public readonly List<string> Entries = new List<string>();

			public void Record(string locale, string key, string reason)
			{
				Entries.Add(locale + "|" + key + "|" + reason);
			}
		}

		private static TemplateCatalog LoadUiStrings()
		{
			string path = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", UiStringsPath));
			CsvTable table = CsvTable.Parse("UIStrings.csv", File.ReadAllText(path));
			TemplateCatalog catalog = new TemplateCatalog();

			foreach (CsvRow row in table.Rows)
			{
				foreach (string locale in LocaleCodes.Supported)
				{
					catalog.Add(locale, row.Get("key"), row.Get(locale));
				}
			}

			return catalog;
		}

		private static GameDateTime TimeAt(int hour, int minute)
		{
			return GameCalendar.At(hour * GameCalendar.MinutesPerHour + minute, GameDayOfWeek.Monday);
		}

		private static string Format(string locale, string template, TextArguments arguments)
		{
			return MessageFormatter.Format(locale, template, arguments);
		}

		[Test]
		public void SupportedLocales_AreExactlyTheThirteenFromTheGameData()
		{
			string path = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", UiStringsPath));
			CsvTable table = CsvTable.Parse("UIStrings.csv", File.ReadAllText(path));
			List<string> columns = new List<string>(table.Header);
			columns.Remove("key");

			CollectionAssert.AreEqual(columns, LocaleCodes.Supported);
			Assert.AreEqual(13, LocaleCodes.Supported.Count);
			Assert.IsFalse(LocaleCodes.IsSupported(LocaleCodes.Pseudo));
		}

		[Test]
		public void EveryRealUiStringFormatsInEveryLocaleWithTypedSamples()
		{
			TemplateCatalog catalog = LoadUiStrings();
			Regex placeholder = new Regex("\\{([A-Za-z_][A-Za-z0-9_]*)\\}");
			TextArguments samples = new TextArguments()
				.Money("amount", Money.FromUnits(1234))
				.Money("pay", Money.FromUnits(16))
				.Integer("day", 3)
				.Integer("level", 4)
				.Percent("percent", 12.5m)
				.Time("time", TimeAt(15, 5))
				.Time("start", TimeAt(9, 0))
				.Time("end", TimeAt(17, 30))
				.Text("action", "Sleep")
				.Text("item", "Bed")
				.Text("need", "Energy")
				.Text("skill", "Cooking")
				.Text("version", "1.0")
				.Text("reason", "Busy.")
				.Text("hint", "Wait.")
				.Text("duration", "8 h")
				.Integer("hours", 8)
				.Integer("minutes", 30)
				.Integer("seconds", 15)
				.Text("name", "Mira")
				.Text("id", "H01")
				.Text("names", "Mira")
				.Integer("number", 2);
			int checkedCount = 0;

			foreach (string locale in LocaleCodes.Supported)
			{
				foreach (string key in KeysOf(catalog))
				{
					catalog.TryGet(locale, key, out string template);

					foreach (Match match in placeholder.Matches(template))
					{
						Assert.IsTrue(samples.Contains(match.Groups[1].Value), key + " uses unknown placeholder " + match.Value);
					}

					string text = Format(locale, template, samples);

					Assert.IsFalse(text.Contains("{"), key + " " + locale);
					Assert.IsNotEmpty(text);
					checkedCount++;
				}
			}

			Assert.Greater(checkedCount, 13 * 300);
		}

		private static IEnumerable<string> KeysOf(TemplateCatalog catalog)
		{
			string path = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", UiStringsPath));
			CsvTable table = CsvTable.Parse("UIStrings.csv", File.ReadAllText(path));

			foreach (CsvRow row in table.Rows)
			{
				yield return row.Get("key");
			}
		}

		[Test]
		public void Money_UsesLocaleSeparatorsAndSymbolPlacement()
		{
			TextArguments amount = new TextArguments().Money("a", Money.FromMinorUnits(123450));

			Assert.AreEqual("$1,234.50", Format("en", "{a}", amount));
			Assert.AreEqual("1.234,50" + NoBreakSpace + "$", Format("de", "{a}", amount));
			Assert.AreEqual("1" + NoBreakSpace + "234,50" + NoBreakSpace + "$", Format("ru", "{a}", amount));
			Assert.AreEqual("1" + NarrowNoBreakSpace + "234,50" + NoBreakSpace + "$", Format("fr", "{a}", amount));
			Assert.AreEqual("$" + NoBreakSpace + "1.234,50", Format("pt_br", "{a}", amount));
			Assert.AreEqual("$1.234,50", Format("tr", "{a}", amount));
			Assert.AreEqual("$1,234.50", Format("ja", "{a}", amount));
		}

		[Test]
		public void Money_OmitsZeroMinorUnitsAndKeepsSign()
		{
			Assert.AreEqual("$300", Format("en", "{a}", new TextArguments().Money("a", Money.FromUnits(300))));
			Assert.AreEqual("$0.05", Format("en", "{a}", new TextArguments().Money("a", Money.FromMinorUnits(5))));
			Assert.AreEqual("-$12.30", Format("en", "{a}", new TextArguments().Money("a", Money.FromMinorUnits(-1230))));
			Assert.AreEqual("$0", Format("en", "{a}", new TextArguments().Money("a", Money.Zero)));
		}

		[Test]
		public void Integers_GroupByLocaleWithMinimumGrouping()
		{
			TextArguments four = new TextArguments().Integer("n", 1234);
			TextArguments five = new TextArguments().Integer("n", 12345);

			Assert.AreEqual("1,234", Format("en", "{n}", four));
			Assert.AreEqual("1234", Format("es", "{n}", four));
			Assert.AreEqual("12.345", Format("es", "{n}", five));
			Assert.AreEqual("1234", Format("pl", "{n}", four));
			Assert.AreEqual("12" + NoBreakSpace + "345", Format("pl", "{n}", five));
			Assert.AreEqual("-1,234", Format("en", "{n}", new TextArguments().Integer("n", -1234)));
			Assert.AreEqual("0", Format("en", "{n}", new TextArguments().Integer("n", 0)));
		}

		[Test]
		public void Percent_FollowsLocalePattern()
		{
			TextArguments value = new TextArguments().Percent("p", 12.5m);

			Assert.AreEqual("12.5%", Format("en", "{p}", value));
			Assert.AreEqual("12,5" + NoBreakSpace + "%", Format("de", "{p}", value));
			Assert.AreEqual("%12,5", Format("tr", "{p}", value));
			Assert.AreEqual("45%", Format("en", "{p}", new TextArguments().Percent("p", 45m)));
		}

		[Test]
		public void Time_UsesTwelveHourInEnglishAndTwentyFourElsewhere()
		{
			TextArguments afternoon = new TextArguments().Time("t", TimeAt(15, 5));
			TextArguments midnight = new TextArguments().Time("t", TimeAt(0, 30));
			TextArguments noon = new TextArguments().Time("t", TimeAt(12, 0));

			Assert.AreEqual("3:05 PM", Format("en", "{t}", afternoon));
			Assert.AreEqual("12:30 AM", Format("en", "{t}", midnight));
			Assert.AreEqual("12:00 PM", Format("en", "{t}", noon));
			Assert.AreEqual("15:05", Format("de", "{t}", afternoon));
			Assert.AreEqual("00:30", Format("ja", "{t}", midnight));
		}

		[Test]
		public void Formatter_RejectsMissingArgumentsAndBrokenTemplates()
		{
			Assert.Throws<FormatException>(() => Format("en", "Day {day}", new TextArguments()));
			Assert.Throws<FormatException>(() => Format("en", "Day {day", new TextArguments().Integer("day", 1)));
			Assert.Throws<FormatException>(() => Format("en", "Day day}", new TextArguments().Integer("day", 1)));
			Assert.Throws<ArgumentException>(() => Format("xx", "x", new TextArguments()));
		}

		[Test]
		public void TextArgumentsAreNotChangedByFormatting()
		{
			Money money = Money.FromMinorUnits(999);
			GameDateTime time = TimeAt(8, 15);
			TextArguments arguments = new TextArguments().Money("a", money).Time("t", time);

			string first = Format("ru", "{a} {t}", arguments);
			Format("en", "{a} {t}", arguments);
			string second = Format("ru", "{a} {t}", arguments);

			Assert.AreEqual(first, second);
			Assert.AreEqual(999, money.MinorUnits);
			Assert.AreEqual(8 * 60 + 15, time.MinuteOfDay);
		}

		[TestCase("en", 0, PluralRules.Other)]
		[TestCase("en", 1, PluralRules.One)]
		[TestCase("en", 2, PluralRules.Other)]
		[TestCase("de", 1, PluralRules.One)]
		[TestCase("tr", 1, PluralRules.One)]
		[TestCase("tr", 5, PluralRules.Other)]
		[TestCase("fr", 0, PluralRules.One)]
		[TestCase("fr", 1, PluralRules.One)]
		[TestCase("fr", 2, PluralRules.Other)]
		[TestCase("fr", 1000000, PluralRules.Many)]
		[TestCase("pt_br", 0, PluralRules.One)]
		[TestCase("pt_br", 2, PluralRules.Other)]
		[TestCase("es", 1, PluralRules.One)]
		[TestCase("es", 0, PluralRules.Other)]
		[TestCase("es", 2000000, PluralRules.Many)]
		[TestCase("ru", 1, PluralRules.One)]
		[TestCase("ru", 2, PluralRules.Few)]
		[TestCase("ru", 4, PluralRules.Few)]
		[TestCase("ru", 5, PluralRules.Many)]
		[TestCase("ru", 11, PluralRules.Many)]
		[TestCase("ru", 12, PluralRules.Many)]
		[TestCase("ru", 21, PluralRules.One)]
		[TestCase("ru", 22, PluralRules.Few)]
		[TestCase("ru", 25, PluralRules.Many)]
		[TestCase("ru", 100, PluralRules.Many)]
		[TestCase("ru", 101, PluralRules.One)]
		[TestCase("ru", 111, PluralRules.Many)]
		[TestCase("ru", 0, PluralRules.Many)]
		[TestCase("uk", 3, PluralRules.Few)]
		[TestCase("uk", 11, PluralRules.Many)]
		[TestCase("pl", 1, PluralRules.One)]
		[TestCase("pl", 2, PluralRules.Few)]
		[TestCase("pl", 5, PluralRules.Many)]
		[TestCase("pl", 12, PluralRules.Many)]
		[TestCase("pl", 22, PluralRules.Few)]
		[TestCase("pl", 21, PluralRules.Many)]
		[TestCase("ja", 1, PluralRules.Other)]
		[TestCase("ko", 7, PluralRules.Other)]
		[TestCase("zh_cn", 1, PluralRules.Other)]
		[TestCase("zh_tw", 0, PluralRules.Other)]
		[TestCase("en", -1, PluralRules.One)]
		public void PluralRules_FollowTheCldrCategories(string locale, long count, string expected)
		{
			Assert.AreEqual(expected, PluralRules.Select(locale, count));
		}

		[Test]
		public void PluralRules_CoverEverySupportedLocale()
		{
			foreach (string locale in LocaleCodes.Supported)
			{
				Assert.DoesNotThrow(() => PluralRules.Select(locale, 3), locale);
			}

			Assert.Throws<ArgumentException>(() => PluralRules.Select("xx", 1));
		}

		[Test]
		public void PluralKeys_AreStableVariantSuffixes()
		{
			Assert.AreEqual("hud.days.one", PluralRules.KeyFor("hud.days", PluralRules.One));
			Assert.AreEqual("hud.days.few", PluralRules.KeyFor("hud.days", PluralRules.Few));
			Assert.AreEqual("hud.days.other", PluralRules.KeyFor("hud.days", PluralRules.Other));
		}

		private static TemplateCatalog DaysCatalog()
		{
			return new TemplateCatalog()
				.Add("en", "days.one", "{count} day")
				.Add("en", "days.other", "{count} days")
				.Add("ru", "days.one", "{count} день")
				.Add("ru", "days.few", "{count} дня")
				.Add("ru", "days.many", "{count} дней")
				.Add("ru", "days.other", "{count} дня")
				.Add("de", "days.other", "{count} Tage");
		}

		[Test]
		public void Plural_PicksVariantByLocaleAndFormatsCount()
		{
			TextService service = new TextService(DaysCatalog(), TextMode.Development, null, "ru");

			Assert.AreEqual("1 день", service.Plural("days", 1, null));
			Assert.AreEqual("3 дня", service.Plural("days", 3, null));
			Assert.AreEqual("5 дней", service.Plural("days", 5, null));
			Assert.AreEqual("21 день", service.Plural("days", 21, null));

			service.SetLanguage("en");

			Assert.AreEqual("1 day", service.Plural("days", 1, null));
			Assert.AreEqual("2 days", service.Plural("days", 2, null));
			Assert.AreEqual("1,000 days", service.Plural("days", 1000, null));
		}

		[Test]
		public void Plural_FallsBackToOtherVariantOfTheSameLocale()
		{
			TextService service = new TextService(DaysCatalog(), TextMode.Release, null, "de");

			Assert.AreEqual("1 Tage", service.Plural("days", 1, null));
			Assert.AreEqual("4 Tage", service.Plural("days", 4, null));
		}

		[Test]
		public void LanguageSwitch_ChangesOnlyTheRenderedLanguageAndRaisesOneEvent()
		{
			TemplateCatalog catalog = new TemplateCatalog()
				.Add("en", "hud.money", "Balance: {amount}")
				.Add("ru", "hud.money", "Баланс: {amount}");
			TextService service = new TextService(catalog, TextMode.Release, null, "en");
			TextArguments arguments = new TextArguments().Money("amount", Money.FromMinorUnits(123450));
			List<string> changes = new List<string>();
			service.LanguageChanged += changes.Add;

			string english = service.Format("hud.money", arguments);
			service.SetLanguage("ru");
			service.SetLanguage("ru");
			string russian = service.Format("hud.money", arguments);
			service.SetLanguage("en");

			Assert.AreEqual("Balance: $1,234.50", english);
			Assert.AreEqual("Баланс: 1" + NoBreakSpace + "234,50" + NoBreakSpace + "$", russian);
			Assert.AreEqual("Balance: $1,234.50", service.Format("hud.money", arguments));
			CollectionAssert.AreEqual(new[] { "ru", "en" }, changes);
		}

		[Test]
		public void LanguageSwitch_DoesNotTouchSimulationState()
		{
			TemplateCatalog catalog = LoadUiStrings();
			TextService service = new TextService(catalog, TextMode.Release, null, "en");
			GameDateTime before = GameCalendar.At(12345, GameDayOfWeek.Wednesday);
			Money balance = Money.FromUnits(500);
			System.Random random = new System.Random(2026);
			int expectedNext = new System.Random(2026).Next();

			foreach (string locale in LocaleCodes.Supported)
			{
				service.SetLanguage(locale);
				service.Format("hud.money", new TextArguments().Money("amount", balance));
				service.Format("hud.day", new TextArguments().Integer("day", before.Day));
			}

			service.SetLanguage(LocaleCodes.Pseudo);
			GameDateTime after = GameCalendar.At(12345, GameDayOfWeek.Wednesday);

			Assert.AreEqual(before.Tick, after.Tick);
			Assert.AreEqual(before.Day, after.Day);
			Assert.AreEqual(500_00, balance.MinorUnits);
			Assert.AreEqual(expectedNext, random.Next());
		}

		[Test]
		public void Development_MissingTranslationFallsBackToEnglishOnlyAndIsLoggedOnce()
		{
			TemplateCatalog catalog = new TemplateCatalog()
				.Add("en", "menu.new_game", "New life")
				.Add("fr", "menu.new_game", "Nouvelle vie");
			RecordingLog log = new RecordingLog();
			TextService service = new TextService(catalog, TextMode.Development, log.Record, "ru");

			Assert.AreEqual("New life", service.Get("menu.new_game"));
			Assert.AreEqual("New life", service.Get("menu.new_game"));
			CollectionAssert.AreEqual(new[] { "ru|menu.new_game|missing translation" }, log.Entries);
		}

		[Test]
		public void Development_MissingEverywhereShowsMarkedKeyAndLogs()
		{
			RecordingLog log = new RecordingLog();
			TextService service = new TextService(new TemplateCatalog(), TextMode.Development, log.Record, "en");

			Assert.AreEqual("[menu.ghost]", service.Get("menu.ghost"));
			Assert.AreEqual(1, log.Entries.Count);
		}

		[Test]
		public void Release_NeverShowsKeysAndNeverBorrowsAnotherLocale()
		{
			TemplateCatalog catalog = new TemplateCatalog()
				.Add("en", "menu.new_game", "New life")
				.Add("de", "menu.new_game", "Neues Leben");
			RecordingLog log = new RecordingLog();
			TextService service = new TextService(catalog, TextMode.Release, log.Record, "ru");

			Assert.AreEqual(string.Empty, service.Get("menu.new_game"));
			Assert.AreEqual(string.Empty, service.Format("menu.new_game", null));
			Assert.AreEqual(string.Empty, service.Get("menu.ghost"));
			Assert.AreEqual(2, log.Entries.Count);
		}

		[Test]
		public void InvalidFormat_IsLoggedAndNeverThrowsToTheCaller()
		{
			TemplateCatalog catalog = new TemplateCatalog().Add("en", "hud.day", "Day {day}");
			RecordingLog log = new RecordingLog();
			TextService development = new TextService(catalog, TextMode.Development, log.Record, "en");
			TextService release = new TextService(catalog, TextMode.Release, log.Record, "en");

			Assert.AreEqual("[hud.day]", development.Format("hud.day", new TextArguments()));
			Assert.AreEqual(string.Empty, release.Format("hud.day", new TextArguments()));
			Assert.AreEqual(2, log.Entries.Count);
			StringAssert.Contains("invalid format", log.Entries[0]);
		}

		[Test]
		public void Service_RejectsUnsupportedLanguagesAndEmptyKeys()
		{
			TemplateCatalog catalog = new TemplateCatalog().Add("en", "a", "A");

			Assert.Throws<ArgumentException>(() => new TextService(catalog, TextMode.Release, null, "xx"));

			TextService service = new TextService(catalog, TextMode.Release, null, "en");

			Assert.Throws<ArgumentException>(() => service.SetLanguage("xx"));
			Assert.Throws<ArgumentException>(() => service.Get(" "));
			Assert.AreEqual("A", service.Get("a"));
		}

		[Test]
		public void Catalog_RejectsDuplicatesUnsupportedLocalesAndEmptyTemplates()
		{
			TemplateCatalog catalog = new TemplateCatalog().Add("en", "a", "A");

			Assert.Throws<ArgumentException>(() => catalog.Add("en", "a", "B"));
			Assert.Throws<ArgumentException>(() => catalog.Add("xx", "b", "B"));
			Assert.Throws<ArgumentException>(() => catalog.Add("ru", "c", string.Empty));
			Assert.Throws<ArgumentException>(() => catalog.Add("ru", " ", "C"));
			Assert.AreEqual(1, catalog.Count);
		}

		[Test]
		public void Pseudo_RejectsNullTemplate()
		{
			Assert.Throws<ArgumentNullException>(() => TextService.ToPseudo(null));
		}

		[TestCase("Continue")]
		[TestCase("Load game")]
		[TestCase("Demo ends on a quiet evening, remember to save.")]
		public void Pseudo_ExpandsVisibleTextByAboutAThird(string english)
		{
			string pseudo = TextService.ToPseudo(english);
			double ratio = (double)(pseudo.Length - 2) / english.Length;

			Assert.GreaterOrEqual(ratio, 1.3);
			Assert.LessOrEqual(ratio, 1.45);
			Assert.AreEqual('[', pseudo[0]);
			Assert.AreEqual(']', pseudo[pseudo.Length - 1]);
			Assert.AreNotEqual(english, pseudo);
		}

		[Test]
		public void Pseudo_KeepsPlaceholdersIntactAndStillFormats()
		{
			TemplateCatalog catalog = new TemplateCatalog().Add("en", "hud.money", "Balance: {amount}");
			TextService service = new TextService(catalog, TextMode.Release, null, "pseudo");
			string text = service.Format("hud.money", new TextArguments().Money("amount", Money.FromUnits(5)));

			StringAssert.Contains("$5", text);
			StringAssert.DoesNotContain("{", text);
			Assert.AreNotEqual("Balance: $5", text);
			Assert.AreEqual("pseudo", service.Language);
		}

		[Test]
		public void Pseudo_ReportsMissingSourceText()
		{
			RecordingLog log = new RecordingLog();
			TextService service = new TextService(new TemplateCatalog(), TextMode.Development, log.Record, "pseudo");

			Assert.AreEqual("[ghost]", service.Get("ghost"));
			Assert.AreEqual(1, log.Entries.Count);
		}
	}
}
