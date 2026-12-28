using System;
using System.Collections;
using System.Linq;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Simulation;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Housing;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Housing;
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

namespace LifeSim.PlayModeTests
{
	public sealed class WillowbrookGoodsPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Willowbrook.unity";
		private const string HomeId = "town_willowbrook.h01.home";
		private const string IdPrefix = "town_willowbrook.h01.";
		private const string AccountId = "account.actor.a";
		private const float WaitLimitRealSeconds = 25f;
		private const float ExtraSimulationSeconds = 0.2f;
		private const long Savings = 2000000;

		private static readonly HomeEdit GardenArmchair = HomeEdit.PlaceItem("armchair_basic", 1250, 2200, 0);
		private static readonly HomeEdit Pool = HomeEdit.PaintGround(18, 40, 33, 49, HomeGround.Pool);

		private WillowbrookScope _scope;
		private GameSession _session;
		private HomeBuilding _building;
		private HomeConstruction _construction;
		private HomeNavigation _navigation;
		private BuildModeController _build;
		private UiRouter _router;
		private PrototypeCameraController _rig;
		private CharacterView _actor;
		private PlayerActionQueue _queue;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			_scope = UnityEngine.Object.FindAnyObjectByType<WillowbrookScope>();
			_session = _scope.Session;
			_building = Array.Find(UnityEngine.Object.FindObjectsByType<HomeBuilding>(), home => home.HomeId == "town_willowbrook.h01.home");
			_construction = _scope.Container.Resolve<HomeConstruction>();
			_navigation = _scope.Container.Resolve<HomeNavigation>();
			_build = _scope.Container.Resolve<BuildModeController>();
			_router = _scope.Container.Resolve<UiRouter>();
			_queue = _scope.Container.Resolve<PlayerActionQueue>();
			_rig = UnityEngine.Object.FindAnyObjectByType<PrototypeCameraController>();
			_actor = UnityEngine.Object.FindAnyObjectByType<CharacterView>();
			_rig.SmoothMotion = false;
			Transaction savings = new Transaction("test.savings", Party.ForExternal("test"), Party.ForAccount(AccountId), Money.FromMinorUnits(Savings), "test", 0, "test");
			Assert.IsTrue(_session.Ledger.Post(savings).IsApplied);
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator BoughtArmchairStandsInTheWorldAndCanBeUsed()
		{
			long before = Balance();
			HomeQuote bought = _construction.Apply(GardenArmchair);
			Accept(bought);
			Assert.AreEqual(before - bought.Cost.MinorUnits, Balance());
			yield return Until(() => !_navigation.IsUpdating, "navigation");

			HomeFurniture armchair = NewItem();
			Assert.IsNotNull(armchair.GetComponent<BoxCollider>());
			Assert.IsNotNull(armchair.GetComponentInChildren<MeshRenderer>());
			Assert.IsTrue(_actor.Mover.CanReach(armchair.Point.ApproachPosition));
			yield return Perform(armchair.Point, "sit");
			yield return Until(() => _actor.IsPosed, "sit down");
			Assert.Less(Vector3.Distance(armchair.Point.AnchorPosition, _actor.transform.position), 0.05f);

			_construction.Survey();
			Assert.AreEqual(HomeEditFailure.InUse, _construction.Undo().Failure);
			_session.Queue.CancelCurrent(_actor.ActorId);
			yield return Until(() => _session.Actions.SlotOwnerOf(armchair.Point.SlotId) == null, "stand up");

			_construction.Survey();
			Accept(_construction.Undo());
			yield return null;
			Assert.AreEqual(before, Balance());
			Assert.IsTrue(armchair == null);
			Assert.IsFalse(_session.Objects.Contains(IdPrefix + "armchair_basic.b1"));
		}

		[UnityTest]
		public IEnumerator BadPlacesAreRefusedAndCostNothing()
		{
			HomePlan before = _construction.Plan;
			long balance = Balance();
			(HomeEdit edit, HomeEditFailure reason)[] refusals =
			{
				(HomeEdit.PlaceItem("dresser", 1300, 540, 0), HomeEditFailure.OpeningInTheWay),
				(HomeEdit.PlaceItem("dresser", 1070, 585, 0), HomeEditFailure.ObjectInTheWay),
				(HomeEdit.PlaceItem("fridge_basic", 1250, 1350, 0), HomeEditFailure.NeedsRoof),
				(HomeEdit.PlaceItem("plant_large", 2650, 1350, 0), HomeEditFailure.OutsideLot)
			};

			foreach ((HomeEdit edit, HomeEditFailure reason) in refusals)
			{
				Assert.AreEqual(reason, _construction.Apply(edit).Failure, edit.Item + " " + edit.FromX + "," + edit.FromZ);
				Assert.IsTrue(_construction.Plan.HasSameContent(before));
				Assert.AreEqual(balance, Balance());
			}

			yield return null;
		}

		[UnityTest]
		public IEnumerator SoldFridgeReturnsMoneyAndTheNextOneKeepsTheFood()
		{
			long before = Balance();
			string[] food = Food(IdPrefix + "fridge_basic");
			Assert.IsNotEmpty(food);

			HomeQuote sold = _construction.Apply(HomeEdit.SellItem("fridge_basic"));
			Accept(sold);
			yield return null;
			Assert.AreEqual(before - sold.Cost.MinorUnits, Balance());
			Assert.IsTrue(sold.Cost.IsNegative);
			Assert.IsFalse(_session.Objects.Contains(IdPrefix + "fridge_basic"));

			Accept(_construction.Apply(HomeEdit.PlaceItem("fridge_basic", 1605, 546, 3)));
			yield return null;
			HomeFurniture fridge = NewItem();
			CollectionAssert.AreEqual(food, Food(fridge.Point.TargetId));
			Assert.IsEmpty(Food(IdPrefix + "fridge_basic"));

			Accept(_construction.Undo());
			Accept(_construction.Undo());
			yield return null;
			CollectionAssert.AreEqual(food, Food(IdPrefix + "fridge_basic"));
			Assert.AreEqual(before, Balance());
		}

		[UnityTest]
		public IEnumerator TelevisionIsWatchedOnlyFromARealSeat()
		{
			InteractionPoint television = Item("tv_basic").Point;
			Assert.AreEqual(1, television.AdditionalReservations.Length);

			Accept(_construction.Apply(HomeEdit.SellItem("sofa_basic")));
			yield return null;
			Assert.IsEmpty(television.AdditionalReservations);
			Assert.IsFalse(_queue.Enqueue(InteractionRequests.Command(_actor.ActorId, television, ActionOf(television, "watch_tv"))).Accepted);

			Accept(_construction.Apply(HomeEdit.PlaceItem("armchair_basic", 1070, 575, 0)));
			yield return null;
			Assert.AreSame(NewItem().Point, television.AdditionalReservations.Single());
			Assert.AreEqual(NewItem().Point.ApproachPosition, television.ApproachPosition);
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator MouseBuysMovesTurnsAndSells()
		{
			GameViewInputScope input = new GameViewInputScope();
			Mouse mouse = InputSystem.AddDevice<Mouse>();
			VisualElement hud = UnityEngine.Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().rootVisualElement;

			try
			{
				HomePlan start = _construction.Plan;
				long before = Balance();
				_build.Toggle();
				CameraPose pose = _rig.Target;
				_rig.MoveTo(new CameraPose(_building.transform.TransformPoint(_building.ToLocal(13f, 22f)), pose.Yaw, pose.Pitch, pose.ViewSize));
				yield return null;
				_build.SelectCategory(HomeGoodCategory.Decor);
				Assert.IsFalse(hud.Q("build-goods-panel").ClassListContains("hidden"));
				Assert.IsFalse(hud.Q("build-good-plant_large").ClassListContains("hidden"));
				Assert.IsTrue(hud.Q("build-good-sofa_basic").ClassListContains("hidden"));
				_build.SelectGood("plant_large");
				yield return Click(mouse, 1250, 2200);

				HomeFurniture plant = NewItem();
				Assert.AreEqual(new Vector2Int(1250, 2200), new Vector2Int(plant.Item.X, plant.Item.Z));
				Assert.Less(Balance(), before);

				_build.Select(BuildTool.Move);
				yield return Click(mouse, 1250, 2200);
				Assert.IsTrue(_build.IsCarrying);
				Assert.IsFalse(plant.gameObject.activeSelf);
				long afterPurchase = Balance();
				_router.Back();
				Assert.IsFalse(_build.IsCarrying);
				Assert.IsTrue(plant.gameObject.activeSelf);
				Assert.AreEqual(UiRoute.Build, _router.Current);

				yield return Click(mouse, 1250, 2200);
				_build.Turn(1);
				yield return Click(mouse, 1350, 2300);
				Assert.IsFalse(_build.IsCarrying);
				Assert.IsTrue(plant.gameObject.activeSelf);
				Assert.AreEqual(new HomeFurnishing(plant.Item.Id, "plant_large", 1350, 2300, 1), plant.Item);
				Assert.AreEqual(afterPurchase, Balance());

				_build.Select(BuildTool.Sell);
				yield return Click(mouse, 1350, 2300);
				Assert.IsTrue(plant == null);
				Assert.IsTrue(_construction.Plan.HasSameContent(start));
				Assert.Greater(Balance(), afterPurchase);
				Assert.Less(Balance(), before);

				_build.Undo();
				_build.Undo();
				_build.Undo();
				Assert.AreEqual(before, Balance());
				Assert.IsTrue(_construction.Plan.HasSameContent(start));
			}
			finally
			{
				InputSystem.RemoveDevice(mouse);
				input.Dispose();
			}
		}

		[UnityTest]
		public IEnumerator TablewareStandsOnFurnitureRidesWithItAndIsSoldWithIt()
		{
			HomeFurniture kettle = Item("kettle");
			HomeFurniture counter = Item("counter_basic.2");
			Bounds kettleBounds = kettle.GetComponentInChildren<MeshRenderer>().bounds;
			Assert.AreSame(counter.transform, kettle.transform.parent);
			Assert.AreEqual(counter.GetComponent<BoxCollider>().bounds.max.y, kettleBounds.min.y, 0.01f);
			Assert.IsTrue(Physics.Raycast(kettleBounds.center + Vector3.up, Vector3.down, out RaycastHit hit, 2f));
			Assert.AreSame(counter.Point, hit.collider.GetComponentInParent<InteractionPoint>());
			Assert.IsTrue(_actor.Mover.CanReach(counter.Point.ApproachPosition));

			HomePlan start = _construction.Plan;
			long before = Balance();
			Accept(_construction.Apply(HomeEdit.PlaceItem("cup_saucer", 1425, 662, 0, "table_basic")));
			yield return null;
			HomeFurniture cup = NewItem();
			HomeFurniture table = Item("table_basic");
			Vector3 offset = cup.transform.position - table.transform.position;
			Assert.Greater(offset.y, 0.5f);

			Accept(_construction.Apply(HomeEdit.MoveItem("table_basic", 1250, 2200, 1)));
			yield return null;
			Assert.AreSame(table.transform, cup.transform.parent);
			Assert.Less(Vector3.Distance(offset, cup.transform.position - table.transform.position), 0.02f);
			Assert.AreEqual(1, cup.Item.Turns);

			HomeQuote sold = _construction.Apply(HomeEdit.SellItem("table_basic"));
			Accept(sold);
			yield return null;
			Assert.IsTrue(sold.Cost.IsNegative);
			Assert.IsTrue(table == null);
			Assert.IsTrue(cup == null);

			Accept(_construction.Undo());
			yield return null;
			Assert.AreSame(Item("table_basic").transform, NewItem().transform.parent);
			Accept(_construction.Undo());
			Accept(_construction.Undo());
			yield return null;
			Assert.IsTrue(_construction.Plan.HasSameContent(start));
			Assert.AreEqual(before, Balance());
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator MousePutsACupOnATableAndMovesTheTableWithIt()
		{
			GameViewInputScope input = new GameViewInputScope();
			Mouse mouse = InputSystem.AddDevice<Mouse>();

			try
			{
				Accept(_construction.Apply(HomeEdit.PlaceItem("table_coffee", 1250, 2200, 0)));
				string table = NewItem().Item.Id;
				float top = _construction.Furnishings.Catalogue.EntryOf("table_coffee").SurfaceHeight;
				_build.Toggle();
				CameraPose pose = _rig.Target;
				_rig.MoveTo(new CameraPose(_building.transform.TransformPoint(_building.ToLocal(13f, 22f)), pose.Yaw, pose.Pitch, pose.ViewSize));
				yield return null;
				_build.SelectCategory(HomeGoodCategory.Kitchen);
				_build.SelectGood("cup_saucer");
				int count = _construction.Plan.SortedItems().Count;
				yield return Click(mouse, 1350, 2300);
				Assert.AreEqual(count, _construction.Plan.SortedItems().Count);
				Assert.AreEqual(HomeEditFailure.NeedsSurface, _build.Quote.Failure);

				yield return Click(mouse, 1260, 2210, top);
				HomeFurnishing cup = _construction.Plan.ItemsOn(table).Single();
				Assert.AreEqual(new Vector2Int(1260, 2210), new Vector2Int(cup.X, cup.Z));

				_build.Select(BuildTool.Move);
				yield return Click(mouse, 1230, 2180, top);
				Assert.IsTrue(_build.IsCarrying);
				Assert.IsFalse(Item(cup.Id).gameObject.activeInHierarchy);
				yield return Click(mouse, 1350, 2300);
				Assert.IsFalse(_build.IsCarrying);
				Assert.IsTrue(Item(cup.Id).gameObject.activeInHierarchy);
				Assert.IsTrue(_construction.Plan.TryGetItem(cup.Id, out HomeFurnishing moved));
				Assert.AreEqual(new Vector2Int(1360, 2310), new Vector2Int(moved.X, moved.Z));
			}
			finally
			{
				InputSystem.RemoveDevice(mouse);
				input.Dispose();
			}
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator SearchSortCopyAndShiftRepeatWork()
		{
			VisualElement hud = UnityEngine.Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().rootVisualElement;
			GameViewInputScope input = new GameViewInputScope();
			Mouse mouse = InputSystem.AddDevice<Mouse>();
			Keyboard keyboard = InputSystem.AddDevice<Keyboard>();

			try
			{
				_build.Toggle();
				CameraPose pose = _rig.Target;
				_rig.MoveTo(new CameraPose(_building.transform.TransformPoint(_building.ToLocal(13f, 22f)), pose.Yaw, pose.Pitch, pose.ViewSize));
				yield return null;
				_build.SelectCategory(HomeGoodCategory.Seating);
				TextField search = hud.Q<TextField>("build-search");
				search.value = hud.Q("build-good-plant_large").Q<Label>(className: "build-good__name").text;
				Assert.IsFalse(hud.Q("build-good-plant_large").ClassListContains("hidden"));
				Assert.IsTrue(hud.Q("build-good-sofa_basic").ClassListContains("hidden"));
				search.value = "qqqq";
				Assert.IsFalse(hud.Q("build-nothing").ClassListContains("hidden"));

				search.Focus();
				yield return null;
				Vector3 pivot = _rig.Target.Pivot;
				InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.B));
				yield return null;
				yield return null;
				InputSystem.QueueStateEvent(keyboard, new KeyboardState());
				yield return null;
				Assert.IsTrue(_build.IsOpen);
				Assert.AreEqual(pivot, _rig.Target.Pivot);

				_router.Back();
				Assert.AreEqual(string.Empty, search.value);
				Assert.AreEqual(UiRoute.Build, _router.Current);

				_build.SelectGood("plant_large");
				InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
				yield return Click(mouse, 1250, 2200);
				Assert.AreEqual("plant_large", _build.Good);
				InputSystem.QueueStateEvent(keyboard, new KeyboardState());
				long before = Balance();
				yield return Click(mouse, 1350, 2300);
				Assert.IsNull(_build.Good);
				Assert.Less(Balance(), before);

				_build.Select(BuildTool.Copy);
				yield return Click(mouse, 1350, 2300);
				Assert.AreEqual(BuildTool.Goods, _build.Tool);
				Assert.AreEqual("plant_large", _build.Good);
			}
			finally
			{
				InputSystem.RemoveDevice(keyboard);
				InputSystem.RemoveDevice(mouse);
				input.Dispose();
			}
		}

		[UnityTest]
		public IEnumerator SavedFurnitureReturnsAfterLoading()
		{
			Accept(_construction.Apply(GardenArmchair));
			Accept(_construction.Apply(HomeEdit.SellItem("table_basic")));
			yield return null;
			HomePlan saved = _construction.Plan;
			string json = JsonUtility.ToJson(_session.CaptureSnapshot(new SaveMetadata(_session.Settings.Seed, "test", "test", "test", "manual-1", "Home")));

			Assert.IsTrue(GameSession.TryCreateFromSnapshot(_session.Catalog, JsonUtility.FromJson<GameSessionSnapshot>(json), out GameSession loaded));

			using (loaded)
			{
				Assert.IsTrue(loaded.Homes.PlanOf(HomeId).HasSameContent(saved));
			}
		}

		[UnityTest, Timeout(90000)]
		public IEnumerator PlayerEntersTheWaterSwimsAndClimbsOut()
		{
			Accept(_construction.Apply(Pool));
			yield return Until(() => !_navigation.IsUpdating, "navigation");
			InteractionPoint water = Water();
			_session.Clock.SetSpeed(GameSpeed.Fastest);
			yield return Perform(water, "swim");
			yield return Until(() => _actor.IsInWater, "water");

			Assert.Less(_actor.transform.position.y, -0.5f);
			Vector3 entered = _actor.transform.position;
			yield return Until(() => HorizontalDistance(entered, _actor.transform.position) > 1.5f, "swimming");
			AssertInsidePool(_actor.transform.position);
			float head = _actor.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head).position.y;
			float surface = _building.transform.position.y + YardStructure.WaterLevel;
			Assert.That(head, Is.InRange(surface - 0.15f, surface + 0.5f), "head at the surface");

			_construction.Survey();
			Assert.AreEqual(HomeEditFailure.InUse, _construction.Undo().Failure);

			_session.Clock.RequestPause("test");
			yield return null;
			Vector3 paused = _actor.transform.position;
			yield return new WaitForSeconds(0.2f);
			Assert.AreEqual(paused, _actor.transform.position);
			_session.Clock.ReleasePause("test");

			_session.Queue.CancelCurrent(_actor.ActorId);
			yield return Until(() => _session.Actions.CurrentOf(_actor.ActorId) == null && !_actor.Mover.IsSuspended, "climb out");

			Assert.Less(HorizontalDistance(water.ApproachPosition, _actor.transform.position), 0.3f);
			Assert.Greater(_actor.transform.position.y, -0.2f);
			Assert.IsNull(_session.Actions.SlotOwnerOf(water.SlotId));
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator SwimmingToTheEndRaisesFun()
		{
			Accept(_construction.Apply(Pool));
			yield return Until(() => !_navigation.IsUpdating, "navigation");
			NeedsState needs = _session.Characters.Get(_actor.ActorId).Needs;
			needs.SetPoints(NeedKind.Fun, 20);
			decimal before = needs.PointsOf(NeedKind.Fun);
			_session.Clock.SetSpeed(GameSpeed.Fastest);
			SimulationRunner runner = _scope.Container.Resolve<SimulationRunner>();
			yield return Perform(Water(), "swim");
			yield return Until(() =>
			{
				runner.Advance(ExtraSimulationSeconds);

				return _session.Actions.CurrentOf(_actor.ActorId) == null && !_actor.Mover.IsSuspended;
			}, "finish");

			Assert.Greater(needs.PointsOf(NeedKind.Fun), before);
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator ExhaustedPlayerIsToldWhyThePoolIsClosed()
		{
			Accept(_construction.Apply(Pool));
			yield return Until(() => !_navigation.IsUpdating, "navigation");
			NeedsState needs = _session.Characters.Get(_actor.ActorId).Needs;
			InteractionPoint water = Water();
			ActionDefinitionAsset swim = ActionOf(water, "swim");

			needs.SetPoints(NeedKind.Energy, 0);
			ActionAvailability tired = InteractionRequests.Availability(_session, _actor.ActorId, _actor.Mover, water, swim);
			Assert.AreEqual((ActionAvailability.TiredReasonKey, ActionAvailability.TiredHintKey), (tired.ReasonKey, tired.HintKey));
			Assert.AreEqual(ActionFailure.TooTired, _queue.Enqueue(InteractionRequests.Command(_actor.ActorId, water, swim)).Failure);

			needs.SetPoints(NeedKind.Energy, 80);
			needs.SetPoints(NeedKind.Hunger, 0);
			ActionAvailability hungry = InteractionRequests.Availability(_session, _actor.ActorId, _actor.Mover, water, swim);
			Assert.AreEqual((ActionAvailability.HungryReasonKey, ActionAvailability.HungryHintKey), (hungry.ReasonKey, hungry.HintKey));

			needs.SetPoints(NeedKind.Hunger, 80);
			Assert.IsTrue(InteractionRequests.Availability(_session, _actor.ActorId, _actor.Mover, water, swim).IsAvailable);
		}

		private IEnumerator Perform(InteractionPoint point, string action)
		{
			Assert.IsTrue(_queue.Enqueue(InteractionRequests.Command(_actor.ActorId, point, ActionOf(point, action))).Accepted, action);
			yield return Until(() => _session.Actions.CurrentOf(_actor.ActorId)?.Stage == ActionStage.Perform, action);
		}

		private IEnumerator Click(Mouse mouse, int x, int z, float height = 0f)
		{
			foreach (bool pressed in new[] { false, true, false })
			{
				Vector3 world = _building.transform.TransformPoint(_building.ToLocal(x / 100f, z / 100f) + Vector3.up * height);
				MouseState state = new MouseState { position = _rig.ViewCamera.WorldToScreenPoint(world) };
				InputSystem.QueueStateEvent(mouse, state.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, pressed));
				yield return null;
				yield return null;
			}
		}

		private InteractionPoint Water()
		{
			return UnityEngine.Object.FindAnyObjectByType<PoolLane>().Point;
		}

		private void AssertInsidePool(Vector3 world)
		{
			Vector2 point = _building.ToPlan(world);
			Assert.IsTrue(HomePool.Of(_construction.Plan).Single().Contains(Mathf.FloorToInt(point.x / HomePlan.CellSize), Mathf.FloorToInt(point.y / HomePlan.CellSize)));
		}

		private HomeFurniture NewItem()
		{
			HomeFurnishing item = _construction.Plan.SortedItems().Single(candidate => !_building.CreateInitialPlan().TryGetItem(candidate.Id, out HomeFurnishing _));

			return Item(item.Id);
		}

		private HomeFurniture Item(string id)
		{
			Assert.IsTrue(_construction.Furnishings.TryGet(id, out HomeFurniture furniture), id);

			return furniture;
		}

		private string[] Food(string storageId)
		{
			return _session.Pantry.StockOf(storageId).Items.Select(item => item.Key + "=" + item.Value).ToArray();
		}

		private long Balance()
		{
			return _session.Ledger.BalanceOf(AccountId).MinorUnits;
		}

		private static float HorizontalDistance(Vector3 from, Vector3 to)
		{
			return Vector2.Distance(new Vector2(from.x, from.z), new Vector2(to.x, to.z));
		}

		private static ActionDefinitionAsset ActionOf(InteractionPoint point, string action)
		{
			return point.Actions.Single(candidate => candidate.Id == action);
		}

		private static void Accept(HomeQuote quote)
		{
			Assert.AreEqual(HomeEditFailure.None, quote.Failure);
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
