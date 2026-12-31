using LifeSim.Application.Session;
using LifeSim.Application.Simulation;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.UI.Notifications;
using LifeSim.Presentation.UI.Settings;
using UnityEngine;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.Presentation.UI.HUD
{
	[RequireComponent(typeof(UIDocument))]
	[DisallowMultipleComponent]
	public sealed class LiveHudView : MonoBehaviour
	{
		public const string PauseOwnerId = LiveTimeControls.PauseOwnerId;

		private const string HiddenClass = "hidden";
		private const string ActiveClass = "button--active";
		private const string CompactClass = "hud-compact";
		private const float CompactWidth = 1400f;
		private const float PortraitDoubleClickSeconds = 0.3f;
		private const string WarningClass = "need--warning";
		private const string CriticalClass = "need--critical";
		private const string SatisfiedClass = "need--satisfied";
		private const int SatisfiedPoints = 70;
		private const string ZoomButtonsClass = "hud-zoom-buttons";
		private const string WarningMarker = "!";
		private const string CriticalMarker = "!!";
		private const string NeedsKey = "hud.needs";
		private const string FocusActorKey = "hud.focus_actor";
		private const string CameraHomeKey = "hud.camera_home";
		private const string ZoomInKey = "hud.zoom_in";
		private const string ZoomOutKey = "hud.zoom_out";
		private const string NightClass = "time-panel--night";
		private const string DayKey = "hud.day";
		private const string PauseKey = "hud.pause";
		private const string Speed1Key = "hud.speed1";
		private const string Speed3Key = "hud.speed3";
		private const string SpeedUntilEndKey = "hud.speed_until_action_end";
		private const string Speed10Key = "hud.speed10";
		private const string CriticalKey = "need.critical";
		private const string WeekdayKeyPrefix = "time.weekday.";
		private const string PhaseKeyPrefix = "time.phase.";
		private const string NeedKeyPrefix = "need.";
		private const string NeedClassPrefix = "need--";
		private const float FullNeedPoints = 100f;
		private const string DayArgument = "day";
		private const string TimeArgument = "time";
		private const string AmountArgument = "amount";
		private const string NeedArgument = "need";
		[SerializeField] private UIDocument _document;

		private TextService _text;
		private GameSession _session;
		private string _actorId;
		private GameClock _clock;
		private LiveTimeControls _timeControls;
		private WorldInputContext _input;
		private UiRouter _router;
		private UiToolkitPointerBlocker _blocker;
		private PrototypeCameraController _camera;
		private CharacterRegistry _characters;
		private Ledger _ledger;
		private InteractionHudView _toasts;
		private VisualElement _root;
		private VisualElement _timePanel;
		private Label _actorName;
		private ActorPortrait _actorPortrait;
		private Label _needsToggleLabel;
		private Label _dayLabel;
		private Label _weekdayLabel;
		private Label _timeLabel;
		private Label _phaseLabel;
		private Label _moneyLabel;
		private Label _pausedLabel;
		private VisualElement _needsList;
		private Button _portrait;
		private Button _needsToggle;
		private VisualElement _needsChevron;
		private Button _cameraHome;
		private Button _zoomIn;
		private Button _zoomOut;
		private Button _pauseButton;
		private Button _speed1Button;
		private Button _speed3Button;
		private Button _speed10Button;
		private Button _speedUntilEndButton;
		private NeedRow[] _rows;
		private long _shownTick = -1;
		private long _shownBalance = long.MinValue;
		private GameSpeed _shownSpeed;
		private bool _shownPaused;
		private bool _hasShownControls;
		private bool _needsOpen = true;
		private int _shownCharacterCount;
		private GameSettings _settings;
		private string _lastPortraitClickActorId;
		private float _lastPortraitClickTime = float.NegativeInfinity;

		[Inject]
		public void Construct(TextService text, GameSession session, LiveTimeControls timeControls, WorldInputContext input, UiRouter router,
			UiToolkitPointerBlocker blocker, GameSettings settings)
		{
			if (_text != null)
			{
				_text.LanguageChanged -= OnLanguageChanged;
				_settings.PreferencesChanged -= ApplyZoomButtons;
			}

			_settings = settings;
			_settings.PreferencesChanged += ApplyZoomButtons;
			_text = text;
			_session = session;
			_actorId = session.ControlledActorId;
			_clock = session.Clock;
			_timeControls = timeControls;
			_input = input;
			_router = router;
			_blocker = blocker;
			_characters = session.Characters;
			_ledger = session.Ledger;
			_text.LanguageChanged += OnLanguageChanged;
			ApplyStaticTexts();
		}

		private void OnEnable()
		{
			if (_document == null)
			{
				_document = GetComponent<UIDocument>();
			}

			_toasts = GetComponent<InteractionHudView>();
			_root = _document.rootVisualElement.Q("hud-root");
			_root.RegisterCallback<GeometryChangedEvent>(OnRootGeometryChanged);
			_timePanel = _root.Q("time-panel");
			_actorName = _root.Q<Label>("actor-name");
			_actorPortrait = new ActorPortrait(_root.Q("actor-image"), _root.Q("actor-silhouette"));
			_dayLabel = _root.Q<Label>("day-label");
			_weekdayLabel = _root.Q<Label>("weekday-label");
			_timeLabel = _root.Q<Label>("time-label");
			_phaseLabel = _root.Q<Label>("phase-label");
			_moneyLabel = _root.Q<Label>("money-label");
			_pausedLabel = _root.Q<Label>("paused-label");
			_needsList = _root.Q<VisualElement>("needs-list");
			_needsToggle = _root.Q<Button>("needs-toggle");
			_needsToggleLabel = _root.Q<Label>("needs-toggle-label");
			_needsChevron = _root.Q("needs-chevron");
			_cameraHome = _root.Q<Button>("camera-home");
			_zoomIn = _root.Q<Button>("camera-zoom-in");
			_zoomOut = _root.Q<Button>("camera-zoom-out");
			_camera = FindAnyObjectByType<PrototypeCameraController>();
			_portrait = _root.Q<Button>("actor-portrait");
			_portrait.SetEnabled(_camera != null);
			_portrait.clicked += OnPortraitClicked;
			_root.Q("camera-toolbar").EnableInClassList(HiddenClass, _camera == null);
			_needsToggle.clicked += ToggleNeeds;
			_cameraHome.clicked += ResetCamera;
			_zoomIn.clicked += ZoomIn;
			_zoomOut.clicked += ZoomOut;
			ApplyNeedsVisibility();
			_pauseButton = _root.Q<Button>("speed-pause");
			_speed1Button = _root.Q<Button>("speed-1");
			_speed3Button = _root.Q<Button>("speed-3");
			_speed10Button = _root.Q<Button>("speed-10");
			_speedUntilEndButton = _root.Q<Button>("speed-until-end");
			_speedUntilEndButton.clicked += OnSpeedUntilEndClicked;
			_pauseButton.clicked += OnPauseClicked;
			_speed1Button.clicked += OnSpeed1Clicked;
			_speed3Button.clicked += OnSpeed3Clicked;
			_speed10Button.clicked += OnSpeed10Clicked;
			if (_rows == null || _rows[0].Root.parent != _needsList)
			{
				BuildNeedRows();
			}

			ResetShownState();
			ApplyStaticTexts();
		}

		private void OnDisable()
		{
			_actorPortrait?.Dispose();
			_actorPortrait = null;
			_root?.UnregisterCallback<GeometryChangedEvent>(OnRootGeometryChanged);

			if (_pauseButton == null)
			{
				return;
			}

			_portrait.clicked -= OnPortraitClicked;
			_needsToggle.clicked -= ToggleNeeds;
			_cameraHome.clicked -= ResetCamera;
			_zoomIn.clicked -= ZoomIn;
			_zoomOut.clicked -= ZoomOut;
			_pauseButton.clicked -= OnPauseClicked;
			_speed1Button.clicked -= OnSpeed1Clicked;
			_speed3Button.clicked -= OnSpeed3Clicked;
			_speed10Button.clicked -= OnSpeed10Clicked;
			_speedUntilEndButton.clicked -= OnSpeedUntilEndClicked;
			_timeControls?.StopAcceleration();
		}

		private void OnDestroy()
		{
			if (_text != null)
			{
				_text.LanguageChanged -= OnLanguageChanged;
				_settings.PreferencesChanged -= ApplyZoomButtons;
			}
		}

		private void Update()
		{
			if (_clock == null || _pauseButton == null)
			{
				return;
			}

			_input.Sample();
			ApplyTimeHotkeys();

			Character actor = _characters.Get(_session.ControlledActorId);
			RefreshActor(actor);
			RefreshPortrait();
			RefreshClock();
			RefreshControls();
			RefreshMoney(actor);
			RefreshNeeds(actor.Needs);
		}

		private void OnRootGeometryChanged(GeometryChangedEvent evt)
		{
			_root.EnableInClassList(CompactClass, evt.newRect.width < CompactWidth);
		}

		private void BuildNeedRows()
		{
			_needsList.Clear();
			_rows = new NeedRow[NeedKinds.Count];

			for (int index = 0; index < _rows.Length; index++)
			{
				VisualElement row = new VisualElement { focusable = true };
				row.AddToClassList("need");
				row.AddToClassList(TooltipView.CaptionedClass);
				row.AddToClassList(NeedClassPrefix + NeedKinds.ParameterName((NeedKind)index));
				NeedRing ring = new NeedRing { pickingMode = PickingMode.Ignore };
				ring.AddToClassList("need__ring");
				VisualElement glyph = new VisualElement { pickingMode = PickingMode.Ignore };
				glyph.AddToClassList("need__glyph");
				ring.Add(glyph);
				Label marker = new Label { pickingMode = PickingMode.Ignore };
				marker.AddToClassList("need__marker");
				VisualElement tag = new VisualElement { pickingMode = PickingMode.Ignore };
				tag.AddToClassList("need__tag");
				Label name = new Label { pickingMode = PickingMode.Ignore };
				name.AddToClassList("need__name");
				Label value = new Label { pickingMode = PickingMode.Ignore };
				value.AddToClassList("need__value");
				Label lowValue = new Label { pickingMode = PickingMode.Ignore };
				lowValue.AddToClassList("need__low-value");
				tag.Add(name);
				tag.Add(value);
				row.Add(ring);
				row.Add(marker);
				row.Add(lowValue);
				row.Add(tag);
				_needsList.Add(row);
				_rows[index] = new NeedRow(row, name, ring, value, lowValue, marker);
			}
		}

		private void RefreshActor(Character actor)
		{
			if (_shownCharacterCount != _characters.All.Count)
			{
				RefreshName(actor);
			}

			if (_actorId == actor.Id)
			{
				return;
			}

			_timeControls.StopAcceleration();
			_actorId = actor.Id;
			RefreshName(actor);
			ResetShownState();

			foreach (NeedRow row in _rows)
			{
				row.ShownPoints = -1;
				row.LevelApplied = false;
			}
		}

		private void RefreshPortrait()
		{
			_actorPortrait.Show(_toasts != null ? _toasts.ControlledActorView : null);
			_actorPortrait.Tick(Time.unscaledTime);
		}

		private void RefreshName(Character actor)
		{
			_shownCharacterCount = _characters.All.Count;
			_actorName.text = ActorNames.DisplayName(_text, _characters.All, actor);
			_actorName.tooltip = _actorName.text;
		}

		private void ResetShownState()
		{
			_shownTick = -1;
			_shownBalance = long.MinValue;
			_hasShownControls = false;
		}

		private void ApplyStaticTexts()
		{
			if (_text == null || _input == null || _pauseButton == null || _rows == null)
			{
				return;
			}

			ApplyZoomButtons();
			RefreshName(_characters.Get(_session.ControlledActorId));
			_needsToggleLabel.text = _text.Get(NeedsKey);
			_needsToggle.tooltip = _needsToggleLabel.text;
			_portrait.tooltip = _text.Get(FocusActorKey);
			_cameraHome.tooltip = _text.Get(CameraHomeKey);
			_zoomIn.tooltip = _text.Get(ZoomInKey);
			_zoomOut.tooltip = _text.Get(ZoomOutKey);
			_pauseButton.tooltip = TooltipWithKey(_text.Get(PauseKey), _input.PauseKeyDisplayName);
			_speed1Button.tooltip = TooltipWithKey(_text.Get(Speed1Key), _input.Speed1KeyDisplayName);
			_speed3Button.tooltip = TooltipWithKey(_text.Get(Speed3Key), _input.Speed3KeyDisplayName);
			_speedUntilEndButton.tooltip = _text.Get(SpeedUntilEndKey);
			_speed10Button.tooltip = TooltipWithKey(_text.Get(Speed10Key), _input.Speed10KeyDisplayName);
			_pausedLabel.text = _text.Get(PauseKey);
			UiLocaleStyle.Apply(_root, _text.Language);

			for (int index = 0; index < _rows.Length; index++)
			{
				_rows[index].Name.text = _text.Get(NeedKeyPrefix + NeedKinds.ParameterName((NeedKind)index));
				_rows[index].LevelApplied = false;
			}

			ResetShownState();
		}

		private void OnLanguageChanged(string language)
		{
			ApplyStaticTexts();
		}

		private void RefreshClock()
		{
			if (_clock.Tick == _shownTick)
			{
				return;
			}

			_shownTick = _clock.Tick;
			GameDateTime now = _clock.Now;
			_dayLabel.text = _text.Format(DayKey, new TextArguments().Integer(DayArgument, now.Day + 1));
			_weekdayLabel.text = _text.Get(WeekdayKeyPrefix + now.DayOfWeek.ToString().ToLowerInvariant());
			_timeLabel.text = _text.FormatValue(TimeArgument, new TextArguments().Time(TimeArgument, now));
			_phaseLabel.text = _text.Get(PhaseKeyPrefix + now.Phase.ToString().ToLowerInvariant());
			_timePanel.EnableInClassList(NightClass, now.Phase == DayPhase.Night);
		}

		private void RefreshControls()
		{
			bool accelerating = _timeControls.IsAccelerating;
			_speedUntilEndButton.SetEnabled(accelerating || _timeControls.CanAccelerate(_session.Actions.CurrentOf(_actorId)));
			SetActive(_speedUntilEndButton, accelerating);
			SetActive(_speed10Button, !accelerating && !_clock.IsPaused && _clock.Speed == GameSpeed.Fastest);

			if (_hasShownControls && _clock.Speed == _shownSpeed && _clock.IsPaused == _shownPaused)
			{
				return;
			}

			_hasShownControls = true;
			_shownSpeed = _clock.Speed;
			_shownPaused = _clock.IsPaused;
			SetActive(_pauseButton, _shownPaused);
			SetActive(_speed1Button, !_shownPaused && _shownSpeed == GameSpeed.Normal);
			SetActive(_speed3Button, !_shownPaused && _shownSpeed == GameSpeed.Fast);
			_pausedLabel.EnableInClassList(HiddenClass, !_shownPaused);
		}

		private void RefreshMoney(Character actor)
		{
			Money balance = _ledger.BalanceOf(actor.AccountId);

			if (balance.MinorUnits == _shownBalance)
			{
				return;
			}

			_shownBalance = balance.MinorUnits;
			_moneyLabel.text = _text.FormatValue(AmountArgument, new TextArguments().Money(AmountArgument, balance));
		}

		private void RefreshNeeds(NeedsState needs)
		{
			for (int index = 0; index < _rows.Length; index++)
			{
				NeedKind need = (NeedKind)index;
				NeedRow row = _rows[index];
				decimal points = needs.PointsOf(need);
				int rounded = (int)decimal.Round(points, 0, System.MidpointRounding.AwayFromZero);
				NeedLevel level = needs.LevelOf(need);

				if (rounded != row.ShownPoints)
				{
					row.ShownPoints = rounded;
					row.Ring.Share = (float)points / FullNeedPoints;
					row.Root.EnableInClassList(SatisfiedClass, rounded >= SatisfiedPoints);
					row.LowValue.text = row.Value.text = rounded.ToString(System.Globalization.CultureInfo.InvariantCulture);
				}

				if (row.LevelApplied && level == row.ShownLevel)
				{
					continue;
				}

				ApplyLevel(row, level);
			}
		}

		private void ApplyLevel(NeedRow row, NeedLevel level)
		{
			NeedLevel previous = row.ShownLevel;
			bool firstShown = !row.LevelApplied;
			row.LevelApplied = true;
			row.ShownLevel = level;
			row.Root.EnableInClassList(WarningClass, level == NeedLevel.Warning);
			row.Root.EnableInClassList(CriticalClass, level == NeedLevel.Critical);
			row.Marker.text = level == NeedLevel.Critical ? CriticalMarker : level == NeedLevel.Warning ? WarningMarker : string.Empty;
			string needName = row.Name.text;
			row.Root.tooltip = level == NeedLevel.Critical ? _text.Format(CriticalKey, new TextArguments().Text(NeedArgument, needName)) : string.Empty;

			if (level == NeedLevel.Critical && previous != NeedLevel.Critical && !firstShown && _toasts != null)
			{
				string needKey = NeedKeyPrefix + NeedKinds.ParameterName((NeedKind)System.Array.IndexOf(_rows, row));
				_toasts.Notify(new Notice(NoticeKind.Error, NoticeCategories.Needs, CriticalKey, arguments: new NoticeArgument(NeedArgument, needKey)));
			}
		}

		private void ApplyZoomButtons()
		{
			if (_root == null)
			{
				return;
			}

			_root.EnableInClassList(ZoomButtonsClass, _settings.ZoomButtons);
		}

		private void ToggleNeeds()
		{
			_needsOpen = !_needsOpen;
			ApplyNeedsVisibility();
		}

		private void ApplyTimeHotkeys()
		{
			if (_router != null && _router.Current != UiRoute.Live || _blocker != null && _blocker.IsKeyboardControlFocused)
			{
				return;
			}

			if (_input.PausePressed)
			{
				_timeControls.TogglePause();
			}
			else if (_input.Speed1Pressed)
			{
				_timeControls.SelectSpeed(GameSpeed.Normal);
			}
			else if (_input.Speed3Pressed)
			{
				_timeControls.SelectSpeed(GameSpeed.Fast);
			}
			else if (_input.Speed10Pressed)
			{
				_timeControls.SelectSpeed(GameSpeed.Fastest);
			}
		}

		private void OnPortraitClicked()
		{
			string actorId = _session.ControlledActorId;
			float now = Time.unscaledTime;
			bool doubleClick = actorId == _lastPortraitClickActorId && now - _lastPortraitClickTime <= PortraitDoubleClickSeconds;
			_lastPortraitClickActorId = doubleClick ? null : actorId;
			_lastPortraitClickTime = doubleClick ? float.NegativeInfinity : now;

			if (doubleClick)
			{
				Transform actorView = _toasts != null ? _toasts.ControlledActorView : null;

				if (actorView != null)
				{
					_camera.FollowCharacter(actorView);

					return;
				}
			}

			FocusActor();
		}

		private void ApplyNeedsVisibility()
		{
			_needsList.EnableInClassList(HiddenClass, !_needsOpen);
			_needsChevron.EnableInClassList("needs-chevron--open", _needsOpen);
		}

		private void FocusActor()
		{
			CharacterState actor = _characters.Get(_session.ControlledActorId).State;

			if (actor.HasPosition)
			{
				WorldPosition position = actor.Position;
				_camera.FocusCharacter(new Vector3(position.X, position.Y, position.Z));
			}
		}

		private void ResetCamera()
		{
			_camera.ResetToHome(false);
		}

		private void ZoomIn()
		{
			_camera.ZoomByNotches(1f);
		}

		private void ZoomOut()
		{
			_camera.ZoomByNotches(-1f);
		}

		private void OnPauseClicked()
		{
			_timeControls.TogglePause();
		}

		private void OnSpeed1Clicked()
		{
			_timeControls.SelectSpeed(GameSpeed.Normal);
		}

		private void OnSpeed3Clicked()
		{
			_timeControls.SelectSpeed(GameSpeed.Fast);
		}

		private void OnSpeedUntilEndClicked()
		{
			_timeControls.ToggleUntilActionEnds(_session.Actions, _session.Queue, _actorId);
		}

		private void OnSpeed10Clicked()
		{
			_timeControls.SelectSpeed(GameSpeed.Fastest);
		}

		private static void SetActive(Button button, bool active)
		{
			button.EnableInClassList(ActiveClass, active);
		}

		private static string TooltipWithKey(string text, string keyName)
		{
			return string.IsNullOrEmpty(keyName) ? text : text + " (" + keyName + ")";
		}

		private sealed class NeedRow
		{
			public NeedRow(VisualElement root, Label name, NeedRing ring, Label value, Label lowValue, Label marker)
			{
				Root = root;
				Name = name;
				Ring = ring;
				Value = value;
				LowValue = lowValue;
				Marker = marker;
				ShownPoints = -1;
			}

			public VisualElement Root { get; }

			public Label Name { get; }

			public NeedRing Ring { get; }

			public Label Value { get; }

			public Label LowValue { get; }

			public Label Marker { get; }

			public int ShownPoints { get; set; }

			public NeedLevel ShownLevel { get; set; }

			public bool LevelApplied { get; set; }
		}
	}
}
