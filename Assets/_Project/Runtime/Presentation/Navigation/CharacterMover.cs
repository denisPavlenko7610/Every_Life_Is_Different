using System;
using System.Collections.Generic;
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
		public const float WaypointReach = 0.2f;

		private const float DefaultTurnSeconds = 0.6f;
		private const float FastestTurn = 300f;
		private const float TurnSmoothing = 0.16f;
		private const float LookAhead = 0.5f;
		private const float SteeringSpeed = 0.1f;
		private const float Acceleration = 4.5f;
		private const float StandingSpeed = 0.4f;
		private const float MeshLift = 0.035f;
		private const float SnapDistance = 0.12f;
		private const float CornerReach = 0.05f;

		[SerializeField] private NavMeshAgent _agent;
		[SerializeField, Min(0.05f)] private float _sampleDistance = 0.6f;
		[SerializeField, Min(0.01f)] private float _arriveTolerance = 0.08f;

		private NavMeshPath _path;
		private float _timeScale = 1f;
		private float _turnFrom;
		private float _turnProgress;
		private float _turnSeconds;
		private RootTrack _turnTrack;
		private PersonTraffic _traffic;
		private Leg _leg;
		private Vector3 _goal;
		private Vector3[] _corners = Array.Empty<Vector3>();
		private int _nextCorner;
		private float _throttle = 1f;
		private float _catchUp = 1f;
		private float _turnVelocity;

		private enum Leg
		{
			Direct,
			Detour,
			Aside,
			Hold
		}

		public MoveStatus Status { get; private set; }

		public Gait Gait { get; private set; }

		public float TurnDegrees { get; private set; }

		public float TurnPlayback => _turnTrack != null ? _turnTrack.Length / _turnSeconds : GaitRules.TurnRate;

		public bool IsTurning => Status == MoveStatus.Moving && TurnDegrees != 0f;

		public bool IsMoving => Status == MoveStatus.Moving;

		private bool IsSpedUp => _timeScale > 1f;

		public bool IsSuspended => _agent != null && !_agent.enabled;

		public float Speed => _timeScale > 0f ? _agent.velocity.magnitude / _timeScale : 0f;

		public Func<float, RootTrack> TurnTracks { get; set; }

		public bool IsWaiting => IsMoving && (_leg == Leg.Hold || _throttle <= 0f);

		public bool IsHolding => IsMoving && _leg == Leg.Hold;

		public bool IsYielding => IsMoving && (_leg == Leg.Hold || _leg == Leg.Aside);

		public bool IsTravelling => IsMoving && _leg != Leg.Hold && !IsSuspended;

		public Vector3 Position => transform.position;

		public Vector3 Goal => _goal;

		public float Radius => _agent.radius;

		public float TravelSpeed => GaitRules.SpeedOf(Gait) * _catchUp;

		public float MaximumFrameTravel => TravelSpeed * _timeScale * Time.maximumDeltaTime;

		public Vector3 Heading
		{
			get
			{
				if (!IsTravelling)
				{
					return transform.forward;
				}

				Vector3 direction = _agent.steeringTarget - transform.position;
				direction.y = 0f;

				return direction.sqrMagnitude < CornerReach * CornerReach ? transform.forward : direction.normalized;
			}
		}

		private void Awake()
		{
			_path = new NavMeshPath();

			if (_agent == null)
			{
				_agent = GetComponent<NavMeshAgent>();
			}

			_agent.baseOffset = -MeshLift;
			_agent.updateRotation = false;
			ApplyPace();
		}

		private void Update()
		{
			if (Status == MoveStatus.Idle && _agent.enabled && _timeScale > 0f)
			{
				_traffic?.MakeRoom(this, Time.deltaTime * _timeScale);
			}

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

			AdvanceLeg();

			if (IsMoving && _timeScale > 0f)
			{
				_traffic?.Advance(this, Time.deltaTime * _timeScale);
			}

			KeepToRoute();
			FaceRoute(Time.deltaTime * _timeScale);
		}

		private void FaceRoute(float seconds)
		{
			if (seconds <= 0f || !IsTravelling || IsTurning || _agent.velocity.magnitude < SteeringSpeed * _timeScale)
			{
				_turnVelocity = 0f;

				return;
			}

			Vector3 direction = RouteDirection();
			float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
			float turned = Mathf.SmoothDampAngle(transform.eulerAngles.y, yaw, ref _turnVelocity, TurnSmoothing, FastestTurn, seconds);
			transform.rotation = Quaternion.Euler(0f, turned, 0f);
		}

		private Vector3 RouteDirection()
		{
			Vector3 heading = Heading;
			Vector3 corner = _agent.steeringTarget;
			float distance = FlatDistance(corner, transform.position);

			if (distance >= LookAhead)
			{
				return heading;
			}

			for (int index = _nextCorner; index < _corners.Length - 1; index++)
			{
				if (FlatDistance(_corners[index], corner) > CornerReach)
				{
					continue;
				}

				Vector3 next = _corners[index + 1] - _corners[index];
				next.y = 0f;

				return next.sqrMagnitude < CornerReach * CornerReach ? heading : Vector3.Slerp(next.normalized, heading, 0.5f + distance / LookAhead * 0.5f);
			}

			return heading;
		}

		public void SetTimeScale(float scale)
		{
			_timeScale = scale;
			ApplyPace();

			if (scale > 0f)
			{
				LimitVelocity();
			}

			HoldOrRelease();
		}

		public void UseTraffic(PersonTraffic traffic)
		{
			_traffic = traffic;
			_throttle = 1f;
			_agent.obstacleAvoidanceType = traffic == null ? ObstacleAvoidanceType.HighQualityObstacleAvoidance : ObstacleAvoidanceType.NoObstacleAvoidance;
			ApplyPace();

			if (IsYielding)
			{
				ResumeTrip();
			}
		}

		public void SetThrottle(float throttle)
		{
			_throttle = Mathf.Clamp01(throttle);
			ApplyPace();

			LimitVelocity();
		}

		public void SetCatchUp(float factor)
		{
			if (Mathf.Approximately(_catchUp, factor))
			{
				return;
			}

			_catchUp = factor;
			ApplyPace();
			LimitVelocity();
		}

		private void KeepToRoute()
		{
			if (!IsSpedUp || !IsTravelling || _agent.pathPending || _agent.isStopped)
			{
				return;
			}

			ApplyPace();
			_agent.velocity = Heading * _agent.speed;
		}

		private float SpeedToCorner()
		{
			if (!IsSpedUp || !IsTravelling || !_agent.isOnNavMesh || !_agent.hasPath || Time.deltaTime <= 0f)
			{
				return float.PositiveInfinity;
			}

			return Mathf.Max(FlatDistance(_agent.steeringTarget, transform.position), CornerReach) / Time.deltaTime;
		}

		private void LimitVelocity()
		{
			if (_agent.enabled && _agent.isOnNavMesh && _agent.velocity.magnitude > _agent.speed)
			{
				_agent.velocity = Vector3.ClampMagnitude(_agent.velocity, _agent.speed);
			}
		}

		public void CopyRoute(List<Vector3> route)
		{
			route.Clear();
			route.Add(transform.position);

			if (!IsTravelling)
			{
				return;
			}

			while (_nextCorner < _corners.Length - 1 && FlatDistance(_corners[_nextCorner], _agent.steeringTarget) > CornerReach)
			{
				_nextCorner++;
			}

			for (int index = _nextCorner; index < _corners.Length; index++)
			{
				route.Add(_corners[index]);
			}
		}

		public bool TrySnap(Vector3 point, out Vector3 snapped)
		{
			bool isFound = NavMesh.SamplePosition(point, out NavMeshHit hit, SnapDistance, Filter());
			snapped = hit.position;

			return isFound;
		}

		public bool TryPlan(Vector3 from, Vector3 to, List<Vector3> route)
		{
			route.Clear();

			if (!NavMesh.SamplePosition(from, out NavMeshHit start, _sampleDistance, Filter())
				|| !NavMesh.SamplePosition(to, out NavMeshHit end, _sampleDistance, Filter())
				|| !NavMesh.CalculatePath(start.position, end.position, Filter(), _path) || _path.status != NavMeshPathStatus.PathComplete)
			{
				return false;
			}

			route.AddRange(_path.corners);

			return route.Count > 0;
		}

		public bool PlanTrip(List<Vector3> route)
		{
			return TryPlan(transform.position, _goal, route);
		}

		public void Hold()
		{
			_leg = Leg.Hold;
			_throttle = 1f;
			ApplyPace();
			_agent.velocity = Vector3.zero;
			HoldOrRelease();
		}

		public bool StepAside(Vector3 spot)
		{
			return TryTakeLeg(Leg.Aside, spot);
		}

		public bool DetourBy(Vector3 waypoint)
		{
			return TryTakeLeg(Leg.Detour, waypoint);
		}

		public void ResumeTrip()
		{
			if (!TryTakeLeg(Leg.Direct, _goal))
			{
				Stop();
			}
		}

		public void SettleHere()
		{
			Hold();
			_leg = Leg.Direct;
			Status = MoveStatus.Arrived;
		}

		private void AdvanceLeg()
		{
			if (_leg == Leg.Hold || _agent.pathPending)
			{
				return;
			}

			float reach = _leg == Leg.Detour ? Mathf.Max(WaypointReach, _agent.speed * Time.deltaTime) : _agent.stoppingDistance + _arriveTolerance;

			if (_agent.remainingDistance > reach)
			{
				return;
			}

			switch (_leg)
			{
				case Leg.Direct:
					Status = MoveStatus.Arrived;
					break;
				case Leg.Detour:
					ResumeTrip();
					break;
				case Leg.Aside:
					Hold();
					break;
			}
		}

		private bool TryTakeLeg(Leg leg, Vector3 destination)
		{
			if (!_agent.enabled || !_agent.isOnNavMesh || !TryCalculatePath(destination) || !FollowPath())
			{
				return false;
			}

			_leg = leg;
			_agent.autoBraking = leg != Leg.Detour;
			HoldOrRelease();

			return true;
		}

		private bool FollowPath()
		{
			Vector3[] corners = _path.corners;

			if (!_agent.SetPath(_path))
			{
				return false;
			}

			_corners = corners;
			_nextCorner = Mathf.Min(1, corners.Length);

			return true;
		}

		private NavMeshQueryFilter Filter()
		{
			return new NavMeshQueryFilter { agentTypeID = _agent.agentTypeID, areaMask = _agent.areaMask };
		}

		private static float FlatDistance(Vector3 first, Vector3 second)
		{
			return new Vector2(first.x - second.x, first.z - second.z).magnitude;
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

			if (!FollowPath())
			{
				return false;
			}

			_goal = destination;
			_leg = Leg.Direct;
			_throttle = 1f;
			_agent.autoBraking = true;
			_traffic?.Forget(this);
			Status = MoveStatus.Moving;
			Gait = GaitRules.GaitFor(GaitRules.LengthOf(corners));
			ApplyPace();
			float turn = corners.Length > 1 ? GaitRules.TurnToward(transform.forward, corners[1] - transform.position) : 0f;

			if (isStanding && Mathf.Abs(turn) > GaitRules.TurnInPlaceDegrees)
			{
				BeginTurn(turn);
			}

			HoldOrRelease();

			if (_timeScale > 0f && !IsTurning)
			{
				_traffic?.BrakeBeforeMoving(this);
			}

			return true;
		}

		private void BeginTurn(float degrees)
		{
			_turnTrack = TurnTracks?.Invoke(degrees);
			_turnSeconds = _turnTrack != null && _turnTrack.Length > 0f ? GaitRules.TurnSeconds(_turnTrack.Length, degrees) : DefaultTurnSeconds;
			_turnFrom = transform.eulerAngles.y;
			_turnProgress = 0f;
			TurnDegrees = degrees;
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
				_traffic?.BrakeBeforeMoving(this);
			}
		}

		private void EndTurn()
		{
			TurnDegrees = 0f;
			_turnTrack = null;
		}

		private void HoldOrRelease()
		{
			bool isHeld = _timeScale <= 0f || IsTurning || _leg == Leg.Hold;

			if (IsMoving && _agent.enabled && _agent.isOnNavMesh && _agent.isStopped != isHeld)
			{
				_agent.isStopped = isHeld;
			}
		}

		private void ApplyPace()
		{
			_agent.speed = Mathf.Min(TravelSpeed * _timeScale * _throttle, SpeedToCorner());
			_agent.acceleration = Acceleration * Mathf.Max(1f, _timeScale * _timeScale);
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
			_leg = Leg.Direct;
			_throttle = 1f;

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
