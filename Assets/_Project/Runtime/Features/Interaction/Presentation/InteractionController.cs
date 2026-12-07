using LifeSim.Application.Ticks;
using LifeSim.Interaction.Application;
using LifeSim.Interaction.Content;
using LifeSim.Interaction.Domain;
using UnityEngine;
using VContainer;

namespace LifeSim.Interaction.Presentation
{
	[DisallowMultipleComponent]
	public sealed class InteractionController : MonoBehaviour
	{
		[SerializeField] private string _actorId = "actor.a";
		[SerializeField] private CharacterMover _mover;
		[SerializeField] private CharacterClipPlayer _clips;
		[SerializeField] private InteractionHudView _hud;
		[SerializeField] private InteractionPoint[] _points;
		[SerializeField, Min(0.05f)] private float _transitionSeconds = 0.6f;

		private ActionService _service;
		private FixedTickAccumulator _ticks;
		private VisualState _visualState = VisualState.Standing;
		private InteractionPoint _trackedPoint;
		private InteractionPoint _posePoint;
		private bool _hasGoal;
		private bool _goalIsApproach;
		private Vector3 _goal;
		private Vector3 _blendFromPosition;
		private Quaternion _blendFromRotation;
		private Vector3 _blendToPosition;
		private Quaternion _blendToRotation;
		private float _blendTime;

		public string ActorId => _actorId;

		public bool IsPosed => _visualState == VisualState.Posed;

		public string VisualStateName => _visualState.ToString();

		private enum VisualState
		{
			Standing,
			Entering,
			Posed,
			Exiting
		}

		[Inject]
		public void Construct(ActionService service, FixedTickAccumulator ticks)
		{
			if (_service != null)
			{
				_service.ExecutionChanged -= OnExecutionChanged;
			}

			_service = service;
			_ticks = ticks;
			_service.ExecutionChanged += OnExecutionChanged;
		}

		private void OnEnable()
		{
			_hud.ActionChosen += OnActionChosen;
			_hud.CancelRequested += OnCancelRequested;
		}

		private void OnDisable()
		{
			_hud.ActionChosen -= OnActionChosen;
			_hud.CancelRequested -= OnCancelRequested;
		}

		private void OnDestroy()
		{
			if (_service != null)
			{
				_service.ExecutionChanged -= OnExecutionChanged;
			}
		}

		private void Update()
		{
			if (_service == null)
			{
				return;
			}

			float deltaTime = Time.deltaTime;
			_service.Advance(_ticks.Advance(deltaTime));
			PollArrival();
			UpdateBlend(deltaTime);
			TryBeginWalk();
			UpdateLocomotionClip();
		}

		public void RequestMove(Vector3 destination)
		{
			_service.Cancel(_actorId);
			_hasGoal = true;
			_goalIsApproach = false;
			_goal = destination;
		}

		public void RequestAction(InteractionPoint point, ActionDefinitionAsset action)
		{
			ActionCommand command = new ActionCommand(_actorId, point.TargetId, point.SlotId, action.Id);
			SubmitResult result = _service.Submit(command, action.ToDefinition());

			if (!result.Started)
			{
				_hud.ShowToast(ActionMessages.KeyFor(result.Failure));
			}
		}

		public void CancelCurrent()
		{
			_service.Cancel(_actorId);
		}

		private void OnActionChosen(InteractionPoint point, ActionDefinitionAsset action)
		{
			RequestAction(point, action);
		}

		private void OnCancelRequested()
		{
			CancelCurrent();
		}

		private void OnExecutionChanged(ActionExecution execution)
		{
			if (execution.Command.ActorId != _actorId)
			{
				return;
			}

			switch (execution.Stage)
			{
				case ActionStage.Approach:
					_trackedPoint = FindPoint(execution.Command.TargetId);
					_hasGoal = true;
					_goalIsApproach = true;
					_goal = _trackedPoint.ApproachPosition;
					break;
				case ActionStage.Perform:
					BeginEnter(execution);
					break;
				case ActionStage.Finished:
					BeginFinish();
					break;
			}
		}

		private void PollArrival()
		{
			if (_mover.Status != MoveStatus.Arrived)
			{
				return;
			}

			_mover.Stop();
			ActionExecution current = _service.CurrentOf(_actorId);

			if (current != null && current.Stage == ActionStage.Approach)
			{
				_service.NotifyArrived(_actorId);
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
				_service.NotifyUnreachable(_actorId);
			}
			else
			{
				_hud.ShowToast(ActionMessages.UnreachableKey);
			}
		}

		private void BeginEnter(ActionExecution execution)
		{
			_posePoint = _trackedPoint;
			_mover.Suspend();
			BeginBlend(_posePoint.AnchorPosition, _posePoint.AnchorRotation);
			_visualState = VisualState.Entering;
			_clips.Play(execution.Definition.PoseKey);
		}

		private void BeginFinish()
		{
			_hasGoal = _hasGoal && !_goalIsApproach;

			if (_visualState == VisualState.Entering || _visualState == VisualState.Posed)
			{
				BeginBlend(_posePoint.ApproachPosition, _posePoint.ApproachRotation);
				_visualState = VisualState.Exiting;
				_clips.Play(CharacterClipPlayer.IdleKey);

				return;
			}

			if (_visualState == VisualState.Standing)
			{
				_mover.Stop();
			}
		}

		private void BeginBlend(Vector3 position, Quaternion rotation)
		{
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

			_blendTime = Mathf.Min(1f, _blendTime + deltaTime / _transitionSeconds);
			float eased = Mathf.SmoothStep(0f, 1f, _blendTime);
			transform.SetPositionAndRotation(Vector3.Lerp(_blendFromPosition, _blendToPosition, eased), Quaternion.Slerp(_blendFromRotation, _blendToRotation, eased));

			if (_blendTime < 1f)
			{
				return;
			}

			if (_visualState == VisualState.Entering)
			{
				_visualState = VisualState.Posed;

				return;
			}

			_mover.Resume(_blendToPosition, _blendToRotation);
			_visualState = VisualState.Standing;
			_posePoint = null;
		}

		private void UpdateLocomotionClip()
		{
			if (_visualState != VisualState.Standing)
			{
				return;
			}

			_clips.Play(_mover.IsMoving ? CharacterClipPlayer.WalkKey : CharacterClipPlayer.IdleKey);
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
