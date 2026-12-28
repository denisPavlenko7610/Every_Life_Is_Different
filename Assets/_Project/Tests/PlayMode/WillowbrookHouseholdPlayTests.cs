using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LifeSim.Application.Session;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Economy;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.HUD;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.UI.MainMenu;
using NUnit.Framework;
using RD.DependencyInjection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LifeSim.PlayModeTests
{
	public sealed class WillowbrookHouseholdPlayTests
	{
		private const string MenuPath = "Assets/_Project/Scenes/MainMenu.unity";
		private const string MenuName = "MainMenu";
		private const string TownName = "Willowbrook";
		private const string SecondActorId = "actor.household.b";
		private const string SecondAccountId = "account.actor.household.b";
		private const string HiddenClass = "hidden";
		private const long Savings = 123400;
		private const float LoadLimitSeconds = 30f;
		private const float WalkDistance = 3f;

		private readonly HashSet<string> _slotsBefore = new HashSet<string>(StringComparer.Ordinal);

		private bool _hadSavesFolder;
		private WillowbrookScope _scope;
		private GameSession _session;
		private VisualElement _root;

		private static string SavesPath => Path.Combine(UnityEngine.Application.persistentDataPath, "Saves");

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			_hadSavesFolder = Directory.Exists(SavesPath);
			_slotsBefore.Clear();
			_slotsBefore.UnionWith(Entries());
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(MenuPath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return Settle();
			FindMenu();
		}

		[UnityTearDown]
		public IEnumerator TearDown()
		{
			PendingLoad.Discard();

			foreach (string entry in Entries().Where(entry => !_slotsBefore.Contains(entry)))
			{
				if (File.Exists(entry))
				{
					File.Delete(entry);
				}
				else
				{
					Directory.Delete(entry, true);
				}
			}

			if (!_hadSavesFolder && Directory.Exists(SavesPath))
			{
				Directory.Delete(SavesPath);
			}

			yield return null;
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator NewLifeOpensTheHeroHomeWithoutTheStateOfTheLastOne()
		{
			yield return StartFromMenu("entry-play");

			GameSession first = _session;
			string firstLife = _scope.Container.Resolve<SessionOrigin>().LifeId;
			long startingBalance = BalanceOf(first);
			Transaction savings = new Transaction("test.savings", Party.ForExternal("test"),
				Party.ForAccount(first.Characters.Get(first.PlayerActorId).AccountId), Money.FromMinorUnits(Savings), "test", 0, "test");
			Assert.IsTrue(first.Ledger.Post(savings).IsApplied);
			RegisterSecondAdult();
			yield return Settle();

			yield return LeaveToMenu();
			Assert.IsTrue(first.IsDisposed);
			yield return StartFromMenu("entry-play");

			Assert.AreNotSame(first, _session);
			Assert.AreNotEqual(firstLife, _scope.Container.Resolve<SessionOrigin>().LifeId);
			Assert.AreEqual(startingBalance, BalanceOf(_session));
			Assert.AreEqual(1, _session.Characters.All.Count);
			Assert.AreEqual(1, Views().Length);
			Assert.IsTrue(_root.Q(HouseholdSwitcherView.ContainerName).ClassListContains(HiddenClass));
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator SwitchingAdultsMovesControlAndSurvivesContinue()
		{
			yield return StartFromMenu("entry-play");
			RegisterSecondAdult();
			yield return Settle();

			CharacterView hero = ViewOf(_session.PlayerActorId);
			CharacterView second = ViewOf(SecondActorId);
			Assert.IsFalse(_root.Q(HouseholdSwitcherView.ContainerName).ClassListContains(HiddenClass));
			TownInteractionController interaction = _scope.Container.Resolve<TownInteractionController>();
			interaction.RequestMove(hero.transform.position + Vector3.forward * WalkDistance);
			Assert.IsTrue(hero.IsStrolling);

			Click("household-" + SecondActorId);
			yield return Settle();

			Assert.AreEqual(SecondActorId, _session.ControlledActorId);
			Assert.IsFalse(hero.IsStrolling);
			Assert.AreSame(second.transform, _scope.Container.Resolve<InteractionHudView>().ControlledActorView);
			interaction.RequestMove(second.transform.position + Vector3.forward * WalkDistance);
			Assert.IsTrue(second.IsStrolling);
			Assert.IsFalse(hero.IsStrolling);

			yield return LeaveToMenu();
			yield return StartFromMenu("entry-continue");

			Assert.AreEqual(SecondActorId, _session.ControlledActorId);
			Assert.AreEqual(2, Views().Length);
			Assert.AreSame(ViewOf(SecondActorId).transform, _scope.Container.Resolve<InteractionHudView>().ControlledActorView);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator HoveringAnotherAdultShowsNameAndCurrentAction()
		{
			using GameViewInputScope inputScope = new GameViewInputScope();
			Mouse mouse = InputSystem.AddDevice<Mouse>();

			try
			{
				yield return StartFromMenu("entry-play");
				RegisterSecondAdult();
				yield return Until(() => Views().Length == 2, "the second adult view");
				CharacterView second = ViewOf(SecondActorId);
				InteractionHudView hud = _scope.Container.Resolve<InteractionHudView>();
				Camera camera = _scope.Container.Resolve<PrototypeCameraController>().ViewCamera;

				yield return PointAt(mouse, camera, second);
				yield return Until(() => hud.HoverTextValue != null, "the hover caption");

				StringAssert.Contains("2", hud.HoverTextValue);
				StringAssert.DoesNotContain("\n", hud.HoverTextValue);

				Click("speed-pause");
				Assert.IsTrue(StartAnyAction(SecondActorId), "no action could be started for the second adult");
				yield return null;

				StringAssert.Contains("\n", hud.HoverTextValue);

				yield return PointAt(mouse, camera, ViewOf(_session.ControlledActorId));
				yield return null;

				Assert.IsNull(hud.HoverTextValue);
			}
			finally
			{
				InputSystem.RemoveDevice(mouse);
			}
		}

		private bool StartAnyAction(string actorId)
		{
			return UnityEngine.Object.FindObjectsByType<InteractionPoint>()
				.SelectMany(point => point.Actions.Select(action => InteractionRequests.Command(actorId, point, action)))
				.Any(command => _session.Queue.ReplaceCurrent(command).Started);
		}

		private static IEnumerator PointAt(Mouse mouse, Camera camera, CharacterView view)
		{
			yield return Settle();
			Vector3 screen = camera.WorldToScreenPoint(view.GetComponent<CapsuleCollider>().bounds.center);
			mouse.MakeCurrent();
			InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(screen.x, screen.y) });
			yield return null;
			yield return null;
		}

		private void RegisterSecondAdult()
		{
			_session.Ledger.OpenAccount(SecondAccountId, SecondActorId, Money.Zero, _session.Clock.Tick);
			_session.Characters.Register(SecondActorId, CharacterControl.Player, SecondAccountId);
		}

		private IEnumerator StartFromMenu(string button)
		{
			Click(button);
			yield return Until(() => SceneManager.GetActiveScene().name == TownName, "town");
			yield return Until(() => Views().Length > 0, "hero");
			yield return Settle();
			_scope = UnityEngine.Object.FindAnyObjectByType<WillowbrookScope>();
			_session = _scope.Session;
			_root = UnityEngine.Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().rootVisualElement;
		}

		private IEnumerator LeaveToMenu()
		{
			Assert.IsTrue(_scope.Container.Resolve<UiRouter>().Back());
			yield return Settle();
			Click("main-menu");
			yield return Settle();
			Click("leave-confirm");
			yield return Until(() => SceneManager.GetActiveScene().name == MenuName, "menu");
			yield return Settle();
			FindMenu();
		}

		private void FindMenu()
		{
			_root = UnityEngine.Object.FindAnyObjectByType<MainMenuBootstrap>().GetComponent<UIDocument>().rootVisualElement;
		}

		private void Click(string name)
		{
			Button button = _root.Q<Button>(name);
			Assert.IsNotNull(button, name);

			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}

		private static long BalanceOf(GameSession session)
		{
			return session.Ledger.BalanceOf(session.Characters.Get(session.PlayerActorId).AccountId).MinorUnits;
		}

		private static CharacterView[] Views()
		{
			return UnityEngine.Object.FindObjectsByType<CharacterView>();
		}

		private static CharacterView ViewOf(string actorId)
		{
			return Views().Single(view => view.ActorId == actorId);
		}

		private static string[] Entries()
		{
			return Directory.Exists(SavesPath) ? Directory.GetFileSystemEntries(SavesPath) : Array.Empty<string>();
		}

		private static IEnumerator Until(Func<bool> condition, string what)
		{
			float deadline = Time.realtimeSinceStartup + LoadLimitSeconds;

			while (!condition() && Time.realtimeSinceStartup < deadline)
			{
				yield return null;
			}

			Assert.IsTrue(condition(), "Timed out waiting for " + what);
		}

		private static IEnumerator Settle()
		{
			yield return null;
			yield return null;
			yield return null;
		}
	}
}
