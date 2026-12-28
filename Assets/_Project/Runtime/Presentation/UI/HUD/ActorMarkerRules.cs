using System;
using LifeSim.Gameplay.Needs;
using UnityEngine;

namespace LifeSim.Presentation.UI.HUD
{
	public enum ActorMarkerState
	{
		Calm,
		Happy,
		Warning,
		Critical,
		Asleep
	}

	public static class ActorMarkerRules
	{
		public const float MinimumRadius = 10f;
		public const float MaximumRadius = 17f;
		public const float NaturalRadiusMeters = 0.068f;
		private const float HeadTopMeters = 0.2f;
		private const float HeadRadiusMeters = 0.1f;
		private const float GapRadii = 2.2f;
		private const float MinimumVisibleShare = 0.25f;
		private const decimal HappyPoints = 70m;

		public static ActorMarkerState StateOf(NeedsState needs, bool isAsleep)
		{
			if (needs == null)
			{
				throw new ArgumentNullException(nameof(needs));
			}

			if (isAsleep)
			{
				return ActorMarkerState.Asleep;
			}

			bool hasWarning = false;
			bool allHigh = true;

			for (int index = 0; index < NeedKinds.Count; index++)
			{
				NeedKind need = (NeedKind)index;
				NeedLevel level = needs.LevelOf(need);

				if (level == NeedLevel.Critical)
				{
					return ActorMarkerState.Critical;
				}

				hasWarning |= level == NeedLevel.Warning;
				allHigh &= needs.PointsOf(need) >= HappyPoints;
			}

			if (hasWarning)
			{
				return ActorMarkerState.Warning;
			}

			return allHigh ? ActorMarkerState.Happy : ActorMarkerState.Calm;
		}

		public static float WorldRadius(float worldUnitsPerPixel)
		{
			return Radius(NaturalRadiusMeters / worldUnitsPerPixel) * worldUnitsPerPixel;
		}

		public static float Lift(float radius, float cameraPitchDegrees)
		{
			float pitch = cameraPitchDegrees * Mathf.Deg2Rad;
			float visibleShare = Mathf.Max(MinimumVisibleShare, Mathf.Cos(pitch));

			return HeadTopMeters + (HeadRadiusMeters * Mathf.Sin(pitch) + radius * GapRadii) / visibleShare;
		}

		public static float Radius(float projectedRadius)
		{
			return Mathf.Clamp(projectedRadius, MinimumRadius, MaximumRadius);
		}
	}
}
