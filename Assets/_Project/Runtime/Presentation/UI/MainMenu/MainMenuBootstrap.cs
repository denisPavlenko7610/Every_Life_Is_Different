using System;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Presentation.SceneFlow;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.HUD;
using LifeSim.Presentation.UI.Saves;
using LifeSim.Presentation.UI.Settings;
using RD.Menus;
using UnityEngine;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.Presentation.UI.MainMenu
{
	[RequireComponent(typeof(UIDocument))]
	public sealed class MainMenuBootstrap : MonoBehaviour
	{
		private const string MainMenuId = "main-menu";
		private const string MenuScreenName = "menu-screen";
		private const string MainMenuTitleKey = "menu.main_menu";
		private const string ContinueEntryId = "continue";
		private const string ContinueLabelKey = "menu.continue_story";
		private const string PlayEntryId = "play";
		private const string PlayLabelKey = "menu.sandbox";
		private const string PlayHintKey = "menu.sandbox_hint";
		private const string LoadEntryId = "load";
		private const string LoadLabelKey = "menu.load";
		private const string SettingsEntryId = "settings";
		private const string SettingsLabelKey = "menu.settings";
		private const string QuitEntryId = "quit";
		private const string QuitLabelKey = "menu.exit";
		private const string VersionPrefix = "v";
		private const string CompactClass = "menu-compact";
		private const float CompactHeight = 960f;

		[SerializeField] private UIDocument _document;
		[SerializeField] private MenuStreetView _street;

		private readonly SceneNavigator _navigator = new SceneNavigator();

		private TextService _text;
		private GameSettings _settings;
		private SettingsScreenView _settingsView;
		private LoadGameView _loadView;
		private UiPreferences _preferences;
		private ActorPortrait _portrait;
		private Menu _menu;
		private MenuView _menuView;
		private ISavedGames _saves;
		private SavedLife _latestLife;
		private VisualElement _root;
		private Label _message;
		private string _messageKey;
		private bool _hasSave;

		[Inject]
		public void Construct(TextService text, GameSettings settings, ISavedGames saves)
		{
			_saves = saves;
			_text = text;
			_settings = settings;
		}

		public void Configure(MenuStreetView street)
		{
			_street = street;
		}

		private void Awake()
		{
			_document = _document != null ? _document : GetComponent<UIDocument>();
		}

		private void Start()
		{
			if (_document == null)
			{
				throw new InvalidOperationException("MainMenuBootstrap requires a UIDocument.");
			}

			if (_street == null)
			{
				throw new InvalidOperationException("MainMenuBootstrap requires a MenuStreetView; run LifeSim/World/Build Main Menu Street.");
			}

			if (_text == null)
			{
				throw new InvalidOperationException("MainMenuBootstrap requires an injected TextService (MainMenuScope).");
			}

			if (_settings == null)
			{
				throw new InvalidOperationException("MainMenuBootstrap requires injected GameSettings (MainMenuScope).");
			}

			if (_saves == null)
			{
				throw new InvalidOperationException("MainMenuBootstrap requires injected ISavedGames (MainMenuScope).");
			}

			_root = _document.rootVisualElement.Q("menu-ui");
			_message = _root.Q<Label>("menu-message");
			_root.Q<Label>("menu-version").text = VersionPrefix + UnityEngine.Application.version;
			_hasSave = _saves.HasSave;
			_latestLife = _hasSave ? _saves.LatestLife() : null;
			_menu = new Menu(MainMenuId, MainMenuTitleKey);
			_menu.Add(ContinueEntryId, ContinueLabelKey, Continue, isVisible: () => _hasSave, isEnabled: () => !_navigator.IsLoading);
			_menu.Add(PlayEntryId, PlayLabelKey, Play, isEnabled: () => !_navigator.IsLoading);
			_menu.Add(LoadEntryId, LoadLabelKey, OpenLoad, isVisible: () => _hasSave, isEnabled: () => !_navigator.IsLoading);
			_menu.Add(SettingsEntryId, SettingsLabelKey, OpenSettings, isEnabled: () => !_navigator.IsLoading);
			_menu.Add(QuitEntryId, QuitLabelKey, Quit, isVisible: () => MenuProfiles.CanQuit);
			_menuView = MenuView.BindAuthored(_menu, _root.Q(MenuScreenName));

			_settingsView = new SettingsScreenView(_root.Q("settings-host"), _settings, _text);
			_settingsView.Closed += OnSettingsClosed;
			_loadView = new LoadGameView(_root.Q("load-screen"), _text, _saves);
			_loadView.Closed += OnLoadClosed;
			_loadView.LifeChosen += OnLifeChosen;
			_preferences = new UiPreferences(_settings, _document);

			if (_hasSave)
			{
				_portrait = new ActorPortrait(_root.Q("continue-portrait"), _root.Q("continue-silhouette"));
				_portrait.Show(_street.Hero);
			}

			_root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
			_text.LanguageChanged += RefreshLocale;
			RefreshLocale(_text.Language);
			_menuView.Show();
		}

		private void LateUpdate()
		{
			_portrait?.Tick(Time.unscaledTime);
		}

		private void RefreshLocale(string locale)
		{
			UiLocaleStyle.Apply(_root, locale);
			_root.Q<Label>("continue-title").text = _text.Get(ContinueLabelKey);
			_root.Q<Label>("continue-place").text = _text.Get(SavedLifeText.PlaceKey);
			Label time = _root.Q<Label>("continue-time");
			time.text = _latestLife == null ? string.Empty : SavedLifeText.GameTimeOf(_text, _latestLife);
			time.style.display = _latestLife == null ? DisplayStyle.None : DisplayStyle.Flex;
			_root.Q<Label>("play-title").text = _text.Get(PlayLabelKey);
			_root.Q<Label>("play-hint").text = _text.Get(PlayHintKey);
			_root.Q<Button>("entry-load").text = _text.Get(LoadLabelKey);
			_root.Q<Button>("entry-settings").text = _text.Get(SettingsLabelKey);
			_root.Q<Button>("entry-quit").text = _text.Get(QuitLabelKey);
			_message.text = string.IsNullOrEmpty(_messageKey) ? string.Empty : _text.Get(_messageKey);
		}

		private void OnGeometryChanged(GeometryChangedEvent evt)
		{
			_root.EnableInClassList(CompactClass, evt.newRect.height < CompactHeight);
		}

		private void OnDestroy()
		{
			if (_text != null)
			{
				_text.LanguageChanged -= RefreshLocale;
			}

			_root?.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);

			if (_settingsView != null)
			{
				_settingsView.Closed -= OnSettingsClosed;
				_settingsView.Dispose();
				_settingsView = null;
			}

			_loadView?.Dispose();
			_loadView = null;
			_portrait?.Dispose();
			_portrait = null;
			_preferences?.Dispose();
			_preferences = null;
			_menuView?.Dispose();
			_menuView = null;
			_menu = null;
		}

		private Awaitable Play()
		{
			_saves.CancelLoad();

			return _navigator.LoadAsync(_saves.SceneName);
		}

		private Awaitable Continue()
		{
			return LoadPrepared(_saves.PrepareLoad());
		}

		private async void OnLifeChosen(string lifeId)
		{
			if (_navigator.IsLoading)
			{
				return;
			}

			await LoadPrepared(_saves.PrepareLoad(lifeId));
		}

		private async Awaitable LoadPrepared(LoadOutcome outcome)
		{
			string failureKey = SaveMessages.FailureKeyOf(outcome);
			ShowMessage(failureKey);

			if (failureKey != null)
			{
				return;
			}

			try
			{
				await _navigator.LoadAsync(_saves.SceneName);
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				_saves.CancelLoad();
				ShowMessage(SaveMessages.FailureKeyOf(LoadOutcome.Failed));
			}
		}

		private void ShowMessage(string key)
		{
			_messageKey = key;
			_message.text = key == null ? string.Empty : _text.Get(key);
			_message.style.display = key == null ? DisplayStyle.None : DisplayStyle.Flex;
		}

		private void OpenLoad()
		{
			ShowMessage(null);
			_menuView.Hide();
			_loadView.Open();
		}

		private void OnLoadClosed()
		{
			_menuView?.Show();
		}

		private void OpenSettings()
		{
			_menuView.Hide();
			_settingsView.Open();
		}

		private void OnSettingsClosed()
		{
			_menuView?.Show();
		}

		private static void Quit()
		{
			UnityEngine.Application.Quit();
		}
	}
}
