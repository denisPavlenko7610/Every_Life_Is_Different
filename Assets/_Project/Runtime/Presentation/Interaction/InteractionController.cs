using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Simulation;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
using LifeSim.Presentation.Animation;
using LifeSim.Presentation.Navigation;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.Vfx;
using UnityEngine;
using RD.DependencyInjection;

namespace LifeSim.Presentation.Interaction
{
	[DisallowMultipleComponent]
	public sealed class InteractionController : MonoBehaviour
	{
		[SerializeField] private CharacterMover _mover;
		[SerializeField] private CharacterClipPlayer _clips;
		[SerializeField] private InteractionHudView _hud;
		[SerializeField] private InteractionPoint[] _points;
		[SerializeField, Min(0.05f)] private float _transitionSeconds = 0.6f;

		private const string EnterSuffix = "_enter";
		private const string LoopSuffix = "_loop";
		private const string ExitSuffix = "_exit";

		private GameSession _session;
		private string _actorId;
		private ActionService _service;
		private ActionQueueService _queue;
		private PlayerActionQueue _playerActions;
		private WorldObjectRegistry _objects;
		private SimulationRunner _runner;
		private Ledger _ledger;
		private CharacterRegistry _characters;
		private NavMeshTravelRouteProvider _travelRouteProvider;
		private InteractionPointRegistry _interactionPointRegistry;
		private ActionVfxPresenter _vfx;
		private Renderer[] _actorRenderers;
		private bool[] _actorRendererEnabled;
		private bool _initialized;
		private VisualState _visualState = VisualState.Standing;
		private InteractionPoint _trackedPoint;
		private InteractionPoint _posePoint;
		private bool _hasGoal;
		private bool _goalIsApproach;
		private string _goalExecutionId;
		private Vector3 _goal;
		private Vector3 _blendFromPosition;
		private Quaternion _blendFromRotation;
		private Vector3 _blendToPosition;
		private Quaternion _blendToRotation;
		private float _blendTime;
		private float _blendSeconds;
		private string _poseLoopKey;
		private string _poseExitKey;
		private string _visualExitExecutionId;

		public string ActorId => _actorId;

		public bool IsControlled => _session != null && _session.ControlledActorId == _actorId;

		public bool IsPosed => _visualState == VisualState.Posed;

		public string VisualStateName => _visualState.ToString();

		public float CurrentActionProgress => _service == null ? 0f : _service.CurrentOf(_actorId)?.PerformProgress ?? 0f;

		private enum VisualState
		{
			Standing,
			Entering,
			Posed,
			Exiting
		}

		[Inject]
		public void Construct(GameSession session, NavMeshTravelRouteProvider travelRouteProvider, InteractionPointRegistry interactionPointRegistry,
			PlayerActionQueue playerActions, ActionVfxPresenter vfx)
		{
			if (_service != null)
			{
				_service.ExecutionChanged -= OnExecutionChanged;
			}

			_travelRouteProvider?.UnregisterActor(_actorId, _mover);

			_session = session;
			_actorId = session.PlayerActorId;
			_service = session.Actions;
			_queue = session.Queue;
			_playerActions = playerActions;
			_objects = session.Objects;
			_runner = session.Runner;
			_ledger = session.Ledger;
			_characters = session.Characters;
			_travelRouteProvider = travelRouteProvider;
			_interactionPointRegistry = interactionPointRegistry;
			_vfx = vfx;
			_service.ExecutionChanged += OnExecutionChanged;
		}

		private void Awake()
		{
			_actorRenderers = _clips == null ? new Renderer[0] : _clips.GetComponentsInChildren<Renderer>(true);
			_actorRendererEnabled = new bool[_actorRenderers.Length];

			for (int index = 0; index < _actorRenderers.Length; index++)
			{
				_actorRendererEnabled[index] = _actorRenderers[index] != null && _actorRenderers[index].enabled;
			}
		}

		private void Start()
		{
			Character character = _characters.Get(_actorId);

			if (character.State.HasPosition)
			{
				WorldPosition position = character.State.Position;

				if (!_mover.Resume(ToVector3(position), transform.rotation))
				{
					Debug.LogError("Character '" + _actorId + "' could not restore its saved navigation position.", this);
				}
			}
			else
			{
				character.State.SetInitialPosition(ToWorldPosition(transform.position));
			}

			_travelRouteProvider.RegisterActor(_actorId, _mover);
			_hud.BindActor(_actorId, transform);

			foreach (InteractionPoint point in _points)
			{
				_interactionPointRegistry.Register(point);
				_objects.Register(
					point.TargetId,
					point.DefinitionId,
					new[] { point.SlotId },
					approachPosition: ToWorldPosition(point.ApproachPosition));
			}

			_initialized = true;
			_vfx?.Refresh();
			RestoreCurrentExecution();
		}

		private void OnEnable()
		{
			_hud.ActionChosen += OnActionChosen;
			_hud.MenuClosed += OnMenuClosed;

			if (_initialized)
			{
				RestoreCurrentExecution();
			}
		}

		private void OnDisable()
		{
			_hud.ActionChosen -= OnActionChosen;
			_hud.MenuClosed -= OnMenuClosed;
			_vfx?.ClearHighlight();
			SetActorHidden(false);
		}

		private void OnDestroy()
		{
			CompleteVisualExit();

			if (_hud != null)
			{
				_hud.UnbindActor(transform);
			}

			_vfx?.ClearHighlight();

			if (_service != null)
			{
				_service.ExecutionChanged -= OnExecutionChanged;
			}

			_travelRouteProvider?.UnregisterActor(_actorId, _mover);
		}

		private void Update()
		{
			if (_service == null)
			{
				return;
			}

			float deltaTime = Time.deltaTime;
			float timeScale = _runner.TimeScale;
			_mover.SetTimeScale(timeScale);
			_clips.SetTimeScale(timeScale);

			if (timeScale <= 0f)
			{
				return;
			}

			PollArrival();
			UpdateBlend(deltaTime * timeScale);
			TryBeginWalk();
			UpdateLocomotionClip();
		}

		public void RequestMove(Vector3 destination)
		{
			if (!IsControlled)
			{
				return;
			}

			_queue.CancelCurrent(_actorId);
			_hasGoal = true;
			_goalIsApproach = false;
			_goalExecutionId = null;
			_goal = destination;
		}

		public ActionAvailability AvailabilityOf(InteractionPoint point, ActionDefinitionAsset action)
		{
			bool isSlotFree = _service.IsSlotFreeFor(point.SlotId, _actorId);

			ActionAvailability availability = ActionAvailability.Evaluate(_service.IsContentAvailable(action.Id), isSlotFree, _mover.CanReach(point.ApproachPosition), action.Cost, _ledger.BalanceOf(_characters.Get(_actorId).AccountId));
			ActionCommand command = CreateCommand(point, action);

			if (availability.IsAvailable && _service.Validate(command) != ActionFailure.None)
			{
				return new ActionAvailability(ActionAvailability.UnavailableReasonKey, null);
			}

			return availability;
		}

		public void OpenMenu(InteractionPoint point, Vector2 screenPosition)
		{
			if (!IsControlled)
			{
				return;
			}

			_hud.ShowMenu(point, screenPosition, AvailabilityOf);

			if (_hud.IsMenuOpen)
			{
				_vfx?.ShowHighlight(point);
			}
		}

		private void OnMenuClosed()
		{
			_vfx?.ClearHighlight();
		}

		public void RequestAction(InteractionPoint point, ActionDefinitionAsset action)
		{
			if (!IsControlled)
			{
				return;
			}

			ActionCommand command = CreateCommand(point, action);
			SubmitResult result = _queue.ReplaceCurrent(command);

			if (!result.Started)
			{
				_hud.ShowFailure(result.Failure);
			}
		}

		public void CancelCurrent()
		{
			_queue.CancelCurrent(_actorId);
		}

		private void OnActionChosen(InteractionPoint point, ActionDefinitionAsset action)
		{
			if (!IsControlled)
			{
				return;
			}

			EnqueueResult result = _playerActions.Enqueue(CreateCommand(point, action));

			if (!result.Accepted)
			{
				_hud.ShowFailure(result.Failure);
			}
		}

		private ActionCommand CreateCommand(InteractionPoint point, ActionDefinitionAsset action)
		{
			InteractionPoint[] additional = point.AdditionalReservations;
			int additionalCount = additional == null ? 0 : additional.Length;
			ActionReservation[] reservations = new ActionReservation[additionalCount + 1];
			reservations[0] = new ActionReservation(point.TargetId, point.SlotId);

			for (int index = 0; index < additionalCount; index++)
			{
				InteractionPoint reservation = additional[index];
				reservations[index + 1] = new ActionReservation(reservation.TargetId, reservation.SlotId);
			}

			return new ActionCommand(_actorId, reservations, action.Id);
		}

		private void OnExecutionChanged(ActionExecution execution)
		{
			if (_session.IsDisposed || execution.Command.ActorId != _actorId)
			{
				return;
			}

			switch (execution.Stage)
			{
				case ActionStage.Approach:
					_trackedPoint = FindPoint(execution.Command.TargetId);
					_hasGoal = true;
					_goalIsApproach = true;
					_goalExecutionId = execution.ExecutionId;
					_goal = _trackedPoint.ApproachPosition;
					break;
				case ActionStage.Perform:
					if (_trackedPoint == null || _trackedPoint.TargetId != execution.Command.TargetId)
					{
						_trackedPoint = FindPoint(execution.Command.TargetId);
					}

					BeginEnter(execution);
					break;
				case ActionStage.Finished:
					BeginFinish();
					break;
			}
		}

		private void RestoreCurrentExecution()
		{
			ActionExecution execution = _service.CurrentOf(_actorId);

			if (execution == null)
			{
				return;
			}

			_trackedPoint = FindPoint(execution.Command.TargetId);

			if (execution.Stage == ActionStage.Perform && execution.StageTicks > 0)
			{
				BeginResume(execution);

				return;
			}

			OnExecutionChanged(execution);
		}

		private void PollArrival()
		{
			if (_mover.Status != MoveStatus.Arrived)
			{
				return;
			}

			_mover.Stop();

			if (_goalIsApproach && _goalExecutionId != null)
			{
				_service.NotifyArrived(_goalExecutionId);
			}
		}

		private void TryBeginWalk()
		{
			if (!_hasGoal || _visualState != VisualState.Standing)
			{
				return;
			}

			_hasGoal = false;

			if (_mover.TryMoveTo(_goal))
			{
				return;
			}

			if (_goalIsApproach)
			{
				_service.NotifyUnreachable(_goalExecutionId);
			}
			else if (IsControlled)
			{
				_hud.ShowFailure(ActionFailure.Unreachable);
			}
		}

		private void BeginEnter(ActionExecution execution)
		{
			CompleteVisualExit();

			if (_service.RequestVisualExitReservation(execution.ExecutionId))
			{
				_visualExitExecutionId = execution.ExecutionId;
			}

			_posePoint = _trackedPoint;
			SetActorHidden(HidesActor(_posePoint, execution.Command.ActionId));
			_mover.Suspend();
			string poseKey = PoseKeyOf(_posePoint, execution.Command.ActionId);
			string enterKey = poseKey + EnterSuffix;
			_poseLoopKey = ResolveLoopKey(poseKey);
			_poseExitKey = poseKey + ExitSuffix;
			BeginBlend(_posePoint.AnchorPosition, _posePoint.AnchorRotation, _clips.LengthOf(enterKey));
			_visualState = VisualState.Entering;

			if (_clips.Has(enterKey))
			{
				_clips.PlayThen(enterKey, _poseLoopKey);

				return;
			}

			_clips.Play(_poseLoopKey);
		}

		private void BeginResume(ActionExecution execution)
		{
			CompleteVisualExit();

			if (_service.RequestVisualExitReservation(execution.ExecutionId))
			{
				_visualExitExecutionId = execution.ExecutionId;
			}

			_posePoint = _trackedPoint;
			SetActorHidden(HidesActor(_posePoint, execution.Command.ActionId));
			_mover.Suspend();
			string poseKey = PoseKeyOf(_posePoint, execution.Command.ActionId);
			_poseLoopKey = ResolveLoopKey(poseKey);
			_poseExitKey = poseKey + ExitSuffix;
			transform.SetPositionAndRotation(_posePoint.AnchorPosition, _posePoint.AnchorRotation);
			_visualState = VisualState.Posed;
			_clips.Play(_poseLoopKey);
		}

		private void BeginFinish()
		{
			_hasGoal = _hasGoal && !_goalIsApproach;

			if (_visualState == VisualState.Entering || _visualState == VisualState.Posed)
			{
				BeginBlend(_posePoint.ApproachPosition, _posePoint.ApproachRotation, _clips.LengthOf(_poseExitKey));
				_visualState = VisualState.Exiting;

				if (_clips.Has(_poseExitKey))
				{
					_clips.PlayThen(_poseExitKey, CharacterClipPlayer.IdleKey);

					return;
				}

				_clips.Play(CharacterClipPlayer.IdleKey);

				return;
			}

			if (_visualState == VisualState.Standing)
			{
				_mover.Stop();
				CompleteVisualExit();
			}
		}

		private void BeginBlend(Vector3 position, Quaternion rotation, float clipSeconds)
		{
			_blendSeconds = Mathf.Max(_transitionSeconds, clipSeconds);
			_blendFromPosition = transform.position;
			_blendFromRotation = transform.rotation;
			_blendToPosition = position;
			_blendToRotation = rotation;
			_blendTime = 0f;
		}

		private void UpdateBlend(float deltaTime)
		{
			if (_visualState != VisualState.Entering && _visualState != VisualState.Exiting)
			{
				return;
			}

			_blendTime = Mathf.Min(1f, _blendTime + deltaTime / _blendSeconds);
			float eased = Mathf.SmoothStep(0f, 1f, _blendTime);
			transform.SetPositionAndRotation(Vector3.Lerp(_blendFromPosition, _blendToPosition, eased), Quaternion.Slerp(_blendFromRotation, _blendToRotation, eased));

			if (_blendTime < 1f)
			{
				return;
			}

			if (_visualState == VisualState.Entering)
			{
				_visualState = VisualState.Posed;
				_clips.Play(_poseLoopKey);

				return;
			}

			if (!_mover.Resume(_blendToPosition, _blendToRotation))
			{
				Debug.LogError("Character '" + _actorId + "' could not return to the navigation mesh after the action.", this);
			}

			_visualState = VisualState.Standing;
			_posePoint = null;
			CompleteVisualExit();
		}

		private void CompleteVisualExit()
		{
			SetActorHidden(false);

			if (_visualExitExecutionId == null)
			{
				return;
			}

			_service?.CompleteVisualExit(_visualExitExecutionId);
			_visualExitExecutionId = null;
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

		private void UpdateLocomotionClip()
		{
			if (_visualState != VisualState.Standing)
			{
				return;
			}

			_clips.Play(_mover.IsMoving ? CharacterClipPlayer.WalkKey : CharacterClipPlayer.IdleKey);
		}

		private string ResolveLoopKey(string poseKey)
		{
			string loopKey = poseKey + LoopSuffix;

			if (_clips.Has(loopKey))
			{
				return loopKey;
			}

			return _clips.Has(poseKey) ? poseKey : CharacterClipPlayer.IdleKey;
		}

		private static WorldPosition ToWorldPosition(Vector3 position)
		{
			return new WorldPosition(position.x, position.y, position.z);
		}

		private static Vector3 ToVector3(WorldPosition position)
		{
			return new Vector3(position.X, position.Y, position.Z);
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

		private InteractionPoint FindPoint(string targetId)
		{
			foreach (InteractionPoint point in _points)
			{
				if (point.TargetId == targetId)
				{
					return point;
				}
			}

			throw new System.InvalidOperationException("No interaction point for target " + targetId);
		}
	}
}
