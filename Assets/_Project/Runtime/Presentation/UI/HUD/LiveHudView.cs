using LifeSim.Application.Session;
using LifeSim.Application.Simulation;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.UI.Interaction;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace LifeSim.Presentation.UI.HUD
{
	[RequireComponent(typeof(UIDocument))]
	[DisallowMultipleComponent]
	public sealed class LiveHudView : MonoBehaviour
	{
		public const string PauseOwnerId = "hud.pause";

		private const string HiddenClass = "hidden";
		private const string ActiveClass = "button--active";
		private const string WarningClass = "need--warning";
		private const string CriticalClass = "need--critical";
		private const string WarningMarker = "!";
		private const string CriticalMarker = "!!";
		private const string PauseSymbol = "II";
		private const string Speed1Symbol = "×1";
		private const string Speed3Symbol = "×3";
		private const string Speed10Symbol = "×10";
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
		private const string LanguageClassPrefix = "lang-";

		private static readonly string[] CjkLanguages = { LocaleCodes.Japanese, LocaleCodes.Korean, LocaleCodes.ChineseSimplified, LocaleCodes.ChineseTraditional };

		[SerializeField] private UIDocument _document;

		private TextService _text;
		private GameSession _session;
		private string _actorId;
		private SimulationRunner _runner;
		private CharacterRegistry _characters;
		private Ledger _ledger;
		private InteractionHudView _toasts;
		private VisualElement _root;
		private Label _dayLabel;
		private Label _weekdayLabel;
		private Label _timeLabel;
		private Label _phaseLabel;
		private Label _moneyLabel;
		private Label _pausedLabel;
		private VisualElement _needsList;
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

		[Inject]
		public void Construct(TextService text, GameSession session)
		{
			if (_text != null)
			{
				_text.LanguageChanged -= OnLanguageChanged;
			}

			_text = text;
			_session = session;
			_actorId = session.ControlledActorId;
			_runner = session.Runner;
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
			_root = _document.rootVisualElement;
			_dayLabel = _root.Q<Label>("day-label");
			_weekdayLabel = _root.Q<Label>("weekday-label");
			_timeLabel = _root.Q<Label>("time-label");
			_phaseLabel = _root.Q<Label>("phase-label");
			_moneyLabel = _root.Q<Label>("money-label");
			_pausedLabel = _root.Q<Label>("paused-label");
			_needsList = _root.Q<VisualElement>("needs-list");
			_pauseButton = _root.Q<Button>("speed-pause");
			_speed1Button = _root.Q<Button>("speed-1");
			_speed3Button = _root.Q<Button>("speed-3");
			_speed10Button = _root.Q<Button>("speed-10");
			_pauseButton.clicked += OnPauseClicked;
			_speed1Button.clicked += OnSpeed1Clicked;
			_speed3Button.clicked += OnSpeed3Clicked;
			_speed10Button.clicked += OnSpeed10Clicked;
			BuildNeedRows();
			ResetShownState();
			ApplyStaticTexts();
		}

		private void OnDisable()
		{
			if (_pauseButton == null)
			{
				return;
			}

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
			if (_runner == null || _pauseButton == null)
			{
				return;
			}

			RefreshActor();
			RefreshClock();
			RefreshControls();
			RefreshMoney();
			RefreshNeeds();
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
				VisualElement track = new VisualElement();
				track.AddToClassList("need__track");
				VisualElement fill = new VisualElement();
				fill.AddToClassList("need__fill");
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

		private void RefreshActor()
		{
			if (_actorId == _session.ControlledActorId)
			{
				return;
			}

			_actorId = _session.ControlledActorId;
			ResetShownState();

			foreach (NeedRow row in _rows)
			{
				row.ShownPoints = -1;
				row.LevelApplied = false;
			}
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

			_pauseButton.text = PauseSymbol;
			_pauseButton.tooltip = _text.Get(PauseKey);
			_speed1Button.text = Speed1Symbol;
			_speed1Button.tooltip = _text.Get(Speed1Key);
			_speed3Button.text = Speed3Symbol;
			_speed3Button.tooltip = _text.Get(Speed3Key);
			_speed10Button.text = Speed10Symbol;
			_speed10Button.tooltip = _text.Get(Speed10Key);
			_pausedLabel.text = _text.Get(PauseKey);
			ApplyLanguageFont();

			for (int index = 0; index < _rows.Length; index++)
			{
				_rows[index].Name.text = _text.Get(NeedKeyPrefix + NeedKinds.ParameterName((NeedKind)index));
				_rows[index].LevelApplied = false;
			}

			_shownTick = -1;
			_shownBalance = long.MinValue;
		}

		private void ApplyLanguageFont()
		{
			foreach (string code in CjkLanguages)
			{
				_root.EnableInClassList(LanguageClassPrefix + code, code == _text.Language);
			}
		}

		private void OnLanguageChanged(string language)
		{
			ApplyStaticTexts();
		}

		private void RefreshClock()
		{
			GameClock clock = _runner.Clock;

			if (clock.Tick == _shownTick)
			{
				return;
			}

			_shownTick = clock.Tick;
			GameDateTime now = clock.Now;
			_dayLabel.text = _text.Format(DayKey, new TextArguments().Integer(DayArgument, now.Day + 1));
			_weekdayLabel.text = _text.Get(WeekdayKeyPrefix + now.DayOfWeek.ToString().ToLowerInvariant());
			_timeLabel.text = _text.Format(TimeKey, new TextArguments().Time(TimeArgument, now));
			_phaseLabel.text = _text.Get(PhaseKeyPrefix + now.Phase.ToString().ToLowerInvariant());
		}

		private void RefreshControls()
		{
			GameClock clock = _runner.Clock;

			if (_hasShownControls && clock.Speed == _shownSpeed && clock.IsPaused == _shownPaused)
			{
				return;
			}

			_hasShownControls = true;
			_shownSpeed = clock.Speed;
			_shownPaused = clock.IsPaused;
			SetActive(_pauseButton, _shownPaused);
			SetActive(_speed1Button, !_shownPaused && _shownSpeed == GameSpeed.Normal);
			SetActive(_speed3Button, !_shownPaused && _shownSpeed == GameSpeed.Fast);
			SetActive(_speed10Button, !_shownPaused && _shownSpeed == GameSpeed.Fastest);
			_pausedLabel.EnableInClassList(HiddenClass, !_shownPaused);
		}

		private void RefreshMoney()
		{
			Money balance = _ledger.BalanceOf(_characters.Get(_actorId).AccountId);

			if (balance.MinorUnits == _shownBalance)
			{
				return;
			}

			_shownBalance = balance.MinorUnits;
			_moneyLabel.text = _text.Format(MoneyKey, new TextArguments().Money(AmountArgument, balance));
		}

		private void RefreshNeeds()
		{
			NeedsState needs = _characters.Get(_actorId).Needs;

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
				_toasts.ShowToastText(row.Root.tooltip);
			}
		}

		private void OnPauseClicked()
		{
			GameClock clock = _runner.Clock;

			if (clock.IsPausedBy(PauseOwnerId))
			{
				clock.ReleasePause(PauseOwnerId);
			}
			else
			{
				clock.RequestPause(PauseOwnerId);
			}
		}

		private void OnSpeed1Clicked()
		{
			ChooseSpeed(GameSpeed.Normal);
		}

		private void OnSpeed3Clicked()
		{
			ChooseSpeed(GameSpeed.Fast);
		}

		private void OnSpeed10Clicked()
		{
			ChooseSpeed(GameSpeed.Fastest);
		}

		private void ChooseSpeed(GameSpeed speed)
		{
			GameClock clock = _runner.Clock;
			clock.SetSpeed(speed);
			clock.ReleasePause(PauseOwnerId);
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
