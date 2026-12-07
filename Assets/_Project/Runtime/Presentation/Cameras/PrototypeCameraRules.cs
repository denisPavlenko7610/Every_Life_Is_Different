using UnityEngine;

namespace LifeSim.Presentation.Cameras
{
	public static class PrototypeCameraRules
	{
		public const float FullCircleDegrees = 360f;
		public const float NormalizedScrollThresholdShare = 0.25f;

		public static float ScrollToNotches(float rawScroll, float rawUnitsPerNotch)
		{
			if (Mathf.Abs(rawScroll) >= rawUnitsPerNotch * NormalizedScrollThresholdShare)
			{
				return rawScroll / rawUnitsPerNotch;
			}

			return rawScroll;
		}

		public static float ZoomBy(float size, float notches, float sensitivity, float minSize, float maxSize)
		{
			float next = size * Mathf.Exp(-notches * sensitivity);

			return Mathf.Clamp(next, minSize, maxSize);
		}

		public static float ClampPitch(float pitch, float minPitch, float maxPitch)
		{
			return Mathf.Clamp(pitch, minPitch, maxPitch);
		}

		public static float WrapYaw(float yaw)
		{
			return Mathf.Repeat(yaw, FullCircleDegrees);
		}

		public static Vector3 PanDelta(float yaw, Vector2 input, float speed, float orthographicSize, float deltaTime)
		{
			if (input.sqrMagnitude > 1f)
			{
				input.Normalize();
			}

			Vector3 direction = Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y);

			return direction * (speed * orthographicSize * deltaTime);
		}

		public static Vector3 ClampPivot(Vector3 pivot, Bounds limits)
		{
			Vector3 min = limits.min;
			Vector3 max = limits.max;

			return new Vector3(Mathf.Clamp(pivot.x, min.x, max.x), pivot.y, Mathf.Clamp(pivot.z, min.z, max.z));
		}

		public static CameraPose Orbit(CameraPose pose, Vector2 pointerDelta, float degreesPerPixel, float minPitch, float maxPitch)
		{
			pose.Yaw = WrapYaw(pose.Yaw + pointerDelta.x * degreesPerPixel);
			pose.Pitch = ClampPitch(pose.Pitch - pointerDelta.y * degreesPerPixel, minPitch, maxPitch);

			return pose;
		}

		public static CameraPose Smooth(CameraPose current, CameraPose target, float smoothTime, float deltaTime)
		{
			if (smoothTime <= 0f)
			{
				return target;
			}

			float share = 1f - Mathf.Exp(-deltaTime / smoothTime);

			return new CameraPose(
				Vector3.Lerp(current.Pivot, target.Pivot, share),
				Mathf.LerpAngle(current.Yaw, target.Yaw, share),
				Mathf.Lerp(current.Pitch, target.Pitch, share),
				Mathf.Lerp(current.OrthographicSize, target.OrthographicSize, share)
			);
		}
	}
}
