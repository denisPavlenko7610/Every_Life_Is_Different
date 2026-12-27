using System.Collections;
using System.Collections.Generic;
using LifeSim.Presentation.Audio;
using NUnit.Framework;
using RD.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LifeSim.PlayModeTests
{
	public sealed class AudioPresentationPlayTests
	{
		private const string MixerPath = "Assets/_Project/Settings/Audio/GameAudio.mixer";

		private readonly List<AudioClip> _clips = new List<AudioClip>();
		private readonly List<AudioCue> _cues = new List<AudioCue>();
		private readonly List<AudioClipDefinition> _definitions = new List<AudioClipDefinition>();
		private GameObject _owner;
		private AudioMixer _mixer;
		private AudioService _audio;
		private AudioLoopRegistry _loops;
		private MusicController _music;
		private GameObject _uiDocumentObject;
		private UiAudioSignalBridge _uiBridge;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			_mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
			Assert.IsNotNull(_mixer);
			_owner = new GameObject("AudioPresentationPlayTests");
			_audio = new AudioService(_owner.transform);
			_loops = new AudioLoopRegistry(_audio);
			yield return null;
		}

		[UnityTearDown]
		public IEnumerator TearDown()
		{
			_uiBridge?.Dispose();
			_music?.Dispose();
			_loops?.Dispose();
			_audio?.Dispose();

			if (_owner != null)
			{
				Object.Destroy(_owner);
			}

			if (_uiDocumentObject != null)
			{
				Object.Destroy(_uiDocumentObject);
			}

			foreach (AudioClipDefinition definition in _definitions)
			{
				if (definition != null)
				{
					Object.Destroy(definition);
				}
			}

			foreach (AudioCue cue in _cues)
			{
				if (cue != null)
				{
					Object.Destroy(cue);
				}
			}

			foreach (AudioClip clip in _clips)
			{
				if (clip != null)
				{
					Object.Destroy(clip);
				}
			}

			yield return null;
		}

		[UnityTest]
		public IEnumerator LoopRegistry_ReplacesOwnerAndPauseResumeKeepsOneVoice()
		{
			AudioCue cue = CreateCue(AudioBus.Ambience, true, 0f, 0f);

			Assert.IsTrue(_loops.TryStart("zone.park", cue, Vector3.zero));
			Assert.AreEqual(1, _loops.ActiveCount);
			Assert.AreEqual(1, _audio.ActiveVoiceCount);
			Assert.IsTrue(_loops.IsPlaying("zone.park"));

			Assert.IsTrue(_loops.TryStart("zone.park", cue, Vector3.one));
			Assert.AreEqual(1, _loops.ActiveCount);
			Assert.AreEqual(1, _audio.ActiveVoiceCount);

			_loops.SetPaused(true);
			Assert.AreEqual(1, _loops.ActiveCount);
			_loops.SetPaused(false);
			Assert.IsTrue(_loops.IsPlaying("zone.park"));

			Assert.IsTrue(_loops.Stop("zone.park"));
			Assert.IsFalse(_loops.Stop("zone.park"));
			Assert.AreEqual(0, _loops.ActiveCount);
			Assert.AreEqual(0, _audio.ActiveVoiceCount);
			yield return null;
		}

		[UnityTest]
		public IEnumerator MusicController_CrossfadesToNewStateAndDoesNotRestartSameState()
		{
			AudioClipDefinition firstMenuTrack = CreateDefinition("music.menu.first", AudioBus.Music, AudioMusicState.MainMenu,
				CreateCue(AudioBus.Music, false, 0.02f, 0.02f, 4800));
			AudioClipDefinition secondMenuTrack = CreateDefinition("music.menu.second", AudioBus.Music, AudioMusicState.MainMenu,
				CreateCue(AudioBus.Music, false, 0.08f, 0.08f));
			AudioClipDefinition day = CreateDefinition("music.day", AudioBus.Music, AudioMusicState.Day,
				CreateCue(AudioBus.Music, false, 0.08f, 0.08f));
			AudioCueCatalog catalog = new AudioCueCatalog(new[] { firstMenuTrack, secondMenuTrack, day });
			_music = new MusicController(_audio, catalog);

			_music.SetState(AudioMusicState.MainMenu);
			Assert.AreEqual("music.menu.first", _music.CurrentTrackKey);
			Assert.AreEqual(1, _audio.ActiveVoiceCount);

			_music.SetState(AudioMusicState.MainMenu);
			Assert.AreEqual(1, _audio.ActiveVoiceCount);
			yield return new WaitForSecondsRealtime(0.2f);
			_music.Tick();
			Assert.AreEqual("music.menu.second", _music.CurrentTrackKey);
			Assert.AreEqual(1, _audio.ActiveVoiceCount);

			_music.SetState(AudioMusicState.Day);
			Assert.AreEqual("music.day", _music.CurrentTrackKey);
			Assert.AreEqual(2, _audio.ActiveVoiceCount);
			yield return new WaitForSecondsRealtime(0.25f);
			Assert.AreEqual(1, _audio.ActiveVoiceCount);

			_music.Stop(0f);
			Assert.AreEqual(0, _audio.ActiveVoiceCount);
		}

		[UnityTest]
		public IEnumerator UiClickBridgePlaysOneCueAndUnregistersOnDispose()
		{
			AudioClipDefinition definition = AssetDatabase.LoadAssetAtPath<AudioClipDefinition>(
				"Assets/_Project/Settings/Audio/Definitions/AudioClipDefinition_UI_Click.asset");
			PanelSettings panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/_Project/UI/Screens/InteractionPrototype/HudPanelSettings.asset");
			Assert.IsNotNull(definition);
			Assert.IsNotNull(panelSettings);
			AudioCueCatalog catalog = new AudioCueCatalog(new[] { definition });
			_uiDocumentObject = new GameObject("UiAudioSignalBridgeTest");
			UIDocument document = _uiDocumentObject.AddComponent<UIDocument>();
			document.panelSettings = panelSettings;
			yield return null;

			VisualElement root = document.rootVisualElement;
			Assert.IsNotNull(root.panel);
			Button button = new Button();
			root.Add(button);
			_uiBridge = new UiAudioSignalBridge(_audio, catalog, document);
			_uiBridge.Start();
			_uiBridge.Start();

			SendClick(button);

			Assert.AreEqual(1, _audio.ActiveVoiceCount);
			_uiBridge.Dispose();
			yield return new WaitForSecondsRealtime(0.15f);
			Assert.AreEqual(0, _audio.ActiveVoiceCount);

			SendClick(button);

			Assert.AreEqual(0, _audio.ActiveVoiceCount);
		}

		private static void SendClick(VisualElement target)
		{
			using (ClickEvent click = ClickEvent.GetPooled())
			{
				click.target = target;
				target.SendEvent(click);
			}
		}

		private AudioCue CreateCue(AudioBus bus, bool loop, float fadeInSeconds, float fadeOutSeconds, int sampleCount = 48000)
		{
			AudioClip clip = AudioClip.Create("AudioCueTest", sampleCount, 1, 48000, false);
			AudioCue cue = ScriptableObject.CreateInstance<AudioCue>();
			SerializedObject serializedCue = new SerializedObject(cue);
			SerializedProperty clips = serializedCue.FindProperty("_clips");
			clips.arraySize = 1;
			SerializedProperty clipEntry = clips.GetArrayElementAtIndex(0);
			clipEntry.FindPropertyRelative("_clip").objectReferenceValue = clip;
			clipEntry.FindPropertyRelative("_weight").floatValue = 1f;
			serializedCue.FindProperty("_output").objectReferenceValue = AudioMixerBuses.FindGroup(_mixer, bus);
			serializedCue.FindProperty("_loop").boolValue = loop;
			serializedCue.FindProperty("_ignoreListenerPause").boolValue = bus == AudioBus.Music || bus == AudioBus.Ui;
			serializedCue.FindProperty("_fadeInSeconds").floatValue = fadeInSeconds;
			serializedCue.FindProperty("_fadeOutSeconds").floatValue = fadeOutSeconds;
			serializedCue.FindProperty("_maxInstances").intValue = 4;
			serializedCue.ApplyModifiedPropertiesWithoutUndo();
			_clips.Add(clip);
			_cues.Add(cue);

			return cue;
		}

		private AudioClipDefinition CreateDefinition(string key, AudioBus bus, AudioMusicState state, AudioCue cue)
		{
			AudioClipDefinition definition = ScriptableObject.CreateInstance<AudioClipDefinition>();
			SerializedObject serializedDefinition = new SerializedObject(definition);
			serializedDefinition.FindProperty("_key").stringValue = key;
			serializedDefinition.FindProperty("_cue").objectReferenceValue = cue;
			serializedDefinition.FindProperty("_bus").enumValueIndex = (int)bus;
			serializedDefinition.FindProperty("_musicState").enumValueIndex = (int)state;
			serializedDefinition.FindProperty("_signal").enumValueIndex = (int)AudioCueSignal.None;
			serializedDefinition.ApplyModifiedPropertiesWithoutUndo();
			_definitions.Add(definition);

			return definition;
		}
	}
}