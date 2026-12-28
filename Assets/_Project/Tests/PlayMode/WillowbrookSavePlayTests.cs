using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Housing;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Gameplay.Simulation;
using LifeSim.Infrastructure.Persistence;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Housing;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.HUD;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.UI.MainMenu;
using LifeSim.Presentation.UI.Settings;
using NUnit.Framework;
using RD.DependencyInjection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LifeSim.PlayModeTests
{
	public sealed class WillowbrookSavePlayTests
	{
		private const string TownPath = "Assets/_Project/Scenes/Willowbrook.unity";
		private const string PrototypePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string TownName = "Willowbrook";
		private const string MenuName = "MainMenu";
		private const string HomeId = "town_willowbrook.h01.home";
		private const string IdPrefix = "town_willowbrook.h01.";
		private const string AccountId = "account.actor.a";
		private const string HiddenClass = "hidden";
		private const string MessageClass = "main-menu__message";
		private const string BrokenFile = "{ not a save";
		private const float WaitLimitRealSeconds = 30f;
		private const int SettleFrames = 4;
		private const int HouseLeft = 19;
		private const int HouseFront = 10;
		private const long Savings = 2000000;

		private static readonly string[] Locales = { "en", "ru", "uk", "zh_cn", "es", "pt_br", "de", "fr", "ja", "pl", "ko", "tr", "zh_tw" };
		private static readonly HomeEdit GardenArmchair = HomeEdit.PlaceItem("armchair_basic", 1250, 2200, 0);
		private static readonly HomeEdit SideRoom = HomeEdit.Room(HouseLeft - 7, HouseFront + 2, HouseLeft, HouseFront + 10);
		private static readonly HomeEdit SideDoor = HomeEdit.Door(new HomeEdge(HouseLeft, HouseFront + 4, HomeAxis.Z));

		private readonly HashSet<string> _slotsBefore = new HashSet<string>();

		private bool _hadSavesFolder;
		private string _lifeId;
		private WillowbrookScope _scope;
		private GameSession _session;
		private HomeConstruction _construction;
		private UiRouter _router;
		private CharacterView _actor;
		private VisualElement _root;
		private TextService _text;

		private static string SavesPath => Path.Combine(UnityEngine.Application.persistentDataPath, "Saves");

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			_hadSavesFolder = Directory.Exists(SavesPath);
			_slotsBefore.Clear();
			_slotsBefore.UnionWith(Entries());
			yield return LoadScene(TownPath);
			FindTown();
			_lifeId = _scope.Container.Resolve<SessionOrigin>().LifeId;
		}

		[UnityTearDown]
		public IEnumerator TearDown()
		{
			LogAssert.ignoreFailingMessages = false;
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
		public IEnumerator LeavingAndContinuingRestoresTheSameLife()
		{
			AddSavings();
			Accept(_construction.Apply(GardenArmchair));
			Accept(_construction.Apply(HomeEdit.PlaceItem("cup_saucer", 1425, 662, 0, "table_basic")));
			Accept(_construction.Apply(HomeEdit.MoveItem("table_basic", 1600, 2200, 1)));
			_session.Characters.Get(_actor.ActorId).Needs.SetPoints(NeedKind.Fun, 42);
			_session.Pantry.StockOf(IdPrefix + "fridge_basic").Add("sandwich", 1);
			Assert.AreEqual(TakeFoodStatus.Taken, _session.Kitchen.TakeFood(_actor.ActorId, IdPrefix + "fridge_basic", "sandwich"));
			Assert.IsNotNull(_session.Kitchen.ConsumeCarried(_actor.ActorId, HomeId));
			_session.Clock.SetSpeed(GameSpeed.Fastest);
			long startTick = _session.Clock.Tick;
			yield return Until(() => _session.Clock.Tick > startTick + 5, "time");
			yield return OpenPause();
			string saved = Capture();
			int furniture = CountFurniture();

			yield return LeaveToMenu();
			Assert.IsTrue(File.Exists(MainFile(LifeSlots.AutosaveOf(_lifeId))));
			Assert.IsFalse(Directory.Exists(SlotPath(LifeSlots.ManualOf(_lifeId))));

			yield return ContinueFromMenu();

			Assert.AreEqual(_lifeId, _scope.Container.Resolve<SessionOrigin>().LifeId);
			Assert.AreEqual(saved, Capture());
			Assert.IsTrue(_session.Kitchen.HasDirtyDishes(HomeId));
			Assert.AreEqual(HomeId, _session.Objects.Get(IdPrefix + "sink_kitchen").HomeId);
			Assert.AreEqual(furniture, CountFurniture());
			Assert.IsTrue(_construction.Plan.TryGetItem("table_basic", out HomeFurnishing movedTable));
			Assert.AreEqual(1600, movedTable.X);
			Assert.AreEqual(2200, movedTable.Z);
			Assert.AreEqual(1, movedTable.Turns);
			string cup = _construction.Plan.ItemsOn("table_basic").Single().Id;
			Assert.IsTrue(_construction.Furnishings.TryGet(cup, out HomeFurniture loadedCup));
			Assert.AreEqual("table_basic", loadedCup.transform.parent.GetComponent<HomeFurniture>().Item.Id);
			string[] expectedActors = { "actor.a", "actor.willowbrook.daniel", "actor.willowbrook.emma" };
			CollectionAssert.AreEquivalent(expectedActors, _session.Characters.All.Select(character => character.Id));
			CollectionAssert.AreEquivalent(
				expectedActors, UnityEngine.Object.FindObjectsByType<CharacterView>().Select(view => view.ActorId)
			);
			Assert.IsEmpty(UnityEngine.Object.FindObjectsByType<PendingLoad>());
			Assert.IsNull(_scope.Container.Resolve<InteractionHudView>().ToastTextValue);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator LoadedLifeWaitsOnPauseUntilThePlayerStartsTime()
		{
			yield return OpenPause();
			yield return LeaveToMenu();
			yield return ContinueFromMenu();

			long tick = _session.Clock.Tick;
			Assert.IsTrue(_session.Clock.IsPausedBy(LiveHudView.PauseOwnerId));
			Assert.IsFalse(_session.Clock.IsPausedBy(GameSession.LoadPauseOwnerId));
			yield return new WaitForSecondsRealtime(0.5f);
			Assert.AreEqual(tick, _session.Clock.Tick);

			_session.Clock.ReleasePause(LiveHudView.PauseOwnerId);
			Assert.IsFalse(_session.Clock.IsPaused);
			yield return Until(() => _session.Clock.Tick > tick, "time after load");
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator SleepingHeroIsStillInBedAfterTheLoad()
		{
			InteractionPoint bed = Point("bed_basic");
			ActionDefinitionAsset sleep = bed.Actions.Single(action => action.Id == "sleep");
			_session.Characters.Get(_actor.ActorId).Needs.SetPoints(NeedKind.Energy, 20);
			Assert.IsTrue(_scope.Container.Resolve<PlayerActionQueue>().Enqueue(InteractionRequests.Command(_actor.ActorId, bed, sleep)).Accepted);
			yield return Until(() => _session.Actions.CurrentOf(_actor.ActorId)?.Stage == ActionStage.Perform, "sleep");
			yield return OpenPause();
			string saved = Capture();
			yield return LeaveToMenu();
			yield return ContinueFromMenu();

			Assert.AreEqual(saved, Capture());
			_session.Clock.ReleasePause(LiveHudView.PauseOwnerId);
			yield return Until(() => Vector3.Distance(Point("bed_basic").AnchorPosition, _actor.transform.position) < 0.1f, "hero in bed");
			Assert.AreEqual("sleep", _session.Actions.CurrentOf(_actor.ActorId).Definition.Id);

			_session.Queue.CancelCurrent(_actor.ActorId);
			yield return Until(() => _session.Actions.CurrentOf(_actor.ActorId) == null && !_actor.Mover.IsSuspended, "stand up");
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator LoadFromThePauseMenuReturnsToTheSavedMoment()
		{
			AddSavings();
			Accept(_construction.Apply(GardenArmchair));
			yield return OpenPause();
			Assert.IsFalse(Button("load-game").enabledSelf);
			string saved = Capture();
			Click("save-game");
			yield return Settle();
			AssertStatus("save.saved");
			Assert.IsTrue(Button("load-game").enabledSelf);
			yield return ClosePause();

			Accept(_construction.Apply(HomeEdit.SellItem("bed_basic")));
			_session.Characters.Get(_actor.ActorId).Needs.SetPoints(NeedKind.Fun, 5);
			Assert.AreNotEqual(saved, Capture());

			yield return OpenPause();
			Assert.IsTrue(_root.Q("save-status").ClassListContains(HiddenClass));
			GameSession previous = _session;
			Click("load-game");
			yield return Settle();
			Assert.AreEqual(UiRoute.LeaveConfirm, _router.Current);
			Assert.AreEqual(_text.Get("menu.load_confirm"), _root.Q<Label>("leave-title").text);
			Click("leave-confirm");
			yield return Until(() => previous.IsDisposed, "old session");
			yield return WaitForTown();

			Assert.AreEqual(saved, Capture());
			Assert.IsTrue(_construction.Furnishings.TryGet("bed_basic", out HomeFurniture _));
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator HeroInsideABuiltRoomIsRestoredThere()
		{
			AddSavings();
			Accept(_construction.Apply(SideRoom));
			Accept(_construction.Apply(SideDoor));
			HomeNavigation navigation = _scope.Container.Resolve<HomeNavigation>();
			yield return Until(() => !navigation.IsUpdating, "navigation");
			HomeBuilding building = Array.Find(UnityEngine.Object.FindObjectsByType<HomeBuilding>(), home => home.HomeId == "town_willowbrook.h01.home");
			Vector3 target = building.transform.TransformPoint(building.ToLocal((HouseLeft - 3.5f) * HomePlan.CellSize, (HouseFront + 6) * HomePlan.CellSize));
			Assert.IsTrue(_actor.Mover.CanReach(target));
			_session.Characters.Get(_actor.ActorId).State.SetPosition(new WorldPosition(target.x, target.y, target.z));
			Assert.IsTrue(_actor.Mover.Resume(target, Quaternion.identity));
			yield return Settle();
			yield return OpenPause();
			string saved = Capture();
			Vector3 position = _actor.transform.position;
			yield return LeaveToMenu();
			yield return ContinueFromMenu();

			Assert.AreEqual(saved, Capture());
			Assert.Less(Vector3.Distance(position, _actor.transform.position), 0.1f);
			Assert.IsTrue(_actor.Mover.CanReach(Point("fridge_basic").ApproachPosition));
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator BrokenFileFallsBackToTheOlderSaveAndSaysSo()
		{
			yield return OpenPause();
			Click("save-game");
			yield return Settle();
			string older = Capture();
			_session.Characters.Get(_actor.ActorId).Needs.SetPoints(NeedKind.Fun, 11);
			Click("save-game");
			yield return Settle();
			File.WriteAllText(MainFile(LifeSlots.ManualOf(_lifeId)), BrokenFile);

			GameSession previous = _session;
			Click("load-game");
			yield return Settle();
			Click("leave-confirm");
			yield return Until(() => previous.IsDisposed, "old session");
			yield return WaitForTown();

			Assert.AreEqual(older, Capture());
			Assert.AreEqual(_text.Get("save.older_loaded"), _scope.Container.Resolve<InteractionHudView>().ToastTextValue);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator UnreadableSaveShowsAnErrorAndKeepsTheRunningGame()
		{
			yield return OpenPause();
			Click("save-game");
			yield return Settle();
			File.WriteAllText(MainFile(LifeSlots.ManualOf(_lifeId)), BrokenFile);
			string running = Capture();

			Click("load-game");
			yield return Settle();
			Click("leave-confirm");
			yield return Settle();

			Assert.AreEqual(UiRoute.Pause, _router.Current);
			AssertStatus("error.load");
			Assert.IsFalse(_session.IsDisposed);
			Assert.AreEqual(running, Capture());
			Assert.IsEmpty(UnityEngine.Object.FindObjectsByType<PendingLoad>());
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator SaveFromAnotherVersionIsNamedInTheMainMenu()
		{
			yield return OpenPause();
			yield return LeaveToMenu();
			string file = MainFile(LifeSlots.AutosaveOf(_lifeId));
			string contents = File.ReadAllText(file);
			string changed = contents.Replace(SaveVersions.Content, "gamedata-other");
			Assert.AreNotEqual(contents, changed);
			File.WriteAllText(file, changed);
			MainMenuScope menuScope = UnityEngine.Object.FindAnyObjectByType<MainMenuScope>();
			MainMenuBootstrap menu = UnityEngine.Object.FindAnyObjectByType<MainMenuBootstrap>();
			TextService text = menuScope.Container.Resolve<TextService>();
			menu.Construct(text, menuScope.Container.Resolve<GameSettings>(), OnlyThisLife());

			Click("entry-continue");
			yield return Settle();

			Label message = _root.Q<Label>(className: MessageClass);
			Assert.AreEqual(text.Get("error.save_incompatible"), message.text);
			Assert.AreEqual(DisplayStyle.Flex, message.resolvedStyle.display);
			Assert.AreEqual(MenuName, SceneManager.GetActiveScene().name);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator FailedAutosaveKeepsThePlayerInTheGameUntilLossIsAccepted()
		{
			Directory.CreateDirectory(SavesPath);
			File.WriteAllText(SlotPath(LifeSlots.AutosaveOf(_lifeId)), BrokenFile);
			yield return OpenPause();
			Click("main-menu");
			yield return Settle();
			Assert.AreEqual(_text.Get("menu.leave_saved"), _root.Q<Label>("leave-title").text);
			Click("leave-confirm");
			yield return Settle();

			Assert.AreEqual(UiRoute.Pause, _router.Current);
			AssertStatus("error.save");
			Assert.AreEqual(TownName, SceneManager.GetActiveScene().name);
			Assert.IsFalse(_session.IsDisposed);

			Click("main-menu");
			yield return Settle();
			Assert.AreEqual(_text.Get(UiShellView.LossQuestionKey), _root.Q<Label>("leave-title").text);
			Click("leave-confirm");
			yield return Until(() => SceneManager.GetActiveScene().name == MenuName, "menu");
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator SaveMenuFitsInEveryLocale()
		{
			string language = _text.Language;

			try
			{
				yield return OpenPause();
				Click("save-game");

				foreach (string locale in Locales)
				{
					_text.SetLanguage(locale);
					yield return Settle();
					AssertFits(Button("save-game"), locale);
					AssertFits(Button("load-game"), locale);
					AssertFits(_root.Q<Label>("save-status"), locale);
					AssertInside(_root.Q("pause-card"), locale);

					foreach (string button in new[] { "load-game", "main-menu" })
					{
						Click(button);
						yield return Settle();
						AssertFits(_root.Q<Label>("leave-title"), locale + " " + button);
						AssertInside(_root.Q("leave-card"), locale + " " + button);
						Click("leave-cancel");
						yield return Settle();
					}
				}
			}
			finally
			{
				_text.SetLanguage(language);
			}
		}

		[UnityTest]
		public IEnumerator PrototypeSceneOffersNoSaving()
		{
			yield return LoadScene(PrototypePath);
			_root = UnityEngine.Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().rootVisualElement;

			Assert.IsTrue(Button("save-game").ClassListContains(HiddenClass));
			Assert.IsTrue(Button("load-game").ClassListContains(HiddenClass));
		}

		private void FindTown()
		{
			_scope = UnityEngine.Object.FindAnyObjectByType<WillowbrookScope>();
			_session = _scope.Session;
			_construction = _scope.Container.Resolve<HomeConstruction>();
			_router = _scope.Container.Resolve<UiRouter>();
			_text = _scope.Container.Resolve<TextService>();
			_actor = UnityEngine.Object.FindObjectsByType<CharacterView>()
				.Single(view => view.ActorId == _session.ControlledActorId);
			_root = UnityEngine.Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().rootVisualElement;
		}

		private IEnumerator LeaveToMenu()
		{
			Click("main-menu");
			yield return Settle();
			Click("leave-confirm");
			yield return Until(() => SceneManager.GetActiveScene().name == MenuName, "menu");
			yield return Settle();
			_root = UnityEngine.Object.FindAnyObjectByType<MainMenuBootstrap>().GetComponent<UIDocument>().rootVisualElement;
		}

		private IEnumerator ContinueFromMenu()
		{
			Assert.AreEqual(DisplayStyle.Flex, Button("entry-continue").resolvedStyle.display);
			Click("entry-continue");
			yield return Until(() => SceneManager.GetActiveScene().name == TownName, "town");
			yield return WaitForTown();
		}

		private IEnumerator WaitForTown()
		{
			yield return Until(() => UnityEngine.Object.FindAnyObjectByType<CharacterView>() != null, "hero");
			yield return Settle();
			FindTown();
		}

		private IEnumerator OpenPause()
		{
			Assert.IsTrue(_router.Back());
			yield return Settle();
			Assert.AreEqual(UiRoute.Pause, _router.Current);
		}

		private IEnumerator ClosePause()
		{
			Assert.IsTrue(_router.Back());
			yield return Settle();
			Assert.AreEqual(UiRoute.Live, _router.Current);
		}

		private SavedGames OnlyThisLife()
		{
			return new SavedGames(SavedGames.CreateStore(_session.Catalog), _lifeId);
		}

		private string Capture()
		{
			SaveMetadata metadata = new SaveMetadata(_session.Settings.Seed, SaveVersions.Generator, SaveVersions.Content, "test", "test", "test");

			return JsonUtility.ToJson(_session.CaptureSnapshot(metadata), true);
		}

		private void AddSavings()
		{
			Transaction savings = new Transaction("test.savings", Party.ForExternal("test"), Party.ForAccount(AccountId), Money.FromMinorUnits(Savings), "test", 0, "test");
			Assert.IsTrue(_session.Ledger.Post(savings).IsApplied);
		}

		private static InteractionPoint Point(string item)
		{
			return UnityEngine.Object.FindObjectsByType<InteractionPoint>().Single(point => point.TargetId == IdPrefix + item);
		}

		private static int CountFurniture()
		{
			return UnityEngine.Object.FindObjectsByType<HomeFurniture>().Length;
		}

		private static string[] Entries()
		{
			return Directory.Exists(SavesPath) ? Directory.GetFileSystemEntries(SavesPath) : Array.Empty<string>();
		}

		private static string SlotPath(string slotId)
		{
			return Path.Combine(SavesPath, slotId);
		}

		private static string MainFile(string slotId)
		{
			return Path.Combine(SlotPath(slotId), SaveSlotStore.MainFileName);
		}

		private Button Button(string name)
		{
			Button button = _root.Q<Button>(name);
			Assert.IsNotNull(button, name);

			return button;
		}

		private void Click(string name)
		{
			Button button = Button(name);

			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}

		private void AssertStatus(string key)
		{
			Label status = _root.Q<Label>("save-status");
			Assert.AreEqual(_text.Get(key), status.text);
			Assert.IsFalse(status.ClassListContains(HiddenClass));
		}

		private void AssertInside(VisualElement card, string description)
		{
			Assert.GreaterOrEqual(card.worldBound.yMin, _root.worldBound.yMin, description);
			Assert.LessOrEqual(card.worldBound.yMax, _root.worldBound.yMax, description);
		}

		private static void AssertFits(TextElement element, string description)
		{
			Vector2 measured = element.MeasureTextSize(element.text, element.contentRect.width,
				VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined);

			Assert.Greater(element.contentRect.width, 0f, description + " " + element.name);
			Assert.LessOrEqual(measured.y, element.layout.height, description + " " + element.name);
		}

		private static void Accept(HomeQuote quote)
		{
			Assert.AreEqual(HomeEditFailure.None, quote.Failure);
		}

		private static IEnumerator LoadScene(string path)
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
			yield return Settle();
		}

		private static IEnumerator Settle()
		{
			for (int frame = 0; frame < SettleFrames; frame++)
			{
				yield return null;
			}
		}

		private static IEnumerator Until(Func<bool> condition, string label)
		{
			float startedAt = Time.realtimeSinceStartup;

			while (!condition())
			{
				Assert.Less(Time.realtimeSinceStartup - startedAt, WaitLimitRealSeconds, "Timed out: " + label);
				yield return null;
			}
		}
	}
}
