using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.Navigation;
using LifeSim.Presentation.UI.Interaction;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using RD.DependencyInjection;

namespace LifeSim.PlayModeTests
{
	public sealed class NavigationFailurePlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string SofaTargetId = "sofa_basic";
		private const string BedTargetId = "bed_basic";
		private const string ApproachPointField = "_approachPoint";
		private const string StandingState = "Standing";
		private const string PosedState = "Posed";
		private const string ReturnFailureMessage = "could not return to the navigation mesh";
		private const string NpcId = "actor.b";
		private const string PauseOwner = "test.session-close";
		private const float WaitLimitRealSeconds = 30f;

		private static readonly Vector3 OffMesh = new Vector3(40f, 0f, 40f);

		private GameSession _session;
		private TextService _text;
		private InteractionController _controller;
		private InteractionHudView _hud;
		private CharacterMover _mover;
		private InteractionPoint _sofa;
		private InteractionPoint _bed;
		private List<ActionExecution> _finished;

		[UnitySetUp]
		public IEnumerator LoadScene()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			InteractionPrototypeScope scope = UnityEngine.Object.FindAnyObjectByType<InteractionPrototypeScope>();
			Assert.IsNotNull(scope);
			_session = scope.Container.Resolve(typeof(GameSession), null) as GameSession;
			_text = scope.Container.Resolve(typeof(TextService), null) as TextService;
			_controller = UnityEngine.Object.FindAnyObjectByType<InteractionController>();
			_hud = UnityEngine.Object.FindAnyObjectByType<InteractionHudView>();
			_mover = _controller.GetComponent<CharacterMover>();

			foreach (InteractionPoint point in UnityEngine.Object.FindObjectsByType<InteractionPoint>())
			{
				if (point.TargetId == SofaTargetId)
				{
					_sofa = point;
				}
				else if (point.TargetId == BedTargetId)
				{
					_bed = point;
				}
			}

			Assert.IsNotNull(_sofa);
			Assert.IsNotNull(_bed);

			_finished = new List<ActionExecution>();
			_session.Actions.ExecutionChanged += RecordFinished;
		}

		[TearDown]
		public void Unsubscribe()
		{
			if (_session != null)
			{
				_session.Actions.ExecutionChanged -= RecordFinished;
			}
		}

		[UnityTest]
		public IEnumerator UnreachableApproach_FailsExplicitlyInsteadOfHangingOrArriving()
		{
			MoveApproachPoint(_sofa, OffMesh);
			ActionDefinitionAsset sit = _sofa.Actions[0];

			ActionAvailability menu = _controller.AvailabilityOf(_sofa, sit);

			Assert.IsFalse(menu.IsAvailable);
			Assert.AreEqual(ActionAvailability.UnreachableReasonKey, menu.ReasonKey);

			_controller.RequestAction(_sofa, sit);

			yield return WaitUntil(() => _finished.Count > 0);

			ActionExecution execution = _finished[0];

			Assert.AreEqual(ActionOutcome.Failed, execution.Outcome);
			Assert.AreEqual(ActionFailure.Unreachable, execution.Failure);
			Assert.IsNull(_session.Actions.SlotOwnerOf(_sofa.SlotId));
			Assert.AreEqual(0, _session.Actions.ActiveCount);
			Assert.AreEqual(StandingState, _controller.VisualStateName);
			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
			Assert.AreEqual(ActionMessages.Describe(_text, ActionFailure.Unreachable), _hud.ToastTextValue);
		}

		[UnityTest]
		public IEnumerator UnreachableApproach_LeavesTheSlotUsableForSomeoneElse()
		{
			MoveApproachPoint(_sofa, OffMesh);
			_controller.RequestAction(_sofa, _sofa.Actions[0]);

			yield return WaitUntil(() => _finished.Count > 0);

			Assert.IsTrue(_session.Actions.IsSlotFreeFor(_sofa.SlotId, "actor.other"));
			Assert.AreEqual(ActionFailure.None, _session.Actions.Validate(new ActionCommand(_session.PlayerActorId, _sofa.TargetId, _sofa.SlotId, _sofa.Actions[0].Id)));
		}

		[UnityTest]
		public IEnumerator FailedReturnToTheMesh_ReportsTheErrorAndNeverFakesMovement()
		{
			_controller.RequestAction(_sofa, _sofa.Actions[0]);

			yield return WaitUntil(() => _controller.VisualStateName == PosedState);

			MoveApproachPoint(_sofa, OffMesh);
			LogAssert.Expect(LogType.Error, new Regex(ReturnFailureMessage));
			_controller.CancelCurrent();

			yield return WaitUntil(() => _controller.VisualStateName == StandingState);

			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
			Assert.AreEqual(0, _session.Actions.ActiveCount);
			Assert.IsNull(_session.Actions.SlotOwnerOf(_sofa.SlotId));
			Assert.AreEqual(ActionOutcome.Cancelled, _finished[_finished.Count - 1].Outcome);

			SubmitResult next = _session.Actions.Submit(new ActionCommand(_session.PlayerActorId, _bed.TargetId, _bed.SlotId, _bed.Actions[0].Id));

			Assert.IsFalse(next.Started);
			Assert.AreEqual(ActionFailure.Unreachable, next.Failure);

			_controller.RequestAction(_bed, _bed.Actions[0]);
			yield return null;
			yield return null;

			Assert.IsNull(_session.Actions.CurrentOf(_session.PlayerActorId));
			Assert.IsNull(_session.Actions.SlotOwnerOf(_bed.SlotId));
			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
		}

		[UnityTest]
		public IEnumerator ClosingTheSessionWhileSomeoneIsBusy_DoesNotSendThemBackToTheUnloadedMesh()
		{
			Character actor = _session.Characters.Register(NpcId, CharacterControl.Npc, "account." + NpcId);
			CharacterView view = TestCharacterViews.SpawnNearPlayer(actor);
			_session.Clock.RequestPause(PauseOwner);
			SubmitResult submitted = _session.Actions.Submit(new ActionCommand(NpcId, _bed.TargetId, _bed.SlotId, _bed.Actions[0].Id));
			Assert.IsTrue(submitted.Started, submitted.Failure.ToString());
			Assert.IsTrue(view.Mover.Resume(_bed.ApproachPosition, _bed.ApproachRotation));
			_session.Actions.Advance(submitted.Execution.Route.DurationTicks);
			Assert.AreEqual(ActionStage.Perform, submitted.Execution.Stage);
			Assert.IsTrue(view.Mover.IsSuspended);

			NavMesh.RemoveAllNavMeshData();
			_session.Dispose();

			Assert.AreEqual(ActionStage.Finished, submitted.Execution.Stage);
			Assert.IsTrue(view.Mover.IsSuspended);
			LogAssert.NoUnexpectedReceived();
			yield return null;
		}

		private void RecordFinished(ActionExecution execution)
		{
			if (execution.Stage == ActionStage.Finished)
			{
				_finished.Add(execution);
			}
		}

		private static void MoveApproachPoint(InteractionPoint point, Vector3 position)
		{
			SerializedObject serialized = new SerializedObject(point);
			Transform approach = (Transform)serialized.FindProperty(ApproachPointField).objectReferenceValue;

			approach.position = position;
		}

		private IEnumerator WaitUntil(Func<bool> condition)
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
