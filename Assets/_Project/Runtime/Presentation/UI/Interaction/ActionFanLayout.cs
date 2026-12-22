using UnityEngine;

namespace LifeSim.Presentation.UI.Interaction
{
	public static class ActionFanLayout
	{
		public const int MinimumFanEntries = 3;
		public const int MaximumFanEntries = 6;
		public const float ArcDepth = 48f;

		public static float ArcOffset(int index, int count)
		{
			if (count < MinimumFanEntries || count > MaximumFanEntries || index < 0 || index >= count)
			{
				return 0f;
			}

			return ArcDepth * Mathf.Sin(Mathf.PI * index / (count - 1));
		}

		public static bool OpensLeft(float anchorX, float menuWidth, float gap, float margin, float panelWidth)
		{
			bool fitsRight = anchorX + gap + menuWidth + margin <= panelWidth;
			bool fitsLeft = anchorX - gap - menuWidth - margin >= 0f;

			return !fitsRight && fitsLeft;
		}

		public static Vector2 Place(Vector2 anchor, Vector2 menuSize, Vector2 panelSize, float gap, float margin)
		{
			bool opensLeft = OpensLeft(anchor.x, menuSize.x, gap, margin, panelSize.x);
			float left = opensLeft ? anchor.x - gap - menuSize.x : anchor.x + gap;
			float top = anchor.y - menuSize.y * 0.5f;

			return new Vector2(ClampInside(left, menuSize.x, panelSize.x, margin), ClampInside(top, menuSize.y, panelSize.y, margin));
		}

		private static float ClampInside(float start, float length, float available, float margin)
		{
			return Mathf.Clamp(start, margin, Mathf.Max(margin, available - length - margin));
		}
	}
}
