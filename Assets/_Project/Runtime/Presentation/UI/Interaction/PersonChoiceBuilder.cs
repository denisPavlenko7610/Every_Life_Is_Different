using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Presentation.UI.HUD;

namespace LifeSim.Presentation.UI.Interaction
{
	public sealed class PersonChoiceBuilder
	{
		private const string ActionTextGroup = "action";
		private const string BusyKey = "error.person_busy";
		private const string BusyHintKey = "hint.person_busy";
		private const string MetaSeparator = "  ";

		private readonly TextService _text;
		private readonly GameSession _session;
		private readonly ActionMenuTexts _texts;

		public PersonChoiceBuilder(TextService text, GameSession session, ActionMenuTexts texts)
		{
			_text = text;
			_session = session;
			_texts = texts;
		}

		public string NameOf(string actorId)
		{
			return ActorNames.DisplayName(_text, _session.Characters.All, _session.Characters.Get(actorId));
		}

		public List<MenuChoice> For(string targetActorId)
		{
			List<MenuChoice> choices = new List<MenuChoice>();

			foreach (ActionCommand command in _session.SocialActions.CreatePlayerChoices(_session.ControlledActorId, targetActorId))
			{
				string title = _text.Get(ContentTextKeys.Name(ActionTextGroup, command.ActionId));
				choices.Add(new MenuChoice(command, title, () => DetailsOf(command), () => AvailabilityOf(command)));
			}

			return choices;
		}

		public ActionAvailability AvailabilityOf(ActionCommand command)
		{
			bool interrupts = false;

			foreach (string targetActorId in command.SocialRequest.TargetActorIds)
			{
				if (_session.Queue.Partners.IsBusy(targetActorId, command.ActorId))
				{
					return new ActionAvailability(BusyKey, BusyHintKey);
				}

				interrupts |= _session.Queue.Partners.IsInterruptible(targetActorId);
			}

			return interrupts ? ActionAvailability.Available : ActionAvailability.For(_session.Actions.Validate(command));
		}

		private string DetailsOf(ActionCommand command)
		{
			string duration = _texts.DurationOf(command.ActionId);
			IReadOnlyList<string> targets = command.SocialRequest.TargetActorIds;

			return targets.Count > 1 ? NameOf(targets[1]) + MetaSeparator + duration : duration;
		}
	}
}
