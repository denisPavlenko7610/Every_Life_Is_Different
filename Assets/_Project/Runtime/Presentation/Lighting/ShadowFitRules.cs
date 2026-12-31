using UnityEngine;

namespace LifeSim.Presentation.Lighting
{
	public static class ShadowFitRules
	{
		public const float MinDistance = 15f;
		public const float MaxDistance = 1200f;

		private const float DistanceStep = 1.12f;
		private const float FadeMargin = 1.12f;
		private const float SmallestRayPitch = 8f;
		private const float SteepestRayPitch = 90f;
		private const int CascadesWithEmptyFirst = 3;

		public static ShadowFit For(float cameraHeight, float pitch, float fieldOfView, float aspect, int cascadeCount)
		{
			float halfAngle = fieldOfView * 0.5f;
			float vertical = Mathf.Tan(halfAngle * Mathf.Deg2Rad);
			float horizontal = vertical * aspect;
			float farDepth = GroundDepth(cameraHeight, pitch - halfAngle, halfAngle);
			float nearDepth = GroundDepth(cameraHeight, pitch + halfAngle, halfAngle);
			float farthest = farDepth * Mathf.Sqrt(1f + vertical * vertical + horizontal * horizontal) * FadeMargin;
			float distance = Mathf.Clamp(RoundUp(farthest), MinDistance, MaxDistance);
			float near = Mathf.Clamp01(nearDepth / distance);

			if (cascadeCount < CascadesWithEmptyFirst)
			{
				float middle = (near + 1f) * 0.5f;

				return new ShadowFit(distance, middle, middle, middle);
			}

			float step = (1f - near) / (cascadeCount - 1);

			return new ShadowFit(distance, near, near + step, near + step * 2f);
		}

		private static float GroundDepth(float cameraHeight, float rayPitch, float halfAngle)
		{
			float pitch = Mathf.Clamp(rayPitch, SmallestRayPitch, SteepestRayPitch);

			return cameraHeight / Mathf.Sin(pitch * Mathf.Deg2Rad) * Mathf.Cos(halfAngle * Mathf.Deg2Rad);
		}

		private static float RoundUp(float distance)
		{
			float steps = Mathf.Ceil(Mathf.Log(Mathf.Max(distance, MinDistance) / MinDistance, DistanceStep));

			return MinDistance * Mathf.Pow(DistanceStep, steps);
		}
	}
}
