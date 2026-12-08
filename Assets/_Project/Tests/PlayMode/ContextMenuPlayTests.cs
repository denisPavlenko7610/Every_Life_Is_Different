using System.Collections;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Interaction;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;

namespace LifeSim.PlayModeTests
{
	public sealed class ContextMenuPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string BedTargetId = "bed_basic";
		private const string OtherActor = "actor.other";
		private const float EdgeTolerance = 0.5f;
		private const string RequiresConfirmationField = "_requiresConfirmation";

		private static readonly string[] Locales = { "en", "ru", "uk", "zh_cn", "es", "pt_br", "de", "fr", "ja", "pl", "ko", "tr", "zh_tw" };

		private static readonly string[] MenuKeys =
		{
			"error.busy", "error.unreachable", "error.money", "hint.busy", "hint.unreachable", "hint.money",
			"msg.with_hint", "menu.duration", "menu.cost", "time.duration.minutes", "time.duration.hours", "time.duration.hours_minutes", "common.confirm", "common.cancel", "common.none"
		};

		private InteractionController _controller;
		private InteractionHudView _hud;
		private InteractionPoint _bed;
		private ActionService _service;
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
			_service = scope.Container.Resolve(typeof(ActionService), null) as ActionService;
			_catalog = scope.Container.Resolve(typeof(GameDataCatalog), null) as GameDataCatalog;
			CharacterRegistry characters = scope.Container.Resolve(typeof(CharacterRegistry), null) as CharacterRegistry;
			characters.Register(OtherActor, CharacterControl.Npc, "account." + OtherActor);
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
			}

			Assert.IsNotNull(_bed);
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
			ActionDefinitionAsset original = _bed.Actions[0];
			ActionDefinitionAsset guarded = Object.Instantiate(original);
			SerializedObject serialized = new SerializedObject(guarded);
			serialized.FindProperty(RequiresConfirmationField).boolValue = true;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			_bed.Actions[0] = guarded;

			OpenAtCenter();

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

			Click(_menu.Query<Button>().ToList()[0]);

			yield return null;

			Assert.IsNotNull(_service.CurrentOf(_controller.ActorId));
			Assert.IsFalse(_hud.IsMenuOpen);

			_bed.Actions[0] = original;
			Object.Destroy(guarded);
		}

		[UnityTest]
		public IEnumerator PlainActionStartsWithoutConfirmation()
		{
			OpenAtCenter();

			yield return null;
			yield return null;

			Click(_menu.Q<Button>());

			yield return null;

			Assert.IsNotNull(_service.CurrentOf(_controller.ActorId));
			Assert.IsFalse(_hud.IsMenuOpen);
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

			Vector2 center = _menu.worldBound.center;
			float scale = _root.layout.width / Screen.width;
			Assert.IsTrue(_blocker.IsPointerOverUi(center.x / scale, Screen.height - center.y / scale));

			_hud.HideMenu();

			Assert.IsFalse(_hud.IsMenuOpen);
		}

		[UnityTest]
		public IEnumerator CancelButtonFollowsTheLanguage()
		{
			_text.SetLanguage("ru");

			yield return null;

			Assert.AreEqual(_text.Get("common.cancel"), _root.Q<Button>("status-cancel").text);
			Assert.AreNotEqual("Cancel", _root.Q<Button>("status-cancel").text);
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
	}
}
