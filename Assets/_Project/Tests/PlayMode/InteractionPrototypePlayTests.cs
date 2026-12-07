using System;
using System.Collections;
using LifeSim.Application.Pointer;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Domain.Needs;
using LifeSim.Interaction.Application;
using LifeSim.Interaction.Content;
using LifeSim.Interaction.Domain;
using LifeSim.Interaction.Presentation;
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
	public sealed class InteractionPrototypePlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string ActorB = "actor.b";
		private const string BedTargetId = "bed_basic";
		private const string FridgeTargetId = "fridge_basic";
		private const string SofaTargetId = "sofa_basic";
		private const float TestTimeScale = 8f;
		private const float ArriveDistance = 0.35f;
		private const float WaitLimitRealSeconds = 40f;
		private const float SleepSeconds = 8f;
		private const float SleepToleranceSeconds = 0.5f;

		private InteractionController _controller;
		private CharacterMover _mover;
		private CharacterClipPlayer _clips;
		private InteractionHudView _hud;
		private ActionService _service;
		private ActionEffectsBinder _effects;
		private ITextProvider _text;
		private IPointerBlocker _blocker;
		private InteractionPoint _bed;
		private InteractionPoint _fridge;
		private InteractionPoint _sofa;
		private float _previousTimeScale;

		[UnitySetUp]
		public IEnumerator LoadScene()
		{
			_previousTimeScale = Time.timeScale;
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			_controller = UnityEngine.Object.FindAnyObjectByType<InteractionController>();
			_hud = UnityEngine.Object.FindAnyObjectByType<InteractionHudView>();
			InteractionPrototypeScope scope = UnityEngine.Object.FindAnyObjectByType<InteractionPrototypeScope>();
			Assert.IsNotNull(_controller);
			Assert.IsNotNull(_hud);
			Assert.IsNotNull(scope);

			_mover = _controller.GetComponent<CharacterMover>();
			_clips = _controller.GetComponentInChildren<CharacterClipPlayer>();
			_service = scope.Container.Resolve(typeof(ActionService), null) as ActionService;
			_effects = scope.Container.Resolve(typeof(ActionEffectsBinder), null) as ActionEffectsBinder;
			_text = scope.Container.Resolve(typeof(ITextProvider), null) as ITextProvider;
			_blocker = scope.Container.Resolve(typeof(IPointerBlocker), null) as IPointerBlocker;

			foreach (InteractionPoint point in UnityEngine.Object.FindObjectsByType<InteractionPoint>())
			{
				if (point.TargetId == BedTargetId)
				{
					_bed = point;
				}
				else if (point.TargetId == FridgeTargetId)
				{
					_fridge = point;
				}
				else if (point.TargetId == SofaTargetId)
				{
					_sofa = point;
				}
			}

			Assert.IsNotNull(_effects);
			Assert.IsNotNull(_bed);
			Assert.IsNotNull(_fridge);
			Assert.IsNotNull(_sofa);
			Time.timeScale = TestTimeScale;
		}

		[TearDown]
		public void RestoreTimeScale()
		{
			Time.timeScale = _previousTimeScale;
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator ClickMove_WalksToPointThenStopsIdle()
		{
			Vector3 target = new Vector3(0.5f, 0f, -1f);
			bool sawWalk = false;

			_controller.RequestMove(target);

			yield return WaitUntil(() =>
			{
				sawWalk |= _clips.CurrentKey == CharacterClipPlayer.WalkKey;

				return _mover.Status == MoveStatus.Idle && _mover.enabled && FlatDistance(_controller.transform.position, target) < ArriveDistance;
			});

			Assert.IsTrue(sawWalk, "Walk clip was never used while moving.");
			Assert.AreEqual(CharacterClipPlayer.IdleKey, _clips.CurrentKey);
			Assert.AreEqual(0, _service.ActiveCount);
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator ClickMove_UnreachablePointShowsMessageAndDoesNotMove()
		{
			Vector3 start = _controller.transform.position;

			_controller.RequestMove(new Vector3(40f, 0f, 40f));

			yield return WaitUntil(() => _hud.ToastTextValue != null);

			Assert.AreEqual(_text.Get(ActionMessages.UnreachableKey), _hud.ToastTextValue);
			Assert.Less(FlatDistance(start, _controller.transform.position), 0.1f);
			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator Sleep_RestoresEnergyOnceWhenCompleted()
		{
			NeedsState needs = _effects.NeedsOf(_controller.ActorId);
			needs.SetPoints(NeedKind.Energy, 10m);
			int committedBefore = _effects.Ledger.CommittedCount;

			_controller.RequestAction(_bed, _bed.Actions[0]);

			yield return WaitUntil(() => _service.CurrentOf(_controller.ActorId) == null && _controller.VisualStateName == "Standing");

			Assert.AreEqual(95m, needs.PointsOf(NeedKind.Energy));
			Assert.AreEqual(committedBefore + 1, _effects.Ledger.CommittedCount);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator Sleep_CancelledMidwayKeepsOnlyReceivedEnergy()
		{
			NeedsState needs = _effects.NeedsOf(_controller.ActorId);
			needs.SetPoints(NeedKind.Energy, 10m);
			int committedBefore = _effects.Ledger.CommittedCount;

			_controller.RequestAction(_bed, _bed.Actions[0]);

			yield return WaitUntil(() => _controller.IsPosed);
			yield return new WaitForSeconds(1f);

			_controller.RequestMove(_bed.ApproachPosition);

			yield return WaitUntil(() => _service.CurrentOf(_controller.ActorId) == null);

			decimal energy = needs.PointsOf(NeedKind.Energy);
			Assert.Greater(energy, 10m);
			Assert.Less(energy, 95m);
			Assert.AreEqual(committedBefore, _effects.Ledger.CommittedCount);
			Assert.IsNull(_service.Reservations.OwnerOf(_bed.SlotId));
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator Sleep_RunsFullCycleAndReturnsToApproachPoint()
		{
			ActionDefinitionAsset sleep = _bed.Actions[0];
			float performStarted = -1f;
			float performFinished = -1f;
			Action<ActionExecution> track = execution =>
			{
				if (execution.Stage == ActionStage.Perform)
				{
					performStarted = Time.time;
				}
				else if (execution.Stage == ActionStage.Finished)
				{
					performFinished = Time.time;
				}
			};
			_service.ExecutionChanged += track;

			_controller.RequestAction(_bed, sleep);

			Assert.AreEqual(ActionStage.Approach, _service.CurrentOf(_controller.ActorId).Stage);
			Assert.AreEqual(_controller.ActorId, _service.Reservations.OwnerOf(_bed.SlotId));

			yield return WaitUntil(() => _controller.IsPosed);

			Assert.AreEqual("lie", _clips.CurrentKey);
			Assert.IsTrue(_hud.IsStatusVisible);

			yield return WaitUntil(() => _service.CurrentOf(_controller.ActorId) == null && _controller.VisualStateName == "Standing");
			_service.ExecutionChanged -= track;

			Assert.IsNull(_service.Reservations.OwnerOf(_bed.SlotId));
			Assert.IsFalse(_hud.IsStatusVisible);
			Assert.Less(FlatDistance(_controller.transform.position, _bed.ApproachPosition), ArriveDistance);
			Assert.AreEqual(CharacterClipPlayer.IdleKey, _clips.CurrentKey);

			float performSeconds = performFinished - performStarted;
			Assert.AreEqual(SleepSeconds, performSeconds, SleepToleranceSeconds);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator TakeFood_UsesInteractClipAndReturns()
		{
			bool sawInteract = false;

			_controller.RequestAction(_fridge, _fridge.Actions[0]);

			yield return WaitUntil(() =>
			{
				sawInteract |= _clips.CurrentKey == "interact";

				return _service.CurrentOf(_controller.ActorId) == null && _controller.VisualStateName == "Standing";
			});

			Assert.IsTrue(sawInteract);
			Assert.IsNull(_service.Reservations.OwnerOf(_fridge.SlotId));
			Assert.Less(FlatDistance(_controller.transform.position, _fridge.ApproachPosition), ArriveDistance);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator Sit_PosesOnSofaThenReturns()
		{
			bool sawSit = false;

			_controller.RequestAction(_sofa, _sofa.Actions[0]);

			yield return WaitUntil(() =>
			{
				sawSit |= _controller.IsPosed && _clips.CurrentKey == "sit";

				return _service.CurrentOf(_controller.ActorId) == null && _controller.VisualStateName == "Standing";
			});

			Assert.IsTrue(sawSit);
			Assert.IsNull(_service.Reservations.OwnerOf(_sofa.SlotId));
			Assert.Less(FlatDistance(_controller.transform.position, _sofa.ApproachPosition), ArriveDistance);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator Cancel_WhilePerformingReleasesSlotAndStandsUp()
		{
			_controller.RequestAction(_bed, _bed.Actions[0]);

			yield return WaitUntil(() => _controller.IsPosed);

			_controller.CancelCurrent();

			Assert.IsNull(_service.Reservations.OwnerOf(_bed.SlotId));
			Assert.IsNull(_service.CurrentOf(_controller.ActorId));

			yield return WaitUntil(() => _controller.VisualStateName == "Standing");

			Assert.Less(FlatDistance(_controller.transform.position, _bed.ApproachPosition), ArriveDistance);
			Assert.IsFalse(_hud.IsStatusVisible);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator Cancel_WhileApproachingStopsWalkingAndReleasesSlot()
		{
			_controller.RequestAction(_fridge, _fridge.Actions[0]);

			yield return new WaitForSeconds(0.3f);

			Assert.AreEqual(MoveStatus.Moving, _mover.Status);

			_controller.CancelCurrent();
			yield return null;
			yield return null;

			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
			Assert.IsNull(_service.Reservations.OwnerOf(_fridge.SlotId));
			Assert.AreEqual(CharacterClipPlayer.IdleKey, _clips.CurrentKey);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator NewCommand_ReplacesCurrentActionAndReleasesItsSlot()
		{
			Vector3 target = new Vector3(-1.5f, 0f, -2f);
			_controller.RequestAction(_bed, _bed.Actions[0]);

			yield return WaitUntil(() => _controller.IsPosed);

			_controller.RequestMove(target);

			Assert.IsNull(_service.Reservations.OwnerOf(_bed.SlotId));

			yield return WaitUntil(() => _controller.VisualStateName == "Standing" && _mover.Status == MoveStatus.Idle && FlatDistance(_controller.transform.position, target) < ArriveDistance);

			Assert.IsFalse(_controller.IsPosed);
			Assert.AreEqual(0, _service.ActiveCount);
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator OccupiedSlot_IsRejectedWithLocalizedMessage()
		{
			ActionDefinition sleepDefinition = _bed.Actions[0].ToDefinition();
			SubmitResult other = _service.Submit(new ActionCommand(ActorB, _bed.TargetId, _bed.SlotId, sleepDefinition.Id), sleepDefinition);
			Assert.IsTrue(other.Started);

			_controller.RequestAction(_bed, _bed.Actions[0]);

			yield return WaitUntil(() => _hud.ToastTextValue != null);

			Assert.AreEqual(_text.Get(ActionMessages.SlotOccupiedKey), _hud.ToastTextValue);
			Assert.IsNull(_service.CurrentOf(_controller.ActorId));
			Assert.AreEqual(ActorB, _service.Reservations.OwnerOf(_bed.SlotId));

			_service.Cancel(ActorB);

			Assert.IsNull(_service.Reservations.OwnerOf(_bed.SlotId));
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator Menu_BlocksWorldPointerOnlyWhereItIsDrawn()
		{
			_hud.ShowMenu(_bed, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));

			yield return null;
			yield return null;

			UIDocument document = _hud.GetComponent<UIDocument>();
			VisualElement root = document.rootVisualElement;
			VisualElement menu = root.Q<VisualElement>("menu");
			float scale = root.layout.width / Screen.width;
			Vector2 center = menu.worldBound.center;
			Vector2 insideMenu = new Vector2(center.x / scale, Screen.height - center.y / scale);
			Vector2 emptyCorner = new Vector2(5f, Screen.height - 5f);

			Assert.IsTrue(_hud.IsMenuOpen);
			Assert.IsTrue(_blocker.IsPointerOverUi(insideMenu.x, insideMenu.y));
			Assert.IsFalse(_blocker.IsPointerOverUi(emptyCorner.x, emptyCorner.y));

			_hud.HideMenu();

			yield return null;

			Assert.IsFalse(_hud.IsMenuOpen);
			Assert.IsFalse(_blocker.IsPointerOverUi(insideMenu.x, insideMenu.y));
		}

		private static float FlatDistance(Vector3 a, Vector3 b)
		{
			return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
		}

		private static IEnumerator WaitUntil(Func<bool> condition)
		{
			float startedAt = Time.realtimeSinceStartup;

			while (!condition())
			{
				if (Time.realtimeSinceStartup - startedAt > WaitLimitRealSeconds)
				{
					Assert.Fail("Timed out waiting for the condition.");
				}

				yield return null;
			}
		}
	}
}
