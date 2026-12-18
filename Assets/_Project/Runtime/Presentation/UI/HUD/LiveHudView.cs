using LifeSim.Application.Session;
using LifeSim.Application.Simulation;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.UI.Notifications;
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
		private const string WarningClass = "need--warning";
		private const string CriticalClass = "need--critical";
		private const string WarningMarker = "!";
		private const string CriticalMarker = "!!";
		private const string PauseSymbol = "Ⅱ";
		private const string NeedsKey = "hud.needs";
		private const string PlayerKey = "hud.player";
		private const string FocusActorKey = "hud.focus_actor";
		private const string CameraHomeKey = "hud.camera_home";
		private const string ZoomInKey = "hud.zoom_in";
		private const string ZoomOutKey = "hud.zoom_out";
		private const string NightClass = "time-panel--night";
		private const string Speed1Symbol = "1";
		private const string Speed3Symbol = "2";
		private const string Speed10Symbol = "3";
		private const string DayKey = "hud.day";
		private const string TimeKey = "hud.time";
		private const string MoneyKey = "hud.money";
		private const string PauseKey = "hud.pause";
		private const string Speed1Key = "hud.speed1";
		private const string Speed3Key = "hud.speed3";
		private const string Speed10Key = "hud.speed10";
		private const string CriticalKey = "need.critical";
		private const string WeekdayKeyPrefix = "time.weekday.";
		private const string PhaseKeyPrefix = "time.phase.";
		private const string NeedKeyPrefix = "need.";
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
		private PrototypeCameraController _camera;
		private CharacterRegistry _characters;
		private Ledger _ledger;
		private InteractionHudView _toasts;
		private VisualElement _root;
		private VisualElement _timePanel;
		private Label _actorName;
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
		private NeedRow[] _rows;
		private long _shownTick = -1;
		private long _shownBalance = long.MinValue;
		private GameSpeed _shownSpeed;
		private bool _shownPaused;
		private bool _hasShownControls;
		private bool _needsOpen = true;

		[Inject]
		public void Construct(TextService text, GameSession session, LiveTimeControls timeControls)
		{
			if (_text != null)
			{
				_text.LanguageChanged -= OnLanguageChanged;
			}

			_text = text;
			_session = session;
			_actorId = session.ControlledActorId;
			_clock = session.Clock;
			_timeControls = timeControls;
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
			_timePanel = _root.Q("time-panel");
			_actorName = _root.Q<Label>("actor-name");
			_dayLabel = _root.Q<Label>("day-label");
			_weekdayLabel = _root.Q<Label>("weekday-label");
			_timeLabel = _root.Q<Label>("time-label");
			_phaseLabel = _root.Q<Label>("phase-label");
			_moneyLabel = _root.Q<Label>("money-label");
			_pausedLabel = _root.Q<Label>("paused-label");
			_needsList = _root.Q<VisualElement>("needs-list");
			_needsToggle = _root.Q<Button>("needs-toggle");
			_needsChevron = _root.Q("needs-chevron");
			_cameraHome = _root.Q<Button>("camera-home");
			_zoomIn = _root.Q<Button>("camera-zoom-in");
			_zoomOut = _root.Q<Button>("camera-zoom-out");
			_camera = FindAnyObjectByType<PrototypeCameraController>();
			_portrait = _root.Q<Button>("actor-portrait");
			_portrait.SetEnabled(_camera != null);
			_portrait.clicked += FocusActor;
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
			if (_pauseButton == null)
			{
				return;
			}

			_portrait.clicked -= FocusActor;
			_needsToggle.clicked -= ToggleNeeds;
			_cameraHome.clicked -= ResetCamera;
			_zoomIn.clicked -= ZoomIn;
			_zoomOut.clicked -= ZoomOut;
			_pauseButton.clicked -= OnPauseClicked;
			_speed1Button.clicked -= OnSpeed1Clicked;
			_speed3Button.clicked -= OnSpeed3Clicked;
			_speed10Button.clicked -= OnSpeed10Clicked;
		}

		private void OnDestroy()
		{
			if (_text != null)
			{
				_text.LanguageChanged -= OnLanguageChanged;
			}
		}

		private void Update()
		{
			if (_clock == null || _pauseButton == null)
			{
				return;
			}

			Character actor = _characters.Get(_session.ControlledActorId);
			RefreshActor(actor);
			RefreshClock();
			RefreshControls();
			RefreshMoney(actor);
			RefreshNeeds(actor.Needs);
		}

		private void BuildNeedRows()
		{
			_needsList.Clear();
			_rows = new NeedRow[NeedKinds.Count];

			for (int index = 0; index < _rows.Length; index++)
			{
				VisualElement row = new VisualElement();
				row.AddToClassList("need");
				Label name = new Label();
				name.AddToClassList("need__name");
				VisualElement track = new VisualElement { pickingMode = PickingMode.Ignore };
				track.AddToClassList("need__track");
				track.AddToClassList("progress-track");
				VisualElement fill = new VisualElement { pickingMode = PickingMode.Ignore };
				fill.AddToClassList("need__fill");
				fill.AddToClassList("progress-fill");
				track.Add(fill);
				Label value = new Label();
				value.AddToClassList("need__value");
				Label marker = new Label();
				marker.AddToClassList("need__marker");
				row.Add(name);
				row.Add(track);
				row.Add(value);
				row.Add(marker);
				_needsList.Add(row);
				_rows[index] = new NeedRow(row, name, fill, value, marker);
			}
		}

		private void RefreshActor(Character actor)
		{
			if (_actorId == actor.Id)
			{
				return;
			}

			_actorId = actor.Id;
			RefreshName(actor);
			ResetShownState();

			foreach (NeedRow row in _rows)
			{
				row.ShownPoints = -1;
				row.LevelApplied = false;
			}
		}

		private void RefreshName(Character actor)
		{
			_actorName.text = actor.Id == actor.Name && actor.Control == CharacterControl.Player
				? _text.Get(PlayerKey)
				: actor.Name;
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
			if (_text == null || _pauseButton == null || _rows == null)
			{
				return;
			}

			RefreshName(_characters.Get(_session.ControlledActorId));
			_needsToggle.text = _text.Get(NeedsKey);
			_portrait.tooltip = _text.Get(FocusActorKey);
			_cameraHome.tooltip = _text.Get(CameraHomeKey);
			_zoomIn.tooltip = _text.Get(ZoomInKey);
			_zoomOut.tooltip = _text.Get(ZoomOutKey);
			_pauseButton.text = PauseSymbol;
			_pauseButton.tooltip = _text.Get(PauseKey);
			_speed1Button.text = Speed1Symbol;
			_speed1Button.tooltip = _text.Get(Speed1Key);
			_speed3Button.text = Speed3Symbol;
			_speed3Button.tooltip = _text.Get(Speed3Key);
			_speed10Button.text = Speed10Symbol;
			_speed10Button.tooltip = _text.Get(Speed10Key);
			_pausedLabel.text = _text.Get(PauseKey);
			UiLocaleStyle.Apply(_root, _text.Language);

			for (int index = 0; index < _rows.Length; index++)
			{
				_rows[index].Name.text = _text.Get(NeedKeyPrefix + NeedKinds.ParameterName((NeedKind)index));
				_rows[index].LevelApplied = false;
			}

			_shownTick = -1;
			_shownBalance = long.MinValue;
			_hasShownControls = false;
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
			_timeLabel.text = _text.Format(TimeKey, new TextArguments().Time(TimeArgument, now));
			_phaseLabel.text = _text.Get(PhaseKeyPrefix + now.Phase.ToString().ToLowerInvariant());
			_timePanel.EnableInClassList(NightClass, now.Phase == DayPhase.Night);
		}

		private void RefreshControls()
		{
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
			SetActive(_speed10Button, !_shownPaused && _shownSpeed == GameSpeed.Fastest);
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
			_moneyLabel.text = _text.Format(MoneyKey, new TextArguments().Money(AmountArgument, balance));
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
					row.Fill.style.width = Length.Percent((float)points);
					row.Value.text = rounded.ToString(System.Globalization.CultureInfo.InvariantCulture);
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

		private void ToggleNeeds()
		{
			_needsOpen = !_needsOpen;
			ApplyNeedsVisibility();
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
				_camera.FocusOn(new Vector3(position.X, position.Y, position.Z));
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

		private void OnSpeed10Clicked()
		{
			_timeControls.SelectSpeed(GameSpeed.Fastest);
		}

		private static void SetActive(Button button, bool active)
		{
			button.EnableInClassList(ActiveClass, active);
		}

		private sealed class NeedRow
		{
			public NeedRow(VisualElement root, Label name, VisualElement fill, Label value, Label marker)
			{
				Root = root;
				Name = name;
				Fill = fill;
				Value = value;
				Marker = marker;
				ShownPoints = -1;
			}

			public VisualElement Root { get; }

			public Label Name { get; }

			public VisualElement Fill { get; }

			public Label Value { get; }

			public Label Marker { get; }

			public int ShownPoints { get; set; }

			public NeedLevel ShownLevel { get; set; }

			public bool LevelApplied { get; set; }
		}
	}
}
