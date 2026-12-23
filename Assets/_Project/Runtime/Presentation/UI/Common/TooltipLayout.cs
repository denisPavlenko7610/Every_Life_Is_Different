using UnityEngine;

namespace LifeSim.Presentation.UI.Common
{
	public static class TooltipLayout
	{
		public static Vector2 Place(Rect target, Vector2 size, Vector2 panelSize, float gap, float margin)
		{
			float left = target.center.x - size.x * 0.5f;
			float above = target.yMin - gap - size.y;
			float top = above >= margin ? above : target.yMax + gap;

			return new Vector2(ClampInside(left, size.x, panelSize.x, margin), ClampInside(top, size.y, panelSize.y, margin));
		}

		private static float ClampInside(float start, float length, float available, float margin)
		{
			return Mathf.Clamp(start, margin, Mathf.Max(margin, available - length - margin));
		}
	}
}
