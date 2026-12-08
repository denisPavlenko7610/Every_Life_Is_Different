using System;
using LifeSim.Application.Text;
using LifeSim.Presentation.SceneFlow;
using RD.Menus;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace LifeSim.Presentation.UI.MainMenu
{
	[RequireComponent(typeof(UIDocument))]
	public sealed class MainMenuBootstrap : MonoBehaviour
	{
		private const string MainMenuId = "main-menu";
		private const string MainMenuTitleKey = "menu.main_menu";
		private const string PlayEntryId = "play";
		private const string PlayLabelKey = "menu.new_game";
		private const string QuitEntryId = "quit";
		private const string QuitLabelKey = "menu.exit";

		[SerializeField] private UIDocument _document;
		[SerializeField] private MenuAssets _menuAssets;
		[SerializeField] private string _gameSceneName = "InteractionPrototype";

		private readonly SceneNavigator _navigator = new SceneNavigator();

		private TextService _text;
		private Menu _menu;
		private MenuView _menuView;

		[Inject]
		public void Construct(TextService text)
		{
			_text = text;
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

			if (string.IsNullOrWhiteSpace(_gameSceneName))
			{
				throw new InvalidOperationException("MainMenuBootstrap requires a game scene name.");
			}

			_menu = new Menu(MainMenuId, MainMenuTitleKey);
			_menu.Add(PlayEntryId, PlayLabelKey, Play, isEnabled: () => !_navigator.IsLoading);
			if (MenuProfiles.CanQuit)
			{
				_menu.Add(QuitEntryId, QuitLabelKey, Quit);
			}

			_menuView = new MenuView(_menu, _document.rootVisualElement, _menuAssets, new FuncMenuTextProvider(_text.Get));
			_menuView.Show();
		}

		private void OnDestroy()
		{
			_menuView?.Dispose();
			_menuView = null;
			_menu = null;
		}

		private Awaitable Play()
		{
			return _navigator.LoadAsync(_gameSceneName);
		}

		private static void Quit()
		{
			UnityEngine.Application.Quit();
		}
	}
}
