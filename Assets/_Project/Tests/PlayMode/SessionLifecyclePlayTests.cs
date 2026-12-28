using System;
using System.Collections;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Economy;
using LifeSim.Infrastructure.Localization;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.SceneFlow;
using LifeSim.Presentation.UI.HUD;
using LifeSim.Presentation.UI.MainMenu;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.PlayModeTests
{
	public sealed class SessionLifecyclePlayTests
	{
		private const string GameSceneName = "InteractionPrototype";
		private const string MenuSceneName = "MainMenu";
		private const string ExtraActorId = "actor.temp";
		private const string ExtraAccountId = "account.actor.temp";
		private const string ShopId = "external.shop";
		private const string NewGameKey = "menu.sandbox";
		private const string MainMenuTitleKey = "menu.main_menu";
		private const string QuitKey = "menu.exit";
		private const float FrameSeconds = 0.25f;
		private const int AdvanceFrames = 240;
		private const int SettleFrames = 3;
		private const float LoadLimitRealSeconds = 30f;

		private static readonly string[] Locales = { "en", "ru", "uk", "zh_cn", "es", "pt_br", "de", "fr", "ja", "pl", "ko", "tr", "zh_tw" };

		private string _storedLanguage;

		[SetUp]
		public void RememberLanguage()
		{
			_storedLanguage = PlayerPrefs.HasKey(LanguagePreference.StorageKey) ? PlayerPrefs.GetString(LanguagePreference.StorageKey) : null;
		}

		[TearDown]
		public void RestoreLanguage()
		{
			if (_storedLanguage == null)
			{
				PlayerPrefs.DeleteKey(LanguagePreference.StorageKey);
			}
			else
			{
				PlayerPrefs.SetString(LanguagePreference.StorageKey, _storedLanguage);
			}

			PlayerPrefs.Save();
		}

		[UnityTest]
		public IEnumerator GameToMenuToGame_StartsAnIndependentSession()
		{
			yield return Load(GameSceneName);

			InteractionPrototypeScope firstScope = UnityEngine.Object.FindAnyObjectByType<InteractionPrototypeScope>();
			GameSession first = ResolveSession(firstScope);
			InteractionController firstController = UnityEngine.Object.FindAnyObjectByType<InteractionController>();
			long startTick = first.Clock.Tick;
			Money startBalance = first.Ledger.BalanceOf(PlayerAccountOf(first));

			Assert.IsNotNull(firstController);
			Assert.AreEqual(first.PlayerActorId, firstController.ActorId);

			first.Characters.Register(ExtraActorId, CharacterControl.Npc, ExtraAccountId);
			first.Ledger.Post(new Transaction("tx.first", Party.ForAccount(PlayerAccountOf(first)), Party.ForExternal(ShopId), Money.FromUnits(10m), "test", startTick, "play test"));

			for (int frame = 0; frame < AdvanceFrames; frame++)
			{
				first.Runner.Advance(FrameSeconds);
			}

			Assert.Greater(first.Clock.Tick, startTick);

			yield return Load(MenuSceneName);

			Assert.IsTrue(first.IsDisposed);
			Assert.IsTrue(first.Runner.IsClosed);
			Assert.AreEqual(0, first.Runner.Advance(FrameSeconds));
			Assert.IsNull(UnityEngine.Object.FindAnyObjectByType<InteractionPrototypeScope>());

			yield return Load(GameSceneName);

			InteractionPrototypeScope secondScope = UnityEngine.Object.FindAnyObjectByType<InteractionPrototypeScope>();
			GameSession second = ResolveSession(secondScope);
			InteractionController secondController = UnityEngine.Object.FindAnyObjectByType<InteractionController>();

			Assert.AreNotSame(first, second);
			Assert.IsFalse(second.IsDisposed);
			Assert.IsFalse(second.Runner.IsClosed);
			Assert.AreSame(second, secondScope.Container.Resolve(typeof(GameSession), null));
			Assert.AreEqual(second.PlayerActorId, secondController.ActorId);
			Assert.False(second.Characters.Contains(ExtraActorId));
			Assert.IsNull(second.Ledger.FindTransaction("tx.first"));
			Assert.AreEqual(startBalance, second.Ledger.BalanceOf(PlayerAccountOf(second)));
			Assert.IsNull(second.Actions.CurrentOf(second.PlayerActorId));
			Assert.LessOrEqual(second.Clock.Tick, startTick + SettleFrames * 2);
			Assert.IsTrue(first.IsDisposed);
		}

		[UnityTest]
		public IEnumerator MenuText_ComesFromTheTextServiceInEveryLocale()
		{
			yield return Load(MenuSceneName);

			MainMenuScope scope = UnityEngine.Object.FindAnyObjectByType<MainMenuScope>();
			MainMenuBootstrap bootstrap = UnityEngine.Object.FindAnyObjectByType<MainMenuBootstrap>();
			Assert.IsNotNull(scope);
			Assert.IsNotNull(bootstrap);

			TextService text = scope.Container.Resolve(typeof(TextService), null) as TextService;
			VisualElement root = bootstrap.GetComponent<UIDocument>().rootVisualElement;
			string english = ReadAll(text, "en");

			VisualElement logo = root.Q("menu-logo");
			Label playTitle = root.Q<Label>("play-title");
			Assert.IsNotNull(logo.resolvedStyle.backgroundImage.texture);
			Button play = root.Q<Button>("entry-play");
			CollectionAssert.IsSubsetOf(new[] { text.Get(NewGameKey) }, TextsOf(root));
			Assert.IsTrue(play.ClassListContains("button"));

			foreach (string locale in Locales)
			{
				text.SetLanguage(locale);
				yield return null;

				string title = text.Get(MainMenuTitleKey);
				string newGame = text.Get(NewGameKey);
				string quit = text.Get(QuitKey);

				Assert.IsFalse(string.IsNullOrWhiteSpace(title), locale);
				Assert.IsFalse(string.IsNullOrWhiteSpace(newGame), locale);
				Assert.IsFalse(string.IsNullOrWhiteSpace(quit), locale);
				Assert.IsFalse(title.StartsWith("["), locale + " " + title);
				Assert.AreEqual(newGame, playTitle.text, locale);
				AssertTextFits(playTitle, locale);

				if (locale != "en")
				{
					Assert.AreNotEqual(english, ReadAll(text, locale), locale);
				}
			}
		}

		[UnityTest]
		public IEnumerator SharedMenuButtonShowsFocusAndWrapsLongText()
		{
			yield return Load(MenuSceneName);

			MainMenuBootstrap bootstrap = UnityEngine.Object.FindAnyObjectByType<MainMenuBootstrap>();
			Button play = bootstrap.GetComponent<UIDocument>().rootVisualElement.Q<Button>("entry-settings");
			play.Focus();
			yield return null;
			yield return null;

			Assert.AreSame(play, play.focusController.focusedElement);
			Color32 focus = play.resolvedStyle.borderTopColor;
			Assert.AreEqual(new Color32(138, 75, 224, 255), focus);

			play.text = string.Join(" ", System.Linq.Enumerable.Repeat("Änderungen übernehmen und zur Auswahl zurückkehren", 8));
			yield return null;
			yield return null;

			AssertTextFits(play, "long German text");
			play.SetEnabled(false);
			yield return null;

			Assert.AreEqual(FontStyle.Italic, play.resolvedStyle.unityFontStyleAndWeight);
		}

		private static void AssertTextFits(TextElement element, string description)
		{
			Vector2 measured = element.MeasureTextSize(element.text, element.contentRect.width,
				VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined);

			Assert.Greater(element.contentRect.width, 0f, description);
			Assert.LessOrEqual(measured.y, element.contentRect.height + 1f, description);
		}

		[UnityTest]
		public IEnumerator Language_ChosenInTheGameIsUsedByTheMenuAndTheNextGame()
		{
			yield return Load(GameSceneName);

			InteractionPrototypeScope gameScope = UnityEngine.Object.FindAnyObjectByType<InteractionPrototypeScope>();
			TextService gameText = gameScope.Container.Resolve(typeof(TextService), null) as TextService;
			string chosen = gameText.Language == "ja" ? "ko" : "ja";
			gameText.SetLanguage(chosen);

			yield return Load(MenuSceneName);

			MainMenuScope menuScope = UnityEngine.Object.FindAnyObjectByType<MainMenuScope>();
			TextService menuText = menuScope.Container.Resolve(typeof(TextService), null) as TextService;
			VisualElement root = UnityEngine.Object.FindAnyObjectByType<MainMenuBootstrap>().GetComponent<UIDocument>().rootVisualElement;

			Assert.AreEqual(chosen, menuText.Language);
			CollectionAssert.Contains(TextsOf(root), menuText.Get(NewGameKey));

			yield return Load(GameSceneName);

			InteractionPrototypeScope nextScope = UnityEngine.Object.FindAnyObjectByType<InteractionPrototypeScope>();
			TextService nextText = nextScope.Container.Resolve(typeof(TextService), null) as TextService;
			Assert.AreEqual(chosen, nextText.Language);
		}

		[UnityTest]
		public IEnumerator Navigator_RejectsASecondLoadWhileOneIsRunningAndInvalidNames()
		{
			SceneNavigator navigator = new SceneNavigator();

			Assert.Throws<ArgumentException>(() => navigator.LoadAsync(" "));
			Assert.IsFalse(navigator.IsLoading);

			navigator.LoadAsync(MenuSceneName);

			Assert.IsTrue(navigator.IsLoading);
			Assert.Throws<InvalidOperationException>(() => navigator.LoadAsync(GameSceneName));

			float deadline = Time.realtimeSinceStartup + LoadLimitRealSeconds;

			while (navigator.IsLoading && Time.realtimeSinceStartup < deadline)
			{
				yield return null;
			}

			Assert.IsFalse(navigator.IsLoading);
			Assert.AreEqual(MenuSceneName, SceneManager.GetActiveScene().name);
		}

		private static IEnumerator Load(string sceneName)
		{
			SceneNavigator navigator = new SceneNavigator();
			navigator.LoadAsync(sceneName);
			float deadline = Time.realtimeSinceStartup + LoadLimitRealSeconds;

			while (navigator.IsLoading && Time.realtimeSinceStartup < deadline)
			{
				yield return null;
			}

			Assert.IsFalse(navigator.IsLoading, "Scene '" + sceneName + "' did not finish loading.");
			Assert.AreEqual(sceneName, SceneManager.GetActiveScene().name);

			for (int frame = 0; frame < SettleFrames; frame++)
			{
				yield return null;
			}
		}

		private static GameSession ResolveSession(InteractionPrototypeScope scope)
		{
			Assert.IsNotNull(scope);

			return scope.Container.Resolve(typeof(GameSession), null) as GameSession;
		}

		private static string PlayerAccountOf(GameSession session)
		{
			return session.Characters.Get(session.PlayerActorId).AccountId;
		}

		private static string ReadAll(TextService text, string locale)
		{
			string previous = text.Language;
			text.SetLanguage(locale);
			string joined = text.Get(MainMenuTitleKey) + "|" + text.Get(NewGameKey) + "|" + text.Get(QuitKey);
			text.SetLanguage(previous);

			return joined;
		}

		private static List<string> TextsOf(VisualElement root)
		{
			List<string> result = new List<string>();

			foreach (TextElement element in root.Query<TextElement>().ToList())
			{
				result.Add(element.text);
			}

			return result;
		}
	}
}
