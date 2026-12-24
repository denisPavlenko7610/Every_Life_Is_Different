using System;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Presentation.SceneFlow;
using LifeSim.Presentation.UI.Common;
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
		private const string MainMenuTitleKey = "menu.main_menu";
		private const string ContinueEntryId = "continue";
		private const string ContinueLabelKey = "menu.continue";
		private const string MessageClass = "main-menu__message";
		private const string PlayEntryId = "play";
		private const string PlayLabelKey = "menu.new_game";
		private const string SettingsEntryId = "settings";
		private const string SettingsLabelKey = "menu.settings";
		private const string QuitEntryId = "quit";
		private const string QuitLabelKey = "menu.exit";

		[SerializeField] private UIDocument _document;
		[SerializeField] private MenuAssets _menuAssets;
		[SerializeField] private string _gameSceneName = "InteractionPrototype";

		private readonly SceneNavigator _navigator = new SceneNavigator();

		private TextService _text;
		private GameSettings _settings;
		private SettingsScreenView _settingsView;
		private UiPreferences _preferences;
		private Menu _menu;
		private MenuView _menuView;
		private ISavedGames _saves;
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

			if (_menuAssets == null)
			{
				throw new InvalidOperationException("MainMenuBootstrap requires MenuAssets.");
			}

			if (_text == null)
			{
				throw new InvalidOperationException("MainMenuBootstrap requires an injected TextService (MainMenuScope).");
			}

			if (_settings == null)
			{
				throw new InvalidOperationException("MainMenuBootstrap requires injected GameSettings (MainMenuScope).");
			}

			if (string.IsNullOrWhiteSpace(_gameSceneName))
			{
				throw new InvalidOperationException("MainMenuBootstrap requires a game scene name.");
			}

			if (_saves == null)
			{
				throw new InvalidOperationException("MainMenuBootstrap requires injected ISavedGames (MainMenuScope).");
			}

			_hasSave = _saves.HasSave;
			_menu = new Menu(MainMenuId, MainMenuTitleKey);
			_menu.Add(ContinueEntryId, ContinueLabelKey, Continue, isVisible: () => _hasSave, isEnabled: () => !_navigator.IsLoading);
			_menu.Add(PlayEntryId, PlayLabelKey, Play, isEnabled: () => !_navigator.IsLoading);
			_menu.Add(SettingsEntryId, SettingsLabelKey, OpenSettings, isEnabled: () => !_navigator.IsLoading);
			if (MenuProfiles.CanQuit)
			{
				_menu.Add(QuitEntryId, QuitLabelKey, Quit);
			}

			_menuView = new MenuView(_menu, _document.rootVisualElement, _menuAssets, new FuncMenuTextProvider(_text.Get));
			foreach (Button button in _menuView.Buttons)
			{
				button.RemoveFromClassList("rd-menu__entry");
				button.AddToClassList("button");
			}

			_message = new Label { style = { display = DisplayStyle.None } };
			_message.AddToClassList(MessageClass);
			_document.rootVisualElement.Q("menu-entries").parent.Add(_message);
			_document.rootVisualElement.Q<Button>("entry-quit")?.AddToClassList("button--secondary");
			_document.rootVisualElement.Q<Button>("entry-settings")?.AddToClassList("button--secondary");
			_settingsView = new SettingsScreenView(_document.rootVisualElement.Q("settings-host"), _settings, _text);
			_settingsView.Closed += OnSettingsClosed;
			_preferences = new UiPreferences(_settings, _document);

			_text.LanguageChanged += RefreshLocale;
			RefreshLocale(_text.Language);
			_menuView.Show();
		}

		private void RefreshLocale(string locale)
		{
			VisualElement root = _document.rootVisualElement.Q("menu-ui");
			UiLocaleStyle.Apply(root, locale);
			root.Q<Label>("menu-title").text = _text.Get(MainMenuTitleKey);
			root.Q<Button>("entry-play").text = _text.Get(PlayLabelKey);
			root.Q<Button>("entry-settings").text = _text.Get(SettingsLabelKey);
			_message.text = _messageKey == null ? string.Empty : _text.Get(_messageKey);
			Button resume = root.Q<Button>("entry-continue");

			if (resume != null)
			{
				resume.text = _text.Get(ContinueLabelKey);
			}

			Button quit = root.Q<Button>("entry-quit");

			if (quit != null)
			{
				quit.text = _text.Get(QuitLabelKey);
			}
		}

		private void OnDestroy()
		{
			if (_text != null)
			{
				_text.LanguageChanged -= RefreshLocale;
			}

			if (_settingsView != null)
			{
				_settingsView.Closed -= OnSettingsClosed;
				_settingsView.Dispose();
				_settingsView = null;
			}

			_preferences?.Dispose();
			_preferences = null;
			_menuView?.Dispose();
			_menuView = null;
			_menu = null;
		}

		private Awaitable Play()
		{
			return _navigator.LoadAsync(_gameSceneName);
		}

		private async Awaitable Continue()
		{
			ShowMessage(null);
			string failureKey = SaveMessages.FailureKeyOf(_saves.PrepareLoad());

			if (failureKey != null)
			{
				ShowMessage(failureKey);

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
