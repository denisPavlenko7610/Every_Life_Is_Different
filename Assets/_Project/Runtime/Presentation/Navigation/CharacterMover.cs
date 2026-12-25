using System;
using LifeSim.Gameplay.Simulation;
using LifeSim.Presentation.Animation;
using UnityEngine;
using UnityEngine.AI;

namespace LifeSim.Presentation.Navigation
{
	public enum MoveStatus
	{
		Idle,
		Moving,
		Arrived
	}

	[RequireComponent(typeof(NavMeshAgent))]
	[DisallowMultipleComponent]
	public sealed class CharacterMover : MonoBehaviour
	{
		private const float DefaultTurnSeconds = 0.6f;
		private const float SteeringDegreesPerSecond = 420f;
		private const float Acceleration = 6f;
		private const float StandingSpeed = 0.4f;
		private const float MeshLift = 0.035f;

		[SerializeField] private NavMeshAgent _agent;
		[SerializeField, Min(0.05f)] private float _sampleDistance = 0.6f;
		[SerializeField, Min(0.01f)] private float _arriveTolerance = 0.08f;

		private NavMeshPath _path;
		private float _timeScale = 1f;
		private float _turnFrom;
		private float _turnProgress;
		private float _turnSeconds;
		private RootTrack _turnTrack;

		public MoveStatus Status { get; private set; }

		public Gait Gait { get; private set; }

		public float TurnDegrees { get; private set; }

		public bool IsTurning => Status == MoveStatus.Moving && TurnDegrees != 0f;

		public bool IsMoving => Status == MoveStatus.Moving;

		public bool IsSuspended => _agent != null && !_agent.enabled;

		public float Speed => _timeScale > 0f ? _agent.velocity.magnitude / _timeScale : 0f;

		public Func<float, RootTrack> TurnTracks { get; set; }

		private void Awake()
		{
			_path = new NavMeshPath();

			if (_agent == null)
			{
				_agent = GetComponent<NavMeshAgent>();
			}

			_agent.baseOffset = -MeshLift;
			ApplyPace();
		}

		private void Update()
		{
			if (Status != MoveStatus.Moving)
			{
				return;
			}

			if (!_agent.enabled || !_agent.isOnNavMesh)
			{
				EndTurn();
				Status = MoveStatus.Idle;

				return;
			}

			if (IsTurning)
			{
				AdvanceTurn();

				return;
			}

			if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + _arriveTolerance)
			{
				Status = MoveStatus.Arrived;
			}
		}

		public void SetTimeScale(float scale)
		{
			_timeScale = scale;
			ApplyPace();
			HoldOrRelease();
		}

		public bool CanReach(Vector3 destination)
		{
			if (IsSuspended)
			{
				return true;
			}

			return _agent.isOnNavMesh && TryCalculatePath(destination);
		}

		public bool TryCreateTravelRoute(WorldPosition origin, WorldPosition destination, out TravelRoute route)
		{
			route = null;

			if (_path == null || _agent == null || !IsSuspended && !_agent.isOnNavMesh
				|| !NavMesh.SamplePosition(ToVector3(origin), out NavMeshHit originHit, _sampleDistance, _agent.areaMask)
				|| !NavMesh.SamplePosition(ToVector3(destination), out NavMeshHit destinationHit, _sampleDistance, _agent.areaMask)
				|| !NavMesh.CalculatePath(originHit.position, destinationHit.position, _agent.areaMask, _path)
				|| _path.status != NavMeshPathStatus.PathComplete || _path.corners == null || _path.corners.Length == 0)
			{
				return false;
			}

			Vector3[] path = _path.corners;
			WorldPosition[] corners = new WorldPosition[path.Length];

			for (int index = 0; index < path.Length; index++)
			{
				Vector3 point = path[index];
				corners[index] = new WorldPosition(point.x, point.y, point.z);
			}

			route = new TravelRoute(corners, GaitRules.UnitsPerTick(GaitRules.GaitFor(GaitRules.LengthOf(path))));

			return true;
		}

		public bool TryMoveTo(Vector3 destination)
		{
			if (!_agent.enabled || !_agent.isOnNavMesh || !TryCalculatePath(destination))
			{
				return false;
			}

			Vector3[] corners = _path.corners;
			bool isStanding = Speed < StandingSpeed;
			EndTurn();
			_agent.isStopped = false;

			if (!_agent.SetPath(_path))
			{
				return false;
			}

			Status = MoveStatus.Moving;
			Gait = GaitRules.GaitFor(GaitRules.LengthOf(corners));
			ApplyPace();
			float turn = corners.Length > 1 ? GaitRules.TurnToward(transform.forward, corners[1] - transform.position) : 0f;

			if (isStanding && Mathf.Abs(turn) > GaitRules.TurnInPlaceDegrees)
			{
				BeginTurn(turn);
			}

			HoldOrRelease();

			return true;
		}

		private void BeginTurn(float degrees)
		{
			_turnTrack = TurnTracks?.Invoke(degrees);
			_turnSeconds = _turnTrack != null && _turnTrack.Length > 0f ? _turnTrack.Length / GaitRules.TurnRate : DefaultTurnSeconds;
			_turnFrom = transform.eulerAngles.y;
			_turnProgress = 0f;
			TurnDegrees = degrees;
			_agent.updateRotation = false;
		}

		private void AdvanceTurn()
		{
			_turnProgress = Mathf.Min(1f, _turnProgress + Time.deltaTime * _timeScale / _turnSeconds);
			float turned = _turnTrack != null ? _turnTrack.YawAt(_turnProgress) : RootTrack.Eased(_turnProgress);
			transform.rotation = Quaternion.Euler(0f, _turnFrom + TurnDegrees * turned, 0f);

			if (_turnProgress >= 1f)
			{
				EndTurn();
				HoldOrRelease();
			}
		}

		private void EndTurn()
		{
			TurnDegrees = 0f;
			_turnTrack = null;
			_agent.updateRotation = true;
		}

		private void HoldOrRelease()
		{
			bool isHeld = _timeScale <= 0f || IsTurning;

			if (IsMoving && _agent.enabled && _agent.isOnNavMesh && _agent.isStopped != isHeld)
			{
				_agent.isStopped = isHeld;
			}
		}

		private void ApplyPace()
		{
			_agent.speed = GaitRules.SpeedOf(Gait) * _timeScale;
			_agent.acceleration = Acceleration * Mathf.Max(1f, _timeScale * _timeScale);
			_agent.angularSpeed = SteeringDegreesPerSecond * Mathf.Max(1f, _timeScale);
		}

		private bool TryCalculatePath(Vector3 destination)
		{
			return NavMesh.SamplePosition(destination, out NavMeshHit hit, _sampleDistance, _agent.areaMask)
				&& _agent.CalculatePath(hit.position, _path)
				&& _path.status == NavMeshPathStatus.PathComplete;
		}

		private static Vector3 ToVector3(WorldPosition position)
		{
			return new Vector3(position.X, position.Y, position.Z);
		}

		public void Stop()
		{
			EndTurn();

			if (_agent.enabled && _agent.isOnNavMesh)
			{
				_agent.ResetPath();
			}

			Status = MoveStatus.Idle;
		}

		public void Suspend()
		{
			Stop();
			_agent.enabled = false;
		}

		public bool Resume(Vector3 position, Quaternion rotation)
		{
			EndTurn();
			transform.SetPositionAndRotation(position, rotation);
			_agent.enabled = true;
			Status = MoveStatus.Idle;

			return _agent.Warp(position) && _agent.isOnNavMesh;
		}
	}
}
