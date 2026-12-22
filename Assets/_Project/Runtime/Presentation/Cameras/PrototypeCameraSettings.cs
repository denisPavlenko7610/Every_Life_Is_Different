using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace LifeSim.Presentation.Cameras
{
	[Serializable]
	public sealed class PrototypeCameraSettings
	{
		public const float DefaultFieldOfView = 30f;
		public const float MinFieldOfView = 25f;
		public const float MaxFieldOfView = 35f;

		[field: Header("Home pose")]
		[field: SerializeField] public Vector3 HomePivot { get; private set; } = new Vector3(0f, 0.8f, 0f);
		[field: SerializeField] public float HomeYaw { get; private set; } = 45f;
		[field: SerializeField] public float HomePitch { get; private set; } = 45f;
		[field: SerializeField, FormerlySerializedAs("<HomeOrthographicSize>k__BackingField")] public float HomeViewSize { get; private set; } = 5.2f;

		[field: SerializeField] public float FieldOfView { get; private set; } = DefaultFieldOfView;

		[field: Header("Limits")]
		[field: SerializeField, FormerlySerializedAs("<MinOrthographicSize>k__BackingField")] public float MinViewSize { get; private set; } = 1.5f;
		[field: SerializeField, FormerlySerializedAs("<MaxOrthographicSize>k__BackingField")] public float MaxViewSize { get; private set; } = 18f;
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
		[field: SerializeField] public float NearClipPlane { get; private set; } = 0.3f;
		[field: SerializeField, FormerlySerializedAs("<FarClipPlane>k__BackingField")] public float FarClipMargin { get; private set; } = 120f;

		[field: SerializeField] public bool IsTownRig { get; private set; }

		public static PrototypeCameraSettings ForTown(Bounds bounds, Vector3 home)
		{
			return new PrototypeCameraSettings
			{
				IsTownRig = true,
				PanLimits = bounds,
				HomePivot = home,
				HomePitch = 50f,
				HomeViewSize = 10f,
				MinViewSize = 1.8f,
				MaxViewSize = 185f,
				MinPitch = 35f,
				MaxPitch = 75f,
				FarClipMargin = 600f
			};
		}

		public CameraPose HomePose => new CameraPose(HomePivot, HomeYaw, HomePitch, HomeViewSize);

		public bool TryValidate(out string error)
		{
			if (!IsFinitePositive(MinViewSize) || !IsFinitePositive(MaxViewSize) || MinViewSize > MaxViewSize)
			{
				error = "Orthographic size limits must be finite, positive and ordered.";

				return false;
			}

			if (!IsFinite(MinPitch) || !IsFinite(MaxPitch) || MinPitch > MaxPitch)
			{
				error = "Pitch limits must be finite and ordered.";

				return false;
			}

			if (HomeViewSize < MinViewSize || HomeViewSize > MaxViewSize || HomePitch < MinPitch || HomePitch > MaxPitch)
			{
				error = "Home pose must lie inside the zoom and pitch limits.";

				return false;
			}

			if (!(FieldOfView >= MinFieldOfView && FieldOfView <= MaxFieldOfView))
			{
				error = "Field of view must lie between 25 and 35 degrees.";

				return false;
			}

			if (!IsFinitePositive(PanSpeed) || !IsFinitePositive(ZoomSensitivity) || !IsFinitePositive(RawScrollUnitsPerNotch) || !IsFinitePositive(OrbitDegreesPerPixel))
			{
				error = "Pan, zoom and orbit factors must be finite and positive.";

				return false;
			}

			if (!IsFiniteNonNegative(SmoothTime) || !IsFinitePositive(NearClipPlane) || !IsFinitePositive(FarClipMargin))
			{
				error = "Smooth time and clip planes are invalid.";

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
