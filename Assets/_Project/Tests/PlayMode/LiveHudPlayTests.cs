using System.Collections;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.HUD;
using LifeSim.Presentation.UI.Interaction;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.PlayModeTests
{
	public sealed class LiveHudPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const int OpenCloseRepeats = 20;
		private const float MaximumCoveredShare = 0.5f;
		private const float TextFitTolerance = 1f;
		private const float ObserveSeconds = 1f;

		private static readonly string[] Locales = { "en", "ru", "uk", "zh_cn", "es", "pt_br", "de", "fr", "ja", "pl", "ko", "tr", "zh_tw" };

		private LiveHudView _live;
		private InteractionHudView _hud;
		private VisualElement _root;
		private TextService _text;
		private GameSession _session;
		private GameClock _clock;
		private Ledger _ledger;
		private CharacterRegistry _characters;
		private UiRouter _router;
		private IPointerBlocker _blocker;
		private string _initialLanguage;

		[UnitySetUp]
		public IEnumerator LoadScene()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			InteractionPrototypeScope scope = Object.FindAnyObjectByType<InteractionPrototypeScope>();
			_live = Object.FindAnyObjectByType<LiveHudView>();
			_hud = Object.FindAnyObjectByType<InteractionHudView>();
			Assert.IsNotNull(scope);
			Assert.IsNotNull(_live);

			_root = _live.GetComponent<UIDocument>().rootVisualElement;
			_text = scope.Container.Resolve(typeof(TextService), null) as TextService;
			_session = scope.Container.Resolve(typeof(GameSession), null) as GameSession;
			_clock = _session.Clock;
			_ledger = scope.Container.Resolve(typeof(Ledger), null) as Ledger;
			_characters = scope.Container.Resolve(typeof(CharacterRegistry), null) as CharacterRegistry;
			_router = scope.Container.Resolve(typeof(UiRouter), null) as UiRouter;
			_blocker = scope.Container.Resolve(typeof(IPointerBlocker), null) as IPointerBlocker;
			_initialLanguage = _text.Language;
		}

		[TearDown]
		public void RestoreLanguage()
		{
			_text.SetLanguage(_initialLanguage);
		}

		[UnityTest]
		public IEnumerator Hud_ShowsDayTimeMoneyAndEveryNeed()
		{
			yield return null;

			Assert.AreEqual(_text.Format("hud.day", new TextArguments().Integer("day", 1)), _root.Q<Label>("day-label").text);
			Assert.AreEqual(_text.Get("time.weekday.monday"), _root.Q<Label>("weekday-label").text);
			Assert.AreEqual(_text.Get("time.phase.morning"), _root.Q<Label>("phase-label").text);
			Assert.AreEqual(_text.FormatValue("time", new TextArguments().Time("time", _clock.Now)), _root.Q<Label>("time-label").text);
			Assert.AreEqual(_text.FormatValue("amount", new TextArguments().Money("amount", _ledger.BalanceOf(_session.Characters.Get(_session.PlayerActorId).AccountId))), _root.Q<Label>("money-label").text);
			Assert.AreEqual(NeedKinds.Count, _root.Query<VisualElement>(className: "need").ToList().Count);

			foreach (Label name in _root.Query<Label>(className: "need__name").ToList())
			{
				Assert.IsNotEmpty(name.text);
			}
		}

		[UnityTest]
		public IEnumerator Clock_AdvancesTheDisplayedTimeAndDrainsNeeds()
		{
			decimal hungerBefore = _characters.Get(_session.PlayerActorId).Needs.PointsOf(NeedKind.Hunger);
			long tickBefore = _clock.Tick;
			_clock.SetSpeed(GameSpeed.Fastest);

			yield return new WaitForSecondsRealtime(ObserveSeconds);

			Assert.Greater(_clock.Tick, tickBefore);
			Assert.Less(_characters.Get(_session.PlayerActorId).Needs.PointsOf(NeedKind.Hunger), hungerBefore);
			Assert.AreEqual(_text.FormatValue("time", new TextArguments().Time("time", _clock.Now)), _root.Q<Label>("time-label").text);
		}

		[UnityTest]
		public IEnumerator Pause_StopsTimeAndResumeRestoresThePreviousSpeed()
		{
			_clock.SetSpeed(GameSpeed.Fast);

			yield return null;

			Assert.IsTrue(_root.Q<Button>("speed-3").ClassListContains("button--active"));

			Click("speed-pause");

			yield return null;

			long pausedTick = _clock.Tick;

			Assert.IsTrue(_clock.IsPausedBy(LiveHudView.PauseOwnerId));
			Assert.IsTrue(_root.Q<Button>("speed-pause").ClassListContains("button--active"));
			Assert.IsFalse(_root.Q<Button>("speed-3").ClassListContains("button--active"));
			Assert.IsFalse(_root.Q<Label>("paused-label").ClassListContains("hidden"));

			yield return new WaitForSecondsRealtime(ObserveSeconds);

			Assert.AreEqual(pausedTick, _clock.Tick);

			Click("speed-pause");

			yield return null;

			Assert.IsFalse(_clock.IsPaused);
			Assert.AreEqual(GameSpeed.Fast, _clock.Speed);
			Assert.IsTrue(_root.Q<Button>("speed-3").ClassListContains("button--active"));
			Assert.IsTrue(_root.Q<Label>("paused-label").ClassListContains("hidden"));
		}

		[UnityTest]
		public IEnumerator ChoosingASpeedWhilePausedResumesAtThatSpeed()
		{
			Click("speed-pause");
			Click("speed-10");

			yield return null;

			Assert.IsFalse(_clock.IsPaused);
			Assert.AreEqual(GameSpeed.Fastest, _clock.Speed);
		}

		[UnityTest]
		public IEnumerator PauseOwnedByAnotherSystemIsNotReleasedByTheHud()
		{
			_clock.RequestPause("test.other");
			Click("speed-pause");
			Click("speed-pause");

			yield return null;

			Assert.IsTrue(_clock.IsPausedBy("test.other"));
			Assert.IsFalse(_clock.IsPausedBy(LiveHudView.PauseOwnerId));
			Assert.IsTrue(_clock.IsPaused);

			_clock.ReleasePause("test.other");
		}

		[UnityTest]
		public IEnumerator ReopeningTheHudManyTimesDoesNotDuplicateHandlers()
		{
			for (int index = 0; index < OpenCloseRepeats; index++)
			{
				_live.enabled = false;

				yield return null;

				_live.enabled = true;

				yield return null;
			}

			_root = _live.GetComponent<UIDocument>().rootVisualElement;
			Click("speed-pause");

			yield return null;

			Assert.IsTrue(_clock.IsPausedBy(LiveHudView.PauseOwnerId));
			Assert.AreEqual(NeedKinds.Count, _root.Query<VisualElement>(className: "need").ToList().Count);

			Click("speed-pause");

			yield return null;

			Assert.IsFalse(_clock.IsPaused);
		}

		[UnityTest]
		public IEnumerator LowNeedsShowAMarkerAndTooltipNotJustAColor()
		{
			NeedsState needs = _characters.Get(_session.PlayerActorId).Needs;
			needs.SetPoints(NeedKind.Hygiene, 25m);
			needs.SetPoints(NeedKind.Social, 10m);

			yield return null;
			yield return null;

			VisualElement[] rows = _root.Query<VisualElement>(className: "need").ToList().ToArray();
			VisualElement warning = rows[(int)NeedKind.Hygiene];
			VisualElement critical = rows[(int)NeedKind.Social];

			Assert.AreEqual("!", warning.Q<Label>(className: "need__marker").text);
			Assert.AreEqual("!!", critical.Q<Label>(className: "need__marker").text);
			Assert.IsTrue(warning.ClassListContains("need--warning"));
			Assert.IsTrue(critical.ClassListContains("need--critical"));
			Assert.AreEqual(string.Empty, rows[(int)NeedKind.Hunger].Q<Label>(className: "need__marker").text);

			string expected = _text.Format("need.critical", new TextArguments().Text("need", _text.Get("need.social")));
			Assert.AreEqual(expected, critical.tooltip);
			Assert.AreEqual(expected, _hud.ToastTextValue);
		}

		[UnityTest]
		public IEnumerator EveryLabelFitsItsTextInAllThirteenLocales()
		{
			foreach (string locale in Locales)
			{
				_text.SetLanguage(locale);
				_characters.Get(_session.PlayerActorId).Needs.SetPoints(NeedKind.Fun, 10m);
				Click("speed-pause");

				yield return null;
				yield return null;

				Font font = _root.Q("hud-root").resolvedStyle.unityFontDefinition.font;
				Assert.IsNotNull(font, locale);
				string expectedFont = locale switch
				{
					"ja" => "NotoSansJP",
					"ko" => "NotoSansKR",
					"zh_cn" => "NotoSansSC",
					"zh_tw" => "NotoSansTC",
					_ => "Nunito"
				};
				StringAssert.Contains(expectedFont, font.name, locale);

				foreach (Label label in _root.Query<Label>().ToList())
				{
					if (!IsDisplayed(label) || string.IsNullOrEmpty(label.text) || label.name == "notice-text")
					{
						continue;
					}

					bool wraps = label.resolvedStyle.whiteSpace == WhiteSpace.Normal;
					Vector2 size = label.MeasureTextSize(label.text, label.contentRect.width,
						wraps ? VisualElement.MeasureMode.Exactly : VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
					Assert.LessOrEqual(size.x, label.contentRect.width + TextFitTolerance, locale + ": " + label.text);
					Assert.LessOrEqual(size.y, label.contentRect.height + TextFitTolerance, locale + ": " + label.text);
				}

				Click("speed-pause");
			}
		}

		private static bool IsDisplayed(VisualElement element)
		{
			for (VisualElement ancestor = element; ancestor != null; ancestor = ancestor.parent)
			{
				if (ancestor.resolvedStyle.display == DisplayStyle.None)
				{
					return false;
				}
			}

			return true;
		}

		[UnityTest]
		public IEnumerator PanelsCoverLessThanHalfOfTheScreenAndBlockThePointerOnlyWhereDrawn()
		{
			yield return null;
			yield return null;

			float rootArea = _root.layout.width * _root.layout.height;
			float covered = 0f;

			foreach (VisualElement panel in _root.Query<VisualElement>(className: "panel").ToList())
			{
				if (panel.resolvedStyle.display == DisplayStyle.None)
				{
					continue;
				}

				covered += panel.worldBound.width * panel.worldBound.height;
			}

			Assert.Less(covered / rootArea, MaximumCoveredShare);

			float scale = _root.layout.width / Screen.width;
			Vector2 needsCenter = _root.Q<VisualElement>("needs-panel").worldBound.center;
			Vector2 insideNeeds = new Vector2(needsCenter.x / scale, Screen.height - needsCenter.y / scale);
			Vector2 controlsCenter = _root.Q<VisualElement>("time-controls").worldBound.center;
			Vector2 insideControls = new Vector2(controlsCenter.x / scale, Screen.height - controlsCenter.y / scale);
			Vector2 worldCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.6f);

			Assert.IsTrue(_blocker.IsPointerOverUi(insideNeeds.x, insideNeeds.y));
			Assert.IsTrue(_blocker.IsPointerOverUi(insideControls.x, insideControls.y));
			Assert.IsFalse(_blocker.IsPointerOverUi(worldCenter.x, worldCenter.y));
		}

		[UnityTest]
		public IEnumerator NeedsDockKeepsItsRowsAndStateAcrossPauseAndLocaleChange()
		{
			VisualElement list = _root.Q("needs-list");
			VisualElement firstRow = list[0];
			NeedsState needs = _characters.Get(_session.PlayerActorId).Needs;
			float previousScale = Time.timeScale;
			Time.timeScale = 0f;

			try
			{
				Click("speed-pause");
				Click("needs-toggle");
				_text.SetLanguage("ja");

				yield return null;

				Assert.IsTrue(_clock.IsPausedBy(LiveHudView.PauseOwnerId));
				Assert.AreEqual(DisplayStyle.None, list.resolvedStyle.display);
				Assert.AreEqual(_text.Get("hud.needs"), _root.Q<Label>("needs-toggle-label").text);

				Click("needs-toggle");
				Click("speed-3");

				yield return null;

				Assert.AreEqual(DisplayStyle.Flex, list.resolvedStyle.display);
				Assert.AreSame(firstRow, list[0]);
				Assert.AreSame(needs, _characters.Get(_session.PlayerActorId).Needs);
				Assert.IsFalse(_clock.IsPaused);
				Assert.AreEqual(GameSpeed.Fast, _clock.Speed);
			}
			finally
			{
				Time.timeScale = previousScale;
			}
		}

		[UnityTest]
		public IEnumerator HudTracksOnlyTheControlledPlayer()
		{
			const string npcId = "actor.hud-npc";
			const string playerId = "actor.hud-player";
			const string accountId = "account.hud-player";
			Character npc = _characters.Register(npcId, CharacterControl.Npc, "account.hud-npc");
			npc.Needs.SetPoints(NeedKind.Hunger, 7m);
			Assert.IsFalse(_session.TryControl(npcId));

			yield return null;

			Label name = _root.Q<Label>("actor-name");
			VisualElement hunger = _root.Q("needs-list")[(int)NeedKind.Hunger];
			Assert.AreEqual(_text.Get("hud.member_name.1"), name.text);
			Assert.AreNotEqual("7", hunger.Q<Label>(className: "need__value").text);

			CharacterDefinition definition = new CharacterDefinition(playerId, "Casey", CharacterDefinition.UnassignedAppearanceId,
				System.Array.Empty<string>(), System.Array.Empty<string>(), System.Array.Empty<string>());
			Character player = _characters.Register(definition, CharacterControl.Player, accountId);
			Money balance = Money.FromMinorUnits(23050);
			_ledger.OpenAccount(accountId, playerId, balance, _clock.Tick);
			player.Needs.SetPoints(NeedKind.Hunger, 19m);
			Assert.IsTrue(_session.TryControl(playerId));

			yield return null;

			Assert.AreEqual(player.Name, name.text);
			Assert.AreEqual("19", hunger.Q<Label>(className: "need__value").text);
			Assert.AreEqual(_text.FormatValue("amount", new TextArguments().Money("amount", balance)), _root.Q<Label>("money-label").text);
		}

		[UnityTest]
		public IEnumerator CameraToolbarChangesOnlyTheCamera()
		{
			PrototypeCameraController rig = Object.FindAnyObjectByType<PrototypeCameraController>();
			Assert.IsNotNull(rig);
			rig.ResetToHome(true);
			float homeSize = rig.Target.ViewSize;
			CharacterState actor = _characters.Get(_session.PlayerActorId).State;
			WorldPosition position = actor.Position;

			Click("camera-zoom-in");
			Assert.Less(rig.Target.ViewSize, homeSize);
			Click("camera-zoom-out");
			Click("camera-home");

			yield return null;

			Assert.AreEqual(homeSize, rig.Target.ViewSize);
			Click("actor-portrait");
			Vector3 focus = new Vector3(position.X, position.Y + 0.9f, position.Z);
			Assert.AreEqual(focus, rig.Target.Pivot);
			Assert.AreEqual(position, actor.Position);
			Assert.AreEqual(_text.Get("hud.camera_home"), _root.Q<Button>("camera-home").tooltip);
		}

		[UnityTest]
		public IEnumerator TimeHotkeysUseLiveModeAndYieldToFocusedControls()
		{
			GameViewInputScope input = new GameViewInputScope();
			Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
			float previousTimeScale = Time.timeScale;
			Time.timeScale = 0f;

			try
			{
				_clock.SetSpeed(GameSpeed.Normal);
				yield return PressKey(keyboard, Key.Digit3);
				Assert.AreEqual(GameSpeed.Fastest, _clock.Speed);
				yield return PressKey(keyboard, Key.Digit2);
				Assert.AreEqual(GameSpeed.Fast, _clock.Speed);
				yield return PressKey(keyboard, Key.Digit1);
				Assert.AreEqual(GameSpeed.Normal, _clock.Speed);
				yield return PressKey(keyboard, Key.Space);
				Assert.IsTrue(_clock.IsPausedBy(LiveHudView.PauseOwnerId));
				yield return PressKey(keyboard, Key.Space);
				Assert.IsFalse(_clock.IsPausedBy(LiveHudView.PauseOwnerId));

				TextField textField = new TextField();
				_root.Add(textField);
				textField.Focus();
				yield return PressKey(keyboard, Key.Digit3);
				Assert.AreEqual(GameSpeed.Normal, _clock.Speed);
				_root.Remove(textField);

				_root.Q<Button>("speed-3").Focus();
				yield return PressKey(keyboard, Key.Space);
				Assert.IsFalse(_clock.IsPausedBy(LiveHudView.PauseOwnerId));
				Assert.AreEqual(GameSpeed.Fast, _clock.Speed);

				Assert.IsTrue(_router.Open(UiRoute.Pause));
				GameSpeed speedBeforeMenu = _clock.Speed;
				yield return PressKey(keyboard, Key.Digit1);
				Assert.AreEqual(speedBeforeMenu, _clock.Speed);
				Assert.IsTrue(_router.Close(UiRoute.Pause));
			}
			finally
			{
				if (_router.Current == UiRoute.Pause)
				{
					_router.Close(UiRoute.Pause);
				}

				Time.timeScale = previousTimeScale;
				InputSystem.RemoveDevice(keyboard);
				input.Dispose();
			}
		}

		[UnityTest]
		public IEnumerator PortraitDoubleClickStartsFollowingAndManualPanStopsIt()
		{
			PrototypeCameraController rig = Object.FindAnyObjectByType<PrototypeCameraController>();
			Assert.IsNotNull(rig);

			Click("actor-portrait");
			Assert.IsFalse(rig.IsFollowing);
			Click("actor-portrait");
			Assert.IsTrue(rig.IsFollowing);

			rig.PanBy(Vector2.right, 0.2f);

			Assert.IsFalse(rig.IsFollowing);

			yield return null;
		}

		private static IEnumerator PressKey(Keyboard keyboard, Key key)
		{
			InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
			yield return null;
			InputSystem.QueueStateEvent(keyboard, new KeyboardState());
			yield return null;
		}

		private void Click(string buttonName)
		{
			Button button = _root.Q<Button>(buttonName);

			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}
	}
}
