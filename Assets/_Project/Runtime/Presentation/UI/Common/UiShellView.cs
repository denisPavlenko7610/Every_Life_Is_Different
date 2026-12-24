using System;
using LifeSim.Application.Text;
using LifeSim.Presentation.SceneFlow;
using LifeSim.Presentation.UI.Settings;
using UnityEngine;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.Presentation.UI.Common
{
	public sealed class UiShellView : IStartable, IDisposable
	{
		public const string LossQuestionKey = "menu.leave_confirm";

		private const string DropdownPopupClass = "unity-base-dropdown";

		private readonly UIDocument _document;
		private readonly TextService _text;
		private readonly UiRouter _routes;
		private readonly SceneNavigator _navigator;
		private readonly string _menuSceneName;
		private readonly GameSettings _settings;
		private SettingsScreenView _settingsView;
		private UiPreferences _preferences;
		private Button _openSettings;
		private VisualElement _root;
		private VisualElement _pause;
		private VisualElement _pauseCard;
		private VisualElement _leaveCard;
		private VisualElement _loading;
		private VisualElement _confirmationScrim;
		private Button _resume;
		private Button _mainMenu;
		private Button _leaveCancel;
		private Button _leaveConfirm;
		private Focusable _previousFocus;
		private Focusable _returnFocus;
		private bool _wasBlocking;
		private UiRoute _focusRoute;
		private string _questionKey = LossQuestionKey;
		private Button _askedFrom;
		private Action _onConfirmed;

		public UiShellView(UIDocument document, TextService text, UiRouter routes, SceneNavigator navigator, GameSettings settings,
			[InjectKey("menuScene")] string menuSceneName)
		{
			_settings = settings ?? throw new ArgumentNullException(nameof(settings));
			_document = document;
			_text = text;
			_routes = routes;
			_navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
			_menuSceneName = string.IsNullOrWhiteSpace(menuSceneName) ? throw new ArgumentException("Menu scene name must not be empty.", nameof(menuSceneName)) : menuSceneName;
		}

		public string LeaveQuestionKey { get; set; } = LossQuestionKey;

		public Func<bool> BeforeLeave { get; set; }

		public void Start()
		{
			_root = _document.rootVisualElement;
			_pause = _root.Q("pause-scrim");
			_loading = _root.Q("loading-scrim");
			_confirmationScrim = _root.Q("context-scrim");
			_pauseCard = _pause.Q("pause-card");
			_leaveCard = _pause.Q("leave-card");
			_resume = _pause.Q<Button>("resume");
			_mainMenu = _pause.Q<Button>("main-menu");
			_openSettings = _pause.Q<Button>("open-settings");
			_settingsView = new SettingsScreenView(_root.Q("settings-host"), _settings, _text);
			_settingsView.Closed += OnSettingsClosed;
			_settingsView.Root.RegisterCallback<NavigationCancelEvent>(LeaveCancelToRouter, TrickleDown.TrickleDown);
			_preferences = new UiPreferences(_settings, _document);
			_openSettings.clicked += OpenSettings;
			_leaveCancel = _pause.Q<Button>("leave-cancel");
			_leaveConfirm = _pause.Q<Button>("leave-confirm");
			_resume.clicked += Resume;
			_mainMenu.clicked += AskToLeave;
			_leaveCancel.clicked += CancelLeave;
			_leaveConfirm.clicked += Confirm;
			_root.RegisterCallback<FocusInEvent>(KeepFocusInside, TrickleDown.TrickleDown);
			_text.LanguageChanged += RefreshText;
			_routes.Changed += RefreshRoute;
			RefreshText(_text.Language);
			RefreshRoute();
		}

		public void Dispose()
		{
			if (_root == null)
			{
				return;
			}

			_routes.Changed -= RefreshRoute;
			if (_openSettings != null)
			{
				_openSettings.clicked -= OpenSettings;
			}

			if (_settingsView != null)
			{
				_settingsView.Closed -= OnSettingsClosed;
				_settingsView.Root.UnregisterCallback<NavigationCancelEvent>(LeaveCancelToRouter, TrickleDown.TrickleDown);
				_settingsView.Dispose();
			}

			_preferences?.Dispose();
			_text.LanguageChanged -= RefreshText;
			_root.UnregisterCallback<FocusInEvent>(KeepFocusInside, TrickleDown.TrickleDown);
			_resume.clicked -= Resume;
			_mainMenu.clicked -= AskToLeave;
			_leaveCancel.clicked -= CancelLeave;
			_leaveConfirm.clicked -= Confirm;
			_root = null;
		}

		private void Resume()
		{
			if (_routes.Current == UiRoute.Pause)
			{
				_routes.Close(UiRoute.Pause);
			}
		}

		private void OpenSettings()
		{
			if (_routes.Open(UiRoute.Settings))
			{
				_settingsView.Open();
			}
		}

		private static void LeaveCancelToRouter(NavigationCancelEvent evt)
		{
			evt.StopPropagation();
		}

		private void OnSettingsClosed()
		{
			_routes.Close(UiRoute.Settings);
		}

		private void AskToLeave()
		{
			Ask(LeaveQuestionKey, _mainMenu, Leave);
		}

		public void Ask(string questionKey, Button askedFrom, Action confirmed)
		{
			if (_routes.Current != UiRoute.Pause)
			{
				return;
			}

			_questionKey = questionKey;
			_askedFrom = askedFrom;
			_onConfirmed = confirmed;
			_pause.Q<Label>("leave-title").text = _text.Get(_questionKey);
			_routes.Open(UiRoute.LeaveConfirm);
		}

		private void CancelLeave()
		{
			_routes.Close(UiRoute.LeaveConfirm);
		}

		private void Confirm()
		{
			if (_routes.Current == UiRoute.LeaveConfirm)
			{
				_onConfirmed?.Invoke();
			}
		}

		private void Leave()
		{
			if (BeforeLeave != null && !BeforeLeave())
			{
				_routes.Close(UiRoute.LeaveConfirm);

				return;
			}

			_ = TravelAsync(_menuSceneName);
		}

		public async Awaitable<bool> TravelAsync(string sceneName)
		{
			if (_navigator.IsLoading || !_routes.Open(UiRoute.Loading))
			{
				return false;
			}

			try
			{
				await _navigator.LoadAsync(sceneName);

				return true;
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				_routes.Close(UiRoute.Loading);

				return false;
			}
		}

		private void RefreshText(string language)
		{
			_pause.Q<Label>("pause-title").text = _text.Get("hud.pause");
			_resume.text = _text.Get("menu.resume");
			_mainMenu.text = _text.Get("menu.main_menu");
			_openSettings.text = _text.Get("menu.settings");
			_pause.Q<Label>("leave-title").text = _text.Get(_questionKey);
			_leaveCancel.text = _text.Get("common.no");
			_leaveConfirm.text = _text.Get("common.yes");
			_loading.Q<Label>("loading-title").text = _text.Get("common.loading");
		}

		private void RefreshRoute()
		{
			UiRoute route = _routes.Current;
			VisualElement boundary = FocusBoundary();
			bool blocking = boundary != null && route != UiRoute.Modal;

			if (blocking && !_wasBlocking)
			{
				_previousFocus = _root.focusController?.focusedElement;
			}

			bool leaving = route == UiRoute.LeaveConfirm;
			bool configuring = route == UiRoute.Settings;

			if (!configuring && _settingsView.IsOpen)
			{
				_settingsView.Close();
			}

			_pause.EnableInClassList("hidden", route != UiRoute.Pause && !leaving && !configuring);
			_pauseCard.EnableInClassList("hidden", leaving || configuring);
			_leaveCard.EnableInClassList("hidden", !leaving);
			_returnFocus = route != UiRoute.Pause ? null
				: _focusRoute == UiRoute.LeaveConfirm ? _askedFrom
				: _focusRoute == UiRoute.Settings ? _openSettings : null;
			_loading.EnableInClassList("hidden", route != UiRoute.Loading);
			_confirmationScrim.EnableInClassList("hidden", route != UiRoute.Modal);

			if (blocking && route != _focusRoute)
			{
				_root.schedule.Execute(FocusInside);
			}
			else if (!blocking && _wasBlocking)
			{
				if (_previousFocus is VisualElement previous && previous.panel == _root.panel)
				{
					previous.Focus();
				}

				_previousFocus = null;
			}

			_wasBlocking = blocking;
			_focusRoute = route;
		}

		private void KeepFocusInside(FocusInEvent evt)
		{
			VisualElement boundary = FocusBoundary();

			if (boundary != null && evt.target is VisualElement focused && focused != boundary && !boundary.Contains(focused)
				&& !IsInsideDropdown(focused))
			{
				_root.schedule.Execute(FocusInside);
			}
		}

		private static bool IsInsideDropdown(VisualElement element)
		{
			for (VisualElement current = element; current != null; current = current.parent)
			{
				if (current.ClassListContains(DropdownPopupClass))
				{
					return true;
				}
			}

			return false;
		}

		private void FocusInside()
		{
			if (_root == null)
			{
				return;
			}

			VisualElement boundary = FocusBoundary();

			if (boundary != null)
			{
				VisualElement focus = _routes.Current == UiRoute.Modal
					? boundary.Q<Button>("cancel-confirmation") : _returnFocus as VisualElement ?? boundary.Q<Button>();
				(focus ?? boundary).Focus();
			}
		}

		private VisualElement FocusBoundary()
		{
			return _routes.Current switch
			{
				UiRoute.Pause => _pauseCard,
				UiRoute.Settings => _settingsView.Root,
				UiRoute.LeaveConfirm => _leaveCard,
				UiRoute.Loading => _loading,
				UiRoute.Modal => _root.Q("action-confirmation"),
				_ => null
			};
		}
	}
}
