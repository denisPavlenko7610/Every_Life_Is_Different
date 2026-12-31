using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Needs;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.HUD;
using LifeSim.Presentation.UI.Settings;
using LifeSim.Infrastructure.Settings;
using NUnit.Framework;
using RD.Menus;
using UnityEditor;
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
	public sealed class HudAcceptancePlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string TownScenePath = "Assets/_Project/Scenes/Willowbrook.unity";
		private const string PauseOwner = "test.hud-acceptance";
		private const string SleepActionId = "sleep";
		private const float Tolerance = 1f;
		private const int MaximumTabs = 40;
		private const int MinimumControls = 12;
		private const int QueuedActions = 6;
		private const float ActionStartTimeoutSeconds = 10f;
		private const float HoverWaitSeconds = TooltipView.HoverDelayMilliseconds / 1000f + 0.3f;

		private static readonly string[] Locales = { "en", "ru", "uk", "zh_cn", "es", "pt_br", "de", "fr", "ja", "pl", "ko", "tr", "zh_tw" };
		private static readonly string[] Regions = { "actor-panel", "needs-panel", "queue-panel", "paused-label", "time-panel", "money-panel", "camera-toolbar" };
		private static readonly Vector2Int[] Resolutions = { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(2560, 1080) };
		private static readonly int[] Scales = { 100, 125, 150 };
		private static readonly string[] TownRegions = { "actor-panel", "needs-panel", "time-panel", "map-open", "camera-toolbar", "money-panel", "household-switcher" };

		private VisualElement _root;
		private TextService _text;
		private GameSession _session;
		private InteractionController _controller;
		private string _initialLanguage;
		private GameSettings _settings;

		[UnitySetUp]
		public IEnumerator LoadScene()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			InteractionPrototypeScope scope = Object.FindAnyObjectByType<InteractionPrototypeScope>();
			_root = Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().rootVisualElement;
			_text = scope.Container.Resolve(typeof(TextService), null) as TextService;
			_session = scope.Container.Resolve(typeof(GameSession), null) as GameSession;
			_controller = Object.FindAnyObjectByType<InteractionController>();
			_settings = scope.Container.Resolve<GameSettings>();
			_initialLanguage = _text.Language;
		}

		[TearDown]
		public void Restore()
		{
			PlayerPrefs.DeleteKey(SettingsKeyValueStore.Prefix + GameSettings.UiScaleId);
			_text.SetLanguage(_initialLanguage);
		}

		[UnityTest]
		public IEnumerator UntilEndControlAcceleratesCurrentSleepAndRestoresSpeedOnCancel()
		{
			Button untilEnd = _root.Q<Button>("speed-until-end");
			Assert.That(untilEnd.enabledSelf, Is.False);

			InteractionPoint bed = FindBed();
			_controller.OpenMenu(bed, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
			yield return null;
			Submit(_root.Query<Button>(className: "menu__pill").First());
			Submit(_root.Q<Button>("speed-3"));

			float deadline = Time.realtimeSinceStartup + ActionStartTimeoutSeconds;

			while (!untilEnd.enabledSelf && Time.realtimeSinceStartup < deadline)
			{
				yield return null;
			}

			Assert.That(untilEnd.enabledSelf, Is.True);
			Submit(untilEnd);
			yield return null;

			Assert.That((int)_session.Clock.Speed, Is.EqualTo(10));
			Assert.That(untilEnd.ClassListContains("button--active"), Is.True);

			Assert.That(_session.Queue.CancelCurrent(_session.ControlledActorId), Is.True);
			yield return null;

			Assert.That((int)_session.Clock.Speed, Is.EqualTo(3));
			Assert.That(untilEnd.ClassListContains("button--active"), Is.False);
		}

		[UnityTest]
		public IEnumerator BusyHudFitsAndNeverOverlapsInAnyLocale([ValueSource(nameof(Resolutions))] Vector2Int resolution, [ValueSource(nameof(Scales))] int scale)
		{
			PlayModeWindow.GetRenderingResolution(out uint previousWidth, out uint previousHeight);
			PlayModeWindow.SetCustomRenderingResolution((uint)resolution.x, (uint)resolution.y, "HUD " + resolution);

			try
			{
				SetScale(scale);
				yield return null;
				yield return null;

				Assert.AreEqual(resolution.y, Screen.height);
				_session.Characters.Get(_session.ControlledActorId).Needs.SetPoints(NeedKind.Fun, 10m);
				InteractionPoint bed = FindBed();

				for (int index = 0; index < QueuedActions; index++)
				{
					_controller.OpenMenu(bed, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
					yield return null;
					Submit(_root.Query<Button>(className: "menu__pill").First());
				}

				yield return WaitForStartedAction();
				_session.Clock.RequestPause(PauseOwner);

				foreach (string locale in Locales)
				{
					_text.SetLanguage(locale);

					yield return null;
					yield return null;
					yield return null;

					AssertRegionsAreSeparate(locale);
					AssertTextsFit(locale);
				}
			}
			finally
			{
				PlayModeWindow.SetCustomRenderingResolution(previousWidth, previousHeight, "HUD restored");
			}
		}

		[UnityTest]
		public IEnumerator TabReachesEveryVisibleHudControlAndNamesIt([Values(ScenePath, TownScenePath)] string scenePath)
		{
			if (scenePath != ScenePath)
			{
				yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath, new LoadSceneParameters(LoadSceneMode.Single));
				yield return null;
				yield return null;

				_root = Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().rootVisualElement;
			}

			GameViewInputScope input = new GameViewInputScope();
			Keyboard keyboard = InputSystem.AddDevice<Keyboard>();

			try
			{
				VisualElement hud = _root.Q("hud-layer");
				Label tooltip = _root.Q<Label>("tooltip");
				HashSet<VisualElement> expected = new HashSet<VisualElement>();
				HashSet<VisualElement> reached = new HashSet<VisualElement>();

				foreach (VisualElement control in hud.Query<VisualElement>().ToList())
				{
					if ((control is Button || control.ClassListContains("need")) && control.enabledInHierarchy && IsDisplayed(control))
					{
						expected.Add(control);
					}
				}

				Assert.GreaterOrEqual(expected.Count, MinimumControls);
				_root.Q<Button>("actor-portrait").Focus();

				for (int index = 0; index < MaximumTabs && !expected.IsSubsetOf(reached); index++)
				{
					yield return null;
					yield return null;

					VisualElement focused = _root.focusController.focusedElement as VisualElement;

					if (focused != null && hud.Contains(focused) && reached.Add(focused))
					{
						AssertNamed(focused, tooltip);
					}

					InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Tab));
					yield return null;
					InputSystem.QueueStateEvent(keyboard, new KeyboardState());
				}

				expected.ExceptWith(reached);
				List<string> missed = new List<string>();

				foreach (VisualElement control in expected)
				{
					missed.Add(NameOf(control));
				}

				CollectionAssert.IsEmpty(missed);
			}
			finally
			{
				InputSystem.RemoveDevice(keyboard);
				input.Dispose();
			}
		}

		[UnityTest]
		public IEnumerator TownHudRegionsStayApartInEveryLocale([ValueSource(nameof(Resolutions))] Vector2Int resolution, [ValueSource(nameof(Scales))] int scale)
		{
			PlayModeWindow.GetRenderingResolution(out uint previousWidth, out uint previousHeight);
			PlayModeWindow.SetCustomRenderingResolution((uint)resolution.x, (uint)resolution.y, "HUD " + resolution);

			try
			{
				yield return EditorSceneManager.LoadSceneAsyncInPlayMode(TownScenePath, new LoadSceneParameters(LoadSceneMode.Single));
				yield return null;
				yield return null;

				WillowbrookScope scope = Object.FindAnyObjectByType<WillowbrookScope>();
				_root = Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().rootVisualElement;
				_text = scope.Container.Resolve<TextService>();
				_settings = scope.Container.Resolve<GameSettings>();
				_initialLanguage = _text.Language;
				SetScale(scale);

				foreach (string locale in Locales)
				{
					_text.SetLanguage(locale);

					yield return null;
					yield return null;
					yield return null;

					Assert.IsTrue(IsDisplayed(_root.Q("map-open")), locale);
					AssertSeparate(TownRegions, locale);
					AssertTextsFit(locale);
				}
			}
			finally
			{
				PlayModeWindow.SetCustomRenderingResolution(previousWidth, previousHeight, "HUD restored");
			}
		}

		[UnityTest]
		public IEnumerator HoverNamesAnIconAfterADelayAndPressingHidesTheName()
		{
			Button home = _root.Q<Button>("camera-home");
			Label tooltip = _root.Q<Label>("tooltip");
			using (PointerOverEvent over = PointerOverEvent.GetPooled())
			{
				over.target = home;
				home.SendEvent(over);
			}

			yield return null;
			Assert.AreEqual(DisplayStyle.None, tooltip.resolvedStyle.display);

			yield return new WaitForSecondsRealtime(HoverWaitSeconds);
			Assert.AreEqual(DisplayStyle.Flex, tooltip.resolvedStyle.display);
			Assert.AreEqual(_text.Get("hud.camera_home"), tooltip.text);
			Assert.AreEqual(PickingMode.Ignore, tooltip.pickingMode);

			using (PointerDownEvent down = PointerDownEvent.GetPooled())
			{
				down.target = home;
				home.SendEvent(down);
			}

			yield return null;
			Assert.AreEqual(DisplayStyle.None, tooltip.resolvedStyle.display);
		}

		[UnityTest]
		public IEnumerator NameDisappearsWithItsHiddenControl()
		{
			Button home = _root.Q<Button>("camera-home");
			Label tooltip = _root.Q<Label>("tooltip");
			home.Focus();
			yield return null;
			yield return null;
			Assert.AreEqual(DisplayStyle.Flex, tooltip.resolvedStyle.display);

			_root.Q("camera-toolbar").AddToClassList("hidden");
			yield return new WaitForSecondsRealtime(HoverWaitSeconds);

			Assert.AreEqual(DisplayStyle.None, tooltip.resolvedStyle.display);
		}

		private IEnumerator WaitForStartedAction()
		{
			float deadline = Time.realtimeSinceStartup + ActionStartTimeoutSeconds;

			while (_session.Actions.CurrentOf(_session.ControlledActorId) == null && Time.realtimeSinceStartup < deadline)
			{
				yield return null;
			}

			Assert.IsNotNull(_session.Actions.CurrentOf(_session.ControlledActorId), "The first queued action has not started.");
		}

		private void AssertNamed(VisualElement focused, Label tooltip)
		{
			string name = NameOf(focused);
			Assert.IsTrue(focused.ClassListContains(TooltipView.KeyboardFocusClass), name);

			if (focused.ClassListContains(TooltipView.CaptionedClass))
			{
				Assert.AreEqual(DisplayStyle.Flex, focused.Q(className: "need__tag").resolvedStyle.display, name);

				return;
			}

			Assert.IsNotEmpty(focused.tooltip, name);
			Assert.AreEqual(DisplayStyle.Flex, tooltip.resolvedStyle.display, name);
			Assert.AreEqual(focused.tooltip, tooltip.text);
			AssertInside(tooltip.worldBound, name);
		}

		private void AssertRegionsAreSeparate(string locale)
		{
			List<VisualElement> shown = AssertSeparate(Regions, locale);
			Assert.Contains(_root.Q("queue-panel"), shown, locale);
			Assert.IsTrue(IsDisplayed(_root.Q("status")), locale);
		}

		private List<VisualElement> AssertSeparate(string[] regions, string locale)
		{
			List<VisualElement> shown = new List<VisualElement>();
			List<string> problems = new List<string>();

			foreach (string name in regions)
			{
				VisualElement region = _root.Q(name);

				if (!IsDisplayed(region))
				{
					continue;
				}

				if (name != "actor-panel")
				{
					AssertInside(region.worldBound, locale + " " + name);
				}

				foreach (VisualElement other in shown)
				{
					Rect first = region.worldBound;
					Rect second = other.worldBound;
					bool separate = first.xMin >= second.xMax - Tolerance || second.xMin >= first.xMax - Tolerance
						|| first.yMin >= second.yMax - Tolerance || second.yMin >= first.yMax - Tolerance;

					if (!separate)
					{
						problems.Add(name + " " + first + " overlaps " + other.name + " " + second);
					}
				}

				shown.Add(region);
			}

			CollectionAssert.IsEmpty(problems, locale + ": " + string.Join("; ", problems));

			return shown;
		}

		private void AssertTextsFit(string locale)
		{
			foreach (Label label in _root.Q("hud-layer").Query<Label>().ToList())
			{
				if (!IsDisplayed(label) || string.IsNullOrEmpty(label.text))
				{
					continue;
				}

				bool wraps = label.resolvedStyle.whiteSpace == WhiteSpace.Normal;
				Vector2 size = label.MeasureTextSize(label.text, label.contentRect.width,
					wraps ? VisualElement.MeasureMode.Exactly : VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
				Assert.LessOrEqual(size.x, label.contentRect.width + Tolerance, locale + ": " + label.name + " " + label.text);
				Assert.LessOrEqual(size.y, label.contentRect.height + Tolerance, locale + ": " + label.name + " " + label.text);
			}
		}

		private void AssertInside(Rect bounds, string message)
		{
			Rect screen = _root.worldBound;
			Assert.GreaterOrEqual(bounds.xMin, screen.xMin - Tolerance, message);
			Assert.GreaterOrEqual(bounds.yMin, screen.yMin - Tolerance, message);
			Assert.LessOrEqual(bounds.xMax, screen.xMax + Tolerance, message);
			Assert.LessOrEqual(bounds.yMax, screen.yMax + Tolerance, message);
		}

		private void SetScale(int percent)
		{
			Assert.IsTrue(_settings.Page.TryGetRow(GameSettings.UiScaleId, out ChoiceRow row));
			row.Value = percent.ToString(CultureInfo.InvariantCulture);
			_settings.Page.Apply();
		}

		private static InteractionPoint FindBed()
		{
			foreach (InteractionPoint point in Object.FindObjectsByType<InteractionPoint>())
			{
				foreach (ActionDefinitionAsset action in point.Actions)
				{
					if (action.Id == SleepActionId)
					{
						return point;
					}
				}
			}

			throw new AssertionException("The scene has no bed.");
		}

		private static string NameOf(VisualElement element)
		{
			if (!string.IsNullOrEmpty(element.name))
			{
				return element.name;
			}

			foreach (string style in element.GetClasses())
			{
				if (style.StartsWith("need--"))
				{
					return style;
				}
			}

			return element.GetType().Name;
		}

		private static void Submit(Button button)
		{
			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}

		private static bool IsDisplayed(VisualElement element)
		{
			for (VisualElement current = element; current != null; current = current.parent)
			{
				if (current.resolvedStyle.display == DisplayStyle.None)
				{
					return false;
				}
			}

			return true;
		}
	}
}
