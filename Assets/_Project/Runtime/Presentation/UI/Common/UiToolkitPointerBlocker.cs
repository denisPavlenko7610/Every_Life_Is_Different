using System.Collections.Generic;
using LifeSim.Presentation.Input;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Common
{
	public sealed class UiToolkitPointerBlocker : IPointerBlocker
	{
		private readonly List<UIDocument> _documents = new List<UIDocument>();

		public UiToolkitPointerBlocker(UIDocument document)
		{
			Register(document);
		}

		public bool IsTextInputFocused
		{
			get
			{
				foreach (UIDocument document in _documents)
				{
					VisualElement focused = document != null
						? document.rootVisualElement?.focusController?.focusedElement as VisualElement : null;

					for (VisualElement element = focused; element != null; element = element.parent)
					{
						if (element is TextField)
						{
							return true;
						}
					}
				}

				return false;
			}
		}

		public bool IsKeyboardControlFocused
		{
			get
			{
				foreach (UIDocument document in _documents)
				{
					VisualElement focused = document != null
						? document.rootVisualElement?.focusController?.focusedElement as VisualElement : null;

					for (VisualElement element = focused; element != null; element = element.parent)
					{
						if (element.focusable)
						{
							return true;
						}
					}
				}

				return false;
			}
		}

		public void Register(UIDocument document)
		{
			if (document != null && !_documents.Contains(document))
			{
				_documents.Add(document);
			}
		}

		public void Unregister(UIDocument document)
		{
			_documents.Remove(document);
		}

		public bool IsPointerOverUi(float screenX, float screenY)
		{
			Vector2 topLeft = new Vector2(screenX, Screen.height - screenY);

			foreach (UIDocument document in _documents)
			{
				VisualElement root = document != null && document.isActiveAndEnabled ? document.rootVisualElement : null;
				IPanel panel = root?.panel;

				if (panel == null)
				{
					continue;
				}

				VisualElement picked = panel.Pick(RuntimePanelUtils.ScreenToPanel(panel, topLeft));

				if (picked != null && picked.pickingMode == PickingMode.Position && ContainsInteractiveElement(picked))
				{
					return true;
				}
			}

			return false;
		}

		private bool ContainsInteractiveElement(VisualElement picked)
		{
			bool insideDocument = false;

			foreach (UIDocument document in _documents)
			{
				VisualElement root = document != null ? document.rootVisualElement : null;

				if (root == picked)
				{
					return false;
				}

				insideDocument |= root != null && root.Contains(picked);
			}

			return insideDocument;
		}
	}
}
