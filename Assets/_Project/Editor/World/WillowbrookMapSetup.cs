using System;
using LifeSim.Bootstrap;
using LifeSim.Editor.Characters;
using LifeSim.Editor.Furniture;
using LifeSim.Infrastructure.Content;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.UI.HUD;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.Vfx;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace LifeSim.Editor.World
{
	public static class WillowbrookMapSetup
	{
		private const string HudPath = "Assets/_Project/UI/Screens/InteractionPrototype/";
		private const string BuildPath = "Assets/_Project/UI/Screens/BuildMode/BuildMode.uxml";
		private const string MapPath = "Assets/_Project/UI/Screens/TownMap/TownMap.uxml";
		private const string ActionEffectsPath = "Assets/_Project/Content/Vfx/ActionEffects.asset";
		private const string CharacterCatalogPath = "Assets/_Project/Content/Definitions/RocketboxCharacters.asset";

		[MenuItem("LifeSim/World/Configure Willowbrook Session")]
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

			if (!Configure(root.transform))
			{
				return;
			}

			EditorSceneManager.MarkSceneDirty(scene);

			if (!EditorSceneManager.SaveScene(scene))
			{
				throw new InvalidOperationException("Willowbrook could not be saved.");
			}
		}

		public static bool Configure(Transform root)
		{
			WillowbrookScope existing = root.GetComponentInChildren<WillowbrookScope>(true);

			if (existing != null)
			{
				return AssignMissingCatalog(existing);
			}

			CityLayoutAsset layout = Require<CityLayoutAsset>(WillowbrookGrayboxBuilder.ManifestPath);
			GameDataDefinitionsAsset definitions = Require<GameDataDefinitionsAsset>("Assets/_Project/Content/Definitions/GameDataDefinitions.asset");
			GameObject actor = Require<GameObject>(CharacterPrefabBuilder.PrefabPath(CharacterPrefabBuilder.DefaultWoman));
			VisualTreeAsset hud = Require<VisualTreeAsset>(HudPath + "Hud.uxml");
			PanelSettings settings = Require<PanelSettings>(HudPath + "HudPanelSettings.asset");
			VisualTreeAsset map = Require<VisualTreeAsset>(MapPath);
			PrototypeCameraController camera = root.GetComponentInChildren<PrototypeCameraController>();
			Transform locations = root.Find("Locations");
			Transform spawn = locations == null ? null : locations.Find("town_willowbrook.h01/entrance_home/Sidewalk");

			if (camera == null || spawn == null)
			{
				throw new InvalidOperationException("The camera or authored starting entrance is missing.");
			}

			CityLayoutData blueprint = layout.ReadLayout();

			foreach (LayoutLot lot in blueprint.lots)
			{
				foreach (LayoutEntrance entrance in lot.entrances)
				{
					if (locations.Find(blueprint.cityId + "." + lot.id + "/" + entrance.id + "/Inside") == null)
					{
						throw new InvalidOperationException("An authored arrival marker is missing for " + lot.id + "/" + entrance.id);
					}
				}
			}

			GameObject runtime = new GameObject("Town Session");
			Undo.RegisterCreatedObjectUndo(runtime, "Configure Willowbrook map");
			runtime.transform.SetParent(root, false);
			GameObject hudObject = new GameObject("Town HUD");
			hudObject.transform.SetParent(runtime.transform, false);
			UIDocument document = hudObject.AddComponent<UIDocument>();
			document.panelSettings = settings;
			document.visualTreeAsset = hud;
			LiveHudView liveHud = hudObject.AddComponent<LiveHudView>();
			InteractionHudView interactionHud = hudObject.AddComponent<InteractionHudView>();

			WillowbrookScope scope = Undo.AddComponent<WillowbrookScope>(runtime);
			SerializedObject serialized = new SerializedObject(scope);
			serialized.FindProperty("_city").objectReferenceValue = layout;
			serialized.FindProperty("_definitions").objectReferenceValue = definitions;
			serialized.FindProperty("_homeGoods").objectReferenceValue = HomeCatalogueBuilder.Load();
			serialized.FindProperty("_actionEffects").objectReferenceValue = Require<ActionVfxAsset>(ActionEffectsPath);
			serialized.FindProperty("_hudDocument").objectReferenceValue = document;
			serialized.FindProperty("_mapLayout").objectReferenceValue = map;
			serialized.FindProperty("_buildLayout").objectReferenceValue = Require<VisualTreeAsset>(BuildPath);
			serialized.FindProperty("_locations").objectReferenceValue = locations;
			serialized.FindProperty("_cameraRig").objectReferenceValue = camera;
			serialized.FindProperty("_playerPrefab").objectReferenceValue = actor;
			serialized.FindProperty("_characterCatalog").objectReferenceValue =
				Require<CharacterCatalog>(CharacterCatalogPath);
			serialized.FindProperty("_liveHud").objectReferenceValue = liveHud;
			serialized.FindProperty("_interactionHud").objectReferenceValue = interactionHud;
			serialized.FindProperty("_homeDwellingId").stringValue = "town_willowbrook.h01.home";
			serialized.ApplyModifiedProperties();

			return true;
		}

		private static bool AssignMissingCatalog(WillowbrookScope scope)
		{
			SerializedObject serialized = new SerializedObject(scope);
			SerializedProperty catalog = serialized.FindProperty("_characterCatalog");

			if (catalog.objectReferenceValue != null)
			{
				return false;
			}

			catalog.objectReferenceValue = Require<CharacterCatalog>(CharacterCatalogPath);

			return serialized.ApplyModifiedProperties();
		}

		private static T Require<T>(string path) where T : UnityEngine.Object
		{
			T asset = AssetDatabase.LoadAssetAtPath<T>(path);

			return asset != null ? asset : throw new InvalidOperationException("Missing asset: " + path);
		}
	}
}
