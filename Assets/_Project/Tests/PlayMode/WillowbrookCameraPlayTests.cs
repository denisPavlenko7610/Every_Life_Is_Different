using System.Collections;
using System.Linq;
using LifeSim.Presentation.Cameras;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LifeSim.PlayModeTests
{
	public sealed class WillowbrookCameraPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Willowbrook.unity";

		[UnityTest]
		public IEnumerator TownFitsAtEveryAspectAndRestoresThePreviousView()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;

			PrototypeCameraController rig = Object.FindAnyObjectByType<PrototypeCameraController>();
			Assert.IsNotNull(rig);
			Assert.AreEqual(1.8f, rig.Settings.MinViewSize, 0.0001f);
			Assert.AreEqual(1, Object.FindObjectsByType<Camera>().Count(candidate => candidate.targetTexture == null));
			rig.SmoothMotion = false;
			Camera camera = rig.GetComponentInChildren<Camera>();
			CameraPose home = rig.Target;
			rig.ToggleTownOverview();
			rig.OrbitBy(new Vector2(1280f, 0f));

			foreach (float aspect in new[] { 16f / 9f, 21f / 9f, 0.7f })
			{
				camera.aspect = aspect;
				yield return null;
				Bounds bounds = rig.Settings.PanLimits;

				foreach (float x in new[] { bounds.min.x, bounds.max.x })
				{
					foreach (float z in new[] { bounds.min.z, bounds.max.z })
					{
						Vector3 point = camera.WorldToViewportPoint(new Vector3(x, 0f, z));
						Assert.That(point.x, Is.InRange(0.01f, 0.99f), aspect.ToString());
						Assert.That(point.y, Is.InRange(0.01f, 0.99f), aspect.ToString());
						Assert.Greater(point.z, camera.nearClipPlane);
						Assert.Less(point.z, camera.farClipPlane);
					}
				}
			}

			rig.ToggleTownOverview();
			Assert.IsFalse(rig.IsTownOverview);
			Assert.AreEqual(home.Pivot, rig.Target.Pivot);
			Assert.AreEqual(home.ViewSize, rig.Target.ViewSize);
			Assert.AreEqual(home.Yaw, rig.Target.Yaw);
		}

		[UnityTest]
		public IEnumerator CursorAnchoredZoomAndFocusWorkWithZeroTimeScale()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;

			PrototypeCameraController rig = Object.FindAnyObjectByType<PrototypeCameraController>();
			rig.SmoothMotion = false;
			Camera camera = rig.GetComponentInChildren<Camera>();
			GameObject actor = new GameObject("Camera focus fixture");
			float previousTimeScale = Time.timeScale;

			try
			{
				Time.timeScale = 0f;
				actor.transform.position = new Vector3(20f, 0f, 15f);
				rig.BindHomeTarget(actor.transform);
				rig.ResetToHome(true);
				Plane ground = new Plane(Vector3.up, Vector3.zero);
				Vector2 cursor = new Vector2(0.68f, 0.31f);
				Ray startRay = camera.ViewportPointToRay(cursor);
				Assert.IsTrue(ground.Raycast(startRay, out float startDistance));
				rig.ZoomAt(2f, cursor * 2f - Vector2.one);
				yield return null;

				Ray endRay = camera.ViewportPointToRay(cursor);
				Assert.IsTrue(ground.Raycast(endRay, out float endDistance));
				Assert.Less(Vector3.Distance(startRay.GetPoint(startDistance), endRay.GetPoint(endDistance)), 0.02f);
				Assert.Less(rig.Current.ViewSize, rig.Settings.HomeViewSize);
				rig.FocusCharacter(actor.transform.position);
				Assert.AreEqual(actor.transform.position + Vector3.up * 0.9f, rig.Target.Pivot);
				Assert.AreEqual(rig.Settings.HomeViewSize, rig.Target.ViewSize, 0.0001f);
				rig.FocusLot(new Bounds(new Vector3(-20f, 0f, -20f), new Vector3(20f, 6f, 30f)));
				Assert.AreEqual(-20f, rig.Target.Pivot.x, 0.01f);
				rig.PanBy(Vector2.one, 100f);
				Assert.That(rig.Target.Pivot.x, Is.InRange(-116f, 116f));
				Assert.That(rig.Target.Pivot.z, Is.InRange(-116f, 116f));
				Assert.AreEqual(new Vector3(20f, 0f, 15f), actor.transform.position);
				Object.DestroyImmediate(actor);
				rig.ResetToHome(true);
				Assert.AreEqual(rig.Settings.HomePose.Pivot, rig.Current.Pivot);
			}
			finally
			{
				if (actor != null)
				{
					Object.Destroy(actor);
				}

				Time.timeScale = previousTimeScale;
			}
		}

		[UnityTest]
		public IEnumerator FollowTracksTransformUntilManualCameraMovement()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;

			PrototypeCameraController rig = Object.FindAnyObjectByType<PrototypeCameraController>();
			Assert.IsNotNull(rig);
			rig.SmoothMotion = false;
			GameObject actor = new GameObject("Camera follow fixture");
			float previousTimeScale = Time.timeScale;

			try
			{
				Time.timeScale = 0f;
				actor.transform.position = new Vector3(20f, 0f, 15f);
				rig.FollowCharacter(actor.transform);
				actor.transform.position = new Vector3(24f, 0f, 18f);
				yield return null;
				Assert.AreEqual(actor.transform.position + Vector3.up * 0.9f, rig.Target.Pivot);

				rig.PanBy(Vector2.right, 0.2f);
				Vector3 manuallyMovedPivot = rig.Target.Pivot;
				actor.transform.position += Vector3.right * 5f;
				yield return null;

				Assert.IsFalse(rig.IsFollowing);
				Assert.AreEqual(manuallyMovedPivot, rig.Target.Pivot);
			}
			finally
			{
				if (actor != null)
				{
					Object.Destroy(actor);
				}

				Time.timeScale = previousTimeScale;
			}
		}
	}
}
