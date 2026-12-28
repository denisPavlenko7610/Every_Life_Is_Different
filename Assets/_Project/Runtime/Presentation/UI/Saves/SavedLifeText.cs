using System.Globalization;
using LifeSim.Application.Session;
using LifeSim.Application.Text;

namespace LifeSim.Presentation.UI.Saves
{
	public static class SavedLifeText
	{
		public const string PlaceKey = "map.city.town_willowbrook";

		private const string DayKey = "hud.day";
		private const string DayArgument = "day";
		private const string TimeArgument = "time";
		private const string Separator = " · ";
		private const string SavedFormat = "g";

		public static string GameTimeOf(TextService text, SavedLife life)
		{
			string day = text.Format(DayKey, new TextArguments().Integer(DayArgument, life.GameTime.Day + 1));

			return day + Separator + text.FormatValue(TimeArgument, new TextArguments().Time(TimeArgument, life.GameTime));
		}

		public static string SavedAtOf(TextService text, SavedLife life)
		{
			CultureInfo culture = text.Language == LocaleCodes.Pseudo
				? CultureInfo.InvariantCulture
				: CultureInfo.GetCultureInfo(text.Language.Replace('_', '-'));

			return text.Get(PlaceKey) + Separator + life.SavedAtUtc.ToLocalTime().ToString(SavedFormat, culture);
		}
	}
}
