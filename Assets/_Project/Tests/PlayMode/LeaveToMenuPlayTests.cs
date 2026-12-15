using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Infrastructure.Localization;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.HUD;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;

namespace LifeSim.PlayModeTests
{
	public sealed class LeaveToMenuPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string MenuSceneName = "MainMenu";
		private const string MissingSceneName = "Missing_Scene_For_Leave_Test";
		private const string MenuPauseOwner = "ui.pause-menu";
		private const string LoadingPauseOwner = "ui.loading";
		private const float LoadLimitRealSeconds = 30f;
		private const int SettleFrames = 3;

		private static readonly string[] Locales = { "en", "ru", "uk", "zh_cn", "es", "pt_br", "de", "fr", "ja", "pl", "ko", "tr", "zh_tw" };
		private static readonly string[] TextKeys = { "hud.pause", "menu.resume", "menu.main_menu", "menu.leave_confirm", "common.yes", "common.no" };

		private InteractionPrototypeScope _scope;
		private UiRouter _router;
		private GameSession _session;
		private TextService _text;
		private VisualElement _root;
		private bool _hadStoredLanguage;
		private string _storedLanguage;

		[UnitySetUp]
		public IEnumerator Load()
		{
			_hadStoredLanguage = PlayerPrefs.HasKey(LanguagePreference.StorageKey);
			_storedLanguage = PlayerPrefs.GetString(LanguagePreference.StorageKey, string.Empty);
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			_scope = Object.FindAnyObjectByType<InteractionPrototypeScope>();
			_router = _scope.Container.Resolve<UiRouter>();
			_session = _scope.Container.Resolve<GameSession>();
			_text = _scope.Container.Resolve<TextService>();
			_root = Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().rootVisualElement;
		}

		[UnityTearDown]
		public IEnumerator CleanUp()
		{
			LogAssert.ignoreFailingMessages = false;

			if (_hadStoredLanguage)
			{
				PlayerPrefs.SetString(LanguagePreference.StorageKey, _storedLanguage);
			}
			else
			{
				PlayerPrefs.DeleteKey(LanguagePreference.StorageKey);
			}

			PlayerPrefs.Save();

			yield return null;
		}

		[UnityTest]
		public IEnumerator MainMenuButtonAsksFirstAndEscapeOrNoReturnsToThePauseMenu()
		{
			yield return OpenPause();

			Assert.IsTrue(_session.Clock.IsPausedBy(MenuPauseOwner));
			Assert.IsFalse(_root.Q("pause-card").ClassListContains("hidden"));
			Assert.IsTrue(_root.Q("leave-card").ClassListContains("hidden"));

			Click("main-menu");
			yield return Settle();

			Assert.AreEqual(UiRoute.LeaveConfirm, _router.Current);
			Assert.IsTrue(_root.Q("pause-card").ClassListContains("hidden"));
			Assert.IsFalse(_root.Q("leave-card").ClassListContains("hidden"));
			Assert.AreSame(_root.Q<Button>("leave-cancel"), _root.focusController.focusedElement);
			Assert.AreEqual(SceneManager.GetActiveScene().name, "InteractionPrototype");
			Assert.IsTrue(_session.Clock.IsPausedBy(MenuPauseOwner));

			yield return Back();

			Assert.AreEqual(UiRoute.Pause, _router.Current);
			Assert.IsFalse(_root.Q("pause-card").ClassListContains("hidden"));
			Assert.IsTrue(_root.Q("leave-card").ClassListContains("hidden"));
			Assert.AreSame(_root.Q<Button>("main-menu"), _root.focusController.focusedElement);

			Click("main-menu");
			yield return Settle();
			Click("leave-cancel");
			yield return Settle();

			Assert.AreEqual(UiRoute.Pause, _router.Current);
			Assert.IsFalse(_session.IsDisposed);
			Assert.AreSame(_root.Q<Button>("main-menu"), _root.focusController.focusedElement);

			yield return Back();

			Assert.AreEqual(UiRoute.Live, _router.Current);
			Assert.IsFalse(_session.Clock.IsPausedBy(MenuPauseOwner));
		}

		[UnityTest]
		public IEnumerator ConfirmingLoadsTheMainMenuOnceAndDisposesTheSession()
		{
			_session.Clock.RequestPause(LiveHudView.PauseOwnerId);
			yield return OpenPause();
			Click("main-menu");
			yield return Settle();

			Click("leave-confirm");
			Click("leave-confirm");

			Assert.AreEqual(UiRoute.Loading, _router.Current);
			Assert.IsFalse(_router.Back());
			Assert.IsTrue(_session.Clock.IsPausedBy(LoadingPauseOwner));

			float deadline = Time.realtimeSinceStartup + LoadLimitRealSeconds;

			while (SceneManager.GetActiveScene().name != MenuSceneName && Time.realtimeSinceStartup < deadline)
			{
				yield return null;
			}

			for (int frame = 0; frame < SettleFrames; frame++)
			{
				yield return null;
			}

			Assert.AreEqual(MenuSceneName, SceneManager.GetActiveScene().name);
			Assert.IsTrue(_session.IsDisposed);
			Assert.IsTrue(_session.Runner.IsClosed);
			Assert.IsNull(Object.FindAnyObjectByType<InteractionPrototypeScope>());
			Assert.IsFalse(_router.Open(UiRoute.Pause));
		}

		[UnityTest]
		public IEnumerator FailedTransitionReturnsToTheConfirmationAndKeepsTheSession()
		{
			LogAssert.ignoreFailingMessages = true;
			SetMenuSceneName(MissingSceneName);
			yield return OpenPause();
			Click("main-menu");
			yield return Settle();

			Click("leave-confirm");
			yield return Settle();
			yield return Settle();

			Assert.AreEqual(UiRoute.LeaveConfirm, _router.Current);
			Assert.IsFalse(_session.IsDisposed);
			Assert.IsTrue(_session.Clock.IsPausedBy(MenuPauseOwner));
			Assert.IsFalse(_session.Clock.IsPausedBy(LoadingPauseOwner));
			Assert.AreEqual("InteractionPrototype", SceneManager.GetActiveScene().name);

			yield return Back();
			yield return Back();

			Assert.AreEqual(UiRoute.Live, _router.Current);
			Assert.IsFalse(_session.Clock.IsPaused);
		}

		[UnityTest]
		public IEnumerator TextComesFromTheTextServiceInEveryLocaleAndFitsTheCard()
		{
			yield return OpenPause();
			string english = ReadAll("en");

			foreach (string locale in Locales)
			{
				_text.SetLanguage(locale);
				_router.Close(UiRoute.Pause);
				yield return Settle();
				yield return OpenPause();

				foreach (string key in TextKeys)
				{
					string value = _text.Get(key);
					Assert.IsFalse(string.IsNullOrWhiteSpace(value), locale + " " + key);
					Assert.IsFalse(value.StartsWith("["), locale + " " + key + " " + value);
				}

				Assert.AreEqual(_text.Get("hud.pause"), _root.Q<Label>("pause-title").text, locale);
				Assert.AreEqual(_text.Get("menu.resume"), _root.Q<Button>("resume").text, locale);
				Assert.AreEqual(_text.Get("menu.main_menu"), _root.Q<Button>("main-menu").text, locale);
				Assert.AreEqual(_text.Get("menu.leave_confirm"), _root.Q<Label>("leave-title").text, locale);
				Assert.AreEqual(_text.Get("common.no"), _root.Q<Button>("leave-cancel").text, locale);
				Assert.AreEqual(_text.Get("common.yes"), _root.Q<Button>("leave-confirm").text, locale);
				AssertFits(_root.Q<Button>("main-menu"), locale);

				Click("main-menu");
				yield return Settle();

				AssertFits(_root.Q<Button>("leave-cancel"), locale);
				AssertFits(_root.Q<Button>("leave-confirm"), locale);
				AssertFits(_root.Q<Label>("leave-title"), locale);

				VisualElement card = _root.Q("leave-card");
				Assert.LessOrEqual(card.worldBound.yMax, _root.worldBound.yMax, locale);
				Assert.GreaterOrEqual(card.worldBound.yMin, _root.worldBound.yMin, locale);

				if (locale != "en")
				{
					Assert.AreNotEqual(english, ReadAll(locale), locale);
				}

				yield return Back();
			}
		}

		[UnityTest]
		public IEnumerator ChangingLanguageWhileTheConfirmationIsOpenRewritesIt()
		{
			yield return OpenPause();
			Click("main-menu");
			yield return Settle();

			string before = _root.Q<Label>("leave-title").text;
			_text.SetLanguage(_text.Language == "ru" ? "de" : "ru");
			yield return Settle();

			Assert.AreNotEqual(before, _root.Q<Label>("leave-title").text);
			Assert.AreEqual(_text.Get("menu.leave_confirm"), _root.Q<Label>("leave-title").text);
			Assert.AreEqual(UiRoute.LeaveConfirm, _router.Current);
		}

		private IEnumerator OpenPause()
		{
			if (_router.Current == UiRoute.Live)
			{
				yield return Back();
			}

			Assert.AreEqual(UiRoute.Pause, _router.Current);
		}

		private IEnumerator Back()
		{
			Assert.IsTrue(_router.Back());
			yield return Settle();
		}

		private static IEnumerator Settle()
		{
			for (int frame = 0; frame < SettleFrames; frame++)
			{
				yield return null;
			}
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

		private void SetMenuSceneName(string sceneName)
		{
			IEnumerable<IStartable> startables = _scope.Container.Resolve<IEnumerable<IStartable>>();

			foreach (IStartable startable in startables)
			{
				if (startable is UiShellView shell)
				{
					FieldInfo field = typeof(UiShellView).GetField("_menuSceneName", BindingFlags.Instance | BindingFlags.NonPublic);
					Assert.IsNotNull(field);
					field.SetValue(shell, sceneName);

					return;
				}
			}

			Assert.Fail("UiShellView is not registered as an entry point.");
		}

		private string ReadAll(string locale)
		{
			string current = _text.Language;
			_text.SetLanguage(locale);
			List<string> values = new List<string>();

			foreach (string key in TextKeys)
			{
				values.Add(_text.Get(key));
			}

			_text.SetLanguage(current);

			return string.Join("|", values);
		}

		private static void AssertFits(TextElement element, string description)
		{
			Vector2 measured = element.MeasureTextSize(element.text, element.contentRect.width,
				VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined);

			Assert.Greater(element.contentRect.width, 0f, description + " " + element.name);
			Assert.LessOrEqual(measured.y, element.layout.height, description + " " + element.name);
		}
	}
}
