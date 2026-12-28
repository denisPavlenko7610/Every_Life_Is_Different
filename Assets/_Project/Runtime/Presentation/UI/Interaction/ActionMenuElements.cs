using System;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Common;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Interaction
{
	public static class ActionMenuElements
	{
		public const string MetaClass = "menu__meta";

		public static VisualElement Pill(ActionDefinitionAsset action, string title, string details, Action clicked)
		{
			VisualElement entry = new VisualElement();
			entry.AddToClassList("menu__entry");
			Button button = new Button(clicked);
			button.AddToClassList("button");
			button.AddToClassList("menu__pill");
			VisualElement icon = ActionIcon.Create();
			ActionIcon.Show(icon, action.Id);
			button.Add(icon);
			VisualElement texts = new VisualElement { pickingMode = PickingMode.Ignore };
			texts.AddToClassList("menu__texts");
			Label label = new Label(title) { pickingMode = PickingMode.Ignore };
			label.AddToClassList("menu__label");
			texts.Add(label);
			Label meta = new Label(details) { pickingMode = PickingMode.Ignore };
			meta.AddToClassList(MetaClass);
			texts.Add(meta);
			button.Add(texts);
			entry.Add(button);

			return entry;
		}

		public static Label Note(string text)
		{
			Label note = new Label(text);
			note.AddToClassList(MetaClass);

			return note;
		}

		public static void ApplyAvailability(VisualElement entry, ActionAvailability availability, TextService text)
		{
			entry.Q<Button>().SetEnabled(availability.IsAvailable);
			entry.EnableInClassList("menu__entry--disabled", !availability.IsAvailable);
			Label reason = entry.Q<Label>(className: "menu__reason");

			if (availability.IsAvailable)
			{
				reason?.RemoveFromHierarchy();

				return;
			}

			if (reason == null)
			{
				reason = new Label { pickingMode = PickingMode.Ignore };
				reason.AddToClassList("menu__reason");
				entry.Q(className: "menu__texts").Add(reason);
			}

			reason.text = ActionMessages.Compose(text, availability.ReasonKey, availability.HintKey);
		}
	}
}
