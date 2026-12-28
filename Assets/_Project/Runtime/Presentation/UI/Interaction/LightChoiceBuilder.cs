using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Interaction;

namespace LifeSim.Presentation.UI.Interaction
{
	public sealed class LightChoiceBuilder
	{
		private const string OnKey = "lamp.turn_on";
		private const string OffKey = "lamp.turn_off";
		private const string AutoKey = "lamp.auto";

		private static readonly (HomeLightMode Mode, string Key)[] Modes =
		{
			(HomeLightMode.On, OnKey),
			(HomeLightMode.Off, OffKey),
			(HomeLightMode.Auto, AutoKey)
		};

		private readonly TextService _text;
		private readonly GameSession _session;
		private readonly ActionMenuTexts _texts;

		public LightChoiceBuilder(TextService text, GameSession session, ActionMenuTexts texts)
		{
			_text = text;
			_session = session;
			_texts = texts;
		}

		public List<MenuChoice> For(InteractionPoint point, ActionDefinitionAsset action)
		{
			List<MenuChoice> choices = new List<MenuChoice>();

			if (!_session.TryGetLight(point.TargetId, out HomeLightMode current))
			{
				return choices;
			}

			ActionCommand plain = InteractionRequests.Command(_session.ControlledActorId, point, action);

			foreach ((HomeLightMode Mode, string Key) mode in Modes)
			{
				if (mode.Mode != current)
				{
					ActionCommand command = new ActionCommand(plain.ActorId, plain.Reservations, plain.ActionId, null, null, light: mode.Mode);
					choices.Add(new MenuChoice(command, _text.Get(mode.Key), () => _texts.Meta(action), () => ActionAvailability.For(ActionFailure.None)));
				}
			}

			return choices;
		}
	}
}
