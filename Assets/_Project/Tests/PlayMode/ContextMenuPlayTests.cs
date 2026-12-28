using System.Collections;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Interaction;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using LifeSim.Gameplay.Needs;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.UI.HUD;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.PlayModeTests
{
	public sealed class ContextMenuPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string BedTargetId = "bed_basic";
		private const string ToiletTargetId = "toilet_basic";
		private const string OtherActor = "actor.other";
		private const float EdgeTolerance = 0.5f;
		private const string RequiresConfirmationField = "_requiresConfirmation";
		private const string CostField = "_costMinorUnits";
		private const string IdField = "_id";
		private const string Shop = "external.test_shop";
		private const string SecondPlayer = "actor.second_player";
		private const float RefreshWaitSeconds = 0.6f;

		private static readonly string[] Locales = { "en", "ru", "uk", "zh_cn", "es", "pt_br", "de", "fr", "ja", "pl", "ko", "tr", "zh_tw" };

		private static readonly string[] MenuKeys =
		{
			"error.busy", "error.unreachable", "error.money", "hint.busy", "hint.unreachable", "hint.money",
			"error.too_tired", "error.too_hungry", "hint.too_tired", "hint.too_hungry",
			"msg.with_hint", "menu.duration", "menu.cost", "time.duration.minutes", "time.duration.hours", "time.duration.hours_minutes", "common.confirm", "common.cancel", "common.none"
		};

		private InteractionController _controller;
		private InteractionHudView _hud;
		private InteractionPoint _bed;
		private InteractionPoint _toilet;
		private ActionService _service;
		private GameSession _session;
		private TextService _text;
		private IPointerBlocker _blocker;
		private VisualElement _root;
		private VisualElement _menu;
		private string _initialLanguage;
		private GameDataCatalog _catalog;

		[UnitySetUp]
		public IEnumerator LoadScene()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			InteractionPrototypeScope scope = Object.FindAnyObjectByType<InteractionPrototypeScope>();
			_controller = Object.FindAnyObjectByType<InteractionController>();
			_hud = Object.FindAnyObjectByType<InteractionHudView>();
			_session = scope.Container.Resolve<GameSession>();
			_service = scope.Container.Resolve(typeof(ActionService), null) as ActionService;
			_catalog = scope.Container.Resolve(typeof(GameDataCatalog), null) as GameDataCatalog;
			CharacterRegistry characters = scope.Container.Resolve(typeof(CharacterRegistry), null) as CharacterRegistry;
			TestCharacterViews.SpawnNearPlayer(characters.Register(OtherActor, CharacterControl.Npc, "account." + OtherActor));
			_text = scope.Container.Resolve(typeof(TextService), null) as TextService;
			_blocker = scope.Container.Resolve(typeof(IPointerBlocker), null) as IPointerBlocker;
			_root = _hud.GetComponent<UIDocument>().rootVisualElement;
			_menu = _root.Q<VisualElement>("menu");
			_initialLanguage = _text.Language;

			foreach (InteractionPoint point in Object.FindObjectsByType<InteractionPoint>())
			{
				if (point.TargetId == BedTargetId)
				{
					_bed = point;
				}
				else if (point.TargetId == ToiletTargetId)
				{
					_toilet = point;
				}
			}

			Assert.IsNotNull(_bed);
			Assert.IsNotNull(_toilet);
		}

		[TearDown]
		public void Restore()
		{
			_text.SetLanguage(_initialLanguage);
		}

		[UnityTest]
		public IEnumerator Entries_ShowDurationOfEveryAction()
		{
			OpenAtCenter();

			yield return null;
			yield return null;

			ActionDefinitionAsset sleep = _bed.Actions[0];
			string eightHours = _text.Format("time.duration.hours", new TextArguments().Integer("hours", 8));
			string expected = _text.Format("menu.duration", new TextArguments().Text("duration", eightHours));

			Assert.IsTrue(_catalog.TryGetAction(sleep.Id, out ActionDefinition sleepDefinition));
			Assert.AreEqual(480, sleepDefinition.Minutes);
			Assert.AreEqual(expected, _menu.Q<Label>(className: "menu__meta").text);
			Assert.IsTrue(_menu.Q<Button>().enabledSelf);
			Assert.IsNull(_menu.Q<Label>(className: "menu__reason"));
		}

		[UnityTest]
		public IEnumerator OccupiedSlot_DisablesTheEntryAndExplainsReasonAndWayOut()
		{
			ActionDefinitionAsset sleep = _bed.Actions[0];
			Assert.IsTrue(_service.Submit(new ActionCommand(OtherActor, _bed.TargetId, _bed.SlotId, sleep.Id)).Started);

			OpenAtCenter();

			yield return null;
			yield return null;

			Button button = _menu.Q<Button>();
			Label reason = _menu.Q<Label>(className: "menu__reason");
			Assert.IsFalse(button.enabledSelf);
			Assert.IsNotNull(reason);
			Assert.AreEqual(ActionMessages.Compose(_text, "error.busy", "hint.busy"), reason.text);

			Click(button);

			yield return null;

			Assert.IsNull(_service.CurrentOf(_controller.ActorId));
			Assert.IsTrue(_hud.IsMenuOpen);

			_service.Cancel(OtherActor);
			OpenAtCenter();

			yield return null;

			Assert.IsTrue(_menu.Q<Button>().enabledSelf);
			Assert.IsNull(_menu.Q<Label>(className: "menu__reason"));
		}

		[UnityTest]
		public IEnumerator ExpensiveOrIrreversibleActionAsksForConfirmationOnly()
		{
			ActionDefinitionAsset original = _toilet.Actions[0];
			ActionDefinitionAsset guarded = Object.Instantiate(original);
			SerializedObject serialized = new SerializedObject(guarded);
			serialized.FindProperty(RequiresConfirmationField).boolValue = true;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			_toilet.Actions[0] = guarded;

			_controller.OpenMenu(_toilet, new Vector2(Screen.width / 2f, Screen.height / 2f));

			yield return null;
			yield return null;

			Click(_menu.Q<Button>());

			yield return null;

			Assert.IsNull(_service.CurrentOf(_controller.ActorId), "The action must not start before confirmation.");
			Assert.IsTrue(_hud.IsMenuOpen);
			Assert.AreEqual(2, _menu.Query<Button>().ToList().Count);

			Click(_menu.Query<Button>(className: "button--secondary").First());

			yield return null;

			Assert.IsNull(_service.CurrentOf(_controller.ActorId));
			Assert.AreEqual(1, _menu.Query<Button>().ToList().Count);

			Click(_menu.Q<Button>());

			yield return null;

			_session.Clock.RequestPause("test.menu");
			Click(_menu.Query<Button>().ToList()[0]);

			yield return null;

			Assert.IsNull(_service.CurrentOf(_controller.ActorId));
			Assert.AreEqual(1, _session.Queue.QueueOf(_controller.ActorId).Count);
			Assert.IsFalse(_hud.IsMenuOpen);

			_toilet.Actions[0] = original;
			Object.Destroy(guarded);
		}

		[UnityTest]
		public IEnumerator PlainActionQueuesWithoutConfirmation()
		{
			OpenAtCenter();

			yield return null;
			yield return null;

			_session.Clock.RequestPause("test.menu");
			Click(_menu.Q<Button>());

			yield return null;

			Assert.IsNull(_service.CurrentOf(_controller.ActorId));
			Assert.AreEqual(1, _session.Queue.QueueOf(_controller.ActorId).Count);
			Assert.IsFalse(_hud.IsMenuOpen);
		}

		[UnityTest]
		public IEnumerator ActionFanCanBeNavigatedAndSubmittedWithKeyboard()
		{
			GameViewInputScope input = new GameViewInputScope();
			Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
			const string pauseOwner = "test.keyboard-menu";
			_session.Clock.RequestPause(pauseOwner);

			try
			{
				OpenAtCenter();
				yield return null;
				yield return null;

				Button[] entries = _menu.Query<Button>(className: "menu__pill").ToList().ToArray();
				Assert.GreaterOrEqual(entries.Length, 2);
				Assert.IsTrue(entries[0].canGrabFocus);
				Assert.IsTrue(entries[1].canGrabFocus);

				entries[0].Focus();
				yield return null;
				Assert.AreSame(entries[0], _root.focusController.focusedElement);

				yield return PressKey(keyboard, Key.DownArrow);
				Assert.AreSame(entries[1], _root.focusController.focusedElement);

				yield return PressKey(keyboard, Key.Enter);
				yield return null;

				Assert.AreEqual(1, _session.Queue.QueueOf(_controller.ActorId).Count);
				Assert.IsFalse(_hud.IsMenuOpen);
			}
			finally
			{
				InputSystem.RemoveDevice(keyboard);
				input.Dispose();
			}
		}

		[UnityTest]
		public IEnumerator MenuStaysInsideTheScreenAtEveryCornerInEveryLocale()
		{
			Vector2[] corners =
			{
				new Vector2(1f, 1f),
				new Vector2(Screen.width - 1f, 1f),
				new Vector2(1f, Screen.height - 1f),
				new Vector2(Screen.width - 1f, Screen.height - 1f),
				new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)
			};

			foreach (string locale in Locales)
			{
				_text.SetLanguage(locale);

				foreach (Vector2 corner in corners)
				{
					_controller.OpenMenu(_bed, corner);

					yield return null;
					yield return null;

					Rect menu = _menu.worldBound;
					Rect root = _root.worldBound;
					Assert.GreaterOrEqual(menu.xMin, root.xMin - EdgeTolerance, locale + " " + corner);
					Assert.GreaterOrEqual(menu.yMin, root.yMin - EdgeTolerance, locale + " " + corner);
					Assert.LessOrEqual(menu.xMax, root.xMax + EdgeTolerance, locale + " " + corner);
					Assert.LessOrEqual(menu.yMax, root.yMax + EdgeTolerance, locale + " " + corner);
				}
			}

			_hud.HideMenu();
		}

		[UnityTest]
		public IEnumerator MenuBlocksTheWorldOverEveryEntryIncludingDisabledOnes()
		{
			_service.Submit(new ActionCommand(OtherActor, _bed.TargetId, _bed.SlotId, _bed.Actions[0].Id));

			OpenAtCenter();

			yield return null;
			yield return null;

			float scale = _root.layout.width / Screen.width;

			foreach (VisualElement element in new VisualElement[] { _menu.Q<Button>(), _menu.Q<Label>(className: "menu__reason"), _menu.Q<Label>(className: "menu__meta") })
			{
				Vector2 center = element.worldBound.center;
				Assert.IsTrue(_blocker.IsPointerOverUi(center.x / scale, Screen.height - center.y / scale));
			}

			_service.Cancel(OtherActor);
		}

		[UnityTest]
		public IEnumerator CharacterMenuSkeletonShowsNameAndEmptyState()
		{
			_hud.ShowCharacterMenu("Test Person", new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));

			yield return null;
			yield return null;

			Assert.IsTrue(_hud.IsMenuOpen);
			Assert.AreEqual("Test Person", _root.Q<Label>("menu-title").text);
			Assert.AreEqual(_text.Get("common.none"), _menu.Q<Label>(className: "menu__meta").text);

			float scale = _root.layout.width / Screen.width;

			foreach (Label label in new[] { _root.Q<Label>("menu-title"), _menu.Q<Label>(className: "menu__meta") })
			{
				Vector2 center = label.worldBound.center;
				Assert.IsTrue(_blocker.IsPointerOverUi(center.x / scale, Screen.height - center.y / scale));
			}

			_hud.HideMenu();

			Assert.IsFalse(_hud.IsMenuOpen);
		}

		[UnityTest]
		public IEnumerator CancelButtonFollowsTheLanguage()
		{
			_text.SetLanguage("ru");

			yield return null;

			Assert.AreEqual(_text.Get("common.cancel"), _root.Q<Button>("status-cancel").tooltip);
			Assert.AreNotEqual("Cancel", _root.Q<Button>("status-cancel").tooltip);
		}

		[Test]
		public void EveryMenuStringExistsInAllThirteenLocales()
		{
			foreach (string locale in Locales)
			{
				_text.SetLanguage(locale);

				foreach (string key in MenuKeys)
				{
					string value = _text.Get(key);
					Assert.IsFalse(string.IsNullOrEmpty(value), locale + " " + key);
					Assert.IsFalse(value.StartsWith("["), locale + " " + key);
				}
			}
		}

		[UnityTest]
		public IEnumerator OpenMenuFollowsSlotChangesWithoutReopening()
		{
			OpenAtCenter();

			yield return null;
			yield return null;

			Assert.IsTrue(_menu.Q<Button>().enabledSelf);
			Assert.IsTrue(_service.Submit(new ActionCommand(OtherActor, _bed.TargetId, _bed.SlotId, _bed.Actions[0].Id)).Started);

			yield return null;

			Assert.IsTrue(_hud.IsMenuOpen);
			Assert.IsFalse(_menu.Q<Button>().enabledSelf);
			Assert.AreEqual(ActionMessages.Compose(_text, "error.busy", "hint.busy"), _menu.Q<Label>(className: "menu__reason").text);

			_service.Cancel(OtherActor);

			yield return null;

			Assert.IsTrue(_menu.Q<Button>().enabledSelf);
			Assert.IsNull(_menu.Q<Label>(className: "menu__reason"));
		}

		[UnityTest]
		public IEnumerator OpenMenuFollowsBalanceChangesWithoutReopening()
		{
			ActionDefinitionAsset original = _bed.Actions[0];
			ActionDefinitionAsset priced = WithField(original, CostField, 1000);
			_bed.Actions[0] = priced;
			string account = _session.Characters.Get(_controller.ActorId).AccountId;
			Money balance = _session.Ledger.BalanceOf(account);
			Money spent = balance - Money.FromMinorUnits(500);

			try
			{
				OpenAtCenter();

				yield return null;
				yield return null;

				Assert.IsTrue(_menu.Q<Button>().enabledSelf);
				Assert.IsTrue(_session.Ledger.Post(new Transaction("tx.menu.spend", Party.ForAccount(account), Party.ForExternal(Shop), spent, "test", _session.Clock.Tick, "menu refresh")).IsApplied);

				yield return new WaitForSecondsRealtime(RefreshWaitSeconds);

				Assert.IsTrue(_hud.IsMenuOpen);
				Assert.IsFalse(_menu.Q<Button>().enabledSelf);
				Assert.AreEqual(ActionMessages.Compose(_text, "error.money", "hint.money"), _menu.Q<Label>(className: "menu__reason").text);

				Assert.IsTrue(_session.Ledger.Post(new Transaction("tx.menu.refund", Party.ForExternal(Shop), Party.ForAccount(account), spent, "test", _session.Clock.Tick, "menu refresh")).IsApplied);

				yield return new WaitForSecondsRealtime(RefreshWaitSeconds);

				Assert.IsTrue(_menu.Q<Button>().enabledSelf);
				Assert.IsNull(_menu.Q<Label>(className: "menu__reason"));
			}
			finally
			{
				_bed.Actions[0] = original;
				Object.Destroy(priced);
			}
		}

		[UnityTest]
		public IEnumerator UnplayableContentIsHiddenInsteadOfShownAsBlocked()
		{
			ActionDefinitionAsset original = _bed.Actions[0];
			ActionDefinitionAsset draft = WithField(original, IdField, "action.draft_only_test");
			_bed.Actions[0] = draft;

			try
			{
				OpenAtCenter();

				yield return null;
				yield return null;

				Assert.IsFalse(_service.IsContentAvailable(draft.Id));
				Assert.AreEqual(_bed.Actions.Length - 1, _menu.Query<Button>().ToList().Count);
				Assert.IsNull(_menu.Q<Label>(className: "menu__reason"));
			}
			finally
			{
				_hud.HideMenu();
				_bed.Actions[0] = original;
				Object.Destroy(draft);
			}
		}

		[UnityTest]
		public IEnumerator RemovedTargetClosesTheMenuWithoutErrors()
		{
			OpenAtCenter();

			yield return null;
			yield return null;

			Button entry = _menu.Q<Button>();
			Object.Destroy(_bed.gameObject);

			yield return null;
			yield return null;

			Assert.IsFalse(_hud.IsMenuOpen);
			Assert.IsTrue(_root.Q("target-marker").ClassListContains("hidden"));
			Click(entry);

			yield return null;

			Assert.IsNull(_service.CurrentOf(_controller.ActorId));
			Assert.AreEqual(0, _session.Queue.QueueOf(_controller.ActorId).Count);
			LogAssert.NoUnexpectedReceived();
		}

		[UnityTest]
		public IEnumerator MenuAndMarkerFollowTheTargetWhileTheCameraPansAndCloseOffScreen()
		{
			PrototypeCameraController rig = Object.FindAnyObjectByType<PrototypeCameraController>();
			rig.SmoothMotion = false;
			Camera view = rig.ViewCamera;
			Vector3 screen = view.WorldToScreenPoint(_bed.transform.position);
			_controller.OpenMenu(_bed, new Vector2(screen.x, screen.y));

			yield return null;
			yield return null;

			VisualElement marker = _root.Q("target-marker");
			Assert.IsFalse(marker.ClassListContains("hidden"));
			Vector2 menuBefore = _menu.worldBound.position;
			Vector2 markerBefore = marker.worldBound.center;
			rig.FocusOn(rig.Current.Pivot + view.transform.right * 1.5f);

			yield return null;
			yield return null;

			Assert.IsTrue(_hud.IsMenuOpen);
			Vector2 markerShift = marker.worldBound.center - markerBefore;
			Vector2 menuShift = _menu.worldBound.position - menuBefore;
			Assert.Greater(markerShift.magnitude, 5f);
			Assert.AreEqual(markerShift.x, menuShift.x, 1f);
			Assert.AreEqual(markerShift.y, menuShift.y, 1f);

			rig.FocusOn(_bed.transform.position + view.transform.right * 60f);

			yield return null;
			yield return null;

			Assert.IsFalse(_hud.IsMenuOpen);
			Assert.IsTrue(marker.ClassListContains("hidden"));
		}

		[UnityTest]
		public IEnumerator StateMarkerFloatsAboveTheControlledActorOnlyAndFollowsItsNeeds()
		{
			yield return null;
			yield return null;

			ActorCrystal crystal = _hud.ActorCrystal;
			Assert.IsTrue(crystal.IsVisible);
			Camera view = Object.FindAnyObjectByType<PrototypeCameraController>().ViewCamera;
			Vector3 head = CharacterBones.FindHead(_controller.transform).position;

			Assert.Greater(view.WorldToScreenPoint(crystal.Position).y, view.WorldToScreenPoint(head).y);
			Assert.Less(Vector2.Distance(new Vector2(crystal.Position.x, crystal.Position.z), new Vector2(head.x, head.z)), 0.1f);
			Quaternion before = crystal.Rotation;

			NeedsState needs = _session.Characters.Get(_controller.ActorId).Needs;
			SetEveryNeed(needs, 90m);

			yield return null;
			yield return null;

			Assert.AreEqual(ActorMarkerState.Happy, crystal.State);
			Assert.Greater(Quaternion.Angle(before, crystal.Rotation), 0f);
			needs.SetPoints(NeedKind.Fun, 5m);

			yield return null;
			yield return null;

			Assert.AreEqual(ActorMarkerState.Critical, crystal.State);
			SetEveryNeed(needs, 90m);

			_session.Ledger.OpenAccount("account." + SecondPlayer, SecondPlayer, Money.Zero, _session.Clock.Tick);
			_session.Characters.Register(SecondPlayer, CharacterControl.Player, "account." + SecondPlayer);
			Assert.IsTrue(_session.TryControl(SecondPlayer));

			yield return null;

			Assert.IsFalse(crystal.IsVisible);

			Assert.IsTrue(_session.TryControl(_controller.ActorId));

			yield return null;

			Assert.IsTrue(crystal.IsVisible);
		}

		private static void SetEveryNeed(NeedsState needs, decimal points)
		{
			for (int index = 0; index < NeedKinds.Count; index++)
			{
				needs.SetPoints((NeedKind)index, points);
			}
		}

		private static ActionDefinitionAsset WithField(ActionDefinitionAsset original, string field, object value)
		{
			ActionDefinitionAsset copy = Object.Instantiate(original);
			SerializedObject serialized = new SerializedObject(copy);
			SerializedProperty property = serialized.FindProperty(field);

			if (value is string text)
			{
				property.stringValue = text;
			}
			else
			{
				property.longValue = (int)value;
			}

			serialized.ApplyModifiedPropertiesWithoutUndo();

			return copy;
		}

		private void OpenAtCenter()
		{
			_controller.OpenMenu(_bed, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
		}

		private static void Click(Button button)
		{
			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}

		private static IEnumerator PressKey(Keyboard keyboard, Key key)
		{
			InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
			yield return null;
			InputSystem.QueueStateEvent(keyboard, new KeyboardState());
			yield return null;
		}
	}
}
