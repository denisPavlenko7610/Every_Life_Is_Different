using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Common
{
	public static class ActionIcon
	{
		private const string RootClass = "action-icon";
		private const string GlyphClass = "action-icon__glyph";
		private const string ActionClassPrefix = "action-icon--";

		public static VisualElement Create()
		{
			VisualElement icon = new VisualElement { pickingMode = PickingMode.Ignore };
			icon.AddToClassList(RootClass);
			VisualElement glyph = new VisualElement { pickingMode = PickingMode.Ignore };
			glyph.AddToClassList(GlyphClass);
			icon.Add(glyph);

			return icon;
		}

		public static void Show(VisualElement icon, string actionId)
		{
			string current = icon.userData as string;

			if (current == actionId)
			{
				return;
			}

			if (current != null)
			{
				icon.RemoveFromClassList(ActionClassPrefix + current);
			}

			icon.userData = actionId;

			if (actionId != null)
			{
				icon.AddToClassList(ActionClassPrefix + actionId);
			}
		}
	}
}
