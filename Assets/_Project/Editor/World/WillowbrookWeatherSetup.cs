using System;
using DynamicWeatherSystem;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Weather;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LifeSim.Editor.World
{
	public static class WillowbrookWeatherSetup
	{
		private const string RootName = "Weather";
		private const string Folder = "Assets/_Project/Settings/Weather";
		private const string VendorPresets = "Assets/ThirdPartyAssets/DynamicWeatherSystem/Presets/";
		private const string MixerPath = "Assets/_Project/Settings/Audio/GameAudio.mixer";
		private const string ParticleShader = "Universal Render Pipeline/Particles/Unlit";
		private const int RainPerSecond = 1800;
		private const float RainRadius = 20f;
		private const float WeatherVolume = 0.6f;

		[MenuItem("LifeSim/World/Configure Willowbrook Weather")]
		public static void ConfigureActiveScene()
		{
			Scene scene = SceneManager.GetActiveScene();

			if (scene.path != WillowbrookGrayboxBuilder.ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
			{
				throw new InvalidOperationException("Open the saved Willowbrook scene in Edit Mode.");
			}

			if (Array.Exists(scene.GetRootGameObjects(), candidate => candidate.name == RootName))
			{
				return;
			}

			GameObject town = Array.Find(scene.GetRootGameObjects(), candidate => candidate.name == WillowbrookGrayboxBuilder.GeneratedRoot);
			PrototypeCameraController rig = town == null ? null : town.GetComponentInChildren<PrototypeCameraController>();
			Light sun = town == null ? null : town.transform.Find("Sun")?.GetComponent<Light>();

			if (rig == null || sun == null)
			{
				throw new InvalidOperationException("The camera rig or the sun is missing.");
			}

			AudioMixer mixer = Require<AudioMixer>(MixerPath);

			if (!AssetDatabase.IsValidFolder(Folder))
			{
				AssetDatabase.CreateFolder("Assets/_Project/Settings", "Weather");
			}

			WeatherStateData[] states =
			{
				State("Weather_Clear", "WS_Clear", state =>
				{
					state.lightColor = new Color(1f, 0.94f, 0.82f);
					state.lightIntensity = 2f;
					state.fogEnabled = false;
				}),
				State("Weather_Rain", "WS_Rain", state =>
				{
					state.lightColor = new Color(0.75f, 0.8f, 0.9f);
					state.lightIntensity = 1.1f;
					state.fogDensity = 0.005f;
					state.rainIntensity = 0.6f;
				}),
				State("Weather_Storm", "WS_Storm", state =>
				{
					state.lightColor = new Color(0.6f, 0.66f, 0.8f);
					state.lightIntensity = 0.7f;
					state.fogDensity = 0.007f;
					state.lightningFrequency = 4f;
				}),
				State("Weather_Fog", "WS_Fog", state =>
				{
					state.lightColor = new Color(0.9f, 0.9f, 0.86f);
					state.lightIntensity = 1.2f;
					state.fogDensity = 0.014f;
				})
			};

			GameObject root = new GameObject(RootName);
			WeatherManager manager = root.AddComponent<WeatherManager>();

			LightModule light = Child<LightModule>(root, "Light");
			Set(light, "directionalLight", property => property.objectReferenceValue = sun);
			Set(light, "controlAmbientLight", property => property.boolValue = false);

			RainModule rain = Child<RainModule>(root, "Rain");
			Set(rain, "followTarget", property => property.objectReferenceValue = rig.transform);
			Set(rain, "maxEmissionRate", property => property.intValue = RainPerSecond);
			Set(rain, "spawnRadius", property => property.floatValue = RainRadius);
			Set(rain, "rainMaterial", property => property.objectReferenceValue = RainMaterial());

			AudioModule audio = Child<AudioModule>(root, "Audio");
			Set(audio, "masterVolume", property => property.floatValue = WeatherVolume);

			Child<LightningModule>(root, "Lightning");
			Child<CameraFogModule>(root, "Fog").Configure(rig.ViewCamera.transform, rig.transform);
			root.AddComponent<WeatherView>().Configure(manager, mixer, states);

			AddListener(rig.ViewCamera);

			RenderSettings.fog = true;
			RenderSettings.fogMode = FogMode.ExponentialSquared;
			RenderSettings.fogDensity = 0f;

			Undo.RegisterCreatedObjectUndo(root, "Configure Willowbrook weather");
			EditorSceneManager.MarkSceneDirty(scene);
			AssetDatabase.SaveAssets();

			if (!EditorSceneManager.SaveScene(scene))
			{
				throw new InvalidOperationException("Willowbrook could not be saved.");
			}
		}

		private static void AddListener(Camera camera)
		{
			if (UnityEngine.Object.FindAnyObjectByType<AudioListener>() == null)
			{
				Undo.AddComponent<AudioListener>(camera.gameObject);
			}
		}

		private static WeatherStateData State(string name, string source, Action<WeatherStateData> tune)
		{
			string path = Folder + "/" + name + ".asset";
			WeatherStateData state = AssetDatabase.LoadAssetAtPath<WeatherStateData>(path);

			if (state != null)
			{
				return state;
			}

			if (!AssetDatabase.CopyAsset(VendorPresets + source + ".asset", path))
			{
				throw new InvalidOperationException("Weather preset could not be copied: " + source);
			}

			state = Require<WeatherStateData>(path);
			tune(state);
			EditorUtility.SetDirty(state);

			return state;
		}

		private static Material RainMaterial()
		{
			string path = Folder + "/Rain.mat";
			Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

			if (material != null)
			{
				return material;
			}

			Shader shader = Shader.Find(ParticleShader);

			if (shader == null)
			{
				throw new InvalidOperationException("Missing shader: " + ParticleShader);
			}

			material = new Material(shader);
			material.SetFloat("_Surface", 1f);
			material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
			material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
			material.SetFloat("_ZWrite", 0f);
			material.SetOverrideTag("RenderType", "Transparent");
			material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
			material.renderQueue = (int)RenderQueue.Transparent;
			AssetDatabase.CreateAsset(material, path);

			return material;
		}

		private static T Child<T>(GameObject root, string name) where T : Component
		{
			GameObject child = new GameObject(name);
			child.transform.SetParent(root.transform, false);

			return child.AddComponent<T>();
		}

		private static void Set(Component component, string field, Action<SerializedProperty> assign)
		{
			SerializedObject serialized = new SerializedObject(component);
			SerializedProperty property = serialized.FindProperty(field);

			if (property == null)
			{
				throw new InvalidOperationException("Missing serialized field: " + field);
			}

			assign(property);
			serialized.ApplyModifiedPropertiesWithoutUndo();
		}

		private static T Require<T>(string path) where T : UnityEngine.Object
		{
			T asset = AssetDatabase.LoadAssetAtPath<T>(path);

			return asset != null ? asset : throw new InvalidOperationException("Missing asset: " + path);
		}
	}
}
