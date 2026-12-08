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
		}

		public bool CanReach(Vector3 destination)
		{
			if (IsSuspended)
			{
				return true;
			}

			return _agent.isOnNavMesh && TryCalculatePath(destination);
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
