using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Infrastructure.Content;
using LifeSim.Presentation.Audio;
using LifeSim.Presentation.Cameras;
using NUnit.Framework;
using RD.Audio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace LifeSim.EditModeTests
{
	public sealed class AudioPresentationTests
	{
		private const string MixerPath = "Assets/_Project/Settings/Audio/GameAudio.mixer";
		private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu.unity";
		private const string WillowbrookScenePath = "Assets/_Project/Scenes/Willowbrook.unity";
		private const string UiClickDefinitionPath = "Assets/_Project/Settings/Audio/Definitions/AudioClipDefinition_UI_Click.asset";
		private const string ReadStartedDefinitionPath = "Assets/_Project/Settings/Audio/Definitions/AudioClipDefinition_ReadStarted.asset";
		private const string ReadCompletedDefinitionPath = "Assets/_Project/Settings/Audio/Definitions/AudioClipDefinition_ReadCompleted.asset";
		private const string AmbienceDefinitionPath = "Assets/_Project/Settings/Audio/Definitions/AudioClipDefinition_WillowbrookAmbience.asset";
		private const string UiClickClipPath = "Assets/ThirdPartyAssets/Audio/SFX/kenney_ui-audio/Audio/click1.ogg";
		private const string PageTurnClipPath = "Assets/ThirdPartyAssets/Audio/SFX/Sonniss.com-GDC2026-GameAudioBundle/344 Audio - Antique Books/PAPRMisc_Antique Books Flicking Through Pages 11_344 Audio_Antiques - Books.wav";
		private const string AmbienceClipPath = "Assets/ThirdPartyAssets/Audio/SFX/Sonniss.com-GDC2026-GameAudioBundle/Epic Stock Media - Public Spaces - Urban Life Exteriors/AMBTown_City Courtyard Calm Street Distant Traffic Children Playing 03_ESM_CPS.wav";
		private const float MarketZonePadding = 5f;
		private const float MarketZoneHeight = 12f;
		private const float MarketZoneCenterHeight = 5f;

		[TestCase(0, AudioMusicState.Night)]
		[TestCase(5, AudioMusicState.Night)]
		[TestCase(6, AudioMusicState.Morning)]
		[TestCase(11, AudioMusicState.Morning)]
		[TestCase(12, AudioMusicState.Day)]
		[TestCase(17, AudioMusicState.Day)]
		[TestCase(18, AudioMusicState.Evening)]
		[TestCase(21, AudioMusicState.Evening)]
		[TestCase(22, AudioMusicState.Night)]
		[TestCase(23, AudioMusicState.Night)]
		public void MusicStateForHour_UsesStableDaypartBoundaries(int hour, AudioMusicState expected)
		{
			Assert.AreEqual(expected, AudioStateDriver.StateForHour(hour));
		}

		[TestCase(-1)]
		[TestCase(24)]
		public void MusicStateForHour_RejectsInvalidHours(int hour)
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => AudioStateDriver.StateForHour(hour));
		}

		[Test]
		public void VolumeConversion_ClampsNormalizedValuesAndProvidesMute()
		{
			Assert.AreEqual(-80f, AudioMixerBuses.DecibelsFor(0f));
			Assert.AreEqual(0f, AudioMixerBuses.DecibelsFor(1f));
			Assert.AreEqual(-80f, AudioMixerBuses.DecibelsFor(-1f));
			Assert.AreEqual(0f, AudioMixerBuses.DecibelsFor(2f));
			Assert.AreEqual(-6.0206f, AudioMixerBuses.DecibelsFor(0.5f), 0.001f);
		}

		[TestCase(0.2f, GameSpeed.Normal, 0.2f)]
		[TestCase(0.2f, GameSpeed.Fast, 0.6f)]
		[TestCase(0.2f, GameSpeed.Fastest, 2f)]
		public void ActionCueCooldown_ScalesWithGameSpeed(float baseSeconds, GameSpeed speed, float expectedSeconds)
		{
			Assert.AreEqual(expectedSeconds, AudioActionSignalBridge.CooldownFor(baseSeconds, speed), 0.001f);
		}

		[Test]
		public void ActionCueCooldown_RejectsInvalidInputs()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => AudioActionSignalBridge.CooldownFor(-1f, GameSpeed.Normal));
			Assert.Throws<ArgumentOutOfRangeException>(() => AudioActionSignalBridge.CooldownFor(float.NaN, GameSpeed.Normal));
			Assert.Throws<ArgumentOutOfRangeException>(() => AudioActionSignalBridge.CooldownFor(1f, (GameSpeed)0));
		}

		[Test]
		public void Mixer_ContainsRoutedGroupsAndEveryExposedVolumeParameter()
		{
			AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);

			Assert.IsNotNull(mixer);
			Assert.IsNotNull(AudioMixerBuses.FindGroup(mixer, AudioBus.Music));
			Assert.IsNotNull(AudioMixerBuses.FindGroup(mixer, AudioBus.Ambience));
			Assert.IsNotNull(AudioMixerBuses.FindGroup(mixer, AudioBus.WorldSfx));
			Assert.IsNotNull(AudioMixerBuses.FindGroup(mixer, AudioBus.FoleySfx));
			Assert.IsNotNull(AudioMixerBuses.FindGroup(mixer, AudioBus.Ui));

			string[] parameters =
			{
				AudioMixerBuses.MasterVolumeParameter,
				AudioMixerBuses.MusicVolumeParameter,
				AudioMixerBuses.AmbienceVolumeParameter,
				AudioMixerBuses.SfxVolumeParameter,
				AudioMixerBuses.UiVolumeParameter
			};

			foreach (string parameter in parameters)
			{
				Assert.IsTrue(mixer.GetFloat(parameter, out _), parameter);
			}
		}

		[Test]
		public void CueCatalog_EmptyCatalogHasNoMusicOrActionCues()
		{
			AudioCueCatalog catalog = new AudioCueCatalog(null);

			Assert.AreEqual(0, catalog.Definitions.Count);
			Assert.AreEqual(0, catalog.MusicFor(AudioMusicState.Morning).Count);
			Assert.IsFalse(catalog.TryGetActionCue("cook", AudioCueSignal.ActionStarted, out _));
			Assert.IsFalse(catalog.TryGetActionCue("cook", AudioCueSignal.None, out _));
		}

		[Test]
		public void CueCatalog_RejectsNullDefinitionEntries()
		{
			Assert.Throws<ArgumentException>(() => new AudioCueCatalog(new AudioClipDefinition[] { null }));
		}

		[Test]
		public void Aud13AudioDefinitionsUseValidatedCuesAndExistingClips()
		{
			AudioClipDefinition uiClick = AssetDatabase.LoadAssetAtPath<AudioClipDefinition>(UiClickDefinitionPath);
			AudioClipDefinition readStarted = AssetDatabase.LoadAssetAtPath<AudioClipDefinition>(ReadStartedDefinitionPath);
			AudioClipDefinition readCompleted = AssetDatabase.LoadAssetAtPath<AudioClipDefinition>(ReadCompletedDefinitionPath);
			AudioClipDefinition ambience = AssetDatabase.LoadAssetAtPath<AudioClipDefinition>(AmbienceDefinitionPath);
			Assert.IsNotNull(uiClick);
			Assert.IsNotNull(readStarted);
			Assert.IsNotNull(readCompleted);
			Assert.IsNotNull(ambience);

			AudioCueCatalog menuCatalog = new AudioCueCatalog(new[] { uiClick });
			AudioCueCatalog gameplayCatalog = new AudioCueCatalog(new[] { uiClick, readStarted, readCompleted, ambience });
			Assert.AreSame(uiClick, menuCatalog.Definitions[0]);
			Assert.AreSame(readStarted, GetActionCue(gameplayCatalog, "read", AudioCueSignal.ActionStarted));
			Assert.AreSame(readCompleted, GetActionCue(gameplayCatalog, "read", AudioCueSignal.ActionCompleted));
			Assert.AreEqual(AudioBus.Ui, uiClick.Bus);
			Assert.AreEqual(AudioBus.FoleySfx, readStarted.Bus);
			Assert.AreEqual(AudioBus.FoleySfx, readCompleted.Bus);
			Assert.AreEqual(AudioBus.Ambience, ambience.Bus);
			Assert.AreEqual(0f, uiClick.Cue.SpatialBlend);
			Assert.IsTrue(uiClick.Cue.IgnoreListenerPause);
			Assert.IsFalse(uiClick.Cue.Loop);
			Assert.Greater(readStarted.Cue.SpatialBlend, 0f);
			Assert.IsFalse(readStarted.Cue.IgnoreListenerPause);
			AssertHeardFromTheHomeCamera(readStarted.Cue);
			AssertHeardFromTheHomeCamera(readCompleted.Cue);
			Assert.IsTrue(ambience.Cue.Loop);
			Assert.Greater(ambience.Cue.FadeInSeconds, 0f);
			Assert.Greater(ambience.Cue.FadeOutSeconds, 0f);
			Assert.AreSame(AssetDatabase.LoadAssetAtPath<AudioClip>(UiClickClipPath), ClipOf(uiClick.Cue));
			Assert.AreSame(AssetDatabase.LoadAssetAtPath<AudioClip>(PageTurnClipPath), ClipOf(readStarted.Cue));
			Assert.AreSame(AssetDatabase.LoadAssetAtPath<AudioClip>(PageTurnClipPath), ClipOf(readCompleted.Cue));
			Assert.AreSame(AssetDatabase.LoadAssetAtPath<AudioClip>(AmbienceClipPath), ClipOf(ambience.Cue));

			AudioImporter importer = AssetImporter.GetAtPath(AmbienceClipPath) as AudioImporter;
			Assert.IsNotNull(importer);
			Assert.AreEqual(AudioClipLoadType.Streaming, importer.defaultSampleSettings.loadType);
			Assert.IsTrue(importer.loadInBackground);
		}

		[Test]
		public void Aud13ScenesHaveTheExpectedListenersDocumentsAndAmbienceZone()
		{
			Scene mainMenu = OpenAdditively(MainMenuScenePath, out bool openedMainMenu);

			try
			{
				MonoBehaviour menuScope = UniqueBehaviourOfType(mainMenu, "MainMenuScope");
				UIDocument[] documents = ComponentsInScene<UIDocument>(mainMenu);
				AudioListener[] listeners = ComponentsInScene<AudioListener>(mainMenu);
				Assert.AreEqual(1, documents.Length);
				Assert.AreEqual(1, listeners.Length);
				Assert.AreSame(menuScope.gameObject, listeners[0].gameObject);

				SerializedObject serializedScope = new SerializedObject(menuScope);
				Assert.AreSame(documents[0], serializedScope.FindProperty("_document").objectReferenceValue);
				Assert.AreSame(AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath), serializedScope.FindProperty("_audioMixer").objectReferenceValue);
				AssertDefinitions(serializedScope.FindProperty("_audioDefinitions"), new[]
				{
					AssetDatabase.LoadAssetAtPath<AudioClipDefinition>(UiClickDefinitionPath)
				});
			}
			finally
			{
				CloseIfOpened(mainMenu, openedMainMenu);
			}

			Scene willowbrook = OpenAdditively(WillowbrookScenePath, out bool openedWillowbrook);

			try
			{
				MonoBehaviour willowbrookScope = UniqueBehaviourOfType(willowbrook, "WillowbrookScope");
				AudioListener[] listeners = ComponentsInScene<AudioListener>(willowbrook);
				Camera[] cameras = ComponentsInScene<Camera>(willowbrook);
				AmbienceZone[] zones = ComponentsInScene<AmbienceZone>(willowbrook);
				Assert.AreEqual(1, listeners.Length);
				Assert.AreEqual(1, cameras.Length);
				Assert.AreSame(cameras[0].transform, listeners[0].transform);
				Assert.AreEqual(1, zones.Length);

				SerializedObject serializedScope = new SerializedObject(willowbrookScope);
				Assert.AreSame(AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath), serializedScope.FindProperty("_audioMixer").objectReferenceValue);
				AssertDefinitions(serializedScope.FindProperty("_audioDefinitions"), new[]
				{
					AssetDatabase.LoadAssetAtPath<AudioClipDefinition>(UiClickDefinitionPath),
					AssetDatabase.LoadAssetAtPath<AudioClipDefinition>(ReadStartedDefinitionPath),
					AssetDatabase.LoadAssetAtPath<AudioClipDefinition>(ReadCompletedDefinitionPath),
					AssetDatabase.LoadAssetAtPath<AudioClipDefinition>(AmbienceDefinitionPath)
				});

				CityLayoutAsset city = serializedScope.FindProperty("_city").objectReferenceValue as CityLayoutAsset;
				Assert.IsNotNull(city);
				LayoutLot market = FindMarketLot(city.ReadLayout());
				Vector3 marketCenter = new Vector3((market.bounds.minX + market.bounds.maxX) * 0.5f, 0f, (market.bounds.minZ + market.bounds.maxZ) * 0.5f);
				Vector3 expectedZoneSize = new Vector3(market.bounds.maxX - market.bounds.minX + MarketZonePadding * 2f, MarketZoneHeight,
					market.bounds.maxZ - market.bounds.minZ + MarketZonePadding * 2f);
				Assert.That(Vector3.Distance(marketCenter, zones[0].transform.position), Is.LessThan(0.001f));
				Assert.IsTrue(zones[0].GetComponent<BoxCollider>().isTrigger);
				Assert.IsTrue(zones[0].GetComponent<Rigidbody>().isKinematic);
				Assert.AreEqual(LayerMask.NameToLayer(AmbienceZone.SensorLayer), zones[0].gameObject.layer);
				Assert.AreEqual(expectedZoneSize, zones[0].GetComponent<BoxCollider>().size);
				Assert.AreEqual(new Vector3(0f, MarketZoneCenterHeight, 0f), zones[0].GetComponent<BoxCollider>().center);
				SerializedObject serializedZone = new SerializedObject(zones[0]);
				Assert.AreEqual("willowbrook.market", serializedZone.FindProperty("_zoneId").stringValue);
				Assert.AreSame(AssetDatabase.LoadAssetAtPath<AudioClipDefinition>(AmbienceDefinitionPath),
					serializedZone.FindProperty("_ambience").objectReferenceValue);
			}
			finally
			{
				CloseIfOpened(willowbrook, openedWillowbrook);
			}
		}

		private static void AssertHeardFromTheHomeCamera(RD.Audio.AudioCue cue)
		{
			PrototypeCameraSettings town = PrototypeCameraSettings.ForTown(new Bounds(), Vector3.zero);
			float distance = PrototypeCameraRules.Distance(town.HomeViewSize, town.FieldOfView);
			Assert.GreaterOrEqual(cue.MinDistance, distance);
			Assert.AreEqual(AudioRolloffMode.Linear, cue.RolloffMode);
		}

		private static AudioClipDefinition GetActionCue(AudioCueCatalog catalog, string actionId, AudioCueSignal signal)
		{
			Assert.IsTrue(catalog.TryGetActionCue(actionId, signal, out AudioClipDefinition definition));

			return definition;
		}

		private static LayoutLot FindMarketLot(CityLayoutData layout)
		{
			foreach (LayoutLot lot in layout.lots)
			{
				if (lot.id == "market")
				{
					return lot;
				}
			}

			Assert.Fail("The Willowbrook city layout has no market lot.");

			return null;
		}

		private static AudioClip ClipOf(RD.Audio.AudioCue cue)
		{
			SerializedObject serializedCue = new SerializedObject(cue);
			SerializedProperty clips = serializedCue.FindProperty("_clips");
			Assert.IsNotNull(clips);
			Assert.AreEqual(1, clips.arraySize);

			return clips.GetArrayElementAtIndex(0).FindPropertyRelative("_clip").objectReferenceValue as AudioClip;
		}

		private static Scene OpenAdditively(string scenePath, out bool openedForTest)
		{
			Scene scene = SceneManager.GetSceneByPath(scenePath);
			openedForTest = !scene.IsValid() || !scene.isLoaded;

			return openedForTest ? EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive) : scene;
		}

		private static void CloseIfOpened(Scene scene, bool openedForTest)
		{
			if (openedForTest)
			{
				EditorSceneManager.CloseScene(scene, true);
			}
		}

		private static T[] ComponentsInScene<T>(Scene scene) where T : Component
		{
			List<T> components = new List<T>();

			foreach (GameObject root in scene.GetRootGameObjects())
			{
				components.AddRange(root.GetComponentsInChildren<T>(true));
			}

			return components.ToArray();
		}

		private static MonoBehaviour UniqueBehaviourOfType(Scene scene, string typeName)
		{
			MonoBehaviour match = null;

			foreach (MonoBehaviour component in ComponentsInScene<MonoBehaviour>(scene))
			{
				if (component == null || component.GetType().Name != typeName)
				{
					continue;
				}

				if (match != null)
				{
					Assert.Fail("The scene contains multiple components of type " + typeName + ".");
				}

				match = component;
			}

			Assert.IsNotNull(match, typeName);

			return match;
		}

		private static void AssertDefinitions(SerializedProperty definitions, AudioClipDefinition[] expected)
		{
			Assert.IsNotNull(definitions);
			Assert.AreEqual(expected.Length, definitions.arraySize);

			for (int index = 0; index < expected.Length; index++)
			{
				Assert.AreSame(expected[index], definitions.GetArrayElementAtIndex(index).objectReferenceValue);
			}
		}
	}
}