using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Application.Session;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Housing;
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
	public sealed class WillowbrookBuildPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Willowbrook.unity";
		private const string HomeId = "town_willowbrook.h01.home";
		private const string AccountId = "account.actor.a";
		private const float WaitLimitRealSeconds = 20f;
		private const int Left = 19;
		private const int Front = 10;

		private static readonly HomeEdit SideRoom = HomeEdit.Room(Left - 7, Front + 2, Left, Front + 10);
		private static readonly HomeEdit SideDoor = HomeEdit.Door(new HomeEdge(Left, Front + 4, HomeAxis.Z));

		private static readonly HomeEdit Pool = HomeEdit.PaintGround(18, 40, 33, 49, HomeGround.Pool);
		private static readonly HomeEdit PoolWing = HomeEdit.PaintGround(18, 50, 23, 55, HomeGround.Pool);
		private static readonly HomeEdit GardenFence = HomeEdit.FenceLine(1, 36, 51, 36, HomeFence.Board);

		private static readonly HomeWallFace BackWallInside = new HomeWallFace(new HomeEdge(Left + 6, Front + 12, HomeAxis.X), HomeWallSide.Low);

		private WillowbrookScope _scope;
		private GameSession _session;
		private HomeBuilding _building;
		private HomeConstruction _construction;
		private HomeNavigation _navigation;
		private BuildModeController _build;
		private UiRouter _router;
		private PrototypeCameraController _rig;
		private CharacterView _actor;

		private Vector3 InSideRoom => _building.transform.TransformPoint(_building.ToLocal((Left - 4) * HomePlan.CellSize, (Front + 7) * HomePlan.CellSize));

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
			_rig = UnityEngine.Object.FindAnyObjectByType<PrototypeCameraController>();
			_actor = UnityEngine.Object.FindAnyObjectByType<CharacterView>();
			_rig.SmoothMotion = false;
		}

		private void GiveSavings()
		{
			Transaction savings = new Transaction("test.savings", Party.ForExternal("test"), Party.ForAccount(AccountId), Money.FromMinorUnits(2000000), "test", 0, "test");
			Assert.IsTrue(_session.Ledger.Post(savings).IsApplied);
		}

		[UnityTest]
		public IEnumerator StartingHomeFollowsTheRulesOfTheBuilder()
		{
			HomePlan plan = _construction.Plan;
			HomeSurroundings surroundings = _scope.Container.Resolve<HomeSite>().Read(new string[0]);

			Assert.IsTrue(plan.HasSameContent(_building.CreateInitialPlan()));
			Assert.IsTrue(HomeSiteRules.CanReachEverything(plan, surroundings));
			Assert.AreEqual(HomeEditFailure.None, HomeSiteRules.Check(new HomePlan(plan.Width, plan.Depth), plan, surroundings, _construction.Furnishings.Goods));
			Assert.IsTrue(_building.HasPorch);
			Assert.AreEqual(3, _building.Structure.GetComponentsInChildren<ProximityDoor>().Length);

			yield return null;
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator PlayerWalksThroughTheNewDoorIntoTheNewRoom()
		{
			long before = Balance();
			Accept(_construction.Apply(SideRoom));
			Accept(_construction.Apply(SideDoor));
			yield return Until(() => !_navigation.IsUpdating, "navigation");

			Assert.Less(Balance(), before);
			Assert.AreEqual(4, _building.Structure.GetComponentsInChildren<ProximityDoor>().Length);
			AssertFurnitureIsReachable();

			_scope.Container.Resolve<TownInteractionController>().RequestMove(InSideRoom);
			Assert.IsTrue(_actor.IsStrolling);
			yield return Until(() => !_actor.IsStrolling, "walk");

			Vector3 offset = _actor.transform.position - InSideRoom;
			offset.y = 0f;
			Assert.Less(offset.magnitude, 0.3f);
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator UndoRemovesTheRoomFromTheWorldAndRedoReturnsIt()
		{
			HomePlan start = _construction.Plan;
			long before = Balance();
			int walls = _building.Cutaway.Walls.Length;
			Accept(_construction.Apply(SideRoom));
			Accept(_construction.Apply(SideDoor));
			yield return Until(() => !_navigation.IsUpdating, "navigation");
			Assert.Greater(_building.Cutaway.Walls.Length, walls);
			Assert.IsTrue(_actor.Mover.CanReach(InSideRoom));

			Accept(_construction.Apply(HomeEdit.RemoveOpening(new HomeEdge(Left, Front + 4, HomeAxis.Z))));
			yield return Until(() => !_navigation.IsUpdating, "closed door");
			Assert.IsFalse(_actor.Mover.CanReach(InSideRoom));

			Accept(_construction.Undo());
			yield return Until(() => !_navigation.IsUpdating, "returned door");
			Assert.IsTrue(_actor.Mover.CanReach(InSideRoom));

			Accept(_construction.Undo());
			Accept(_construction.Undo());
			yield return Until(() => !_navigation.IsUpdating, "undone room");
			Assert.IsTrue(_construction.Plan.HasSameContent(start));
			Assert.AreEqual(before, Balance());
			Assert.AreEqual(walls, _building.Cutaway.Walls.Length);
			AssertFurnitureIsReachable();
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator DugPoolIsDeepFullOfWaterAndNotWalkable()
		{
			GiveSavings();
			HomePlan start = _construction.Plan;
			long before = Balance();
			Vector3 inPool = AtNode(26, 45);
			Vector3 inWing = AtNode(21, 53);
			Vector3 besideWing = AtNode(30, 53);
			Assert.IsTrue(_actor.Mover.CanReach(inPool));

			Accept(_construction.Apply(Pool));
			Accept(_construction.Apply(PoolWing));
			yield return Until(() => !_navigation.IsUpdating, "pool");

			foreach (Vector3 point in new[] { inPool, inWing })
			{
				Assert.IsFalse(_actor.Mover.CanReach(point));
				float[] surfaces = SurfacesAt(point);
				Assert.AreEqual(2, surfaces.Length, string.Join(", ", surfaces));
				Assert.AreEqual(YardStructure.WaterLevel, surfaces[0], 0.01f);
				Assert.AreEqual(-YardStructure.PoolDepth, surfaces[1], 0.01f);
			}

			Assert.IsTrue(_actor.Mover.CanReach(besideWing));
			AssertFurnitureIsReachable();

			Accept(_construction.Undo());
			Accept(_construction.Undo());
			yield return Until(() => !_navigation.IsUpdating, "filled pool");
			Assert.IsTrue(_actor.Mover.CanReach(inPool));
			Assert.IsTrue(_construction.Plan.HasSameContent(start));
			Assert.AreEqual(before, Balance());
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator FenceClosesTheGardenAndTheGateLetsThePlayerIn()
		{
			Vector3 garden = AtNode(26, 60);
			Assert.IsTrue(_actor.Mover.CanReach(garden));

			Accept(_construction.Apply(GardenFence));
			yield return Until(() => !_navigation.IsUpdating, "fence");
			Assert.IsFalse(_actor.Mover.CanReach(garden));

			Accept(_construction.Apply(HomeEdit.Gate(new HomeEdge(15, 36, HomeAxis.X))));
			yield return Until(() => !_navigation.IsUpdating, "gate");
			Assert.IsTrue(_actor.Mover.CanReach(garden));

			ProximityDoor gate = _building.Structure.GetComponentsInChildren<ProximityDoor>()
				.OrderBy(door => Vector3.Distance(door.transform.position, AtNode(16, 36))).First();
			bool wasOpened = false;
			_scope.Container.Resolve<TownInteractionController>().RequestMove(garden);
			yield return Until(() =>
			{
				wasOpened |= gate.IsOpen;

				return !_actor.IsStrolling;
			}, "walk to the garden");

			Assert.IsTrue(wasOpened);
			Assert.Less(Vector3.Distance(Vector3.Scale(_actor.transform.position, new Vector3(1f, 0f, 1f)), Vector3.Scale(garden, new Vector3(1f, 0f, 1f))), 0.3f);
		}

		[UnityTest]
		public IEnumerator GroundHasNoGapAroundTheYard()
		{
			for (float offset = -1.5f; offset <= HomePlan.CellSize * _construction.Plan.Depth + 1.5f; offset += 0.5f)
			{
				foreach (float side in new[] { -1.2f, -0.6f, 0.4f, 25.6f, 26.4f, 27.2f })
				{
					Vector3 point = _building.transform.TransformPoint(_building.ToLocal(side, offset));
					Assert.IsNotEmpty(SurfacesAt(point), point.ToString());
				}
			}

			for (float side = 0f; side <= HomePlan.CellSize * _construction.Plan.Width; side += 0.5f)
			{
				foreach (float offset in new[] { -0.6f, 0.4f, 35.6f, 36.4f })
				{
					Vector3 point = _building.transform.TransformPoint(_building.ToLocal(side, offset));
					Assert.IsNotEmpty(SurfacesAt(point), point.ToString());
				}
			}

			yield return null;
		}

		[UnityTest]
		public IEnumerator RoofFollowsTheRoomsAndTheFrontGateIsReal()
		{
			Bounds before = RoofBounds();
			Accept(_construction.Apply(SideRoom));
			yield return null;
			Bounds after = RoofBounds();
			Assert.AreEqual(before.size.x + 7 * HomePlan.CellSize, after.size.x, 0.05f);
			Assert.AreEqual(before.max.y, after.max.y, 0.05f);

			Accept(_construction.Undo());
			yield return null;
			Assert.AreEqual(before, RoofBounds());
			Assert.AreEqual(HomeEditFailure.PathBlocked, _construction.Check(HomeEdit.RemoveOpening(new HomeEdge(Left + 6, 1, HomeAxis.X))).Failure);
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator LoadedHomeLooksTheSame()
		{
			Accept(_construction.Apply(SideRoom));
			Accept(_construction.Apply(SideDoor));
			GiveSavings();
			Accept(_construction.Apply(Pool));
			Accept(_construction.Apply(PoolWing));
			Accept(_construction.Apply(GardenFence));
			Accept(_construction.Apply(HomeEdit.FinishWall(BackWallInside, HomeWallFinish.FloralPaper)));
			Accept(_construction.Apply(HomeEdit.FinishRoom(BackWallInside.Opposite, HomeWallFinish.Brick)));
			yield return null;
			string saved = Describe();
			string json = JsonUtility.ToJson(_session.CaptureSnapshot(new SaveMetadata(_session.Settings.Seed, "test", "test", "test", "manual-1", "Home")));

			Accept(_construction.Undo());
			yield return null;
			Assert.AreNotEqual(saved, Describe());

			Assert.IsTrue(GameSession.TryCreateFromSnapshot(_session.Catalog, JsonUtility.FromJson<GameSessionSnapshot>(json), out GameSession loaded));

			using (loaded)
			{
				Assert.IsTrue(_building.Show(loaded.Homes.PlanOf(HomeId)));
				yield return null;
				Assert.AreEqual(saved, Describe());
			}
		}

		[UnityTest]
		public IEnumerator RefusalKeepsTheHomeAndTheMoney()
		{
			HomePlan before = _construction.Plan;
			long balance = Balance();
			(HomeEdit edit, HomeEditFailure reason)[] refusals =
			{
				(HomeEdit.Wall(Left + 1, Front + 9, Left + 4, Front + 9), HomeEditFailure.ObjectInTheWay),
				(HomeEdit.RemoveOpening(new HomeEdge(Left + 6, Front, HomeAxis.X)), HomeEditFailure.PathBlocked),
				(HomeEdit.RemoveOpening(new HomeEdge(Left + 11, Front + 7, HomeAxis.X)), HomeEditFailure.PathBlocked),
				(HomeEdit.Room(Left - 15, Front + 14, Left - 1, Front + 40), HomeEditFailure.ObjectInTheWay),
				(HomeEdit.Wall(50, 5, 60, 5), HomeEditFailure.OutsideLot)
			};

			foreach ((HomeEdit edit, HomeEditFailure reason) in refusals)
			{
				Assert.AreEqual(reason, _construction.Apply(edit).Failure, edit.Kind + " " + edit.FromX + "," + edit.FromZ);
				Assert.IsTrue(_construction.Plan.HasSameContent(before));
				Assert.AreEqual(balance, Balance());
			}

			yield return null;
		}

		[UnityTest]
		public IEnumerator BuildModePausesTimeShowsItsPanelAndRestoresTheView()
		{
			VisualElement hud = UnityEngine.Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().rootVisualElement;
			HomeViewController view = _scope.Container.Resolve<HomeViewController>();
			CameraPose pose = _rig.Target;
			Assert.IsTrue(hud.Q("build-mode").ClassListContains("hidden"));

			_build.Toggle();
			Assert.AreEqual(UiRoute.Build, _router.Current);
			Assert.IsTrue(_session.Clock.IsPaused);
			Assert.IsFalse(hud.Q("build-mode").ClassListContains("hidden"));

			yield return null;
			Assert.AreEqual(hud.Q("build-finish").worldBound.y, hud.Q("build-done").worldBound.y, 1f);

			_build.Select(BuildTool.Room);
			_build.Suggest(SideRoom);
			Assert.IsTrue(_build.Quote.IsAccepted, _build.Quote.Failure.ToString());
			Assert.IsFalse(hud.Q("build-cost").ClassListContains("hidden"));
			Assert.IsTrue(_construction.Plan.HasSameContent(_building.CreateInitialPlan()));
			Assert.IsTrue(_build.Confirm());
			Assert.IsTrue(hud.Q<Button>("build-undo").enabledSelf);
			_build.Undo();
			Assert.IsTrue(_construction.Plan.HasSameContent(_building.CreateInitialPlan()));

			view.CycleView();
			_rig.PanBy(Vector2.right, 1f);
			_router.Back();
			yield return null;

			Assert.AreEqual(UiRoute.Live, _router.Current);
			Assert.IsFalse(_session.Clock.IsPaused);
			Assert.AreEqual(WallView.Cut, view.View);
			Assert.Less(Vector3.Distance(pose.Pivot, _rig.Target.Pivot), 0.01f);
			Assert.IsTrue(hud.Q("build-mode").ClassListContains("hidden"));
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator DraggingTheMouseBuildsTheRoomUnderIt()
		{
			GameViewInputScope input = new GameViewInputScope();
			Mouse mouse = InputSystem.AddDevice<Mouse>();

			try
			{
				_build.Toggle();
				_build.Select(BuildTool.Room);
				yield return null;
				yield return Point(mouse, SideRoom.FromX, SideRoom.FromZ, false);
				yield return Point(mouse, SideRoom.FromX, SideRoom.FromZ, true);
				yield return Point(mouse, SideRoom.ToX, SideRoom.ToZ, true);

				Assert.AreEqual(SideRoom, _build.Edit);
				Assert.AreEqual(HomeEditFailure.None, _build.Quote.Failure);
				Assert.IsFalse(_build.CanUndo);

				yield return Point(mouse, SideRoom.ToX, SideRoom.ToZ, false);

				Assert.IsTrue(_build.CanUndo);
				Assert.IsTrue(new HomeRooms(_construction.Plan).IsIndoors(SideRoom.FromX, SideRoom.FromZ));

				_build.Select(BuildTool.Door);
				yield return Point(mouse, Left, Front + 5, false);
				Assert.AreEqual(SideDoor, _build.Edit);
				yield return Point(mouse, Left, Front + 5, true);
				yield return Point(mouse, Left, Front + 5, false);

				Assert.IsTrue(_construction.Plan.HasSameContent(Built(Built(_building.CreateInitialPlan(), SideRoom), SideDoor)));
			}
			finally
			{
				InputSystem.RemoveDevice(mouse);
				input.Dispose();
			}
		}

		[UnityTest]
		public IEnumerator EachSideOfAWallShowsItsOwnFinishAndUndoReturnsTheLook()
		{
			string bare = Describe();
			long before = Balance();
			Material paper = _building.Style.Finish(HomeWallFinish.FloralPaper);
			Material brick = _building.Style.Finish(HomeWallFinish.Brick);

			Accept(_construction.Apply(HomeEdit.FinishWall(BackWallInside, HomeWallFinish.FloralPaper)));
			Accept(_construction.Apply(HomeEdit.FinishWall(BackWallInside.Opposite, HomeWallFinish.Brick)));
			yield return null;

			Assert.IsTrue(_building.Cutaway.Walls.Any(wall => wall.Full[0].sharedMaterials.Contains(paper) && wall.Full[0].sharedMaterials.Contains(brick)
				&& wall.Stub.sharedMaterials.Contains(paper) && wall.Stub.sharedMaterials.Contains(brick)));
			Assert.Less(Balance(), before);

			Accept(_construction.Undo());
			Accept(_construction.Undo());
			yield return null;
			Assert.AreEqual(bare, Describe());
			Assert.AreEqual(before, Balance());
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator ClickingHighOnTheVisibleWallFinishesTheSideThePlayerSees()
		{
			VisualElement hud = UnityEngine.Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().rootVisualElement;
			GameViewInputScope input = new GameViewInputScope();
			Mouse mouse = InputSystem.AddDevice<Mouse>();

			try
			{
				_build.Toggle();
				_build.SelectFinish(HomeWallFinish.StripedPaper);
				yield return null;
				Assert.IsFalse(hud.Q("build-finishes").ClassListContains("hidden"));

				Vector3 seen = _building.transform.TransformPoint(_building.ToLocal((Left + 6.5f) * HomePlan.CellSize, (Front + 12) * HomePlan.CellSize) + new Vector3(0f, 1.8f, -0.13f));
				yield return PointAt(mouse, seen, false);
				Assert.AreEqual(HomeEdit.FinishWall(BackWallInside, HomeWallFinish.StripedPaper), _build.Edit);
				Assert.IsTrue(_build.Quote.Cost.IsPositive);
				yield return PointAt(mouse, seen, true);
				yield return PointAt(mouse, seen, false);

				Assert.AreEqual(HomeWallFinish.StripedPaper, _construction.Plan.FinishOf(BackWallInside));
				Assert.AreEqual(HomeWallFinish.None, _construction.Plan.FinishOf(BackWallInside.Opposite));

				_build.SelectFinishReach(true);
				yield return PointAt(mouse, seen, true);
				yield return PointAt(mouse, seen, false);
				Assert.AreEqual(HomeWallFinish.StripedPaper, _construction.Plan.FinishOf(new HomeWallFace(new HomeEdge(Left, Front + 5, HomeAxis.Z), HomeWallSide.High)));
			}
			finally
			{
				InputSystem.RemoveDevice(mouse);
				input.Dispose();
			}
		}

		private Vector3 AtNode(int x, int z)
		{
			return _building.transform.TransformPoint(_building.ToLocal(x * HomePlan.CellSize, z * HomePlan.CellSize));
		}

		private Bounds RoofBounds()
		{
			return _building.Structure.Find("Roof").GetComponent<MeshRenderer>().bounds;
		}

		private float[] SurfacesAt(Vector3 point)
		{
			Transform dressing = _building.transform.parent.parent.parent;
			Ray ray = new Ray(new Vector3(point.x + 0.07f, 1f, point.z + 0.11f), Vector3.down);
			MeshFilter[] grounds = _building.Structure.GetComponentsInChildren<MeshFilter>()
				.Append(_building.transform.parent.Find("Ground").GetComponent<MeshFilter>())
				.Append(dressing.Find("Terrain/Town ground").GetComponent<MeshFilter>()).ToArray();

			return grounds.SelectMany(ground => HeightsUnder(ground, ray)).OrderByDescending(height => height).ToArray();
		}

		private static float[] HeightsUnder(MeshFilter filter, Ray ray)
		{
			MeshCollider probe = new GameObject("Probe").AddComponent<MeshCollider>();
			probe.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
			probe.sharedMesh = filter.sharedMesh;
			Physics.SyncTransforms();
			float[] heights = probe.Raycast(ray, out RaycastHit hit, 5f) ? new[] { hit.point.y } : Array.Empty<float>();
			UnityEngine.Object.DestroyImmediate(probe.gameObject);

			return heights;
		}

		private IEnumerator Point(Mouse mouse, int nodeX, int nodeZ, bool pressed)
		{
			yield return PointAt(mouse, AtNode(nodeX, nodeZ), pressed);
		}

		private IEnumerator PointAt(Mouse mouse, Vector3 world, bool pressed)
		{
			MouseState state = new MouseState { position = _rig.ViewCamera.WorldToScreenPoint(world) };
			InputSystem.QueueStateEvent(mouse, state.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, pressed));

			yield return null;
			yield return null;
		}

		private static HomePlan Built(HomePlan plan, HomeEdit edit)
		{
			Assert.AreEqual(HomeEditFailure.None, HomeEditor.TryEdit(plan, edit, out HomePlan result));

			return result;
		}

		private string Describe()
		{
			HashSet<Material> finishes = Enum.GetValues(typeof(HomeWallFinish)).Cast<HomeWallFinish>()
				.Where(finish => finish != HomeWallFinish.None)
				.Select(finish => _building.Style.Finish(finish))
				.ToHashSet();

			return string.Join("\n", _building.Structure.GetComponentsInChildren<MeshFilter>(true)
				.Select(part => part.name + part.transform.position + part.sharedMesh.vertexCount + part.sharedMesh.bounds
					+ string.Join(",", part.GetComponent<MeshRenderer>().sharedMaterials.Where(finishes.Contains).Select(material => material.name)))
				.Concat(_building.Structure.GetComponentsInChildren<BoxCollider>(true).Select(box => box.center.ToString() + box.size)));
		}

		private void AssertFurnitureIsReachable()
		{
			foreach (InteractionPoint point in _building.GetComponentsInChildren<InteractionPoint>())
			{
				Assert.IsTrue(_actor.Mover.CanReach(point.ApproachPosition), point.TargetId);
			}
		}

		private long Balance()
		{
			return _session.Ledger.BalanceOf(AccountId).MinorUnits;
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
