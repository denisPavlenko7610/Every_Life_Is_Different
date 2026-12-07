using UnityEngine;
using UnityEngine.AI;

namespace LifeSim.Interaction.Presentation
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

		public MoveStatus Status { get; private set; }

		public bool IsMoving => Status == MoveStatus.Moving;

		private void Awake()
		{
			_path = new NavMeshPath();

			if (_agent == null)
			{
				_agent = GetComponent<NavMeshAgent>();
			}
		}

		private void Update()
		{
			if (Status != MoveStatus.Moving || !_agent.enabled || !_agent.isOnNavMesh)
			{
				return;
			}

			if (!_agent.pathPending && _agent.remainingDistance <= _agent.stoppingDistance + _arriveTolerance)
			{
				Status = MoveStatus.Arrived;
			}
		}

		public bool TryMoveTo(Vector3 destination)
		{
			if (!_agent.enabled || !_agent.isOnNavMesh)
			{
				return false;
			}

			if (!NavMesh.SamplePosition(destination, out NavMeshHit hit, _sampleDistance, _agent.areaMask))
			{
				return false;
			}

			if (!_agent.CalculatePath(hit.position, _path) || _path.status != NavMeshPathStatus.PathComplete)
			{
				return false;
			}

			_agent.isStopped = false;
			_agent.SetPath(_path);
			Status = MoveStatus.Moving;

			return true;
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

		public void Resume(Vector3 position, Quaternion rotation)
		{
			transform.SetPositionAndRotation(position, rotation);
			_agent.enabled = true;
			_agent.Warp(position);
			Status = MoveStatus.Idle;
		}
	}
}
