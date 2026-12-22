using LifeSim.Presentation.Cameras;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class PrototypeCameraRulesTests
	{
		private const float FieldOfView = 30f;
		private const float MinSize = 2.5f;
		private const float MaxSize = 18f;
		private const float Tolerance = 0.0001f;

		[Test]
		public void ZoomBy_ClampsToMinAndMax()
		{
			Assert.AreEqual(MinSize, PrototypeCameraRules.ZoomBy(3f, 100f, 0.12f, MinSize, MaxSize), Tolerance);
			Assert.AreEqual(MaxSize, PrototypeCameraRules.ZoomBy(15f, -100f, 0.12f, MinSize, MaxSize), Tolerance);
		}

		[Test]
		public void ZoomBy_ScrollUpZoomsIn_ScrollDownZoomsOut()
		{
			float zoomedIn = PrototypeCameraRules.ZoomBy(6f, 1f, 0.12f, MinSize, MaxSize);
			float zoomedOut = PrototypeCameraRules.ZoomBy(6f, -1f, 0.12f, MinSize, MaxSize);

			Assert.Less(zoomedIn, 6f);
			Assert.Greater(zoomedOut, 6f);
		}

		[Test]
		public void ZoomBy_ZeroNotchesKeepsSize()
		{
			Assert.AreEqual(6f, PrototypeCameraRules.ZoomBy(6f, 0f, 0.12f, MinSize, MaxSize), Tolerance);
		}

		[TestCase(120f, 1f)]
		[TestCase(-120f, -1f)]
		[TestCase(1f, 1f)]
		[TestCase(0.5f, 0.5f)]
		[TestCase(0f, 0f)]
		public void ScrollToNotches_NormalizesRawAndNotchValues(float raw, float expected)
		{
			Assert.AreEqual(expected, PrototypeCameraRules.ScrollToNotches(raw, 120f), Tolerance);
		}

		[Test]
		public void ClampPitch_StaysInsideRange()
		{
			Assert.AreEqual(40f, PrototypeCameraRules.ClampPitch(10f, 40f, 55f), Tolerance);
			Assert.AreEqual(55f, PrototypeCameraRules.ClampPitch(80f, 40f, 55f), Tolerance);
			Assert.AreEqual(45f, PrototypeCameraRules.ClampPitch(45f, 40f, 55f), Tolerance);
		}

		[TestCase(-90f, 270f)]
		[TestCase(450f, 90f)]
		[TestCase(45f, 45f)]
		public void WrapYaw_KeepsFullCircle(float yaw, float expected)
		{
			Assert.AreEqual(expected, PrototypeCameraRules.WrapYaw(yaw), Tolerance);
		}

		[Test]
		public void PanDelta_ForwardAtYawZeroMovesAlongPositiveZ()
		{
			Vector3 delta = PrototypeCameraRules.PanDelta(0f, Vector2.up, 1f, 1f, 1f);

			Assert.AreEqual(0f, delta.x, Tolerance);
			Assert.AreEqual(1f, delta.z, Tolerance);
			Assert.AreEqual(0f, delta.y, Tolerance);
		}

		[Test]
		public void PanDelta_FollowsYaw()
		{
			Vector3 delta = PrototypeCameraRules.PanDelta(90f, Vector2.up, 1f, 1f, 1f);

			Assert.AreEqual(1f, delta.x, Tolerance);
			Assert.AreEqual(0f, delta.z, Tolerance);
		}

		[Test]
		public void PanDelta_DiagonalInputIsNotFasterThanStraight()
		{
			Vector3 straight = PrototypeCameraRules.PanDelta(0f, Vector2.up, 2f, 3f, 0.5f);
			Vector3 diagonal = PrototypeCameraRules.PanDelta(0f, new Vector2(1f, 1f), 2f, 3f, 0.5f);

			Assert.AreEqual(straight.magnitude, diagonal.magnitude, Tolerance);
		}

		[Test]
		public void PanDelta_ScalesWithZoomAndDeltaTime()
		{
			Vector3 near = PrototypeCameraRules.PanDelta(0f, Vector2.up, 1f, 2f, 1f);
			Vector3 far = PrototypeCameraRules.PanDelta(0f, Vector2.up, 1f, 4f, 1f);

			Assert.AreEqual(near.magnitude * 2f, far.magnitude, Tolerance);
		}

		[Test]
		public void ClampPivot_LimitsHorizontalAndKeepsHeight()
		{
			Bounds limits = new Bounds(Vector3.zero, new Vector3(10f, 0f, 20f));
			Vector3 clamped = PrototypeCameraRules.ClampPivot(new Vector3(50f, 3f, -50f), limits);

			Assert.AreEqual(new Vector3(5f, 3f, -10f), clamped);
		}

		[Test]
		public void FitSizeUsesBothProjectedAxes()
		{
			Bounds bounds = new Bounds(Vector3.zero, new Vector3(200f, 0f, 100f));
			Assert.AreEqual(50f, PrototypeCameraRules.FitSize(bounds, 0f, 90f, FieldOfView, 2f, 1f), Tolerance);
			Assert.AreEqual(200f, PrototypeCameraRules.FitSize(bounds, 0f, 90f, FieldOfView, 0.5f, 1f), Tolerance);
			Assert.AreEqual(100f, PrototypeCameraRules.FitSize(bounds, 90f, 90f, FieldOfView, 2f, 1f), Tolerance);
		}

		[Test]
		public void TownPanLimitsShrinkAtWideZoomWithoutInvertingBounds()
		{
			Bounds bounds = new Bounds(Vector3.zero, new Vector3(232f, 0f, 232f));
			CameraPose pose = new CameraPose(new Vector3(112f, 0f, -102f), 45f, 60f, 8f);
			Vector3 near = PrototypeCameraRules.ClampTownPivot(pose, bounds, 1.77f);
			pose.ViewSize = 185f;
			Vector3 far = PrototypeCameraRules.ClampTownPivot(pose, bounds, 1.77f);
			Assert.Greater(near.sqrMagnitude, far.sqrMagnitude);
			Assert.AreEqual(Vector3.zero, far);
		}

		[Test]
		public void Orbit_ChangesYawAndClampsPitch()
		{
			CameraPose pose = new CameraPose(Vector3.zero, 45f, 45f, 6f);
			CameraPose rotated = PrototypeCameraRules.Orbit(pose, new Vector2(100f, -1000f), 0.25f, 40f, 55f);

			Assert.AreEqual(70f, rotated.Yaw, Tolerance);
			Assert.AreEqual(55f, rotated.Pitch, Tolerance);
			Assert.AreEqual(pose.ViewSize, rotated.ViewSize, Tolerance);
		}

		[Test]
		public void Smooth_ZeroSmoothTimeReturnsTarget()
		{
			CameraPose current = new CameraPose(Vector3.zero, 0f, 40f, 4f);
			CameraPose target = new CameraPose(Vector3.one, 90f, 50f, 8f);

			Assert.AreEqual(target, PrototypeCameraRules.Smooth(current, target, 0f, 0.016f));
		}

		[Test]
		public void Smooth_ConvergesToTarget()
		{
			CameraPose current = new CameraPose(Vector3.zero, 350f, 40f, 4f);
			CameraPose target = new CameraPose(new Vector3(5f, 0f, 5f), 10f, 50f, 8f);

			for (int i = 0; i < 600; i++)
			{
				current = PrototypeCameraRules.Smooth(current, target, 0.08f, 0.016f);
			}

			Assert.AreEqual(8f, current.ViewSize, 0.01f);
			Assert.AreEqual(5f, current.Pivot.x, 0.01f);
			Assert.AreEqual(0f, Mathf.DeltaAngle(current.Yaw, target.Yaw), 0.01f);
		}

		[TestCase(-1f, -1f)]
		[TestCase(1f, 1f)]
		[TestCase(0.36f, -0.38f)]
		public void GroundOffset_MatchesThePerspectiveCamera(float x, float y)
		{
			GameObject cameraObject = new GameObject("Camera", typeof(Camera));

			try
			{
				CameraPose pose = new CameraPose(new Vector3(3f, 0f, -2f), 30f, 45f, 6f);
				Camera view = cameraObject.GetComponent<Camera>();
				view.fieldOfView = FieldOfView;
				view.aspect = 1.6f;
				Quaternion rotation = Quaternion.Euler(pose.Pitch, pose.Yaw, 0f);
				view.transform.SetPositionAndRotation(
					pose.Pivot - rotation * Vector3.forward * PrototypeCameraRules.Distance(pose.ViewSize, FieldOfView), rotation);
				Vector3 ground = pose.Pivot + PrototypeCameraRules.GroundOffset(pose, FieldOfView, view.aspect, new Vector2(x, y));
				Vector3 viewport = view.WorldToViewportPoint(ground);

				Assert.AreEqual((x + 1f) * 0.5f, viewport.x, Tolerance);
				Assert.AreEqual((y + 1f) * 0.5f, viewport.y, Tolerance);
			}
			finally
			{
				Object.DestroyImmediate(cameraObject);
			}
		}

		[Test]
		public void Settings_DefaultsAreValid()
		{
			PrototypeCameraSettings settings = new PrototypeCameraSettings();

			Assert.IsTrue(settings.TryValidate(out string error), error);
		}

		[Test]
		public void Settings_HomePoseMatchesDefaults()
		{
			PrototypeCameraSettings settings = new PrototypeCameraSettings();
			CameraPose home = settings.HomePose;

			Assert.AreEqual(settings.HomeYaw, home.Yaw, Tolerance);
			Assert.AreEqual(settings.HomePitch, home.Pitch, Tolerance);
			Assert.AreEqual(settings.HomeViewSize, home.ViewSize, Tolerance);
			Assert.AreEqual(settings.HomePivot, home.Pivot);
		}

		[Test]
		public void Controller_ResetToHomeRestoresPoseAfterChanges()
		{
			GameObject rig = new GameObject("CameraRig");
			GameObject cameraObject = new GameObject("Camera", typeof(Camera));
			cameraObject.transform.SetParent(rig.transform, false);
			PrototypeCameraController controller = rig.AddComponent<PrototypeCameraController>();

			try
			{
				controller.ResetToHome(true);
				CameraPose home = controller.Current;

				controller.ZoomByNotches(5f);
				controller.PanBy(Vector2.up, 1f);
				controller.OrbitBy(new Vector2(200f, 200f));

				Assert.AreNotEqual(home, controller.Target);

				controller.ResetToHome(true);

				Assert.AreEqual(home, controller.Current);
				Assert.AreEqual(home, controller.Target);
				Camera view = cameraObject.GetComponent<Camera>();
				Assert.IsFalse(view.orthographic);
				Assert.AreEqual(controller.Settings.FieldOfView, view.fieldOfView, Tolerance);
				Assert.AreEqual(PrototypeCameraRules.Distance(home.ViewSize, view.fieldOfView), -view.transform.localPosition.z, Tolerance);
			}
			finally
			{
				Object.DestroyImmediate(rig);
			}
		}

		[Test]
		public void Controller_ZoomAndPanStayInsideLimits()
		{
			GameObject rig = new GameObject("CameraRig");
			GameObject cameraObject = new GameObject("Camera", typeof(Camera));
			cameraObject.transform.SetParent(rig.transform, false);
			PrototypeCameraController controller = rig.AddComponent<PrototypeCameraController>();

			try
			{
				controller.ResetToHome(true);
				controller.ZoomByNotches(1000f);

				Assert.AreEqual(controller.Settings.MinViewSize, controller.Target.ViewSize, Tolerance);

				controller.ZoomByNotches(-1000f);

				Assert.AreEqual(controller.Settings.MaxViewSize, controller.Target.ViewSize, Tolerance);

				for (int i = 0; i < 1000; i++)
				{
					controller.PanBy(Vector2.up, 1f);
				}

				Assert.LessOrEqual(controller.Target.Pivot.z, controller.Settings.PanLimits.max.z + Tolerance);
				Assert.LessOrEqual(controller.Target.Pivot.x, controller.Settings.PanLimits.max.x + Tolerance);
			}
			finally
			{
				Object.DestroyImmediate(rig);
			}
		}
	}
}
