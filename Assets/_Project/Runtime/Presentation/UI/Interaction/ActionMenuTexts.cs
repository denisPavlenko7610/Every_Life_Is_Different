using LifeSim.Application.Text;
using LifeSim.Gameplay.Content;
using LifeSim.Presentation.Interaction;

namespace LifeSim.Presentation.UI.Interaction
{
	public sealed class ActionMenuTexts
	{
		private const string DurationKey = "menu.duration";
		private const string CostKey = "menu.cost";
		private const string MinutesKey = "time.duration.minutes";
		private const string HoursKey = "time.duration.hours";
		private const string HoursMinutesKey = "time.duration.hours_minutes";
		private const string DurationArgument = "duration";
		private const string AmountArgument = "amount";
		private const string MinutesArgument = "minutes";
		private const string HoursArgument = "hours";
		private const string CostSeparator = "  ";
		private const int MinutesPerHour = 60;

		private readonly TextService _text;
		private readonly GameDataCatalog _catalog;

		public ActionMenuTexts(TextService text, GameDataCatalog catalog)
		{
			_text = text;
			_catalog = catalog;
		}

		public string Meta(ActionDefinitionAsset action)
		{
			int minutes = _catalog.TryGetAction(action.Id, out ActionDefinition definition) ? definition.Minutes : 0;
			string text = Duration(minutes);

			if (action.Cost.IsPositive)
			{
				text += CostSeparator + _text.Format(CostKey, new TextArguments().Money(AmountArgument, action.Cost));
			}

			return text;
		}

		public string DurationOf(string actionId)
		{
			return Duration(_catalog.TryGetAction(actionId, out ActionDefinition definition) ? definition.Minutes : 0);
		}

		public string Duration(int totalMinutes)
		{
			return _text.Format(DurationKey, new TextArguments().Text(DurationArgument, Span(totalMinutes)));
		}

		private string Span(int totalMinutes)
		{
			int hours = totalMinutes / MinutesPerHour;
			int minutes = totalMinutes % MinutesPerHour;

			if (hours == 0)
			{
				return _text.Format(MinutesKey, new TextArguments().Integer(MinutesArgument, minutes));
			}

			if (minutes == 0)
			{
				return _text.Format(HoursKey, new TextArguments().Integer(HoursArgument, hours));
			}

			return _text.Format(HoursMinutesKey, new TextArguments().Integer(HoursArgument, hours).Integer(MinutesArgument, minutes));
		}
	}
}
