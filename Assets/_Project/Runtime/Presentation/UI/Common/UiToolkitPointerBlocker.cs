using LifeSim.Presentation.Input;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Common
{
	public sealed class UiToolkitPointerBlocker : IPointerBlocker
	{
		private readonly UIDocument _document;

		public UiToolkitPointerBlocker(UIDocument document)
		{
			_document = document;
		}

		public bool IsPointerOverUi(float screenX, float screenY)
		{
			VisualElement root = _document != null ? _document.rootVisualElement : null;
			IPanel panel = root?.panel;

			if (panel == null)
			{
				return false;
			}

			Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenX, Screen.height - screenY));
			VisualElement picked = panel.Pick(panelPosition);

			return picked != null && picked != root && picked.pickingMode == PickingMode.Position;
		}
	}
}
