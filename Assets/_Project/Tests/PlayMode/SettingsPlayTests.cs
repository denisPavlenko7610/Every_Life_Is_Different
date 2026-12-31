using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Infrastructure.Localization;
using LifeSim.Infrastructure.Settings;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Audio;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.HUD;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.UI.MainMenu;
using LifeSim.Presentation.UI.Notifications;
using LifeSim.Presentation.UI.Settings;
using NUnit.Framework;
using RD.Menus;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.PlayModeTests
{
	public sealed class SettingsPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private static readonly string[] SettingKeys =
		{
			GameSettings.DisplayModeId, GameSettings.ResolutionId, GameSettings.QualityId, GameSettings.VSyncId, GameSettings.FrameRateId,
			GameSettings.MasterVolumeId, GameSettings.MusicVolumeId, GameSettings.AmbienceVolumeId, GameSettings.SfxVolumeId,
			GameSettings.UiVolumeId,
			GameSettings.UiScaleId, GameSettings.ReducedMotionId, GameSettings.SuccessNoticesId
		};

		private bool _hadLanguage;
		private string _language;
		private Keyboard _keyboard;
		private GameViewInputScope _input;
		private UiRouter _router;
		private GameSession _session;
		private GameSettings _settings;
		private TextService _text;
		private UIDocument _document;
		private VisualElement _root;

		[UnitySetUp]
		public IEnumerator Load()
		{
			_hadLanguage = PlayerPrefs.HasKey(LanguagePreference.StorageKey);
			_language = PlayerPrefs.GetString(LanguagePreference.StorageKey, string.Empty);
			PlayerPrefs.SetString(LanguagePreference.StorageKey, LocaleCodes.English);
			DeleteSettingKeys();
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			InteractionPrototypeScope scope = Object.FindAnyObjectByType<InteractionPrototypeScope>();
			_router = scope.Container.Resolve<UiRouter>();
			_session = scope.Container.Resolve<GameSession>();
			_settings = scope.Container.Resolve<GameSettings>();
			_text = scope.Container.Resolve<TextService>();
			_document = Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>();
			_root = _document.rootVisualElement;
			_input = new GameViewInputScope();
			_keyboard = InputSystem.AddDevice<Keyboard>();
		}

		[UnityTearDown]
		public IEnumerator CleanUp()
		{
			InputSystem.RemoveDevice(_keyboard);
			_input?.Dispose();
			Time.timeScale = 1f;
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			DeleteSettingKeys();

			if (_hadLanguage)
			{
				PlayerPrefs.SetString(LanguagePreference.StorageKey, _language);
			}
			else
			{
				PlayerPrefs.DeleteKey(LanguagePreference.StorageKey);
			}
		}

		[UnityTest]
		public IEnumerator PauseOpensSettingsAndEscapeReturnsToThePauseCard()
		{
			yield return OpenSettings();

			Assert.AreEqual(UiRoute.Settings, _router.Current);
			Assert.IsTrue(_session.Clock.IsPaused);
			Assert.AreEqual(DisplayStyle.Flex, Settings.resolvedStyle.display);
			Assert.IsTrue(_root.Q("pause-card").ClassListContains("hidden"));
			Assert.IsTrue(Settings.Contains(_root.focusController.focusedElement as VisualElement), "Keyboard focus must enter the settings screen.");

			yield return Escape();

			Assert.AreEqual(UiRoute.Pause, _router.Current);
			Assert.AreEqual(DisplayStyle.None, Settings.resolvedStyle.display);
			Assert.IsFalse(_root.Q("pause-card").ClassListContains("hidden"));
			Assert.AreSame(_root.Q<Button>("open-settings"), _root.focusController.focusedElement);

			yield return Escape();

			Assert.AreEqual(UiRoute.Live, _router.Current);
		}

		[UnityTest]
		public IEnumerator DropdownPopupUsesTheGameTheme()
		{
			yield return OpenSettings();
			DropdownField mode = _root.Q<DropdownField>(GameSettings.DisplayModeId);

			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = mode;
				mode.SendEvent(submit);
			}

			yield return null;
			yield return null;
			VisualElement list = _root.panel.visualTree.Q(className: "unity-base-dropdown__container-inner");

			Assert.IsNotNull(list);
			Assert.AreEqual(Color.white, list.resolvedStyle.backgroundColor);
		}

		[UnityTest]
		public IEnumerator QualityChangesOnlyAfterApply()
		{
			int before = QualitySettings.GetQualityLevel();
			yield return OpenSettings();
			DropdownField quality = _root.Q<DropdownField>(GameSettings.QualityId);
			string initial = QualityName();
			string target = initial == GraphicsQuality.Low ? GraphicsQuality.Medium : GraphicsQuality.Low;

			try
			{
				quality.index = target == GraphicsQuality.Low ? 0 : 1;
				yield return null;

				Assert.AreEqual(initial, QualityName());

				Click(Settings.Q<Button>("settings-apply"));
				yield return null;

				Assert.AreEqual(target, QualityName());
			}
			finally
			{
				QualitySettings.SetQualityLevel(before, true);
			}
		}

		[UnityTest]
		public IEnumerator AudioSlidersSetIndependentMixerGroupsAndMasterCanMute()
		{
			yield return OpenSettings();
			Assert.IsTrue(_settings.Page.TryGetRow(GameSettings.MasterVolumeId, out SliderRow master));
			Assert.IsTrue(_settings.Page.TryGetRow(GameSettings.MusicVolumeId, out SliderRow music));
			Assert.IsTrue(_settings.Page.TryGetRow(GameSettings.AmbienceVolumeId, out SliderRow ambience));
			Assert.IsTrue(_settings.Page.TryGetRow(GameSettings.SfxVolumeId, out SliderRow sfx));
			Assert.IsTrue(_settings.Page.TryGetRow(GameSettings.UiVolumeId, out SliderRow ui));
			AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/_Project/Settings/Audio/GameAudio.mixer");
			Assert.IsNotNull(mixer);
			float oldMaster = master.Value;
			float oldMusic = music.Value;
			float oldAmbience = ambience.Value;
			float oldSfx = sfx.Value;
			float oldUi = ui.Value;

			try
			{
				master.Value = 0f;
				music.Value = 0.5f;
				ambience.Value = 0.25f;
				sfx.Value = 0.75f;
				ui.Value = 0.35f;
				Click(Settings.Q<Button>("settings-apply"));
				yield return null;

				Assert.IsTrue(mixer.GetFloat(AudioMixerBuses.MasterVolumeParameter, out float masterDecibels));
				Assert.IsTrue(mixer.GetFloat(AudioMixerBuses.MusicVolumeParameter, out float musicDecibels));
				Assert.IsTrue(mixer.GetFloat(AudioMixerBuses.AmbienceVolumeParameter, out float ambienceDecibels));
				Assert.IsTrue(mixer.GetFloat(AudioMixerBuses.SfxVolumeParameter, out float sfxDecibels));
				Assert.IsTrue(mixer.GetFloat(AudioMixerBuses.UiVolumeParameter, out float uiDecibels));
				Assert.AreEqual(-80f, masterDecibels, 0.001f);
				Assert.AreEqual(AudioMixerBuses.DecibelsFor(0.5f), musicDecibels, 0.001f);
				Assert.AreEqual(AudioMixerBuses.DecibelsFor(0.25f), ambienceDecibels, 0.001f);
				Assert.AreEqual(AudioMixerBuses.DecibelsFor(0.75f), sfxDecibels, 0.001f);
				Assert.AreEqual(AudioMixerBuses.DecibelsFor(0.35f), uiDecibels, 0.001f);
			}
			finally
			{
				master.Value = oldMaster;
				music.Value = oldMusic;
				ambience.Value = oldAmbience;
				sfx.Value = oldSfx;
				ui.Value = oldUi;
				Click(Settings.Q<Button>("settings-apply"));
			}

			yield return null;
		}

		[UnityTest]
		public IEnumerator EveryLocaleIsListedAndLanguageChangeKeepsTheScreenAndTheQueue()
		{
			InteractionController actor = Object.FindAnyObjectByType<InteractionController>();
			InteractionPoint sofa = Object.FindObjectsByType<InteractionPoint>().First(point => point.TargetId.Contains("sofa"));
			InteractionPoint bed = Object.FindObjectsByType<InteractionPoint>().First(point => point.TargetId == "bed_basic");
			actor.OpenMenu(sofa, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
			Submit(_root.Q("menu").Q<Button>());
			actor.OpenMenu(bed, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
			Submit(_root.Q("menu").Q<Button>());
			yield return null;
			int queued = _session.Queue.QueueOf(_session.PlayerActorId).Count;

			yield return OpenSettings();
			Click(Settings.Q<Button>("settings-tab-" + GameSettings.InterfaceSection));
			DropdownField language = Settings.Q<DropdownField>(GameSettings.LanguageId);
			Assert.AreEqual(LocaleCodes.Supported.Count, language.choices.Count);
			Assert.Contains("日本語", language.choices);
			Assert.Contains("繁體中文", language.choices);

			language.index = language.choices.IndexOf("日本語");
			Click(Settings.Q<Button>("settings-apply"));
			yield return null;
			yield return null;

			Assert.AreEqual(LocaleCodes.Japanese, _text.Language);
			Assert.AreEqual("ja", PlayerPrefs.GetString(LanguagePreference.StorageKey));
			Assert.AreEqual(UiRoute.Settings, _router.Current);
			Assert.AreEqual(DisplayStyle.Flex, Settings.resolvedStyle.display);
			Assert.AreEqual(DisplayStyle.Flex, Settings.Q("settings-group-" + GameSettings.InterfaceSection).resolvedStyle.display);
			Assert.AreEqual(_text.Get("settings.language"), Settings.Q<Label>("label-" + GameSettings.LanguageId).text);
			Assert.AreEqual(_text.Get("menu.settings"), Settings.Q<Label>("settings-title").text);
			Assert.AreEqual("日本語", Settings.Q<DropdownField>(GameSettings.LanguageId).value);
			Assert.AreEqual(_text.Get("menu.resume"), _root.Q<Button>("resume").text);
			Assert.AreEqual(queued, _session.Queue.QueueOf(_session.PlayerActorId).Count);

			foreach (Label label in Settings.Query<Label>().ToList().Where(label => label.name.StartsWith("label-")))
			{
				Assert.IsFalse(string.IsNullOrEmpty(label.text) || label.text.StartsWith("settings."), label.name);
			}
		}

		[UnityTest]
		public IEnumerator DisplayChangeRollsBackWhenTheUnscaledCountdownEnds()
		{
			yield return OpenSettings();
			Assert.IsTrue(_settings.Page.TryGetRow(GameSettings.DisplayModeId, out ChoiceRow mode));
			string original = mode.Committed;
			string changed = mode.Options.First(option => option.Id != original).Id;

			mode.Value = changed;
			Click(Settings.Q<Button>("settings-apply"));
			yield return null;

			Assert.IsTrue(_settings.IsDisplayConfirmationPending);
			Assert.IsFalse(Settings.Q("settings-confirm").ClassListContains("hidden"));
			StringAssert.Contains("15", Settings.Q<Label>("settings-confirm-countdown").text);

			Time.timeScale = 0f;
			SetDeadline(Time.realtimeSinceStartupAsDouble + 0.3d);
			float limit = Time.realtimeSinceStartup + 3f;

			while (_settings.IsDisplayConfirmationPending && Time.realtimeSinceStartup < limit)
			{
				yield return null;
			}

			Assert.AreEqual(original, mode.Committed);
			Assert.IsFalse(_settings.IsDisplayConfirmationPending);
			Assert.IsTrue(Settings.Q("settings-confirm").ClassListContains("hidden"));
		}

		[UnityTest]
		public IEnumerator KeepingADisplayChangeConfirmsIt()
		{
			yield return OpenSettings();
			Assert.IsTrue(_settings.Page.TryGetRow(GameSettings.FrameRateId, out ChoiceRow rate));
			Assert.IsTrue(_settings.Page.TryGetRow(GameSettings.DisplayModeId, out ChoiceRow mode));
			string changed = mode.Options.First(option => option.Id != mode.Committed).Id;
			rate.Value = "60";
			mode.Value = changed;
			Click(Settings.Q<Button>("settings-apply"));
			yield return null;

			Assert.AreEqual(60, UnityEngine.Application.targetFrameRate);
			Click(Settings.Q<Button>("settings-confirm-keep"));
			yield return null;

			Assert.IsFalse(_settings.IsDisplayConfirmationPending);
			Assert.AreEqual(changed, mode.Committed);
			Assert.IsTrue(Settings.Q("settings-confirm").ClassListContains("hidden"));
			UnityEngine.Application.targetFrameRate = -1;
		}

		[UnityTest]
		public IEnumerator InterfacePreferencesScaleTheHudReduceMotionAndFilterSuccessNotices()
		{
			Vector2Int reference = _document.panelSettings.referenceResolution;
			yield return OpenSettings();
			Assert.IsTrue(_settings.Page.TryGetRow(GameSettings.UiScaleId, out ChoiceRow scale));
			Assert.IsTrue(_settings.Page.TryGetRow(GameSettings.ReducedMotionId, out ToggleRow motion));
			Assert.IsTrue(_settings.Page.TryGetRow(GameSettings.SuccessNoticesId, out ToggleRow notices));
			scale.Value = "150";
			motion.Value = true;
			notices.Value = false;
			Click(Settings.Q<Button>("settings-apply"));
			yield return null;

			Assert.AreEqual(UiPreferences.ScaledReference(reference, 1.5f), _document.panelSettings.referenceResolution);
			Assert.IsTrue(_document.rootVisualElement.ClassListContains(UiPreferences.ReducedMotionClass));
			Assert.IsFalse(Object.FindAnyObjectByType<PrototypeCameraController>().SmoothMotion);
			Assert.AreEqual("150", PlayerPrefs.GetString(SettingsKeyValueStore.Prefix + GameSettings.UiScaleId));

			InteractionHudView hud = Object.FindAnyObjectByType<InteractionHudView>();
			hud.Notices.Clear();
			hud.Notify(new Notice(NoticeKind.Success, NoticeCategories.Travel, "map.visit_queued"));
			hud.Notify(new Notice(NoticeKind.Error, NoticeCategories.Needs, "need.critical", arguments: new[] { new NoticeArgument("need", "need.energy") }));
			Assert.AreEqual(1, hud.Notices.Visible.Count);
			Assert.AreEqual(NoticeKind.Error, hud.Notices.Visible[0].Notice.Kind);

			Click(Settings.Q<Button>("settings-defaults"));
			Click(Settings.Q<Button>("settings-apply"));
			yield return null;

			Assert.AreEqual(reference, _document.panelSettings.referenceResolution);
			Assert.IsFalse(_document.rootVisualElement.ClassListContains(UiPreferences.ReducedMotionClass));
			Assert.AreEqual(LocaleCodes.English, _text.Language, "Restoring defaults must not reset the chosen language.");
		}

		[UnityTest]
		public IEnumerator MainMenuOpensTheSameSettingsAndSharesTheLanguage()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			MainMenuScope scope = Object.FindAnyObjectByType<MainMenuScope>();
			TextService text = scope.Container.Resolve<TextService>();
			GameSettings settings = scope.Container.Resolve<GameSettings>();
			VisualElement root = Object.FindAnyObjectByType<MainMenuBootstrap>().GetComponent<UIDocument>().rootVisualElement;
			VisualElement screen = root.Q("settings");
			Button entry = root.Q<Button>("entry-settings");
			Assert.AreEqual(text.Get("menu.settings"), entry.text);

			Click(entry);
			yield return null;
			yield return null;

			Assert.AreEqual(DisplayStyle.Flex, screen.resolvedStyle.display);
			Assert.Greater(screen.worldBound.width, 0f, "Settings must stay on screen while the menu card is hidden.");
			Assert.IsTrue(settings.Page.TryGetRow(GameSettings.LanguageId, out ChoiceRow language));
			language.Value = LocaleCodes.ChineseSimplified;
			Click(screen.Q<Button>("settings-apply"));
			yield return null;
			yield return null;

			Assert.AreEqual(LocaleCodes.ChineseSimplified, text.Language);
			Assert.AreEqual(text.Get("menu.settings"), screen.Q<Label>("settings-title").text);
			Assert.AreEqual(text.Get("menu.settings"), entry.text);
			Assert.AreEqual(DisplayStyle.Flex, screen.resolvedStyle.display);

			Click(screen.Q<Button>("settings-back"));
			yield return null;

			Assert.AreEqual(DisplayStyle.None, screen.resolvedStyle.display);
			Assert.AreEqual("zh_cn", PlayerPrefs.GetString(LanguagePreference.StorageKey));

			yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/MainMenu.unity", new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			TextService restarted = Object.FindAnyObjectByType<MainMenuScope>().Container.Resolve<TextService>();
			Assert.AreNotSame(text, restarted);
			Assert.AreEqual(LocaleCodes.ChineseSimplified, restarted.Language);
			Assert.AreEqual(restarted.Get("menu.settings"),
				Object.FindAnyObjectByType<MainMenuBootstrap>().GetComponent<UIDocument>().rootVisualElement.Q<Button>("entry-settings").text);
		}

		private VisualElement Settings => _root.Q("settings");

		private static string QualityName()
		{
			return QualitySettings.names[QualitySettings.GetQualityLevel()];
		}

		private IEnumerator OpenSettings()
		{
			Assert.IsTrue(_router.Open(UiRoute.Pause));
			yield return null;
			Click(_root.Q<Button>("open-settings"));
			yield return null;
			yield return null;
		}

		private IEnumerator Escape()
		{
			Keyboard keyboard = Keyboard.current ?? _keyboard;
			Assert.IsNotNull(keyboard);
			InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
			yield return null;
			InputSystem.QueueStateEvent(keyboard, new KeyboardState());
			yield return null;
		}

		private void SetDeadline(double deadline)
		{
			object shell = Object.FindAnyObjectByType<InteractionPrototypeScope>().Container.Resolve<UiShellView>();
			object view = typeof(UiShellView).GetField("_settingsView", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(shell);
			typeof(SettingsScreenView).GetField("_confirmDeadline", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(view, deadline);
		}

		private static void DeleteSettingKeys()
		{
			foreach (string key in SettingKeys)
			{
				PlayerPrefs.DeleteKey(SettingsKeyValueStore.Prefix + key);
			}
		}

		private static void Click(Button button)
		{
			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}

		private static void Submit(Button button)
		{
			Click(button);
		}
	}
}
