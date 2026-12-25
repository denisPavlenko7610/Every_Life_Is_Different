using System;
using LifeSim.Application.Simulation;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
using LifeSim.Presentation.Animation;
using LifeSim.Presentation.Housing;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace LifeSim.Presentation.Characters
{
	[RequireComponent(typeof(NavMeshAgent), typeof(CharacterMover), typeof(CapsuleCollider))]
	[DisallowMultipleComponent]
	public sealed class CharacterView : MonoBehaviour
	{
		private Character _character;
		private CharacterMover _mover;
		private CharacterClipPlayer _clips;
		private ActionService _actions;
		private WorldObjectRegistry _objects;
		private SimulationRunner _runner;
		private NavMeshTravelRouteProvider _routeProvider;
		private InteractionPointRegistry _interactionPointRegistry;
		private InteractionPoint _interactionPoint;
		private Renderer[] _actorRenderers;
		private bool[] _actorRendererEnabled;
		private string _poseLoopKey;
		private string _poseExitKey;
		private string _visualExitExecutionId;
		private bool _isAtPose;
		private bool _isExitingPose;
		private bool _isStrolling;
		private Vector3? _pendingStroll;
		private SwimMotion _swim;

		public Character Character => _character;

		public CharacterMover Mover => _mover;

		public string ActorId => _character?.Id;

		public bool IsStrolling => _isStrolling;

		public bool IsInWater => _swim != null && _swim.IsInWater;

		public ActionExecution CurrentExecution { get; private set; }

		public float CurrentActionProgress => CurrentExecution?.PerformProgress ?? 0f;

		public void Bind(Character character)
		{
			if (character == null)
			{
				throw new ArgumentNullException(nameof(character));
			}

			if (_character != null && !ReferenceEquals(_character, character))
			{
				throw new InvalidOperationException("A character view cannot be rebound to another actor.");
			}

			NavMeshAgent agent = GetComponent<NavMeshAgent>();
			CharacterMover mover = GetComponent<CharacterMover>();
			CapsuleCollider selectionCollider = GetComponent<CapsuleCollider>();
			CharacterClipPlayer clips = GetComponentInChildren<CharacterClipPlayer>();

			if (agent == null || mover == null || selectionCollider == null)
			{
				throw new InvalidOperationException("A character view requires a NavMeshAgent, CharacterMover and CapsuleCollider.");
			}

			_character = character;
			_mover = mover;
			_clips = clips;
			_actorRenderers = GetComponentsInChildren<Renderer>(true);
			_actorRendererEnabled = new bool[_actorRenderers.Length];

			for (int index = 0; index < _actorRenderers.Length; index++)
			{
				_actorRendererEnabled[index] = _actorRenderers[index] != null && _actorRenderers[index].enabled;
			}

			gameObject.name = character.Id;
		}

		public void BindSimulation(
			ActionService actions,
			WorldObjectRegistry objects,
			SimulationRunner runner,
			NavMeshTravelRouteProvider routeProvider,
			InteractionPointRegistry interactionPointRegistry)
		{
			if (_character == null)
			{
				throw new InvalidOperationException("Bind a character before connecting its simulation state.");
			}

			if (_actions != null)
			{
				CompleteVisualExit();
				_actions.ExecutionChanged -= OnExecutionChanged;
			}

			_routeProvider?.UnregisterActor(_character.Id, _mover);

			_actions = actions ?? throw new ArgumentNullException(nameof(actions));
			_objects = objects ?? throw new ArgumentNullException(nameof(objects));
			_runner = runner ?? throw new ArgumentNullException(nameof(runner));
			_routeProvider = routeProvider ?? throw new ArgumentNullException(nameof(routeProvider));
			_interactionPointRegistry = interactionPointRegistry ?? throw new ArgumentNullException(nameof(interactionPointRegistry));
			_routeProvider.RegisterActor(_character.Id, _mover);
			_actions.ExecutionChanged += OnExecutionChanged;
			SyncExecution(_actions.CurrentOf(_character.Id), true);
		}

		private void Update()
		{
			if (_actions == null)
			{

				return;
			}

			float timeScale = _runner.TimeScale;
			_mover.SetTimeScale(timeScale);
			_clips?.SetTimeScale(timeScale);

			if (timeScale > 0f && CurrentExecution != null && CurrentExecution.Stage == ActionStage.Approach
				&& _mover.Status == MoveStatus.Arrived)
			{
				_mover.Stop();
				_actions.NotifyArrived(CurrentExecution.ExecutionId);
			}

			if (timeScale > 0f)
			{
				AdvanceSwim(timeScale);
				CompleteVisualExitIfReady();
				AdvanceStroll();
				UpdateLocomotionClip();
			}
		}

		public bool StrollTo(Vector3 destination)
		{
			if (_mover.IsSuspended || _isAtPose || _isExitingPose)
			{
				_pendingStroll = destination;

				return true;
			}

			_pendingStroll = null;
			_isStrolling = _mover.TryMoveTo(destination);

			return _isStrolling;
		}

		public void StopStroll()
		{
			_pendingStroll = null;

			if (_isStrolling)
			{
				_isStrolling = false;
				_mover.Stop();
			}
		}

		private void AdvanceSwim(float timeScale)
		{
			if (_swim == null)
			{

				return;
			}

			_swim.Advance(Time.deltaTime * timeScale);
			transform.SetPositionAndRotation(_swim.Position, _swim.Rotation);

			if (_clips != null && _clips.CurrentKey != _swim.ClipKey && _clips.Has(_swim.ClipKey))
			{
				_clips.Play(_swim.ClipKey);
			}

			if (!_swim.IsDone)
			{

				return;
			}

			if (!_mover.Resume(_swim.Position, _swim.Rotation))
			{
				Debug.LogError("Character '" + _character.Id + "' could not return to the navigation mesh after swimming.", this);
			}

			_interactionPoint = null;
			CompleteVisualExit();
			SyncExecution(_actions.CurrentOf(_character.Id), false);
		}

		private void AdvanceStroll()
		{
			if (_pendingStroll.HasValue && !_isAtPose && !_isExitingPose)
			{
				StrollTo(_pendingStroll.Value);
			}

			if (_isStrolling && !_mover.IsMoving)
			{
				_isStrolling = false;
				_mover.Stop();
			}
		}

		private void UpdateLocomotionClip()
		{
			if (_clips == null || _isAtPose || _isExitingPose)
			{

				return;
			}

			string key = _mover.IsMoving ? CharacterClipPlayer.WalkKey : CharacterClipPlayer.IdleKey;

			if (_clips.CurrentKey != key && _clips.Has(key))
			{
				_clips.Play(key);
			}
		}

		private void OnDestroy()
		{
			UnbindSimulation();
		}

		public void UnbindSimulation()
		{
			CompleteVisualExit();

			if (_actions != null)
			{
				_actions.ExecutionChanged -= OnExecutionChanged;
			}

			_routeProvider?.UnregisterActor(_character?.Id, _mover);
			_actions = null;
			_routeProvider = null;
		}

		private void OnExecutionChanged(ActionExecution execution)
		{
			if (_character != null && !_runner.IsClosed && execution.Command.ActorId == _character.Id)
			{
				SyncExecution(execution, false);
			}
		}

		private void SyncExecution(ActionExecution execution, bool initialSync)
		{
			CurrentExecution = execution;

			if (execution == null || _isExitingPose)
			{

				return;
			}

			if (execution.Stage == ActionStage.Approach)
			{
				_isStrolling = false;
				_pendingStroll = null;
				Vector3 approachPosition;
				InteractionPoint point = null;

				if (_interactionPointRegistry.TryGet(execution.Command.TargetId, execution.Command.SlotId, out point))
				{
					approachPosition = point.ApproachPosition;
				}
				else if (_objects.TryGet(execution.Command.TargetId, out WorldObject target) && target.HasApproachPosition)
				{
					approachPosition = ToVector3(target.ApproachPosition);
				}
				else
				{
					_actions.NotifyUnreachable(execution.ExecutionId);

					return;
				}

				if (!_mover.TryMoveTo(approachPosition))
				{
					_actions.NotifyUnreachable(execution.ExecutionId);
				}
				else if (_clips != null && _clips.Has(CharacterClipPlayer.WalkKey))
				{
					_clips.Play(CharacterClipPlayer.WalkKey);
				}

				return;
			}

			if (execution.Stage == ActionStage.Perform)
			{
				BeginPose(execution, initialSync || execution.StageTicks > 0);
			}
			else if (execution.Stage == ActionStage.Finished)
			{
				FinishPose();
			}
		}

		private void BeginPose(ActionExecution execution, bool resume)
		{
			CompleteVisualExit();

			if (!_interactionPointRegistry.TryGet(execution.Command.TargetId, execution.Command.SlotId, out _interactionPoint))
			{
				if (_character.State.HasPosition)
				{
					_mover.Resume(ToVector3(_character.State.Position), transform.rotation);
				}
				else
				{
					_mover.Stop();
				}

				return;
			}

			if (_actions.RequestVisualExitReservation(execution.ExecutionId))
			{
				_visualExitExecutionId = execution.ExecutionId;
			}

			_mover.Suspend();

			if (_interactionPoint.TryGetComponent(out PoolLane lane))
			{
				_swim = new SwimMotion(lane, resume);
				_isAtPose = true;

				return;
			}

			SetActorHidden(HidesActor(_interactionPoint, execution.Command.ActionId));
			Vector3 visualPosition = _clips == null ? Vector3.zero : _clips.transform.position;
			Quaternion visualRotation = _clips == null ? Quaternion.identity : _clips.transform.rotation;
			transform.SetPositionAndRotation(_interactionPoint.AnchorPosition, _interactionPoint.AnchorRotation);

			if (_clips != null && !resume)
			{
				_clips.transform.SetPositionAndRotation(visualPosition, visualRotation);
			}

			string poseKey = PoseKeyOf(_interactionPoint, execution.Command.ActionId);
			_poseLoopKey = ResolveLoopKey(poseKey);
			_poseExitKey = poseKey + "_exit";
			_isAtPose = true;

			if (_clips == null)
			{

				return;
			}

			string enterKey = poseKey + "_enter";

			if (!resume && _clips.Has(enterKey))
			{
				_clips.PlayThen(enterKey, _poseLoopKey);

				return;
			}

			_clips.Play(_poseLoopKey);
		}

		private void FinishPose()
		{
			if (!_isAtPose || _interactionPoint == null)
			{
				_mover.Stop();
				_isExitingPose = false;
				CompleteVisualExit();

				return;
			}

			if (_swim != null)
			{
				_swim.Leave();
				_isAtPose = false;
				_isExitingPose = true;

				return;
			}

			Vector3 approachPosition = _interactionPoint.ApproachPosition;
			Quaternion approachRotation = _interactionPoint.ApproachRotation;

			Vector3 visualPosition = _clips == null ? Vector3.zero : _clips.transform.position;
			Quaternion visualRotation = _clips == null ? Quaternion.identity : _clips.transform.rotation;

			if (!_mover.Resume(approachPosition, approachRotation))
			{
				Debug.LogError("Character '" + _character.Id + "' could not return to the navigation mesh after its action.", this);
			}

			if (_clips != null)
			{
				_clips.transform.SetPositionAndRotation(visualPosition, visualRotation);
			}

			bool hasExitClip = _clips != null && _clips.Has(_poseExitKey);

			if (hasExitClip)
			{
				hasExitClip = _clips.PlayThen(_poseExitKey, CharacterClipPlayer.IdleKey);
			}
			else if (_clips != null && _clips.Has(CharacterClipPlayer.IdleKey))
			{
				_clips.Play(CharacterClipPlayer.IdleKey);
			}

			_interactionPoint = null;
			_isAtPose = false;
			_isExitingPose = hasExitClip;

			if (!_isExitingPose)
			{
				CompleteVisualExit();
			}
		}

		private void CompleteVisualExitIfReady()
		{
			if (!_isExitingPose || _swim != null
				|| _clips != null && _clips.CurrentKey == _poseExitKey)
			{

				return;
			}

			CompleteVisualExit();
			SyncExecution(_actions.CurrentOf(_character.Id), false);
		}

		private void CompleteVisualExit()
		{
			SetActorHidden(false);

			if (_visualExitExecutionId != null)
			{
				_actions?.CompleteVisualExit(_visualExitExecutionId);
			}

			_visualExitExecutionId = null;
			_swim = null;
			_isExitingPose = false;
		}

		private void SetActorHidden(bool hidden)
		{
			if (_actorRenderers == null || _actorRendererEnabled == null)
			{

				return;
			}

			for (int index = 0; index < _actorRenderers.Length; index++)
			{
				if (_actorRenderers[index] != null)
				{
					_actorRenderers[index].enabled = !hidden && _actorRendererEnabled[index];
				}
			}
		}

		private string ResolveLoopKey(string poseKey)
		{
			string loopKey = poseKey + "_loop";

			if (_clips != null && _clips.Has(loopKey))
			{

				return loopKey;
			}

			return _clips != null && _clips.Has(poseKey) ? poseKey : CharacterClipPlayer.IdleKey;
		}

		private static string PoseKeyOf(InteractionPoint point, string actionId)
		{
			return ActionOf(point, actionId)?.PoseKey ?? CharacterClipPlayer.IdleKey;
		}

		private static bool HidesActor(InteractionPoint point, string actionId)
		{
			return ActionOf(point, actionId)?.HideActorWhilePerforming ?? false;
		}

		private static ActionDefinitionAsset ActionOf(InteractionPoint point, string actionId)
		{
			if (point == null || point.Actions == null)
			{

				return null;
			}

			foreach (ActionDefinitionAsset action in point.Actions)
			{
				if (action != null && action.Id == actionId)
				{
					return action;
				}
			}

			return null;
		}

		private static WorldPosition ToWorldPosition(Vector3 position)
		{

			return new WorldPosition(position.x, position.y, position.z);
		}

		private static Vector3 ToVector3(WorldPosition position)
		{

			return new Vector3(position.X, position.Y, position.Z);
		}
	}
}