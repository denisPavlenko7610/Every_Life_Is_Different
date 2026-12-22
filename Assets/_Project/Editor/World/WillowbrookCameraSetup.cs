using System;
using LifeSim.Infrastructure.Content;
using LifeSim.Presentation.Cameras;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LifeSim.Editor.World
{
	public static class WillowbrookCameraSetup
	{
		[MenuItem("LifeSim/World/Configure Willowbrook Camera")]
		public static void ConfigureActiveScene()
		{
			Scene scene = SceneManager.GetActiveScene();

			if (scene.path != WillowbrookGrayboxBuilder.ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
			{
				throw new InvalidOperationException("Open the saved Willowbrook scene in Edit Mode.");
			}

			GameObject root = Array.Find(scene.GetRootGameObjects(), candidate => candidate.name == WillowbrookGrayboxBuilder.GeneratedRoot);

			if (root == null)
			{
				throw new InvalidOperationException("The generated Willowbrook root is missing.");
			}

			if (root.GetComponentInChildren<PrototypeCameraController>(true) != null)
			{
				return;
			}

			CityLayoutAsset manifest = AssetDatabase.LoadAssetAtPath<CityLayoutAsset>(WillowbrookGrayboxBuilder.ManifestPath);
			Configure(root.transform, manifest.ReadLayout().bounds);
			EditorSceneManager.MarkSceneDirty(scene);

			if (!EditorSceneManager.SaveScene(scene))
			{
				throw new InvalidOperationException("Willowbrook could not be saved.");
			}
		}

		public static void Configure(Transform root, LayoutRectangle bounds)
		{
			Camera camera = root.GetComponentInChildren<Camera>();
			Transform home = root.Find("Locations/town_willowbrook.h01/entrance_home/Sidewalk");

			if (camera == null || home == null)
			{
				throw new InvalidOperationException("The graybox camera or the h01 review position is missing.");
			}

			Bounds area = new Bounds(
				new Vector3((bounds.minX + bounds.maxX) * 0.5f, 0f, (bounds.minZ + bounds.maxZ) * 0.5f),
				new Vector3(bounds.maxX - bounds.minX, 0f, bounds.maxZ - bounds.minZ));
			PrototypeCameraSettings settings = PrototypeCameraSettings.ForTown(area, home.position);
			GameObject rig = new GameObject("Camera Rig");
			Undo.RegisterCreatedObjectUndo(rig, "Add Willowbrook camera rig");
			rig.transform.SetParent(root, false);
			rig.transform.SetPositionAndRotation(settings.HomePivot, Quaternion.Euler(settings.HomePitch, settings.HomeYaw, 0f));
			Undo.SetTransformParent(camera.transform, rig.transform, "Attach Willowbrook camera");
			Undo.RecordObject(camera, "Set Willowbrook camera");
			float distance = PrototypeCameraRules.Distance(settings.HomeViewSize, settings.FieldOfView);
			camera.transform.SetLocalPositionAndRotation(Vector3.back * distance, Quaternion.identity);
			camera.orthographic = false;
			camera.fieldOfView = settings.FieldOfView;
			camera.nearClipPlane = PrototypeCameraRules.NearClip(distance, settings.NearClipPlane);
			camera.farClipPlane = distance + settings.FarClipMargin;
			PrototypeCameraController controller = Undo.AddComponent<PrototypeCameraController>(rig);
			controller.Configure(camera, settings, home);
			EditorUtility.SetDirty(controller);
		}
	}
}
