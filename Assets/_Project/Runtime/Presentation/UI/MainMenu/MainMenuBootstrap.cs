using System;
using LifeSim.Application.Text;
using LifeSim.Presentation.SceneFlow;
using LifeSim.Presentation.UI.Common;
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

		[Inject]
		public void Construct(TextService text, GameSettings settings)
		{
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

			_menu = new Menu(MainMenuId, MainMenuTitleKey);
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
