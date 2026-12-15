using UnityEngine;

namespace LifeSim.Presentation.Cameras
{
	public static class PrototypeCameraRules
	{
		public const float FullCircleDegrees = 360f;
		public const float NormalizedScrollThresholdShare = 0.25f;
		private const float TownEdgeMargin = 12f;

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

		public static Vector3 GroundOffset(CameraPose pose, float aspect, Vector2 centeredViewport)
		{
			Quaternion yaw = Quaternion.Euler(0f, pose.Yaw, 0f);
			float depth = pose.OrthographicSize / Mathf.Sin(pose.Pitch * Mathf.Deg2Rad);
			return yaw * new Vector3(centeredViewport.x * pose.OrthographicSize * aspect, 0f, centeredViewport.y * depth);
		}

		public static float FitSize(Bounds bounds, float yaw, float pitch, float aspect, float padding)
		{
			Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
			Vector3 right = rotation * Vector3.right;
			Vector3 up = rotation * Vector3.up;
			return Mathf.Max(ProjectionExtent(bounds.extents, up), ProjectionExtent(bounds.extents, right) / aspect) * padding;
		}

		public static Vector3 ClampTownPivot(CameraPose pose, Bounds bounds, float aspect)
		{
			Vector3 first = GroundOffset(pose, aspect, Vector2.one);
			Vector3 second = GroundOffset(pose, aspect, new Vector2(1f, -1f));
			Vector3 extent = bounds.extents;
			extent.x = Mathf.Clamp(extent.x - Mathf.Max(Mathf.Abs(first.x), Mathf.Abs(second.x)) + TownEdgeMargin, 0f, extent.x);
			extent.z = Mathf.Clamp(extent.z - Mathf.Max(Mathf.Abs(first.z), Mathf.Abs(second.z)) + TownEdgeMargin, 0f, extent.z);
			return ClampPivot(pose.Pivot, new Bounds(bounds.center, extent * 2f));
		}

		private static float ProjectionExtent(Vector3 extent, Vector3 axis)
		{
			return Mathf.Abs(axis.x) * extent.x + Mathf.Abs(axis.y) * extent.y + Mathf.Abs(axis.z) * extent.z;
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
