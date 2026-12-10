using UnityEngine;
using UnityEngine.AI;
using LifeSim.Gameplay.Simulation;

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
		[SerializeField] private NavMeshAgent _agent;
		[SerializeField, Min(0.05f)] private float _sampleDistance = 0.6f;
		[SerializeField, Min(0.01f)] private float _arriveTolerance = 0.08f;

		private NavMeshPath _path;
		private float _baseSpeed;
		private float _baseAcceleration;
		private float _baseAngularSpeed;

		public MoveStatus Status { get; private set; }

		public bool IsMoving => Status == MoveStatus.Moving;

		public bool IsSuspended => _agent != null && !_agent.enabled;

		public float BaseSpeed => _baseSpeed;

		private void Awake()
		{
			_path = new NavMeshPath();

			if (_agent == null)
			{
				_agent = GetComponent<NavMeshAgent>();
			}

			_baseSpeed = _agent.speed;
			_baseAcceleration = _agent.acceleration;
			_baseAngularSpeed = _agent.angularSpeed;
		}

		private void Update()
		{
			if (Status != MoveStatus.Moving)
			{
				return;
			}

			if (!_agent.enabled || !_agent.isOnNavMesh)
			{
				Status = MoveStatus.Idle;

				return;
			}

			if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + _arriveTolerance)
			{
				Status = MoveStatus.Arrived;
			}
		}

		public void SetTimeScale(float scale)
		{
			_agent.speed = _baseSpeed * scale;
			_agent.acceleration = _baseAcceleration * Mathf.Max(1f, scale);
			_agent.angularSpeed = _baseAngularSpeed * Mathf.Max(1f, scale);

			if (IsMoving && _agent.enabled && _agent.isOnNavMesh && _agent.isStopped != (scale <= 0f))
			{
				_agent.isStopped = scale <= 0f;
			}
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

			if (_path == null || _agent == null || !_agent.enabled || !_agent.isOnNavMesh
				|| _baseSpeed <= 0f || float.IsNaN(_baseSpeed) || float.IsInfinity(_baseSpeed)
				|| !NavMesh.SamplePosition(ToVector3(origin), out NavMeshHit originHit, _sampleDistance, _agent.areaMask)
				|| !NavMesh.SamplePosition(ToVector3(destination), out NavMeshHit destinationHit, _sampleDistance, _agent.areaMask)
				|| !NavMesh.CalculatePath(originHit.position, destinationHit.position, _agent.areaMask, _path)
				|| _path.status != NavMeshPathStatus.PathComplete || _path.corners == null || _path.corners.Length == 0)
			{
				return false;
			}

			WorldPosition[] corners = new WorldPosition[_path.corners.Length];

			for (int index = 0; index < _path.corners.Length; index++)
			{
				Vector3 point = _path.corners[index];
				corners[index] = new WorldPosition(point.x, point.y, point.z);
			}

			route = new TravelRoute(corners, _baseSpeed);

			return true;
		}

		public bool TryMoveTo(Vector3 destination)
		{
			if (!_agent.enabled || !_agent.isOnNavMesh || !TryCalculatePath(destination))
			{
				return false;
			}

			_agent.isStopped = false;

			if (!_agent.SetPath(_path))
			{
				return false;
			}

			Status = MoveStatus.Moving;

			return true;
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
			transform.SetPositionAndRotation(position, rotation);
			_agent.enabled = true;
			Status = MoveStatus.Idle;

			return _agent.Warp(position) && _agent.isOnNavMesh;
		}
	}
}
