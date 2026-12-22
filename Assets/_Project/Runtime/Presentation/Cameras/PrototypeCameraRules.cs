using UnityEngine;

namespace LifeSim.Presentation.Cameras
{
	public static class PrototypeCameraRules
	{
		public const float FullCircleDegrees = 360f;
		public const float NormalizedScrollThresholdShare = 0.25f;
		private const float TownEdgeMargin = 12f;
		private const float NearClipDistanceShare = 0.05f;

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

		public static Vector3 PanDelta(float yaw, Vector2 input, float speed, float viewSize, float deltaTime)
		{
			if (input.sqrMagnitude > 1f)
			{
				input.Normalize();
			}

			Vector3 direction = Quaternion.Euler(0f, yaw, 0f) * new Vector3(input.x, 0f, input.y);

			return direction * (speed * viewSize * deltaTime);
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

		public static float Distance(float viewSize, float fieldOfView)
		{
			return viewSize / HalfAngleTangent(fieldOfView);
		}

		public static float NearClip(float distance, float minimumNearClip)
		{
			return Mathf.Max(minimumNearClip, distance * NearClipDistanceShare);
		}

		public static Vector3 GroundOffset(CameraPose pose, float fieldOfView, float aspect, Vector2 centeredViewport)
		{
			float tangent = HalfAngleTangent(fieldOfView);
			float distance = Distance(pose.ViewSize, fieldOfView);
			float sine = Mathf.Sin(pose.Pitch * Mathf.Deg2Rad);
			float cosine = Mathf.Cos(pose.Pitch * Mathf.Deg2Rad);
			float vertical = centeredViewport.y * tangent;
			float rayLength = distance * sine / (sine - vertical * cosine);
			float side = rayLength * centeredViewport.x * tangent * aspect;
			float forward = rayLength * (cosine + vertical * sine) - distance * cosine;

			return Quaternion.Euler(0f, pose.Yaw, 0f) * new Vector3(side, 0f, forward);
		}

		public static float FitSize(Bounds bounds, float yaw, float pitch, float fieldOfView, float aspect, float padding)
		{
			Quaternion inverse = Quaternion.Inverse(Quaternion.Euler(pitch, yaw, 0f));
			float tangent = HalfAngleTangent(fieldOfView);
			Vector3 extents = bounds.extents;
			float size = 0f;

			for (int corner = 0; corner < 8; corner++)
			{
				Vector3 offset = inverse * new Vector3(
					(corner & 1) == 0 ? -extents.x : extents.x,
					(corner & 2) == 0 ? -extents.y : extents.y,
					(corner & 4) == 0 ? -extents.z : extents.z);
				float required = Mathf.Max(Mathf.Abs(offset.y), Mathf.Abs(offset.x) / aspect) - offset.z * tangent;
				size = Mathf.Max(size, required);
			}

			return size * padding;
		}

		public static Vector3 ClampTownPivot(CameraPose pose, Bounds bounds, float aspect)
		{
			float side = pose.ViewSize * aspect;
			float forward = pose.ViewSize / Mathf.Sin(pose.Pitch * Mathf.Deg2Rad);
			float sine = Mathf.Abs(Mathf.Sin(pose.Yaw * Mathf.Deg2Rad));
			float cosine = Mathf.Abs(Mathf.Cos(pose.Yaw * Mathf.Deg2Rad));
			Vector3 reach = new Vector3(side * cosine + forward * sine, 0f, side * sine + forward * cosine);
			Vector3 extent = bounds.extents;
			extent.x = Mathf.Clamp(extent.x - reach.x + TownEdgeMargin, 0f, extent.x);
			extent.z = Mathf.Clamp(extent.z - reach.z + TownEdgeMargin, 0f, extent.z);

			return ClampPivot(pose.Pivot, new Bounds(bounds.center, extent * 2f));
		}

		private static float HalfAngleTangent(float fieldOfView)
		{
			return Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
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
				Mathf.Lerp(current.ViewSize, target.ViewSize, share)
			);
		}
	}
}
