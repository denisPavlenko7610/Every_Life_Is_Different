using System;
using System.Collections.Generic;
using System.Globalization;
using LifeSim.Application.Text;
using LifeSim.Presentation.Audio;
using RD.Foundation;
using RD.Menus;
using UnityEngine;
using UnityEngine.Audio;

namespace LifeSim.Presentation.UI.Settings
{
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	public sealed class GameSettings : IDisposable
	{
		public const string DisplaySection = "display";
		public const string AudioSection = "audio";
		public const string InterfaceSection = "interface";
		public const string DisplayModeId = "display.mode";
		public const string ResolutionId = "display.resolution";
		public const string QualityId = "display.quality";
		public const string VSyncId = "display.vsync";
		public const string FrameRateId = "display.frame-rate";
		public const string MasterVolumeId = "audio.master-volume";
		public const string MusicVolumeId = "audio.music-volume";
		public const string AmbienceVolumeId = "audio.ambience-volume";
		public const string SfxVolumeId = "audio.sfx-volume";
		public const string UiVolumeId = "audio.ui-volume";
		public const string LanguageId = "interface.language";
		public const string UiScaleId = "interface.ui-scale";
		public const string ReducedMotionId = "interface.reduced-motion";
		public const string SuccessNoticesId = "interface.success-notices";
		public const string ZoomButtonsId = "interface.zoom-buttons";
		public const string BorderlessId = "borderless";
		public const string FullscreenId = "fullscreen";
		public const string WindowedId = "windowed";
		public const string UnlimitedId = "unlimited";
		public const int DefaultUiScalePercent = 100;

		private const char ResolutionSeparator = 'x';
		private static readonly int[] FrameRates = { 30, 60, 120 };
		private static readonly int[] UiScales = { 100, 125, 150 };

		private static readonly Dictionary<string, string> LanguageNames = new Dictionary<string, string>(StringComparer.Ordinal)
		{
			{ "en", "English" }, { "ru", "Русский" }, { "uk", "Українська" }, { "zh_cn", "简体中文" }, { "es", "Español" },
			{ "pt_br", "Português (Brasil)" }, { "de", "Deutsch" }, { "fr", "Français" }, { "ja", "日本語" }, { "pl", "Polski" },
			{ "ko", "한국어" }, { "tr", "Türkçe" }, { "zh_tw", "繁體中文" }
		};

		private readonly TextService _text;
		private readonly SettingsPage _page;
		private readonly AudioMixer _audioMixer;
		private readonly ChoiceRow _displayMode;
		private readonly ChoiceRow _resolution;
		private string _confirmedMode;
		private string _confirmedResolution;
		private bool _restoringDisplay;
		private bool _confirmationRequested;
		private bool _reducedMotion;
		private bool _successNotices = true;
		private bool _zoomButtons;
		private bool _audioSettingsReady;
		private float _masterVolume = 1f;
		private float _musicVolume = 1f;
		private float _ambienceVolume = 1f;
		private float _sfxVolume = 1f;
		private float _uiVolume = 1f;
		private int _uiScalePercent = DefaultUiScalePercent;

		public GameSettings(IKeyValueStore store, TextService text, AudioMixer audioMixer)
		{
			_text = text ?? throw new ArgumentNullException(nameof(text));
			_audioMixer = audioMixer ?? throw new ArgumentNullException(nameof(audioMixer));
			_page = new SettingsPage(store ?? throw new ArgumentNullException(nameof(store)));

			SettingsSection display = _page.AddSection(DisplaySection, "settings.graphics");
			_displayMode = display.AddChoice(DisplayModeId, "settings.display_mode", DisplayModes(), ModeId(Screen.fullScreenMode), _ => ApplyDisplay());
			_resolution = display.AddChoice(ResolutionId, "settings.resolution", Resolutions(out string current), current, _ => ApplyDisplay());
			display.AddChoice(QualityId, "settings.quality", QualityOptions(), GraphicsQuality.Recommended(SystemInfo.graphicsMemorySize), GraphicsQuality.Apply);
			display.AddToggle(VSyncId, "settings.vsync", QualitySettings.vSyncCount > 0, value => QualitySettings.vSyncCount = value ? 1 : 0);
			display.AddChoice(FrameRateId, "settings.fps_limit", FrameRateOptions(), UnlimitedId, ApplyFrameRate);

			SettingsSection audio = _page.AddSection(AudioSection, "settings.audio");
			audio.AddSlider(MasterVolumeId, "settings.master", 0f, 1f, 1f, 0.05f, SliderFormat.Percent,
				value => SetAudioVolume(ref _masterVolume, value, AudioMixerBuses.MasterVolumeParameter));
			audio.AddSlider(MusicVolumeId, "settings.music", 0f, 1f, 1f, 0.05f, SliderFormat.Percent,
				value => SetAudioVolume(ref _musicVolume, value, AudioMixerBuses.MusicVolumeParameter));
			audio.AddSlider(AmbienceVolumeId, "settings.ambience", 0f, 1f, 1f, 0.05f, SliderFormat.Percent,
				value => SetAudioVolume(ref _ambienceVolume, value, AudioMixerBuses.AmbienceVolumeParameter));
			audio.AddSlider(SfxVolumeId, "settings.sfx", 0f, 1f, 1f, 0.05f, SliderFormat.Percent,
				value => SetAudioVolume(ref _sfxVolume, value, AudioMixerBuses.SfxVolumeParameter));
			audio.AddSlider(UiVolumeId, "settings.ui_volume", 0f, 1f, 1f, 0.05f, SliderFormat.Percent,
				value => SetAudioVolume(ref _uiVolume, value, AudioMixerBuses.UiVolumeParameter));

			SettingsSection ui = _page.AddSection(InterfaceSection, "settings.interface");
			ui.AddChoice(LanguageId, "settings.language", LanguageOptions(), _text.Language, ApplyLanguage);
			ui.AddChoice(UiScaleId, "settings.ui_scale", UiScaleOptions(), DefaultUiScalePercent.ToString(CultureInfo.InvariantCulture), ApplyUiScale);
			ui.AddToggle(ReducedMotionId, "settings.reduced_motion", false, value => SetPreference(ref _reducedMotion, value));
			ui.AddToggle(SuccessNoticesId, "settings.success_notices", true, value => SetPreference(ref _successNotices, value));
			ui.AddToggle(ZoomButtonsId, "settings.zoom_buttons", false, value => SetPreference(ref _zoomButtons, value));

			_page.Load();
			_confirmedMode = _displayMode.Committed;
			_confirmedResolution = _resolution.Committed;
			_page.Changed += OnPageChanged;
		}

		public event Action PreferencesChanged;

		public event Action DisplayConfirmationRequested;

		public SettingsPage Page => _page;

		public float UiScale => _uiScalePercent / 100f;

		public bool ReducedMotion => _reducedMotion;

		public bool SuccessNotices => _successNotices;

		public bool ZoomButtons => _zoomButtons;

		public bool IsDisplayConfirmationPending => _displayMode.Committed != _confirmedMode || _resolution.Committed != _confirmedResolution;

		public void ApplyAudioSettings()
		{
			_audioSettingsReady = true;
			AudioMixerBuses.SetVolume(_audioMixer, AudioMixerBuses.MasterVolumeParameter, _masterVolume);
			AudioMixerBuses.SetVolume(_audioMixer, AudioMixerBuses.MusicVolumeParameter, _musicVolume);
			AudioMixerBuses.SetVolume(_audioMixer, AudioMixerBuses.AmbienceVolumeParameter, _ambienceVolume);
			AudioMixerBuses.SetVolume(_audioMixer, AudioMixerBuses.SfxVolumeParameter, _sfxVolume);
			AudioMixerBuses.SetVolume(_audioMixer, AudioMixerBuses.UiVolumeParameter, _uiVolume);
		}

		public void ConfirmDisplay()
		{
			_confirmationRequested = false;
			_confirmedMode = _displayMode.Committed;
			_confirmedResolution = _resolution.Committed;
		}

		public void RevertDisplay()
		{
			_confirmationRequested = false;

			if (!IsDisplayConfirmationPending)
			{
				return;
			}

			_restoringDisplay = true;

			try
			{
				_displayMode.Value = _confirmedMode;
				_resolution.Value = _confirmedResolution;
				_page.Apply();
			}
			finally
			{
				_restoringDisplay = false;
			}
		}

		public void Dispose()
		{
			_page.Changed -= OnPageChanged;
			_page.Dispose();
		}

		private void OnPageChanged()
		{
			if (!_restoringDisplay && !_confirmationRequested && !_displayMode.IsDirty && !_resolution.IsDirty && IsDisplayConfirmationPending)
			{
				_confirmationRequested = true;
				DisplayConfirmationRequested?.Invoke();
			}
		}

		private void ApplyDisplay()
		{
			if (_displayMode == null || _resolution == null)
			{
				return;
			}

			Vector2Int size = ParseResolution(_resolution.Value);
			Screen.SetResolution(size.x, size.y, ToMode(_displayMode.Value));
		}

		private void ApplyLanguage(string language)
		{
			if (LanguageNames.ContainsKey(language) && _text.Language != language)
			{
				_text.SetLanguage(language);
			}
		}

		private void ApplyUiScale(string value)
		{
			int percent = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) ? parsed : DefaultUiScalePercent;
			SetPreference(ref _uiScalePercent, percent);
		}

		private static void ApplyFrameRate(string value)
		{
			UnityEngine.Application.targetFrameRate = value == UnlimitedId ? -1 : int.Parse(value, CultureInfo.InvariantCulture);
		}

		private void SetPreference<T>(ref T field, T value)
		{
			if (EqualityComparer<T>.Default.Equals(field, value))
			{
				return;
			}

			field = value;
			PreferencesChanged?.Invoke();
		}

		private void SetAudioVolume(ref float field, float value, string parameter)
		{
			field = Mathf.Clamp01(value);

			if (_audioSettingsReady)
			{
				AudioMixerBuses.SetVolume(_audioMixer, parameter, field);
			}
		}

		private static List<ChoiceOption> DisplayModes()
		{
			List<ChoiceOption> options = new List<ChoiceOption> { ChoiceOption.Localized(BorderlessId, "settings.borderless") };

			if (UnityEngine.Application.platform == RuntimePlatform.WindowsPlayer || UnityEngine.Application.platform == RuntimePlatform.WindowsEditor)
			{
				options.Add(ChoiceOption.Localized(FullscreenId, "settings.fullscreen"));
			}

			options.Add(ChoiceOption.Localized(WindowedId, "settings.windowed"));

			return options;
		}

		private static List<ChoiceOption> Resolutions(out string current)
		{
			List<ChoiceOption> options = new List<ChoiceOption>();
			HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
			Resolution[] available = Screen.resolutions;

			for (int index = available.Length - 1; index >= 0; index--)
			{
				AddResolution(options, seen, available[index].width, available[index].height);
			}

			current = ResolutionKey(Screen.width, Screen.height);

			if (!seen.Contains(current))
			{
				AddResolution(options, seen, Screen.width, Screen.height);
			}

			options.Sort((left, right) =>
			{
				Vector2Int a = ParseResolution(left.Id);
				Vector2Int b = ParseResolution(right.Id);

				return a.x != b.x ? b.x.CompareTo(a.x) : b.y.CompareTo(a.y);
			});

			return options;
		}

		private static void AddResolution(List<ChoiceOption> options, HashSet<string> seen, int width, int height)
		{
			string id = ResolutionKey(width, height);

			if (seen.Add(id))
			{
				options.Add(ChoiceOption.Literal(id, width.ToString(CultureInfo.InvariantCulture) + " × " + height.ToString(CultureInfo.InvariantCulture)));
			}
		}

		private static List<ChoiceOption> QualityOptions()
		{
			return new List<ChoiceOption>
			{
				ChoiceOption.Localized(GraphicsQuality.Low, "settings.low"),
				ChoiceOption.Localized(GraphicsQuality.Medium, "settings.medium"),
				ChoiceOption.Localized(GraphicsQuality.High, "settings.high")
			};
		}

		private static List<ChoiceOption> FrameRateOptions()
		{
			List<ChoiceOption> options = new List<ChoiceOption>();

			foreach (int rate in FrameRates)
			{
				string id = rate.ToString(CultureInfo.InvariantCulture);
				options.Add(ChoiceOption.Literal(id, id));
			}

			options.Add(ChoiceOption.Localized(UnlimitedId, "settings.unlimited"));

			return options;
		}

		private static List<ChoiceOption> LanguageOptions()
		{
			List<ChoiceOption> options = new List<ChoiceOption>();

			foreach (string code in LocaleCodes.Supported)
			{
				options.Add(ChoiceOption.Literal(code, LanguageNames.TryGetValue(code, out string name) ? name : code));
			}

			return options;
		}

		private static List<ChoiceOption> UiScaleOptions()
		{
			List<ChoiceOption> options = new List<ChoiceOption>();

			foreach (int percent in UiScales)
			{
				string id = percent.ToString(CultureInfo.InvariantCulture);
				options.Add(ChoiceOption.Literal(id, "×" + (percent / 100f).ToString("0.##", CultureInfo.InvariantCulture)));
			}

			return options;
		}

		private static string ResolutionKey(int width, int height)
		{
			return width.ToString(CultureInfo.InvariantCulture) + ResolutionSeparator + height.ToString(CultureInfo.InvariantCulture);
		}

		private static Vector2Int ParseResolution(string id)
		{
			int separator = id.IndexOf(ResolutionSeparator);

			return new Vector2Int(int.Parse(id.Substring(0, separator), CultureInfo.InvariantCulture), int.Parse(id.Substring(separator + 1), CultureInfo.InvariantCulture));
		}

		private static string ModeId(FullScreenMode mode)
		{
			return mode switch
			{
				FullScreenMode.ExclusiveFullScreen => FullscreenId,
				FullScreenMode.Windowed => WindowedId,
				_ => BorderlessId
			};
		}

		private static FullScreenMode ToMode(string id)
		{
			return id switch
			{
				FullscreenId => FullScreenMode.ExclusiveFullScreen,
				WindowedId => FullScreenMode.Windowed,
				_ => FullScreenMode.FullScreenWindow
			};
		}
	}
}
