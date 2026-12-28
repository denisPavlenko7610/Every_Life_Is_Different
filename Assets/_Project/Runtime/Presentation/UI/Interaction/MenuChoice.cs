using System;
using LifeSim.Gameplay.Actions;
using LifeSim.Presentation.Interaction;

namespace LifeSim.Presentation.UI.Interaction
{
	public sealed class MenuChoice
	{
		public MenuChoice(ActionCommand command, string title, Func<string> details, Func<ActionAvailability> kitchen)
		{
			Command = command;
			Title = title;
			Details = details;
			Kitchen = kitchen;
		}

		public ActionCommand Command { get; }

		public string Title { get; }

		public Func<string> Details { get; }

		public Func<ActionAvailability> Kitchen { get; }
	}
}
