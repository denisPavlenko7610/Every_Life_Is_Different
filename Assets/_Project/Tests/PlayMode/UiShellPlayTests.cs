using System.Collections;
using System.Linq;
using UnityEditor;
using LifeSim.Application.Session;
using LifeSim.Bootstrap;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.HUD;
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
	public sealed class UiShellPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private Mouse _mouse;
		private Keyboard _keyboard;
		private UiRouter _router;
		private GameSession _session;
		private VisualElement _root;
		private PrototypeCameraController _cameraRig;
		private InteractionController _actor;
		private UiToolkitPointerBlocker _blocker;
		private UIDocument _extraDocument;
		private PanelSettings _extraSettings;

		[UnitySetUp]
		public IEnumerator Load()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			InteractionPrototypeScope scope = Object.FindAnyObjectByType<InteractionPrototypeScope>();
			_router = scope.Container.Resolve<UiRouter>();
			_blocker = scope.Container.Resolve<UiToolkitPointerBlocker>();
			_session = scope.Container.Resolve<GameSession>();
			_root = Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().rootVisualElement;
			_cameraRig = Object.FindAnyObjectByType<PrototypeCameraController>();
			_actor = Object.FindAnyObjectByType<InteractionController>();
			_mouse = InputSystem.AddDevice<Mouse>();
			_keyboard = InputSystem.AddDevice<Keyboard>();
		}

		[UnityTearDown]
		public IEnumerator CleanUp()
		{
			if (_extraDocument != null)
			{
				_blocker.Unregister(_extraDocument);
				Object.Destroy(_extraDocument.gameObject);
				Object.Destroy(_extraSettings);
			}

			InputSystem.RemoveDevice(_mouse);
			InputSystem.RemoveDevice(_keyboard);
			yield return null;
		}

		[UnityTest]
		public IEnumerator HudClickAndDragReleaseDoNotMoveButAWorldClickDoes()
		{
			Vector3 initial = _actor.transform.position;
			Vector2 world = Camera.main.WorldToScreenPoint(new Vector3(0f, 0f, -0.5f));
			Vector2 ui = ToScreen(_root, _root.Q<Button>("speed-1").worldBound.center);
			Assert.IsTrue(_blocker.IsPointerOverUi(ui.x, ui.y));
			Assert.IsFalse(_blocker.IsPointerOverUi(world.x, world.y));

			yield return SendMouse(ui, true);
			yield return SendMouse(ui, false);
			yield return SendMouse(ui, true);
			yield return SendMouse(world, true);
			yield return SendMouse(world, false);
			Assert.AreEqual(initial, _actor.transform.position);

			yield return SendMouse(world, true);
			yield return SendMouse(world, false);
			float timeout = Time.realtimeSinceStartup + 5f;

			while (Vector3.Distance(initial, _actor.transform.position) < 0.08f && Time.realtimeSinceStartup < timeout)
			{
				yield return null;
			}

			Assert.GreaterOrEqual(Vector3.Distance(initial, _actor.transform.position), 0.08f);
		}

		[UnityTest]
		public IEnumerator EscapeReturnsFocusAndPreservesTheManualPause()
		{
			Button speed = _root.Q<Button>("speed-1");
			speed.Focus();
			_session.Clock.RequestPause(LiveHudView.PauseOwnerId);
			InteractionPoint point = Object.FindObjectsByType<InteractionPoint>()[0];
			_actor.OpenMenu(point, new Vector2(Screen.width / 2f, Screen.height / 2f));
			Assert.AreEqual(UiRoute.Context, _router.Current);

			yield return Escape();
			Assert.AreEqual(UiRoute.Live, _router.Current);
			yield return Escape();
			Assert.AreEqual(UiRoute.Pause, _router.Current);
			Assert.IsTrue(_blocker.IsPointerOverUi(3f, 3f));
			Button resume = _root.Q<Button>("resume");
			Assert.AreSame(resume, _root.focusController.focusedElement);

			yield return Escape();
			Assert.AreEqual(UiRoute.Live, _router.Current);
			Assert.AreSame(speed, _root.focusController.focusedElement);
			Assert.IsTrue(_session.Clock.IsPausedBy(LiveHudView.PauseOwnerId));

			float zoom = _cameraRig.Target.OrthographicSize;
			yield return SendMouse(new Vector2(8f, Screen.height / 2f), false, 120f);
			Assert.Less(_cameraRig.Target.OrthographicSize, zoom);
		}

		[UnityTest]
		public IEnumerator SecondScaledPanelBlocksWheelButItsTransparentRootDoesNot()
		{
			_extraSettings = Object.Instantiate(Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().panelSettings);
			_extraSettings.referenceResolution = new Vector2Int(1000, 600);
			_extraSettings.sortingOrder = 10;
			_extraDocument = new GameObject("UI-02 test scroll panel").AddComponent<UIDocument>();
			_extraDocument.panelSettings = _extraSettings;
			_blocker.Register(_extraDocument);
			VisualElement documentRoot = _extraDocument.rootVisualElement;
			documentRoot.pickingMode = PickingMode.Ignore;
			ScrollView scroll = new ScrollView();
			scroll.style.position = Position.Absolute;
			scroll.style.left = 280f;
			scroll.style.top = 120f;
			scroll.style.width = 250f;
			scroll.style.height = 150f;
			documentRoot.Add(scroll);

			for (int index = 0; index < 20; index++)
			{
				scroll.Add(new Label(index.ToString()) { style = { height = 32f } });
			}

			yield return null;
			yield return null;
			Vector2 overScroll = ToScreen(documentRoot, scroll.worldBound.center);
			Assert.IsTrue(_blocker.IsPointerOverUi(overScroll.x, overScroll.y));
			Vector2 transparent = new Vector2(Screen.width * 0.75f, Screen.height * 0.6f);
			Assert.IsFalse(_blocker.IsPointerOverUi(transparent.x, transparent.y));

			float zoom = _cameraRig.Target.OrthographicSize;
			yield return SendMouse(overScroll, false, -120f);
			Assert.AreEqual(zoom, _cameraRig.Target.OrthographicSize);
			Assert.Greater(scroll.scrollOffset.y, 0f);
			yield return SendMouse(transparent, false, -120f);
			Assert.Greater(_cameraRig.Target.OrthographicSize, zoom);
		}

		[UnityTest]
		public IEnumerator EscapeCancelsConfirmationAndReturnsFocusToTheContextAction()
		{
			InteractionPoint bed = Object.FindObjectsByType<InteractionPoint>().Single(point => point.TargetId == "bed_basic");
			ActionDefinitionAsset original = bed.Actions[0];
			ActionDefinitionAsset guarded = Object.Instantiate(original);

			try
			{
				SerializedObject asset = new SerializedObject(guarded);
				asset.FindProperty("_requiresConfirmation").boolValue = true;
				asset.ApplyModifiedPropertiesWithoutUndo();
				bed.Actions[0] = guarded;
				_actor.OpenMenu(bed, new Vector2(Screen.width / 2f, Screen.height / 2f));
				yield return null;
				yield return null;

				VisualElement menu = _root.Q("menu");
				Button action = menu.Q<Button>();
				Vector2 position = ToScreen(_root, action.worldBound.center);
				yield return SendMouse(position, true);
				yield return SendMouse(position, false);

				Assert.AreEqual(UiRoute.Modal, _router.Current);
				Assert.AreSame(menu.Q<Button>("cancel-confirmation"), _root.focusController.focusedElement);
				Assert.IsTrue(_blocker.IsPointerOverUi(4f, 4f));
				Assert.IsFalse(_session.Clock.IsPaused);

				yield return Escape();
				Assert.AreEqual(UiRoute.Context, _router.Current);
				Assert.AreSame(menu.Q<Button>(), _root.focusController.focusedElement);
				Assert.IsNull(_session.Actions.CurrentOf(_actor.ActorId));

				yield return Escape();
				Assert.AreEqual(UiRoute.Live, _router.Current);
			}
			finally
			{
				bed.Actions[0] = original;
				Object.Destroy(guarded);
			}
		}

		[UnityTest]
		public IEnumerator ReloadDisposesTheOldRouterAndCreatesOneLiveRoot()
		{
			UiRouter old = _router;
			_session.Clock.RequestPause(LiveHudView.PauseOwnerId);
			Assert.IsTrue(old.Open(UiRoute.Build));
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;

			InteractionPrototypeScope scope = Object.FindAnyObjectByType<InteractionPrototypeScope>();
			Assert.IsFalse(old.Open(UiRoute.Loading));
			Assert.IsTrue(_session.Clock.IsPausedBy(LiveHudView.PauseOwnerId));
			Assert.IsFalse(_session.Clock.IsPausedBy("ui.build"));
			Assert.AreEqual(UiRoute.Live, scope.Container.Resolve<UiRouter>().Current);
			Assert.AreEqual(1, Object.FindObjectsByType<LiveHudView>().Length);
		}

		private IEnumerator Escape()
		{
			InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
			yield return null;
			yield return null;
			InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
			yield return null;
		}

		private IEnumerator SendMouse(Vector2 position, bool down, float scroll = 0f)
		{
			MouseState state = new MouseState { position = position, scroll = new Vector2(0f, scroll) };
			InputSystem.QueueStateEvent(_mouse, state.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, down));
			yield return null;
			yield return null;
		}

		private static Vector2 ToScreen(VisualElement root, Vector2 panelPosition)
		{
			float scale = Screen.width / root.layout.width;

			return new Vector2(panelPosition.x * scale, Screen.height - panelPosition.y * scale);
		}
	}
}
