using System;
using System.Collections.Generic;
using LifeSim.Application.Text;
using RD.Menus;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Settings
{
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	public sealed class SettingsScreenView : IDisposable
	{
		public const float DisplayConfirmSeconds = 15f;

		private const string HiddenClass = "hidden";
		private const string SelectedTabClass = "settings-tab--selected";
		private const string TitleKey = "menu.settings";
		private const string KeepQuestionKey = "settings.keep_changes";
		private const string RevertInKey = "settings.revert_in";
		private const string KeepKey = "settings.keep";
		private const string RevertKey = "settings.revert";
		private const string SecondsArgument = "seconds";
		private const long CountdownIntervalMilliseconds = 200;

		private static readonly string[] Sections = { GameSettings.DisplaySection, GameSettings.AudioSection, GameSettings.InterfaceSection };

		private static readonly Dictionary<string, string> BuiltinKeys = new Dictionary<string, string>(StringComparer.Ordinal)
		{
			{ MenuTextKeys.Apply, "settings.apply" },
			{ MenuTextKeys.Revert, "settings.revert" },
			{ MenuTextKeys.Defaults, "settings.restore_defaults" },
			{ MenuTextKeys.Back, "common.back" },
			{ MenuTextKeys.Unsaved, "settings.unsaved" },
			{ MenuTextKeys.ApplyFailed, "settings.apply_failed" }
		};

		private readonly VisualElement _root;
		private readonly GameSettings _settings;
		private readonly TextService _text;
		private readonly VisualElement _confirm;
		private readonly Label _countdown;
		private readonly Button _keep;
		private readonly Button _revert;
		private SettingsPageView _view;
		private string _section = GameSettings.DisplaySection;
		private IVisualElementScheduledItem _countdownTimer;
		private double _confirmDeadline;
		private bool _disposed;

		public SettingsScreenView(VisualElement container, GameSettings settings, TextService text)
		{
			if (container == null)
			{
				throw new ArgumentNullException(nameof(container));
			}

			_root = container.Q<VisualElement>("settings") ?? throw new InvalidOperationException("The settings screen needs an element named 'settings'.");
			_settings = settings ?? throw new ArgumentNullException(nameof(settings));
			_text = text ?? throw new ArgumentNullException(nameof(text));
			_confirm = _root.Q<VisualElement>("settings-confirm");
			_countdown = _root.Q<Label>("settings-confirm-countdown");
			_keep = _root.Q<Button>("settings-confirm-keep");
			_revert = _root.Q<Button>("settings-confirm-revert");
			_keep.clicked += KeepDisplay;
			_revert.clicked += RevertDisplay;

			foreach (string section in Sections)
			{
				string id = section;
				_root.Q<Button>("settings-tab-" + id).clicked += () => SelectSection(id);
			}

			_root.style.display = DisplayStyle.None;
			_settings.DisplayConfirmationRequested += BeginDisplayConfirmation;
			_text.LanguageChanged += OnLanguageChanged;
		}

		public event Action Closed;

		public bool IsOpen => _view != null && _view.IsVisible;

		public bool IsConfirmingDisplay => !_confirm.ClassListContains(HiddenClass);

		public VisualElement Root => _root;

		public void Open()
		{
			if (_disposed || IsOpen)
			{
				return;
			}

			Bind();
			_view.Show();
			SelectSection(_section);
			_root.schedule.Execute(() => _root.Q<Button>("settings-tab-" + _section)?.Focus());
		}

		public void Close()
		{
			if (!IsOpen)
			{
				return;
			}

			if (IsConfirmingDisplay)
			{
				RevertDisplay();
			}

			_settings.Page.Revert();
			Unbind();
			_root.style.display = DisplayStyle.None;
			Closed?.Invoke();
		}

		public void SelectSection(string section)
		{
			if (Array.IndexOf(Sections, section) < 0)
			{
				throw new ArgumentException("Unknown settings section '" + section + "'.", nameof(section));
			}

			_section = section;

			foreach (string id in Sections)
			{
				_root.Q("settings-group-" + id).style.display = id == section ? DisplayStyle.Flex : DisplayStyle.None;
				_root.Q<Button>("settings-tab-" + id).EnableInClassList(SelectedTabClass, id == section);
			}
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			_countdownTimer?.Pause();
			_settings.DisplayConfirmationRequested -= BeginDisplayConfirmation;
			_text.LanguageChanged -= OnLanguageChanged;
			_keep.clicked -= KeepDisplay;
			_revert.clicked -= RevertDisplay;
			Unbind();
		}

		private void Bind()
		{
			Unbind();
			ApplyTexts();
			_root.Q<Label>("settings-title").text = TitleKey;
			_view = SettingsPageView.BindAuthored(_settings.Page, _root, SettingsApplyMode.Explicit, new FuncMenuTextProvider(Resolve));
			_view.BackRequested += Close;
		}

		private void Unbind()
		{
			if (_view == null)
			{
				return;
			}

			_view.BackRequested -= Close;
			_view.Dispose();
			_view = null;
		}

		private void OnLanguageChanged(string language)
		{
			if (IsOpen)
			{
				_root.schedule.Execute(Rebind);
			}
		}

		private void Rebind()
		{
			if (!IsOpen)
			{
				return;
			}

			float scroll = _root.Q<ScrollView>("settings-scroll").scrollOffset.y;
			Bind();
			_view.Show();
			SelectSection(_section);
			_root.Q<ScrollView>("settings-scroll").scrollOffset = new Vector2(0f, scroll);

			if (IsConfirmingDisplay)
			{
				ApplyConfirmTexts();
			}
		}

		private void ApplyTexts()
		{
			foreach (SettingsSection section in _settings.Page.Sections)
			{
				_root.Q<Button>("settings-tab-" + section.Id).text = _text.Get(section.TitleKey);

				foreach (SettingRow row in section.Rows)
				{
					string labelName = "label-" + row.Id;
					Label label = _root.Q<Label>(labelName);

					if (label == null)
					{
						throw new InvalidOperationException("Settings template is missing label '" + labelName + "'.");
					}

					string localizedLabel = _text.Get(row.LabelKey);

					if (localizedLabel == null)
					{
						throw new InvalidOperationException("Settings label localization is missing: " + row.LabelKey);
					}

					label.text = localizedLabel;
				}
			}

			ApplyConfirmTexts();
		}

		private void ApplyConfirmTexts()
		{
			_root.Q<Label>("settings-confirm-title").text = _text.Get(KeepQuestionKey);
			_keep.text = _text.Get(KeepKey);
			_revert.text = _text.Get(RevertKey);
			UpdateCountdown();
		}

		private string Resolve(string key)
		{
			return _text.Get(BuiltinKeys.TryGetValue(key, out string mapped) ? mapped : key);
		}

		private void BeginDisplayConfirmation()
		{
			if (_disposed)
			{
				return;
			}

			_confirmDeadline = Time.realtimeSinceStartupAsDouble + DisplayConfirmSeconds;
			_confirm.RemoveFromClassList(HiddenClass);
			ApplyConfirmTexts();
			_countdownTimer?.Pause();
			_countdownTimer = _root.schedule.Execute(UpdateCountdown).Every(CountdownIntervalMilliseconds);
			_root.schedule.Execute(() => _keep.Focus());
		}

		private void UpdateCountdown()
		{
			if (!IsConfirmingDisplay)
			{
				return;
			}

			double remaining = _confirmDeadline - Time.realtimeSinceStartupAsDouble;

			if (remaining <= 0d)
			{
				RevertDisplay();

				return;
			}

			_countdown.text = _text.Format(RevertInKey, new TextArguments().Integer(SecondsArgument, (long)Math.Ceiling(remaining)));
		}

		private void KeepDisplay()
		{
			_settings.ConfirmDisplay();
			EndDisplayConfirmation();
		}

		private void RevertDisplay()
		{
			EndDisplayConfirmation();
			_settings.RevertDisplay();
		}

		private void EndDisplayConfirmation()
		{
			_countdownTimer?.Pause();
			_countdownTimer = null;
			_confirm.AddToClassList(HiddenClass);
		}
	}
}
