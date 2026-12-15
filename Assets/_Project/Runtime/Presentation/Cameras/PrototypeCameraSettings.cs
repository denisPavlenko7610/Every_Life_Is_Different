using System;
using UnityEngine;

namespace LifeSim.Presentation.Cameras
{
	[Serializable]
	public sealed class PrototypeCameraSettings
	{
		[field: Header("Home pose")]
		[field: SerializeField] public Vector3 HomePivot { get; private set; } = new Vector3(0f, 0.8f, 0f);
		[field: SerializeField] public float HomeYaw { get; private set; } = 45f;
		[field: SerializeField] public float HomePitch { get; private set; } = 45f;
		[field: SerializeField] public float HomeOrthographicSize { get; private set; } = 5.2f;

		[field: Header("Limits")]
		[field: SerializeField] public float MinOrthographicSize { get; private set; } = 2.5f;
		[field: SerializeField] public float MaxOrthographicSize { get; private set; } = 18f;
		[field: SerializeField] public float MinPitch { get; private set; } = 40f;
		[field: SerializeField] public float MaxPitch { get; private set; } = 55f;
		[field: SerializeField] public Bounds PanLimits { get; private set; } = new Bounds(Vector3.zero, new Vector3(80f, 0f, 80f));

		[field: Header("Feel")]
		[field: SerializeField] public float PanSpeed { get; private set; } = 1.1f;
		[field: SerializeField] public float ZoomSensitivity { get; private set; } = 0.12f;
		[field: SerializeField] public float RawScrollUnitsPerNotch { get; private set; } = 120f;
		[field: SerializeField] public float OrbitDegreesPerPixel { get; private set; } = 0.25f;
		[field: SerializeField] public float SmoothTime { get; private set; } = 0.08f;

		[field: Header("Rig")]
		[field: SerializeField] public float CameraDistance { get; private set; } = 30f;
		[field: SerializeField] public float NearClipPlane { get; private set; } = 0.3f;
		[field: SerializeField] public float FarClipPlane { get; private set; } = 120f;

		[field: SerializeField] public bool IsTownRig { get; private set; }

		public static PrototypeCameraSettings ForTown(Bounds bounds, Vector3 home)
		{
			return new PrototypeCameraSettings
			{
				IsTownRig = true,
				PanLimits = bounds,
				HomePivot = home,
				HomePitch = 50f,
				HomeOrthographicSize = 10f,
				MinOrthographicSize = 5f,
				MaxOrthographicSize = 185f,
				MinPitch = 35f,
				MaxPitch = 75f,
				CameraDistance = 355f,
				FarClipPlane = 950f
			};
		}

		public CameraPose HomePose => new CameraPose(HomePivot, HomeYaw, HomePitch, HomeOrthographicSize);

		public bool TryValidate(out string error)
		{
			if (!IsFinitePositive(MinOrthographicSize) || !IsFinitePositive(MaxOrthographicSize) || MinOrthographicSize > MaxOrthographicSize)
			{
				error = "Orthographic size limits must be finite, positive and ordered.";

				return false;
			}

			if (!IsFinite(MinPitch) || !IsFinite(MaxPitch) || MinPitch > MaxPitch)
			{
				error = "Pitch limits must be finite and ordered.";

				return false;
			}

			if (HomeOrthographicSize < MinOrthographicSize || HomeOrthographicSize > MaxOrthographicSize || HomePitch < MinPitch || HomePitch > MaxPitch)
			{
				error = "Home pose must lie inside the zoom and pitch limits.";

				return false;
			}

			if (!IsFinitePositive(PanSpeed) || !IsFinitePositive(ZoomSensitivity) || !IsFinitePositive(RawScrollUnitsPerNotch) || !IsFinitePositive(OrbitDegreesPerPixel))
			{
				error = "Pan, zoom and orbit factors must be finite and positive.";

				return false;
			}

			if (!IsFiniteNonNegative(SmoothTime) || !IsFinitePositive(CameraDistance) || !IsFinitePositive(NearClipPlane) || FarClipPlane <= NearClipPlane + CameraDistance)
			{
				error = "Smooth time, camera distance and clip planes are invalid.";

				return false;
			}

			if (!IsFinite(HomePivot) || PrototypeCameraRules.ClampPivot(HomePivot, PanLimits) != HomePivot)
			{
				error = "Home pivot must be finite and inside the pan limits.";

				return false;
			}

			error = string.Empty;

			return true;
		}

		private static bool IsFinite(float value)
		{
			return !float.IsNaN(value) && !float.IsInfinity(value);
		}

		private static bool IsFinite(Vector3 value)
		{
			return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
		}

		private static bool IsFinitePositive(float value)
		{
			return IsFinite(value) && value > 0f;
		}

		private static bool IsFiniteNonNegative(float value)
		{
			return IsFinite(value) && value >= 0f;
		}
	}
}
