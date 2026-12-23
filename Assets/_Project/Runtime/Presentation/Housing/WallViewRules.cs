using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public enum WallView
	{
		Cut,
		Down,
		Whole
	}

	public static class WallViewRules
	{
		public const float MaxIndoorViewSize = 26f;
		public const float HouseMargin = 2.5f;

		private const float LowerAbove = 0.3f;
		private const float RaiseBelow = 0.15f;
		private const int ViewCount = 3;

		public static WallView Next(WallView view)
		{
			return (WallView)(((int)view + 1) % ViewCount);
		}

		public static bool ShowsInterior(Rect footprint, Vector2 pivot, float viewSize, bool townOverview)
		{
			return !townOverview && viewSize <= MaxIndoorViewSize
				&& pivot.x >= footprint.xMin - HouseMargin && pivot.x <= footprint.xMax + HouseMargin
				&& pivot.y >= footprint.yMin - HouseMargin && pivot.y <= footprint.yMax + HouseMargin;
		}

		public static bool IsLowered(WallView view, Vector3 outward, Vector3 viewForward, bool wasLowered)
		{
			if (view != WallView.Cut || outward == Vector3.zero)
			{
				return view != WallView.Whole;
			}

			Vector3 heading = Vector3.ProjectOnPlane(viewForward, Vector3.up).normalized;
			float facing = -Vector3.Dot(outward, heading);

			return facing > (wasLowered ? RaiseBelow : LowerAbove);
		}
	}
}
