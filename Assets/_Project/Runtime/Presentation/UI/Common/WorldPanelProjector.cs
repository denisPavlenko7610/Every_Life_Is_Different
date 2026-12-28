using LifeSim.Presentation.UI.Interaction;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Common
{
	public sealed class WorldPanelProjector
	{
		private const string HiddenClass = "hidden";

		public Camera Camera { get; set; }

		public VisualElement Root { get; set; }

		public bool TryProject(Vector3 world, out Vector2 panelPosition)
		{
			panelPosition = Vector2.zero;

			if (Camera == null || Root?.panel == null)
			{
				return false;
			}

			Vector3 screen = Camera.WorldToScreenPoint(world);

			if (!ScreenAnchor.IsOnScreen(screen, Screen.width, Screen.height))
			{
				return false;
			}

			panelPosition = ScreenToPanel(new Vector2(screen.x, screen.y));

			return true;
		}

		public Vector2 ScreenToPanel(Vector2 screenPosition)
		{
			return RuntimePanelUtils.ScreenToPanel(Root.panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
		}

		public bool PlaceMarker(VisualElement marker, Vector3 world, float radiusMeters)
		{
			if (marker == null || Camera == null)
			{
				return false;
			}

			Vector3 depthAxis = Vector3.ProjectOnPlane(Camera.transform.forward, Vector3.up).normalized;

			if (!TryProject(world, out Vector2 center)
				|| !TryProject(world + Camera.transform.right * radiusMeters, out Vector2 side)
				|| !TryProject(world + depthAxis * radiusMeters, out Vector2 depth))
			{
				marker.AddToClassList(HiddenClass);

				return false;
			}

			Rect ellipse = ScreenAnchor.Ellipse(center, side, depth);
			marker.style.left = ellipse.x;
			marker.style.top = ellipse.y;
			marker.style.width = ellipse.width;
			marker.style.height = ellipse.height;
			marker.RemoveFromClassList(HiddenClass);

			return true;
		}
	}
}
