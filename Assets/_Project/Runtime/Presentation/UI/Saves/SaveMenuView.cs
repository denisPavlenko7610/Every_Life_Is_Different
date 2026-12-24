using System;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.UI.Notifications;
using RD.DependencyInjection;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Saves
{
	public sealed class SaveMenuView : IStartable, IDisposable
	{
		private const string HiddenClass = "hidden";
		private const string SaveKey = "menu.save";
		private const string LoadKey = "menu.load";
		private const string LoadQuestionKey = "menu.load_confirm";
		private const string AutosaveQuestionKey = "menu.leave_saved";

		private readonly UIDocument _document;
		private readonly TextService _text;
		private readonly UiRouter _routes;
		private readonly UiShellView _shell;
		private readonly ISessionSaver _saver;
		private readonly ISavedGames _saves;
		private readonly SessionOrigin _origin;
		private readonly InteractionHudView _hud;
		private Button _save;
		private Button _load;
		private Label _status;
		private string _statusKey;
		private bool _wasPaused;
		private bool _isLossAccepted;

		public SaveMenuView(UIDocument document, TextService text, UiRouter routes, UiShellView shell, ISessionSaver saver, ISavedGames saves,
			SessionOrigin origin, InteractionHudView hud)
		{
			_document = document;
			_text = text;
			_routes = routes;
			_shell = shell;
			_saver = saver;
			_saves = saves;
			_origin = origin;
			_hud = hud;
		}

		public void Start()
		{
			VisualElement root = _document.rootVisualElement;
			_save = root.Q<Button>("save-game");
			_load = root.Q<Button>("load-game");
			_status = root.Q<Label>("save-status");
			_save.RemoveFromClassList(HiddenClass);
			_load.RemoveFromClassList(HiddenClass);
			_save.clicked += Save;
			_load.clicked += AskToLoad;
			_routes.Changed += OnRouteChanged;
			_text.LanguageChanged += RefreshText;
			_shell.BeforeLeave = SaveBeforeLeaving;
			_shell.LeaveQuestionKey = AutosaveQuestionKey;
			RefreshText(_text.Language);

			if (_origin.IsFromOlderSave)
			{
				_hud.Notify(new Notice(NoticeKind.Info, NoticeCategories.Saves, SaveMessages.OlderLoadedKey));
			}
		}

		public void Dispose()
		{
			if (_save == null)
			{
				return;
			}

			_save.clicked -= Save;
			_load.clicked -= AskToLoad;
			_routes.Changed -= OnRouteChanged;
			_text.LanguageChanged -= RefreshText;
			_shell.BeforeLeave = null;
			_save = null;
		}

		private void Save()
		{
			if (_routes.Current != UiRoute.Pause)
			{
				return;
			}

			bool isSaved = _saver.Save();
			ShowStatus(isSaved ? SaveMessages.SavedKey : SaveMessages.SaveFailedKey);
			_load.SetEnabled(_saves.HasSave);
		}

		private void AskToLoad()
		{
			_shell.Ask(LoadQuestionKey, _load, Load);
		}

		private void Load()
		{
			string failureKey = SaveMessages.FailureKeyOf(_saves.PrepareLoad());

			if (failureKey == null)
			{
				_ = LoadAsync();

				return;
			}

			_routes.Close(UiRoute.LeaveConfirm);
			ShowStatus(failureKey);
		}

		private async Awaitable LoadAsync()
		{
			if (!await _shell.TravelAsync(_saves.SceneName))
			{
				_saves.CancelLoad();
				_routes.Close(UiRoute.LeaveConfirm);
				ShowStatus(SaveMessages.FailureKeyOf(LoadOutcome.Failed));
			}
		}

		private bool SaveBeforeLeaving()
		{
			if (_saver.Autosave() || _isLossAccepted)
			{
				return true;
			}

			_isLossAccepted = true;
			_shell.LeaveQuestionKey = UiShellView.LossQuestionKey;
			ShowStatus(SaveMessages.SaveFailedKey);

			return false;
		}

		private void OnRouteChanged()
		{
			bool isPaused = _routes.Contains(UiRoute.Pause);

			if (isPaused == _wasPaused)
			{
				return;
			}

			_wasPaused = isPaused;
			_isLossAccepted = false;
			_shell.LeaveQuestionKey = AutosaveQuestionKey;
			ShowStatus(null);

			if (isPaused)
			{
				_load.SetEnabled(_saves.HasSave);
			}
		}

		private void ShowStatus(string key)
		{
			_statusKey = key;
			_status.text = key == null ? string.Empty : _text.Get(key);
			_status.EnableInClassList(HiddenClass, key == null);
		}

		private void RefreshText(string language)
		{
			_save.text = _text.Get(SaveKey);
			_load.text = _text.Get(LoadKey);
			ShowStatus(_statusKey);
		}
	}
}
