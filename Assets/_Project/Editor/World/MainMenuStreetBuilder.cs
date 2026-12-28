using System;
using System.Collections.Generic;
using LifeSim.Presentation.Animation;
using LifeSim.Presentation.UI.MainMenu;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LifeSim.Editor.World
{
	public static class MainMenuStreetBuilder
	{
		public const string ScenePath = "Assets/_Project/Scenes/MainMenu.unity";
		public const string RootName = "__GeneratedByMainMenuStreetBuilder";

		private const string CharacterFolder = "Assets/_Project/Prefabs/Characters/";
		private const string VolumeProfilePath = "Assets/_Project/Settings/Rendering/Willowbrook_VolumeProfile.asset";
		private const string SkyPath = "Assets/_Project/Settings/Lighting/MainMenuSky.mat";
		private const string SkyShader = "Skybox/Procedural";
		private const float FieldOfView = 36f;
		private const float WidestAspect = 2.4f;
		private const float ViewDistance = 260f;
		private const float NearClip = 0.1f;
		private const float SunIntensity = 2.3f;
		private const float SwayMargin = 3f;

		private static readonly Vector3 CameraPosition = new Vector3(-84f, 1.45f, 36f);
		private static readonly Vector3 CameraTarget = new Vector3(-60f, 1.75f, 52f);
		private static readonly Vector3 SunAngles = new Vector3(36f, 30f, 0f);
		private static readonly Color SunColor = new Color(1f, 0.9f, 0.74f);

		private static readonly Placement[] People =
		{
			new Placement("character_female_adult_17", 0.42f, 5.25f, -10f),
			new Placement("character_male_adult_02", 1.22f, 5.6f, -4f),
			new Placement("character_male_adult_12", 2.02f, 5.3f, 10f)
		};

		[MenuItem("LifeSim/World/Build Main Menu Street")]
		public static void BuildActiveScene()
		{
			Scene menu = SceneManager.GetActiveScene();

			if (menu.path != ScenePath || menu.isDirty || SceneManager.sceneCount != 1 || EditorApplication.isPlayingOrWillChangePlaymode)
			{
				throw new InvalidOperationException("Open only the saved MainMenu scene in Edit Mode.");
			}

			MainMenuBootstrap bootstrap = UnityEngine.Object.FindAnyObjectByType<MainMenuBootstrap>();
			VolumeProfile profile = Require<VolumeProfile>(VolumeProfilePath);

			if (bootstrap == null)
			{
				throw new InvalidOperationException("MainMenu has no MainMenuBootstrap.");
			}

			Scene town = EditorSceneManager.OpenScene(WillowbrookGrayboxBuilder.ScenePath, OpenSceneMode.Additive);
			GameObject root;

			try
			{
				GameObject source = Array.Find(town.GetRootGameObjects(), candidate => candidate.name == WillowbrookGrayboxBuilder.GeneratedRoot);

				if (source == null)
				{
					throw new InvalidOperationException("The generated Willowbrook root is missing.");
				}

				GameObject previous = Array.Find(menu.GetRootGameObjects(), candidate => candidate.name == RootName);

				if (previous != null)
				{
					UnityEngine.Object.DestroyImmediate(previous);
				}

				root = new GameObject(RootName);
				SceneManager.MoveGameObjectToScene(root, menu);
				Camera camera = CreateCamera(root.transform);
				CopyStreet(source, camera, Child(root.transform, "Street"));
				RenderSettings.sun = CreateSun(root.transform);
				Volume volume = Child(root.transform, "Volume").gameObject.AddComponent<Volume>();
				volume.isGlobal = true;
				volume.sharedProfile = profile;
				CharacterClipPlayer[] people = CreatePeople(root.transform, camera, source);
				MenuStreetView view = root.AddComponent<MenuStreetView>();
				view.Configure(camera, people);
				bootstrap.Configure(view);
				EditorUtility.SetDirty(bootstrap);
			}
			finally
			{
				EditorSceneManager.CloseScene(town, true);
			}

			ConfigureEnvironment();
			EditorSceneManager.MarkSceneDirty(menu);

			if (!EditorSceneManager.SaveScene(menu))
			{
				throw new InvalidOperationException("MainMenu could not be saved.");
			}
		}

		private static Camera CreateCamera(Transform root)
		{
			GameObject holder = Child(root, "Menu Camera").gameObject;
			holder.tag = "MainCamera";
			holder.transform.SetPositionAndRotation(CameraPosition, Quaternion.LookRotation(CameraTarget - CameraPosition));
			Camera camera = holder.AddComponent<Camera>();
			camera.clearFlags = CameraClearFlags.Skybox;
			camera.fieldOfView = FieldOfView;
			camera.nearClipPlane = NearClip;
			camera.farClipPlane = ViewDistance;
			UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
			data.renderPostProcessing = true;
			data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

			return camera;
		}

		private static void CopyStreet(GameObject source, Camera camera, Transform street)
		{
			Matrix4x4 projection = Matrix4x4.Perspective(FieldOfView + SwayMargin, WidestAspect, NearClip, ViewDistance);
			Plane[] frustum = GeometryUtility.CalculateFrustumPlanes(projection * camera.worldToCameraMatrix);

			foreach (MeshRenderer renderer in source.GetComponentsInChildren<MeshRenderer>())
			{
				MeshFilter filter = renderer.GetComponent<MeshFilter>();

				if (!renderer.enabled || filter == null || filter.sharedMesh == null)
				{
					continue;
				}

				if (!GeometryUtility.TestPlanesAABB(frustum, renderer.bounds))
				{
					continue;
				}

				GameObject copy = Child(street, renderer.name).gameObject;
				copy.transform.SetPositionAndRotation(renderer.transform.position, renderer.transform.rotation);
				copy.transform.localScale = renderer.transform.lossyScale;
				copy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
				MeshRenderer target = copy.AddComponent<MeshRenderer>();
				target.sharedMaterials = renderer.sharedMaterials;
				target.shadowCastingMode = renderer.shadowCastingMode;
				target.receiveShadows = renderer.receiveShadows;
				GameObjectUtility.SetStaticEditorFlags(copy, StaticEditorFlags.BatchingStatic);
			}
		}

		private static Light CreateSun(Transform root)
		{
			Light sun = Child(root, "Sun").gameObject.AddComponent<Light>();
			sun.transform.rotation = Quaternion.Euler(SunAngles);
			sun.type = LightType.Directional;
			sun.color = SunColor;
			sun.intensity = SunIntensity;
			sun.shadows = LightShadows.Soft;

			return sun;
		}

		private static CharacterClipPlayer[] CreatePeople(Transform root, Camera camera, GameObject town)
		{
			List<CharacterClipPlayer> people = new List<CharacterClipPlayer>();
			Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
			Vector3 right = Vector3.Cross(Vector3.up, forward);
			Physics.SyncTransforms();

			foreach (Placement placement in People)
			{
				Vector3 position = CameraPosition + forward * placement.Distance + right * placement.Side;
				position.y = GroundHeight(position, town);
				Vector3 towardViewer = Vector3.ProjectOnPlane(CameraPosition - position, Vector3.up);
				Quaternion rotation = Quaternion.LookRotation(towardViewer) * Quaternion.Euler(0f, placement.Turn, 0f);
				GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(Require<GameObject>(CharacterFolder + placement.Prefab + ".prefab"), root);
				PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
				CharacterClipPlayer model = instance.GetComponentInChildren<CharacterClipPlayer>(true);
				model.transform.SetParent(root, false);
				model.transform.SetPositionAndRotation(position, rotation);
				model.name = placement.Prefab;
				UnityEngine.Object.DestroyImmediate(instance);
				people.Add(model);
			}

			return people.ToArray();
		}

		private static float GroundHeight(Vector3 position, GameObject town)
		{
			Ray ray = new Ray(new Vector3(position.x, CameraPosition.y, position.z), Vector3.down);

			return Physics.Raycast(ray, out RaycastHit hit, CameraPosition.y * 2f)
				? hit.point.y
				: throw new InvalidOperationException("There is no ground under " + position + " in " + town.name + ".");
		}

		private static void ConfigureEnvironment()
		{
			RenderSettings.ambientMode = AmbientMode.Trilight;
			RenderSettings.ambientSkyColor = new Color(0.66f, 0.76f, 0.92f);
			RenderSettings.ambientEquatorColor = new Color(0.66f, 0.66f, 0.64f);
			RenderSettings.ambientGroundColor = new Color(0.44f, 0.45f, 0.35f);
			RenderSettings.fog = false;
			RenderSettings.skybox = Sky();
		}

		private static Material Sky()
		{
			Material sky = AssetDatabase.LoadAssetAtPath<Material>(SkyPath);

			if (sky != null)
			{
				return sky;
			}

			sky = new Material(Shader.Find(SkyShader));
			sky.SetFloat("_SunDisk", 0f);
			sky.SetFloat("_AtmosphereThickness", 0.75f);
			sky.SetFloat("_Exposure", 1.75f);
			sky.SetColor("_SkyTint", new Color(0.42f, 0.5f, 0.62f));
			sky.SetColor("_GroundColor", new Color(0.72f, 0.8f, 0.86f));
			AssetDatabase.CreateAsset(sky, SkyPath);

			return sky;
		}

		private static Transform Child(Transform parent, string name)
		{
			GameObject child = new GameObject(name);
			child.transform.SetParent(parent, false);

			return child.transform;
		}

		private static T Require<T>(string path) where T : UnityEngine.Object
		{
			T asset = AssetDatabase.LoadAssetAtPath<T>(path);

			return asset != null ? asset : throw new InvalidOperationException("Missing asset: " + path);
		}

		private readonly struct Placement
		{
			public Placement(string prefab, float side, float distance, float turn)
			{
				Prefab = prefab;
				Side = side;
				Distance = distance;
				Turn = turn;
			}

			public string Prefab { get; }

			public float Side { get; }

			public float Distance { get; }

			public float Turn { get; }
		}
	}
}
