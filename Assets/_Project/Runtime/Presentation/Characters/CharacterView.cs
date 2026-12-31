using System;
using System.Collections.Generic;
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
		private const float GestureFade = 0.4f;
		private const float RestlessAfterSeconds = 9f;
		private const float ApproachReach = 0.6f;
		private const float PartnerTurnSpeed = 150f;
		private const float RefusalSeconds = 2.5f;

		private static readonly string[] IdleVariations = { "idle_look", "idle_shift", "idle_stretch" };

		private readonly List<Vector3> _remainingRoute = new List<Vector3>();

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
		private string _visualExitExecutionId;
		private bool _isAtPose;
		private bool _isExitingPose;
		private bool _isStrolling;
		private Vector3? _pendingStroll;
		private SwimMotion _swim;
		private PoseMotion _pose;
		private FootPlanter _feet;
		private SeatSlide _slide;
		private bool _awaitsPose;
		private float _idleSeconds;
		private int _idleTurn;
		private float _refusalSeconds;

		public Character Character => _character;

		public CharacterMover Mover => _mover;

		public string ActorId => _character?.Id;

		public bool IsStrolling => _isStrolling;

		public bool IsPosed => _isAtPose && (_pose == null || _pose.IsSettled);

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

			if (clips != null)
			{
				_feet = AddFeet(clips);
				mover.TurnTracks = degrees => clips.TrackOf(TurnClips.KeyFor(degrees));
			}

			_actorRenderers = GetComponentsInChildren<Renderer>(true);
			_actorRendererEnabled = new bool[_actorRenderers.Length];

			for (int index = 0; index < _actorRenderers.Length; index++)
			{
				_actorRendererEnabled[index] = _actorRenderers[index] != null && _actorRenderers[index].enabled;
			}

			gameObject.name = character.Id;
		}

		private FootPlanter AddFeet(CharacterClipPlayer clips)
		{
			FootPlanter feet = clips.gameObject.AddComponent<FootPlanter>();
			feet.Attach(transform);

			return feet;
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
				_actions.SocialActionResolved -= OnSocialActionResolved;
			}

			_routeProvider?.UnregisterActor(_character.Id, _mover);

			_actions = actions ?? throw new ArgumentNullException(nameof(actions));
			_objects = objects ?? throw new ArgumentNullException(nameof(objects));
			_runner = runner ?? throw new ArgumentNullException(nameof(runner));
			_routeProvider = routeProvider ?? throw new ArgumentNullException(nameof(routeProvider));
			_interactionPointRegistry = interactionPointRegistry ?? throw new ArgumentNullException(nameof(interactionPointRegistry));
			_routeProvider.RegisterActor(_character.Id, _mover);
			_actions.ExecutionChanged += OnExecutionChanged;
			_actions.SocialActionResolved += OnSocialActionResolved;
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
			_mover.SetCatchUp(CatchUpFactor());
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
				AdvancePose(timeScale);
				BeginAwaitedPose();
				AdvanceStroll();
				FacePartner(timeScale);
				UpdateLocomotionClip();
				GuideFeet();
			}
		}

		private void GuideFeet()
		{
			if (_feet != null)
			{
				_feet.Follow(_swim != null ? FootRule.Free() : _pose?.Feet);
			}
		}

		private float CatchUpFactor()
		{
			if (CurrentExecution?.Route == null || !_mover.IsTravelling || !_awaitsPose && CurrentExecution.Stage != ActionStage.Approach)
			{
				return 1f;
			}

			TravelRoute route = CurrentExecution.Route;
			float expected = _awaitsPose ? 0f : Mathf.Max(0, route.DurationTicks - CurrentExecution.StageTicks) * route.SpeedUnitsPerTick;
			_mover.CopyRoute(_remainingRoute);

			return GaitRules.CatchUp(GaitRules.LengthOf(_remainingRoute), expected);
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

		private void FacePartner(float timeScale)
		{
			if (CurrentExecution == null || CurrentExecution.Stage != ActionStage.Perform || _awaitsPose
				|| !SocialActionHandler.IsConversationActionId(CurrentExecution.Command.ActionId)
				|| !_routeProvider.TryGetActor(CurrentExecution.Command.TargetId, out CharacterMover partner))
			{
				return;
			}

			float degrees = PartnerTurnSpeed * Time.deltaTime * timeScale;
			TurnToward(_mover, partner.transform.position, degrees);
			TurnToward(partner, transform.position, degrees);
		}

		private static void TurnToward(CharacterMover mover, Vector3 point, float degrees)
		{
			Vector3 direction = point - mover.transform.position;
			direction.y = 0f;

			if (mover.IsMoving || mover.IsSuspended || direction.sqrMagnitude < Mathf.Epsilon)
			{
				return;
			}

			mover.transform.rotation = Quaternion.RotateTowards(mover.transform.rotation, Quaternion.LookRotation(direction), degrees);
		}

		private void AdvanceStroll()
		{
			if (_pendingStroll.HasValue && !_isAtPose && !_isExitingPose)
			{
				StrollTo(_pendingStroll.Value);
			}

			if (CurrentExecution?.Stage != ActionStage.Approach && !_awaitsPose && _mover.Status == MoveStatus.Arrived)
			{
				_mover.Stop();
			}

			if (_isStrolling && !_mover.IsMoving)
			{
				_isStrolling = false;
			}
		}

		private void OnSocialActionResolved(SocialActionResult result)
		{
			if (_character != null && ConversationRules.IsRefusedBy(result, _character.Id))
			{
				_refusalSeconds = RefusalSeconds;
			}
		}

		private string GestureKey()
		{
			if (_refusalSeconds > 0f)
			{
				_refusalSeconds -= Time.deltaTime * _runner.TimeScale;

				return ConversationRules.RefuseKey;
			}

			ActionExecution conversation = _actions.ConversationOf(_character.Id);

			return conversation == null ? null : ConversationRules.GestureOf(conversation, _character.Id);
		}

		private void UpdateLocomotionClip()
		{
			if (_clips == null || _isAtPose || _isExitingPose)
			{
				_idleSeconds = 0f;

				return;
			}

			if (!_mover.IsMoving || _mover.IsWaiting)
			{
				string gesture = GestureKey();

				if (gesture != null && _clips.Has(gesture))
				{
					_idleSeconds = 0f;
					ShowClip(gesture, GestureFade);

					return;
				}

				AdvanceIdle();

				return;
			}

			_idleSeconds = 0f;
			string key = _mover.IsTurning ? TurnClips.KeyFor(_mover.TurnDegrees) : _mover.Gait == Gait.Jog ? CharacterClipPlayer.JogKey : CharacterClipPlayer.WalkKey;
			ShowClip(key, CharacterClipPlayer.DefaultFade);

			if (_clips.CurrentKey == key)
			{
				_clips.SetRate(_mover.IsTurning ? _mover.TurnPlayback : GaitRules.PlaybackRate(_mover.Speed, _clips.TrackOf(key).Speed));
			}
		}

		private void AdvanceIdle()
		{
			_idleSeconds += Time.deltaTime;

			if (_idleSeconds < RestlessAfterSeconds)
			{
				if (Array.IndexOf(IdleVariations, _clips.CurrentKey) < 0)
				{
					ShowClip(CharacterClipPlayer.IdleKey, CharacterClipPlayer.DefaultFade);
				}

				return;
			}

			_idleSeconds = 0f;
			string variation = IdleVariations[_idleTurn % IdleVariations.Length];
			_idleTurn++;

			if (_clips.Has(variation))
			{
				_clips.PlayThen(variation, CharacterClipPlayer.IdleKey);
			}
		}

		private void ShowClip(string key, float fade)
		{
			if (_clips != null && _clips.CurrentKey != key && _clips.Has(key))
			{
				_clips.Play(key, fade);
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
				_actions.SocialActionResolved -= OnSocialActionResolved;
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
				_awaitsPose = false;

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
				else if (SocialActionHandler.IsConversationActionId(execution.Command.ActionId) && execution.Route != null)
				{
					approachPosition = ToVector3(execution.Route.Destination);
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

				return;
			}

			if (execution.Stage == ActionStage.Perform)
			{
				if (_awaitsPose)
				{

					return;
				}

				if (!initialSync && (_mover.IsMoving || WalkToApproach(execution)))
				{
					AwaitPose(execution);

					return;
				}

				BeginPose(execution, initialSync);
			}
			else if (execution.Stage == ActionStage.Finished)
			{
				FinishPose(execution.Outcome == ActionOutcome.Completed);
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
			string poseKey = PoseKeyOf(_interactionPoint, execution.Command.ActionId);
			SeatSlide.TryUse(_interactionPoint, out _slide, out SeatPull pull);
			_pose = new PoseMotion(PoseOf(transform), new Pose(_interactionPoint.ApproachPosition, _interactionPoint.ApproachRotation),
				new Pose(_interactionPoint.AnchorPosition, _interactionPoint.AnchorRotation), poseKey, ResolveLoopKey(poseKey), TrackOf, resume, pull);
			_isAtPose = true;
			ShowPose();
		}

		private bool WalkToApproach(ActionExecution execution)
		{
			if (_mover.IsSuspended || !_interactionPointRegistry.TryGet(execution.Command.TargetId, execution.Command.SlotId, out InteractionPoint point))
			{

				return false;
			}

			return Vector3.Distance(transform.position, point.ApproachPosition) > ApproachReach && _mover.TryMoveTo(point.ApproachPosition);
		}

		private void AwaitPose(ActionExecution execution)
		{
			_awaitsPose = true;

			if (_actions.RequestVisualExitReservation(execution.ExecutionId))
			{
				_visualExitExecutionId = execution.ExecutionId;
			}
		}

		private void BeginAwaitedPose()
		{
			if (!_awaitsPose || _mover.Status == MoveStatus.Moving)
			{

				return;
			}

			_awaitsPose = false;

			if (CurrentExecution != null && CurrentExecution.Stage == ActionStage.Perform)
			{
				BeginPose(CurrentExecution, false);
			}
		}

		private void AdvancePose(float timeScale)
		{
			if (_pose == null)
			{

				return;
			}

			_pose.Advance(Time.deltaTime * timeScale);
			ShowPose();

			if (!_pose.IsDone)
			{

				return;
			}

			_pose = null;

			if (!_mover.Resume(transform.position, transform.rotation))
			{
				Debug.LogError("Character '" + _character.Id + "' could not return to the navigation mesh after its action.", this);
			}

			CompleteVisualExit();
			SyncExecution(_actions.CurrentOf(_character.Id), false);
		}

		private void ShowPose()
		{
			transform.SetPositionAndRotation(_pose.Current.position, _pose.Current.rotation);
			ShowClip(_pose.ClipKey, _pose.Fade);

			if (_slide != null)
			{
				_slide.Show(_pose.SeatOffset, _runner.TimeScale);
			}

			if (_clips != null && _clips.CurrentKey == _pose.ClipKey)
			{
				_clips.SetRate(_pose.Rate);
			}
		}

		private RootTrack TrackOf(string key)
		{
			return _clips == null ? null : _clips.TrackOf(key);
		}

		private static Pose PoseOf(Transform source)
		{
			return new Pose(source.position, source.rotation);
		}

		private void FinishPose(bool isCompleted)
		{
			_awaitsPose = false;

			if (!_isAtPose || _interactionPoint == null)
			{
				if (!isCompleted)
				{
					_mover.Stop();
				}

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

			_pose.Leave();
			_interactionPoint = null;
			_isAtPose = false;
			_isExitingPose = true;
			ShowPose();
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
			_pose = null;

			if (_slide != null)
			{
				_slide.Return();
			}

			_slide = null;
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