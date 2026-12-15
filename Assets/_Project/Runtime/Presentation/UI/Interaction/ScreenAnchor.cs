using UnityEngine;

namespace LifeSim.Presentation.UI.Interaction
{
	public static class ScreenAnchor
	{
		public const float MinRadius = 4f;

		public static bool IsOnScreen(Vector3 screenPoint, float screenWidth, float screenHeight)
		{
			return screenPoint.z > 0f
				&& screenPoint.x >= 0f && screenPoint.x <= screenWidth
				&& screenPoint.y >= 0f && screenPoint.y <= screenHeight;
		}

		public static Rect Ellipse(Vector2 center, Vector2 side, Vector2 depth)
		{
			float radiusX = Mathf.Max(Vector2.Distance(center, side), MinRadius);
			float radiusY = Mathf.Max(Mathf.Abs(depth.y - center.y), MinRadius);

			return new Rect(center.x - radiusX, center.y - radiusY, radiusX * 2f, radiusY * 2f);
		}
	}
}
