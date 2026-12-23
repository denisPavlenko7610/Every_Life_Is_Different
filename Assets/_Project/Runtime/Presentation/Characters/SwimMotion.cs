using System.Collections.Generic;
using LifeSim.Presentation.Animation;
using LifeSim.Presentation.Housing;
using UnityEngine;

namespace LifeSim.Presentation.Characters
{
	public sealed class SwimMotion
	{
		public const string SwimKey = "swim_loop";
		public const string TreadKey = "swim_idle";
		public const float RootBelowWater = 1.2f;

		private const float WalkSpeed = 1f;
		private const float LadderSpeed = 0.6f;
		private const float SwimSpeed = 0.9f;
		private const float TurnDegreesPerSecond = 150f;
		private const float AlignedDegrees = 20f;
		private const float ReachedDistance = 0.01f;

		private static readonly float SwimLevel = YardStructure.WaterLevel - RootBelowWater;

		private readonly PoolLane _lane;
		private readonly Queue<Leg> _legs = new Queue<Leg>();
		private readonly List<Vector3> _laps;
		private bool _isReturning;
		private bool _isLeaving;

		public SwimMotion(PoolLane lane, bool isResumed)
		{
			_lane = lane;
			_laps = lane.Laps();
			Position = lane.Deck;
			Rotation = Quaternion.LookRotation(-(lane.FacingDeck * Vector3.forward));
			ClipKey = CharacterClipPlayer.IdleKey;

			if (isResumed)
			{
				Position = InWater(lane.LadderWater);
				Rotation = lane.FacingDeck;
				ClipKey = TreadKey;
			}
			else
			{
				_legs.Enqueue(new Leg(lane.Edge, lane.FacingDeck, WalkSpeed, CharacterClipPlayer.WalkKey));
				_legs.Enqueue(new Leg(lane.LadderWater, lane.FacingDeck, LadderSpeed, CharacterClipPlayer.IdleKey));
				_legs.Enqueue(new Leg(InWater(lane.LadderWater), lane.FacingDeck, LadderSpeed, TreadKey));
			}

			SwimTo(lane.PathTo(lane.LadderWater, _laps[0]));
		}

		public Vector3 Position { get; private set; }

		public Quaternion Rotation { get; private set; }

		public string ClipKey { get; private set; }

		public bool IsInWater => Position.y < SwimLevel + ReachedDistance;

		private bool IsPastEdge => Vector3.Distance(Position, _lane.Deck) > Vector3.Distance(_lane.Edge, _lane.Deck) + ReachedDistance;

		public bool IsDone => _isLeaving && _legs.Count == 0;

		public void Leave()
		{
			if (_isLeaving)
			{
				return;
			}

			_isLeaving = true;
			_legs.Clear();

			if (IsInWater)
			{
				SwimTo(_lane.PathTo(Position, _lane.LadderWater));
				_legs.Enqueue(new Leg(InWater(_lane.LadderWater), _lane.FacingDeck, LadderSpeed, TreadKey, true));
			}

			if (IsPastEdge)
			{
				_legs.Enqueue(new Leg(_lane.LadderWater, _lane.FacingDeck, LadderSpeed, CharacterClipPlayer.IdleKey));
				_legs.Enqueue(new Leg(_lane.Edge, _lane.FacingDeck, LadderSpeed, CharacterClipPlayer.IdleKey));
			}

			_legs.Enqueue(new Leg(_lane.Deck, _lane.FacingDeck, WalkSpeed, CharacterClipPlayer.WalkKey));
		}

		public void Advance(float seconds)
		{
			if (_legs.Count == 0)
			{
				if (_isLeaving)
				{
					return;
				}

				if (_laps.Count < 2)
				{
					ClipKey = TreadKey;

					return;
				}

				_isReturning = !_isReturning;
				SwimTo(_lane.PathTo(Position, _isReturning ? _laps[_laps.Count - 1] : _laps[0]));
			}

			Leg leg = _legs.Peek();
			Rotation = Quaternion.RotateTowards(Rotation, leg.Rotation, TurnDegreesPerSecond * seconds);
			bool isTurning = leg.TurnsFirst && Quaternion.Angle(Rotation, leg.Rotation) > AlignedDegrees;
			ClipKey = isTurning ? TreadKey : leg.ClipKey;

			if (!isTurning)
			{
				Position = Vector3.MoveTowards(Position, leg.Position, leg.Speed * seconds);
			}

			if (!isTurning && Vector3.Distance(Position, leg.Position) < ReachedDistance)
			{
				_legs.Dequeue();
			}
		}

		private void SwimTo(List<Vector3> path)
		{
			Vector3 previous = path[0];

			for (int index = 1; index < path.Count; index++)
			{
				Vector3 direction = path[index] - previous;
				direction.y = 0f;

				if (direction.magnitude < ReachedDistance)
				{
					continue;
				}

				_legs.Enqueue(new Leg(InWater(path[index]), Quaternion.LookRotation(direction), SwimSpeed, SwimKey, true));
				previous = path[index];
			}
		}

		private static Vector3 InWater(Vector3 surface)
		{
			return surface + Vector3.up * SwimLevel;
		}

		private readonly struct Leg
		{
			public readonly Vector3 Position;
			public readonly Quaternion Rotation;
			public readonly float Speed;
			public readonly string ClipKey;
			public readonly bool TurnsFirst;

			public Leg(Vector3 position, Quaternion rotation, float speed, string clipKey, bool turnsFirst = false)
			{
				Position = position;
				Rotation = rotation;
				Speed = speed;
				ClipKey = clipKey;
				TurnsFirst = turnsFirst;
			}
		}
	}
}
