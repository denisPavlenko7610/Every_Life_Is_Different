using System;
using System.Collections.Generic;
using UnityEngine;

namespace LifeSim.Presentation.Navigation
{
	public sealed class PersonTraffic
	{
		private const float DecisionSeconds = 0.1f;
		private const float HorizonSeconds = 1.8f;
		private const float NoticeDistance = 9f;
		private const float ClearLookAhead = 6f;
		private const float CrowdedLookAhead = 1f;
		private const float NoticeMargin = 0.06f;
		private const float PlanMargin = 0.14f;
		private const float TouchMargin = 0.02f;
		private const float CrowdedMargin = 0.1f;
		private const float BrakeDistance = 0.4f;
		private const float SharedSpotShare = 0.5f;
		private const float SameWayDot = 0.5f;
		private const float BlockedLimitSeconds = 2.5f;
		private const float WaitLimitSeconds = 8f;
		private const float LongestPatienceStep = DecisionSeconds;
		private const float RingStep = 0.35f;
		private const int RingCount = 7;
		private const int DirectionCount = 16;
		private const int DetourRingCount = 3;
		private const float DetourRingStep = 0.25f;
		private const float PassingLaneStep = 0.2f;
		private const int PassingLaneCount = 4;
		private const float PassingPoint = 0.4f;

		private readonly List<CharacterMover> _people = new List<CharacterMover>();
		private readonly Dictionary<CharacterMover, Manners> _manners = new Dictionary<CharacterMover, Manners>();
		private readonly List<Vector3> _ownRoute = new List<Vector3>();
		private readonly List<Vector3> _otherRoute = new List<Vector3>();
		private readonly List<Vector3> _plan = new List<Vector3>();
		private readonly List<Vector3> _secondLeg = new List<Vector3>();
		private readonly Vector3[] _spot = new Vector3[1];

		public void Join(CharacterMover mover)
		{
			if (mover == null)
			{
				throw new ArgumentNullException(nameof(mover));
			}

			if (_manners.ContainsKey(mover))
			{
				return;
			}

			_people.Add(mover);
			_manners.Add(mover, new Manners());
			mover.UseTraffic(this);
		}

		public void Leave(CharacterMover mover)
		{
			if (ReferenceEquals(mover, null) || !_manners.Remove(mover))
			{
				return;
			}

			_people.Remove(mover);

			foreach (Manners manners in _manners.Values)
			{
				manners.Ignored.Remove(mover);
			}

			if (mover != null)
			{
				mover.UseTraffic(null);
			}
		}

		public void Forget(CharacterMover mover)
		{
			if (_manners.TryGetValue(mover, out Manners manners))
			{
				manners.Reset();
			}
		}

		public void Advance(CharacterMover mover, float seconds)
		{
			if (!_manners.TryGetValue(mover, out Manners manners))
			{
				return;
			}

			ForgetPassedPeople(mover, manners);
			manners.DecisionIn -= seconds;
			manners.Step = Mathf.Max(seconds, DecisionSeconds);

			manners.Waited = mover.IsYielding ? manners.Waited + Mathf.Min(seconds, LongestPatienceStep) : 0f;

			if (manners.DecisionIn <= 0f)
			{
				manners.DecisionIn = DecisionSeconds;
				Decide(mover, manners);
			}

			if (!mover.IsHolding)
			{
				Brake(mover, manners, seconds);
			}
		}

		public void BrakeBeforeMoving(CharacterMover mover)
		{
			if (_manners.TryGetValue(mover, out Manners manners))
			{
				Brake(mover, manners, 0f);
			}
		}

		public void MakeRoom(CharacterMover mover, float seconds)
		{
			if (!_manners.TryGetValue(mover, out Manners manners))
			{
				return;
			}

			manners.DecisionIn -= seconds;

			if (manners.DecisionIn > 0f)
			{
				return;
			}

			manners.DecisionIn = DecisionSeconds;

			foreach (CharacterMover other in _people)
			{
				if (!IsPresent(mover, other) || other.IsTravelling
					|| TrafficRules.Separation(mover.Position, other.Position) >= ContactOf(mover, other) - CrowdedMargin)
				{
					continue;
				}

				if (other.IsSuspended || _manners[other].CannotYield || _people.IndexOf(mover) > _people.IndexOf(other))
				{
					manners.CannotYield = !TryStepAside(mover);

					return;
				}
			}

			manners.CannotYield = false;
		}

		private void Decide(CharacterMover mover, Manners manners)
		{
			if (mover.IsYielding)
			{
				DecideWhileYielding(mover, manners);

				return;
			}

			mover.CopyRoute(_ownRoute);
			bool isMeeting = false;

			foreach (CharacterMover other in _people)
			{
				if (!IsRelevant(mover, manners, other) || !other.IsTravelling || other.IsYielding || !WillMeet(mover, other) || IsSameWay(mover, other))
				{
					continue;
				}

				isMeeting = true;

				if (!MustYield(mover, manners, other))
				{
					continue;
				}

				if (TryPassBy(mover, manners, other) || TryStepAside(mover))
				{
					return;
				}

				manners.CannotYield = true;
			}

			manners.CannotYield &= isMeeting;

			foreach (CharacterMover other in _people)
			{
				if (IsRelevant(mover, manners, other) && !other.IsTravelling && WillMeet(mover, other) && PassStanding(mover, manners, other))
				{
					return;
				}
			}
		}

		private void DecideWhileYielding(CharacterMover mover, Manners manners)
		{
			if (!mover.IsHolding)
			{
				return;
			}

			if (manners.Waited > WaitLimitSeconds || !mover.PlanTrip(_ownRoute) || !MeetsTraveller(mover, manners))
			{
				manners.Waited = 0f;
				mover.ResumeTrip();

				return;
			}

			_ownRoute.Clear();
			_ownRoute.Add(mover.Position);

			if (MeetsTraveller(mover, manners))
			{
				TryStepAside(mover);
			}
		}

		private bool MeetsTraveller(CharacterMover mover, Manners manners)
		{
			foreach (CharacterMover other in _people)
			{
				if (IsRelevant(mover, manners, other) && other.IsTravelling && !other.IsYielding && WillMeet(mover, other))
				{
					return true;
				}
			}

			return false;
		}

		private bool PassStanding(CharacterMover mover, Manners manners, CharacterMover other)
		{
			float contact = ContactOf(mover, other);
			float goalGap = TrafficRules.Separation(other.Position, mover.Goal);
			bool isAtGoal = goalGap < contact + NoticeMargin;

			if (other.IsSuspended && goalGap < contact * SharedSpotShare)
			{
				return false;
			}

			if (isAtGoal && other.IsSuspended && PassesStanding(mover, manners, _ownRoute))
			{
				return false;
			}

			if ((!isAtGoal || other.IsSuspended) && TryDetour(mover, manners, other))
			{
				return true;
			}

			if (other.IsSuspended || !other.IsHolding && !TryStepAside(other))
			{
				manners.Ignored.Add(other);
			}

			return false;
		}

		private bool MustYield(CharacterMover mover, Manners manners, CharacterMover other)
		{
			bool otherCannotYield = _manners[other].CannotYield;

			if (manners.CannotYield != otherCannotYield)
			{
				return otherCannotYield;
			}

			return !manners.CannotYield && _people.IndexOf(mover) > _people.IndexOf(other);
		}

		private bool TryStepAside(CharacterMover mover, float lookAhead = ClearLookAhead)
		{
			if (IsClearSpot(mover, mover.Position, lookAhead))
			{
				if (mover.IsTravelling)
				{
					mover.Hold();
				}

				return true;
			}

			for (int ring = 1; ring <= RingCount; ring++)
			{
				float bestLength = float.PositiveInfinity;
				Vector3 best = default;

				for (int direction = 0; direction < DirectionCount; direction++)
				{
					Vector3 candidate = mover.Position + Direction(direction) * (RingStep * ring);

					if (!mover.TrySnap(candidate, out Vector3 spot) || !IsClearSpot(mover, spot, lookAhead) || !mover.TryPlan(mover.Position, spot, _plan)
						|| CrossesTraveller(mover, _plan))
					{
						continue;
					}

					float length = LengthOf(_plan);

					if (length < bestLength)
					{
						bestLength = length;
						best = spot;
					}
				}

				if (bestLength < RingStep * ring * 2f)
				{
					return mover.IsMoving ? mover.StepAside(best) : mover.TryMoveTo(best);
				}
			}

			return false;
		}

		private bool TryPassBy(CharacterMover mover, Manners manners, CharacterMover other)
		{
			Vector3 ahead = mover.Heading;
			Vector3 right = Vector3.Cross(Vector3.up, ahead);
			Vector3 abreast = mover.Position + ahead * (TrafficRules.Separation(mover.Position, other.Position) * PassingPoint);
			float lane = ContactOf(mover, other) + PlanMargin;

			for (int index = 0; index < PassingLaneCount; index++)
			{
				float side = index % 2 == 0 ? 1f : -1f;
				Vector3 candidate = abreast + right * (side * (lane + PassingLaneStep * (index / 2)));

				if (!mover.TrySnap(candidate, out Vector3 spot) || !mover.TryPlan(mover.Position, spot, _plan) || !mover.TryPlan(spot, mover.Goal, _secondLeg))
				{
					continue;
				}

				_plan.AddRange(_secondLeg);

				if (!CrossesTraveller(mover, _plan) && PassesStanding(mover, manners, _plan) && mover.DetourBy(spot))
				{
					return true;
				}
			}

			return false;
		}

		private bool TryDetour(CharacterMover mover, Manners manners, CharacterMover blocker)
		{
			float bestLength = float.PositiveInfinity;
			Vector3 best = default;
			float contact = ContactOf(mover, blocker) + PlanMargin;

			for (int ring = 0; ring < DetourRingCount; ring++)
			{
				for (int direction = 0; direction < DirectionCount; direction++)
				{
					Vector3 candidate = blocker.Position + Direction(direction) * (contact + DetourRingStep * ring + TouchMargin);

					if (!mover.TrySnap(candidate, out Vector3 spot) || TrafficRules.Separation(mover.Position, spot) <= CharacterMover.WaypointReach
						|| !mover.TryPlan(mover.Position, spot, _plan) || !mover.TryPlan(spot, mover.Goal, _secondLeg))
					{
						continue;
					}

					float length = LengthOf(_plan) + LengthOf(_secondLeg);

					if (length < bestLength && PassesStanding(mover, manners, _plan) && PassesStanding(mover, manners, _secondLeg))
					{
						bestLength = length;
						best = spot;
					}
				}
			}

			return bestLength < float.PositiveInfinity && mover.DetourBy(best);
		}

		private bool PassesStanding(CharacterMover mover, Manners manners, List<Vector3> route)
		{
			foreach (CharacterMover other in _people)
			{
				if (!IsRelevant(mover, manners, other) || other.IsTravelling)
				{
					continue;
				}

				float contact = Mathf.Min(ContactOf(mover, other) + NoticeMargin, TrafficRules.Separation(mover.Position, other.Position));
				contact = Mathf.Min(contact, TrafficRules.Separation(mover.Goal, other.Position));

				if (TrafficRules.DistanceToRoute(route, other.Position, ClearLookAhead) < contact - TouchMargin)
				{
					return false;
				}
			}

			return true;
		}

		private bool IsClearSpot(CharacterMover mover, Vector3 spot, float lookAhead)
		{
			foreach (CharacterMover other in _people)
			{
				if (!IsPresent(mover, other))
				{
					continue;
				}

				float contact = ContactOf(mover, other) + PlanMargin;

				if (TrafficRules.Separation(spot, other.Position) < contact)
				{
					return false;
				}

				if (other.IsTravelling)
				{
					other.CopyRoute(_otherRoute);

					if (TrafficRules.DistanceToRoute(_otherRoute, spot, lookAhead) < contact)
					{
						return false;
					}
				}
			}

			return true;
		}

		private bool CrossesTraveller(CharacterMover mover, List<Vector3> route)
		{
			foreach (CharacterMover other in _people)
			{
				if (!IsPresent(mover, other))
				{
					continue;
				}

				CopyRouteOf(other);

				if (TrafficRules.WillMeet(route, mover.TravelSpeed, _otherRoute, other.TravelSpeed, HorizonSeconds, ContactOf(mover, other) + TouchMargin))
				{
					return true;
				}
			}

			return false;
		}

		private bool WillMeet(CharacterMover mover, CharacterMover other)
		{
			CopyRouteOf(other);

			return TrafficRules.WillMeet(_ownRoute, mover.TravelSpeed, _otherRoute, other.TravelSpeed, HorizonSeconds, ContactOf(mover, other) + NoticeMargin);
		}

		private void CopyRouteOf(CharacterMover other)
		{
			if (other.IsTravelling)
			{
				other.CopyRoute(_otherRoute);

				return;
			}

			_spot[0] = other.Position;
			_otherRoute.Clear();
			_otherRoute.AddRange(_spot);
		}

		private void Brake(CharacterMover mover, Manners manners, float seconds)
		{
			CharacterMover blocker = null;
			float nearest = float.PositiveInfinity;
			float goalThrottle = 1f;

			foreach (CharacterMover other in _people)
			{
				if (!IsPresent(mover, other))
				{
					continue;
				}

				if (other.IsSuspended)
				{
					float occupiedGap = GapToOccupiedGoal(mover, other);

					if (occupiedGap <= mover.TravelSpeed * DecisionSeconds)
					{
						mover.SettleHere();

						return;
					}

					float frameTravel = Mathf.Max(mover.MaximumFrameTravel, mover.TravelSpeed * DecisionSeconds);
					goalThrottle = Mathf.Min(goalThrottle, occupiedGap / frameTravel);

					continue;
				}

				if (manners.Ignored.Contains(other))
				{
					continue;
				}

				float contact = ContactOf(mover, other) + TouchMargin;
				float gap = TrafficRules.GapAhead(mover.Position, mover.Heading, other.Position, contact);

				if (other.IsTravelling && !other.IsWaiting)
				{
					Vector3 step = other.Heading * (other.TravelSpeed * seconds);
					gap -= Mathf.Max(0f, -Vector3.Dot(step, mover.Heading));
					gap = Mathf.Min(gap, TrafficRules.GapAhead(mover.Position, mover.Heading, other.Position + step, contact));
				}

				if (gap < nearest)
				{
					nearest = gap;
					blocker = other;
				}
			}

			float stop = mover.TravelSpeed * seconds;
			float throttle = Mathf.Clamp01((nearest - stop) / BrakeDistance);
			mover.SetThrottle(Mathf.Min(throttle, goalThrottle));
			manners.Blocked = throttle > 0f ? 0f : manners.Blocked + Mathf.Min(seconds, LongestPatienceStep);

			if (manners.Blocked > BlockedLimitSeconds)
			{
				manners.Blocked = 0f;

				if (manners.HasBackedOff || !TryStepAside(mover, CrowdedLookAhead))
				{
					manners.Ignored.Add(blocker);
				}

				manners.HasBackedOff = !manners.HasBackedOff;
			}
		}

		private static float GapToOccupiedGoal(CharacterMover mover, CharacterMover other)
		{
			float contact = ContactOf(mover, other);

			return TrafficRules.Separation(other.Position, mover.Goal) < contact * SharedSpotShare
				? TrafficRules.GapAhead(mover.Position, mover.Heading, other.Position, contact + NoticeMargin)
				: float.PositiveInfinity;
		}

		private static bool IsSameWay(CharacterMover mover, CharacterMover other)
		{
			return Vector3.Dot(mover.Heading, other.Heading) > SameWayDot;
		}

		private static bool IsRelevant(CharacterMover mover, Manners manners, CharacterMover other)
		{
			return IsPresent(mover, other) && !manners.Ignored.Contains(other);
		}

		private static bool IsPresent(CharacterMover mover, CharacterMover other)
		{
			return other != null && !ReferenceEquals(mover, other) && other.isActiveAndEnabled
				&& TrafficRules.Separation(mover.Position, other.Position) < NoticeDistance;
		}

		private static void ForgetPassedPeople(CharacterMover mover, Manners manners)
		{
			if (manners.Ignored.Count > 0)
			{
				manners.Ignored.RemoveWhere(other => other == null
					|| TrafficRules.GapAhead(mover.Position, mover.Heading, other.Position, ContactOf(mover, other)) == float.PositiveInfinity
					&& TrafficRules.Separation(mover.Position, other.Position) > ContactOf(mover, other) + PlanMargin);
			}
		}

		private static float ContactOf(CharacterMover mover, CharacterMover other)
		{
			return mover.Radius + other.Radius;
		}

		private static Vector3 Direction(int index)
		{
			return Quaternion.Euler(0f, 360f / DirectionCount * index, 0f) * Vector3.forward;
		}

		private static float LengthOf(List<Vector3> route)
		{
			float length = 0f;

			for (int index = 1; index < route.Count; index++)
			{
				length += Vector3.Distance(route[index - 1], route[index]);
			}

			return length;
		}

		private sealed class Manners
		{
			public HashSet<CharacterMover> Ignored { get; } = new HashSet<CharacterMover>();

			public float DecisionIn { get; set; }

			public float Step { get; set; }

			public float Waited { get; set; }

			public float Blocked { get; set; }

			public bool CannotYield { get; set; }

			public bool HasBackedOff { get; set; }

			public void Reset()
			{
				Ignored.Clear();
				DecisionIn = 0f;
				Waited = 0f;
				Blocked = 0f;
				CannotYield = false;
				HasBackedOff = false;
			}
		}
	}
}
