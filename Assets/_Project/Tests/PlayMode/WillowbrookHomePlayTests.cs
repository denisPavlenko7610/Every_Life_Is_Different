using System;
using System.Collections;
using System.Linq;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Simulation;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.Animation;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Housing;
using LifeSim.Presentation.Interaction;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LifeSim.PlayModeTests
{
	public sealed class WillowbrookHomePlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Willowbrook.unity";
		private const string HomeId = "town_willowbrook.h01.";
		private const float WaitLimitRealSeconds = 20f;
		private const float ExtraSimulationSeconds = 0.2f;
		private const float ShortestFrame = 0.004f;
		private const float FastestBody = 4.5f;
		private const float HighestSeatedHead = 1.35f;

		private WillowbrookScope _scope;
		private GameSession _session;
		private HouseCutaway _home;
		private PrototypeCameraController _rig;
		private CharacterView _actor;
		private PlayerActionQueue _queue;
		private InteractionPoint[] _points;

		[UnitySetUp]
		public IEnumerator SetUp()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			_scope = UnityEngine.Object.FindAnyObjectByType<WillowbrookScope>();
			_session = _scope.Session;
			_home = UnityEngine.Object.FindAnyObjectByType<HouseCutaway>();
			_rig = UnityEngine.Object.FindAnyObjectByType<PrototypeCameraController>();
			_actor = UnityEngine.Object.FindAnyObjectByType<CharacterView>();
			_queue = _scope.Container.Resolve<PlayerActionQueue>();
			_points = UnityEngine.Object.FindObjectsByType<InteractionPoint>();
			_rig.SmoothMotion = false;
		}

		[UnityTest]
		public IEnumerator CutawayChangesOnlyWhatIsDrawn()
		{
			Collider[] colliders = _home.GetComponentsInChildren<Collider>(true);
			bool[] enabled = colliders.Select(part => part.enabled).ToArray();
			HomeViewController view = _scope.Container.Resolve<HomeViewController>();
			Button button = UnityEngine.Object.FindAnyObjectByType<LifeSim.Presentation.UI.HUD.LiveHudView>()
				.GetComponent<UIDocument>().rootVisualElement.Q<Button>("camera-walls");

			Assert.IsTrue(_home.ShowsInterior);
			Assert.IsFalse(button.ClassListContains("hidden"));
			Assert.IsFalse(_home.Roof.Any(part => part.enabled));
			Assert.IsTrue(_home.Walls.Any(wall => wall.IsLowered));
			Assert.IsTrue(_home.Walls.Any(wall => !wall.IsLowered));
			AssertWallsDrawOnce();

			view.CycleView();
			Assert.AreEqual(WallView.Down, view.View);
			Assert.IsTrue(_home.Walls.All(wall => wall.IsLowered));
			AssertWallsDrawOnce();
			AssertEveryPointIsReachable();

			view.CycleView();
			Assert.AreEqual(WallView.Whole, view.View);
			AssertEveryPointIsReachable();
			Assert.IsFalse(_home.Walls.Any(wall => wall.IsLowered));
			Assert.IsFalse(_home.Roof.Any(part => part.enabled));

			view.CycleView();
			_rig.FocusLot(new Bounds(Vector3.zero, new Vector3(20f, 6f, 20f)));
			yield return null;
			yield return null;

			Assert.IsFalse(_home.ShowsInterior);
			Assert.IsTrue(_home.Roof.All(part => part.enabled));
			Assert.IsFalse(_home.Walls.Any(wall => wall.IsLowered));
			Assert.IsTrue(button.ClassListContains("hidden"));
			CollectionAssert.AreEqual(enabled, colliders.Select(part => part.enabled).ToArray());
		}

		[UnityTest]
		public IEnumerator EveryPieceOfFurnitureCanBeReached()
		{
			Assert.GreaterOrEqual(_points.Length, 14);
			CollectionAssert.AllItemsAreUnique(_points.Select(point => point.TargetId));
			CollectionAssert.AllItemsAreUnique(_points.Select(point => point.SlotId));

			foreach (InteractionPoint point in _points)
			{
				StringAssert.StartsWith(HomeId, point.TargetId);
				Assert.IsTrue(_actor.Mover.CanReach(point.ApproachPosition), point.TargetId);
				Assert.IsNotNull(point.GetComponent<BoxCollider>(), point.TargetId);
			}

			yield return null;
		}

		[UnityTest]
		public IEnumerator LoweredWallsLetTheCursorThroughAndRaisedWallsDoNot()
		{
			Assert.IsTrue(_home.IsSeeThrough(_home.transform.TransformPoint(new Vector3(2f, 1.5f, -0.09f))));
			Assert.IsFalse(_home.IsSeeThrough(_home.transform.TransformPoint(new Vector3(2f, 1.5f, 6.09f))));
			Assert.IsFalse(_home.IsSeeThrough(_home.transform.TransformPoint(new Vector3(20f, 0f, 3f))));

			yield return null;
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator PlayerWalksToAPointAndStops()
		{
			TownInteractionController controller = _scope.Container.Resolve<TownInteractionController>();
			Vector3 destination = _home.transform.TransformPoint(new Vector3(-0.6f, 0f, 2.5f));
			controller.RequestMove(destination);
			Assert.IsTrue(_actor.IsStrolling);

			yield return Until(() => !_actor.IsStrolling, "stroll");

			Vector3 offset = _actor.transform.position - destination;
			offset.y = 0f;
			Assert.Less(offset.magnitude, 0.3f);
			Assert.AreEqual(_actor.transform.position.x, _session.Characters.Get(_actor.ActorId).State.Position.X, 0.2f);
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator SofaBedAndComputerPlaceThePlayerOnTheFurnitureAndReleaseThem()
		{
			foreach ((string target, string action) in new[] { ("sofa_basic", "sit"), ("bed_basic", "sleep"), ("computer_basic", "play_game") })
			{
				InteractionPoint point = Point(target);
				Assert.IsTrue(_queue.Enqueue(InteractionRequests.Command(_actor.ActorId, point, ActionOf(point, action))).Accepted, target);
				Vector3 previous = _actor.transform.position;
				float fastest = 0f;
				yield return Until(() =>
				{
					float travelled = Vector3.Distance(previous, _actor.transform.position);
					previous = _actor.transform.position;
					fastest = Mathf.Max(fastest, travelled / Mathf.Max(Time.deltaTime, ShortestFrame));

					return IsPerforming(action) && _actor.IsPosed;
				}, action);

				Assert.Less(fastest, FastestBody, "The body must walk to the furniture instead of jumping through the room: " + action);
				yield return new WaitForSeconds(CharacterClipPlayer.DefaultFade * 2f);
				Assert.Less(CharacterBones.FindHead(_actor.transform).position.y - point.AnchorPosition.y, HighestSeatedHead, "The body must sit or lie on the furniture instead of standing on it: " + action);
				Assert.Less(Vector3.Distance(point.AnchorPosition, _actor.transform.position), 0.05f, action);
				_session.Queue.CancelCurrent(_actor.ActorId);
				yield return Until(() => _session.Actions.CurrentOf(_actor.ActorId) == null && !_actor.Mover.IsSuspended, "release " + action);
			}
		}

		[UnityTest, Timeout(240000)]
		public IEnumerator EveryHouseholdActionStartsAndLetsThePlayerGoWithoutGettingStuck()
		{
			(string Target, string Action, bool Finish)[] route =
			{
				("counter_basic.2", "prepare_food", false),
				("counter_basic", "prepare_food", true),
				("bed_basic", "nap", false),
				("fridge_basic", "take_food", true),
				("chair_padded", "eat", true),
				("sink_kitchen", "wash_dishes", true),
				("toilet_basic", "use_toilet", false),
				("sink_bath", "wash_hands", false),
				("sofa_basic", "relax", false),
				("bookshelf_basic", "read", false),
				("tv_basic", "watch_tv", false),
				("shower_basic", "shower", false),
				("fridge_basic", "take_food", true),
				("chair_office", "sit", false),
				("fridge_basic", "store_food", true),
				("computer_basic", "play_game", false),
				("chair_padded", "sit", false),
				("bed_basic", "sleep", false),
				("sofa_basic", "sit", false)
			};
			string[] offered = _points.SelectMany(point => point.Actions.Select(action => point.TargetId + " " + action.Id)).ToArray();
			CollectionAssert.AreEquivalent(offered, route.Select(step => HomeId + step.Target + " " + step.Action).Distinct());

			foreach ((string target, string action, bool finish) in route)
			{
				if (finish)
				{
					yield return Complete(target, action);

					if (action == "eat" || action == "wash_dishes")
					{
						Assert.AreEqual(action == "eat", _session.Kitchen.HasDirtyDishes(HomeId + "home"));
					}

					_session.Clock.SetSpeed(GameSpeed.Normal);

					continue;
				}

				string label = target + " " + action;
				InteractionPoint point = Point(target);
				EnqueueResult result = _queue.Enqueue(InteractionRequests.Command(_actor.ActorId, point, ActionOf(point, action)));
				Assert.IsTrue(result.Accepted, label + " " + result.Failure);
				yield return Until(() => IsPerforming(action), label);

				_session.Queue.CancelCurrent(_actor.ActorId);
				yield return Until(() => _session.Actions.CurrentOf(_actor.ActorId) == null && !_actor.Mover.IsSuspended, "release " + label);
			}
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator ShowerRestoresHygiene()
		{
			_session.Characters.Get(_actor.ActorId).Needs.SetPoints(NeedKind.Hygiene, 20);
			decimal before = _session.Characters.Get(_actor.ActorId).Needs.PointsOf(NeedKind.Hygiene);
			yield return Complete("shower_basic", "shower");

			Assert.Greater(_session.Characters.Get(_actor.ActorId).Needs.PointsOf(NeedKind.Hygiene), before);
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator FoodFromTheFridgeCanBeEatenAtTheTable()
		{
			_session.Characters.Get(_actor.ActorId).Needs.SetPoints(NeedKind.Hunger, 20);
			decimal before = _session.Characters.Get(_actor.ActorId).Needs.PointsOf(NeedKind.Hunger);
			yield return Complete("fridge_basic", "take_food");
			yield return Complete("chair_padded", "eat");

			Assert.Greater(_session.Characters.Get(_actor.ActorId).Needs.PointsOf(NeedKind.Hunger), before);
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator SleepRestoresEnergy()
		{
			_session.Characters.Get(_actor.ActorId).Needs.SetPoints(NeedKind.Energy, 20);
			decimal before = _session.Characters.Get(_actor.ActorId).Needs.PointsOf(NeedKind.Energy);
			yield return Complete("bed_basic", "sleep", _scope.Container.Resolve<SimulationRunner>());

			Assert.Greater(_session.Characters.Get(_actor.ActorId).Needs.PointsOf(NeedKind.Energy), before);
		}

		[UnityTest]
		public IEnumerator OnlyTheStartingHomeOpens()
		{
			Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<HouseCutaway>().Length);
			Assert.IsNotNull(_home.transform.parent);
			Assert.IsTrue(_points.All(point => _home.Footprint.Contains(LocalGround(point.transform.position))));

			yield return null;
		}

		private Vector2 LocalGround(Vector3 position)
		{
			Vector3 local = _home.transform.InverseTransformPoint(position);

			return new Vector2(local.x, local.z);
		}

		private void AssertEveryPointIsReachable()
		{
			foreach (InteractionPoint point in _points)
			{
				Assert.IsTrue(_actor.Mover.CanReach(point.ApproachPosition), point.TargetId);
			}
		}

		private IEnumerator Complete(string target, string action, SimulationRunner accelerated = null)
		{
			InteractionPoint point = Point(target);
			ActionOutcome? outcome = null;
			void OnChanged(ActionExecution execution)
			{
				if (execution.Command.ActionId == action && execution.Stage == ActionStage.Finished)
				{
					outcome = execution.Outcome;
				}
			}

			_session.Clock.SetSpeed(GameSpeed.Fastest);
			_session.Actions.ExecutionChanged += OnChanged;
			EnqueueResult result = _queue.Enqueue(InteractionRequests.Command(_actor.ActorId, point, ActionOf(point, action)));
			Assert.IsTrue(result.Accepted, action + " " + result.Failure);
			yield return Until(() =>
			{
				if (IsPerforming(action))
				{
					accelerated?.Advance(ExtraSimulationSeconds);
				}

				return outcome.HasValue;
			}, action);
			_session.Actions.ExecutionChanged -= OnChanged;

			Assert.AreEqual(ActionOutcome.Completed, outcome, action);
		}

		private bool IsPerforming(string action)
		{
			ActionExecution execution = _session.Actions.CurrentOf(_actor.ActorId);

			return execution != null && execution.Command.ActionId == action && execution.Stage == ActionStage.Perform;
		}

		private string State()
		{
			ActionExecution execution = _session.Actions.CurrentOf(_actor.ActorId);

			return " stage " + execution?.Stage + " ticks " + execution?.StageTicks + " mover " + _actor.Mover.Status + " suspended " + _actor.Mover.IsSuspended + " posed " + _actor.IsPosed + " queue " + _session.Queue.QueueOf(_actor.ActorId).Count + " at " + _actor.transform.position + " time " + _session.Clock.Speed;
		}

		private IEnumerator Until(Func<bool> condition, string label)
		{
			float startedAt = Time.realtimeSinceStartup;

			while (!condition())
			{
				Assert.Less(Time.realtimeSinceStartup - startedAt, WaitLimitRealSeconds, "Timed out: " + label + State());
				yield return null;
			}
		}

		private InteractionPoint Point(string target)
		{
			return _points.Single(point => point.TargetId == HomeId + target);
		}

		private static ActionDefinitionAsset ActionOf(InteractionPoint point, string action)
		{
			return point.Actions.Single(candidate => candidate.Id == action);
		}

		private void AssertWallsDrawOnce()
		{
			foreach (HouseCutaway.WallPart wall in _home.Walls)
			{
				Assert.IsTrue(wall.Full.All(part => part.enabled != wall.Stub.enabled));
			}
		}
	}
}
