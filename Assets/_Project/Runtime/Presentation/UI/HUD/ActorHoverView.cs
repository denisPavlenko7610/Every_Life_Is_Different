using System;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Presentation.UI.Common;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.HUD
{
	public sealed class ActorHoverView : IDisposable
	{
		public const string ElementName = "actor-hover";

		private const string TooltipClass = "ui-tooltip";
		private const string HiddenClass = "hidden";
		private const string ActionTextGroup = "action";
		private const string ApproachKey = "status.approach";
		private const string ActionArgumentName = "action";
		private const float GapPixels = 6f;
		private const float MarginPixels = 12f;

		private readonly Label _bubble;

		public ActorHoverView(VisualElement layer)
		{
			_bubble = new Label { name = ElementName, pickingMode = PickingMode.Ignore };
			_bubble.AddToClassList(TooltipClass);
			_bubble.AddToClassList(HiddenClass);
			_bubble.style.position = Position.Absolute;
			_bubble.style.unityTextAlign = TextAnchor.MiddleCenter;
			layer.Add(_bubble);
		}

		public bool IsVisible => !_bubble.ClassListContains(HiddenClass);

		public string Text => IsVisible ? _bubble.text : null;

		public void Show(TextService text, GameSession session, Character character, Vector2 anchor)
		{
			string name = ActorNames.DisplayName(text, session.Characters.All, character);
			ActionExecution execution = session.Actions.CurrentOf(character.Id);
			_bubble.text = execution == null ? name : name + "\n" + ActionText(text, execution);
			_bubble.RemoveFromClassList(HiddenClass);
			Place(anchor);
		}

		public void Hide()
		{
			_bubble.AddToClassList(HiddenClass);
		}

		public void Dispose()
		{
			_bubble.RemoveFromHierarchy();
		}

		private static string ActionText(TextService text, ActionExecution execution)
		{
			string action = text.Get(ContentTextKeys.Name(ActionTextGroup, execution.Command.ActionId));

			return execution.Stage == ActionStage.Approach
				? text.Format(ApproachKey, new TextArguments().Text(ActionArgumentName, action))
				: action;
		}

		private void Place(Vector2 anchor)
		{
			Vector2 size = _bubble.layout.size;

			if (float.IsNaN(size.x) || float.IsNaN(size.y))
			{
				size = Vector2.zero;
			}

			Vector2 position = TooltipLayout.Place(new Rect(anchor, Vector2.zero), size, _bubble.parent.layout.size, GapPixels, MarginPixels);
			_bubble.style.left = position.x;
			_bubble.style.top = position.y;
		}
	}
}
