using System;
using System.Collections.Generic;
using DynamicWeatherSystem;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Lighting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LifeSim.Editor.World
{
	public static class WillowbrookDayLightSetup
	{
		private const string RootName = "Day Light";
		private const string Folder = "Assets/_Project/Settings/Lighting";
		private const string NightWindowPath = Folder + "/WindowNight.mat";
		private const string NightFacadeWindowPath = Folder + "/FacadeWindowNight.mat";
		private const string LitLampPath = Folder + "/LampLit.mat";
		private const string Materials = "Assets/_Project/Content/World/WillowbrookDressing/Materials/";
		private const string LampGlowPath = Materials + "Glow_FFE2A8.mat";
		private const string WindowPath = Materials + "ClearGlass_CFE6F0.mat";
		private const string FacadeWindowPath = Materials + "Plain_86AFC4.mat";
		private const string StreetLampName = "StreetLamp";
		private const string EntrancePrefix = "entrance";
		private const float StreetLampHeight = 3.6f;
		private const float StreetLampRange = 11f;
		private const float StreetLampIntensity = 22f;
		private const float DoorLampHeight = 2.2f;
		private const float DoorLampStandOff = 0.7f;
		private const float DoorLampRange = 6f;
		private const float DoorLampIntensity = 7f;
		private const float NightWindowOpacity = 0.85f;
		private const float NightWindowGlow = 0.75f;
		private const float NightFacadeGlow = 0.9f;

		private static readonly Color LampColor = new Color(1f, 0.76f, 0.46f);

		[MenuItem("LifeSim/World/Configure Willowbrook Day Light")]
		public static void ConfigureActiveScene()
		{
			Scene scene = SceneManager.GetActiveScene();

			if (scene.path != WillowbrookGrayboxBuilder.ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
			{
				throw new InvalidOperationException("Open the saved Willowbrook scene in Edit Mode.");
			}

			GameObject[] roots = scene.GetRootGameObjects();
			GameObject town = Array.Find(roots, candidate => candidate.name == WillowbrookGrayboxBuilder.GeneratedRoot);
			PrototypeCameraController rig = town == null ? null : town.GetComponentInChildren<PrototypeCameraController>();
			LightModule weatherLight = UnityEngine.Object.FindAnyObjectByType<LightModule>();

			Volume volume = UnityEngine.Object.FindAnyObjectByType<Volume>();

			if (rig == null || weatherLight == null || volume == null)
			{
				throw new InvalidOperationException("The camera rig, the weather light module or the volume is missing.");
			}

			GameObject previous = Array.Find(roots, candidate => candidate.name == RootName);

			if (previous != null)
			{
				Undo.DestroyObjectImmediate(previous);
			}

			GameObject root = new GameObject(RootName);
			List<Light> lamps = new List<Light>();
			List<float> intensities = new List<float>();

			foreach (Transform part in town.GetComponentsInChildren<Transform>(true))
			{
				if (part.name == StreetLampName)
				{
					lamps.Add(Lamp(root, "Street", part.position + Vector3.up * StreetLampHeight, StreetLampRange));
					intensities.Add(StreetLampIntensity);
				}
				else if (part.name.StartsWith(EntrancePrefix, StringComparison.Ordinal) && part.Find("Inside") != null)
				{
					Vector3 outward = part.position - part.Find("Inside").position;
					outward.y = 0f;
					Vector3 position = part.position + outward.normalized * DoorLampStandOff + Vector3.up * DoorLampHeight;
					lamps.Add(Lamp(root, "Door", position, DoorLampRange));
					intensities.Add(DoorLampIntensity);
				}
			}

			if (lamps.Count == 0)
			{
				throw new InvalidOperationException("Willowbrook has no street lamps or entrances to light.");
			}

			Material window = Require<Material>(WindowPath);
			Material facadeWindow = Require<Material>(FacadeWindowPath);
			Material glow = Require<Material>(LampGlowPath);
			root.AddComponent<DayLightView>().Configure(weatherLight, rig.ViewCamera, glow, LitLamp(glow), new[] { window, facadeWindow },
				new[] { NightWindow(window, NightWindowPath, NightWindowOpacity, NightWindowGlow), NightWindow(facadeWindow, NightFacadeWindowPath, 1f, NightFacadeGlow) },
				lamps.ToArray(), intensities.ToArray());
			root.AddComponent<CameraShadowView>().Configure(rig.ViewCamera, volume);

			Undo.RegisterCreatedObjectUndo(root, "Configure Willowbrook day light");
			EditorSceneManager.MarkSceneDirty(scene);
			AssetDatabase.SaveAssets();

			if (!EditorSceneManager.SaveScene(scene))
			{
				throw new InvalidOperationException("Willowbrook could not be saved.");
			}
		}

		private static Light Lamp(GameObject root, string name, Vector3 position, float range)
		{
			GameObject holder = new GameObject(name + " Lamp");
			holder.transform.SetParent(root.transform, false);
			holder.transform.position = position;
			Light light = holder.AddComponent<Light>();
			light.type = LightType.Point;
			light.color = LampColor;
			light.range = range;
			light.intensity = 0f;
			light.shadows = LightShadows.None;
			light.enabled = false;

			return light;
		}

		private static Material LitLamp(Material source)
		{
			Material lit = AssetDatabase.LoadAssetAtPath<Material>(LitLampPath);

			if (lit != null)
			{
				return lit;
			}

			EnsureFolder();
			lit = new Material(source);
			EnableEmission(lit);
			AssetDatabase.CreateAsset(lit, LitLampPath);

			return lit;
		}

		private static void EnableEmission(Material material)
		{
			material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
			material.EnableKeyword("_EMISSION");
		}

		private static void EnsureFolder()
		{
			if (!AssetDatabase.IsValidFolder(Folder))
			{
				AssetDatabase.CreateFolder("Assets/_Project/Settings", "Lighting");
			}
		}

		private static Material NightWindow(Material day, string path, float opacity, float glow)
		{
			Material night = AssetDatabase.LoadAssetAtPath<Material>(path);

			if (night != null)
			{
				return night;
			}

			EnsureFolder();
			night = new Material(day);
			Color tint = LampColor;
			tint.a = opacity;
			night.SetColor("_BaseColor", tint);
			EnableEmission(night);
			night.SetColor("_EmissionColor", LampColor.linear * glow);
			AssetDatabase.CreateAsset(night, path);

			return night;
		}

		private static T Require<T>(string path) where T : UnityEngine.Object
		{
			T asset = AssetDatabase.LoadAssetAtPath<T>(path);

			return asset != null ? asset : throw new InvalidOperationException("Missing asset: " + path);
		}
	}
}
