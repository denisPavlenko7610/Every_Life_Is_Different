using System;
using System.Collections.Generic;
using LifeSim.Presentation.Animation;
using LifeSim.Presentation.Navigation;
using UnityEngine;

namespace LifeSim.Presentation.Characters
{
	public sealed class PoseMotion
	{
		public const string SitPose = "sit";
		public const string LiePose = "lie";
		public const string LoopSuffix = "_loop";
		public const string ReachPose = "interact";

		public const float BedSitOut = 0.42f;
		public const float WorkStep = 0.18f;

		private const float SmallTurnDegrees = 8f;
		private const float ShuffleDegreesPerSecond = 130f;
		private const float ShuffleSpeed = 0.45f;
		private const float ShuffleDistance = 0.35f;
		private const float SwingSeconds = 1.5f;
		private const float SwingFade = 1.1f;
		private const float SwingLift = 0.35f;
		private const float SwingDelay = 0.2f;
		private const float BeddingHeight = 0.07f;
		private const float StepSeconds = 0.35f;
		private const float StepSpeed = 1.1f;
		private const float SeatRate = 1.35f;
		private const float StepDistance = 0.04f;
		private const float PullSeconds = 0.9f;
		private const float ScootSeconds = 0.8f;
		private const float ToeReach = 0.42f;

		private static readonly string[] WorktopPoses = { "cook", "wash" };

		private readonly Func<string, RootTrack> _tracks;
		private readonly Pose _approach;
		private readonly Pose _anchor;
		private readonly string _loopKey;
		private readonly Queue<Step> _steps = new Queue<Step>();
		private readonly bool _isLying;
		private readonly bool _isSeat;
		private readonly bool _isPulled;
		private readonly SeatPull _pull;
		private readonly SeatSide _side;
		private readonly Pose _seat;
		private readonly Pose _pulledSeat;
		private readonly Pose _stand;
		private readonly Pose _leaving;
		private Pose _from;
		private float _seatFrom;
		private float _elapsed;
		private bool _isOnSeat;
		private bool _isLeaving;

		public PoseMotion(Pose current, Pose approach, Pose anchor, string poseKey, string loopKey, Func<string, RootTrack> tracks, bool isResumed,
			SeatPull pull = default)
		{
			_tracks = tracks ?? throw new ArgumentNullException(nameof(tracks));
			_approach = approach;
			_loopKey = loopKey;
			_isLying = poseKey == LiePose;
			_isSeat = _isLying || SeatRules.IsSeated(poseKey);
			_pull = pull;
			_isPulled = pull.Distance > 0f && _isSeat && !_isLying && SeatRules.SideOf(anchor, approach.position) != SeatSide.Front;
			_anchor = AnchorOf(anchor, poseKey);
			_seat = _isLying ? BedsideOf(approach, anchor) : _anchor;
			_pulledSeat = _isPulled ? Behind(anchor, pull.Distance) : _seat;
			_side = _isLying || _isPulled ? SeatSide.Front : SeatRules.SideOf(anchor, approach.position);
			_stand = _isSeat ? SeatRules.StandingPose(_pulledSeat, tracks(SeatRules.EnterKey(_side)), approach.position.y) : new Pose(approach.position, anchor.rotation);
			_leaving = _isSeat ? SeatRules.LeavingPose(_pulledSeat, tracks(SeatRules.ExitKey(_side)), approach.position.y) : _stand;

			if (_isSeat && _side != SeatSide.Front)
			{
				_stand.position = approach.position;
				_leaving.position = approach.position;
			}

			Current = current;
			ClipKey = CharacterClipPlayer.IdleKey;
			Fade = CharacterClipPlayer.DefaultFade;

			if (isResumed)
			{
				Current = _anchor;
				ClipKey = loopKey;
				_isOnSeat = _isSeat;
				SeatOffset = _isPulled ? pull.Rest : 0f;

				return;
			}

			Enter(current);
			_from = Current;
			Show();
		}

		public Pose Current { get; private set; }

		public string ClipKey { get; private set; }

		public float Fade { get; private set; }

		public float Rate { get; private set; } = 1f;

		public float SeatOffset { get; private set; }

		public bool IsSettled => _steps.Count == 0 && !_isLeaving;

		public bool IsDone => _steps.Count == 0 && _isLeaving;

		public FootRule Feet
		{
			get
			{
				float floor = _approach.position.y;
				Contact contact = _steps.Count > 0 ? _steps.Peek().Contact : _isLying && _isOnSeat ? Contact.Bed : Contact.Floor;
				float progress = _steps.Count > 0 && _steps.Peek().Seconds > 0f ? Mathf.Clamp01(_elapsed / _steps.Peek().Seconds) : 1f;
				float bedding = _anchor.position.y + BeddingHeight;

				switch (contact)
				{
					case Contact.Bed:
						return FootRule.Free();
					case Contact.SwingIn:
						return FootRule.Lifted(Mathf.Lerp(floor, bedding, RootTrack.Eased(progress / SwingLift)));
					case Contact.SwingOut:
						return FootRule.Lifted(Mathf.Lerp(bedding, floor, RootTrack.Eased((progress - 1f + SwingLift) / SwingLift)));
				}

				FootRule rule = FootRule.Standing(floor);

				if (_isPulled && _isOnSeat)
				{
					rule = rule.WithReach(Current, ToeReach);
				}

				return contact == Contact.Slide ? rule.Sliding() : contact == Contact.Still ? rule.Still() : rule;
			}
		}

		public void Leave()
		{
			if (_isLeaving)
			{
				return;
			}

			_isLeaving = true;
			_steps.Clear();
			_elapsed = 0f;
			_from = Current;
			_seatFrom = SeatOffset;
			Pose resting = Current;

			if (_isOnSeat)
			{
				if (_isLying)
				{
					Add(new Step(SitPose + LoopSuffix, _seat, SwingSeconds) { Fade = SwingFade, IsOnSeat = true, Contact = Contact.SwingOut });
				}
				else if (_isPulled && SeatOffset < _pull.Distance)
				{
					Add(new Step(SitPose + LoopSuffix, _pulledSeat, ScootSeconds) { IsOnSeat = true, Contact = Contact.Slide, SeatOffset = _pull.Distance });
				}

				resting = _leaving;
				AddSeatClip(SeatRules.ExitKey(_side), _leaving, _isPulled ? _pull.Clearance : null);
			}

			Vector3 away = _approach.position - resting.position;
			away.y = 0f;

			if (away.magnitude > ShuffleDistance)
			{
				Pose turned = new Pose(resting.position, Quaternion.LookRotation(away));
				TurnTo(resting, turned);
				resting = turned;
			}

			MoveTo(resting, new Pose(_approach.position, resting.rotation), CharacterClipPlayer.IdleKey);
			Show();
		}

		public void Advance(float seconds)
		{
			while (_steps.Count > 0 && seconds > 0f)
			{
				Step step = _steps.Peek();
				float used = Mathf.Min(seconds, step.Seconds - _elapsed);
				_elapsed += used;
				seconds -= used;
				_isOnSeat = step.IsOnSeat;
				float progress = step.Seconds > 0f ? Mathf.Clamp01(_elapsed / step.Seconds) : 1f;
				Current = PoseAt(step, progress);
				SeatOffset = Mathf.Lerp(_seatFrom, step.SeatOffset ?? _seatFrom, RootTrack.Eased(progress));

				if (_elapsed < step.Seconds)
				{
					return;
				}

				_steps.Dequeue();
				Current = step.To;
				SeatOffset = step.SeatOffset ?? _seatFrom;
				_from = step.To;
				_seatFrom = SeatOffset;
				_elapsed = 0f;
				Show();
			}
		}

		private void Enter(Pose current)
		{
			if (!_isSeat)
			{
				Pose facing = new Pose(current.position, _stand.rotation);
				TurnTo(current, facing);
				MoveTo(facing, _anchor, _loopKey);

				return;
			}

			if (_isPulled)
			{
				current = PullSeatOut(current);
			}

			TurnTo(current, _stand);
			AddSeatClip(SeatRules.EnterKey(_side), _pulledSeat);

			if (_isPulled)
			{
				Add(new Step(SitPose + LoopSuffix, _anchor, ScootSeconds) { IsOnSeat = true, Contact = Contact.Slide, SeatOffset = _pull.Rest });
			}

			if (_isLying)
			{
				Add(new Step(_loopKey, _anchor, SwingSeconds) { Fade = SwingFade, IsOnSeat = true, Contact = Contact.SwingIn });
			}
		}

		private Pose PullSeatOut(Pose current)
		{
			Vector3 inward = _stand.position - current.position;
			inward.y = 0f;
			Pose facing = new Pose(current.position, inward.magnitude > StepDistance ? Quaternion.LookRotation(inward) : current.rotation);
			TurnTo(current, facing);
			Add(new Step(ReachPose, facing, PullSeconds) { Contact = Contact.Still, SeatOffset = _pull.Distance });
			Pose beside = new Pose(_stand.position, facing.rotation);
			MoveTo(facing, beside, CharacterClipPlayer.IdleKey);

			return beside;
		}

		private Pose AnchorOf(Pose anchor, string poseKey)
		{
			if (_isPulled)
			{
				return Behind(anchor, _pull.Rest);
			}

			return Array.IndexOf(WorktopPoses, poseKey) >= 0 ? Behind(anchor, -WorkStep) : anchor;
		}

		private Pose PoseAt(Step step, float progress)
		{
			if (step.Contact == Contact.SwingIn)
			{
				return Swung(step, progress, RootTrack.Eased((progress - SwingDelay) / (1f - SwingDelay)));
			}

			if (step.Contact == Contact.SwingOut)
			{
				return Swung(step, progress, RootTrack.Eased(progress / (1f - SwingDelay)));
			}

			float eased = RootTrack.Eased(progress);

			if (step.Track == null)
			{
				return new Pose(Vector3.Lerp(_from.position, step.To.position, eased), _from.rotation * Quaternion.Euler(0f, step.Degrees * eased, 0f));
			}

			Vector2 path = step.Track.PathAt(progress);
			Vector3 end = _from.position + _from.rotation * new Vector3(step.Track.Travel.x, 0f, step.Track.Travel.y);
			Vector3 position = _from.position + _from.rotation * new Vector3(path.x, 0f, path.y) + (step.To.position - end) * eased;

			return new Pose(position, _from.rotation * Quaternion.Euler(0f, step.Degrees * step.Track.YawAt(progress), 0f));
		}

		private Pose Swung(Step step, float progress, float moved)
		{
			Vector3 position = Vector3.Lerp(_from.position, step.To.position, moved);
			position.y = Mathf.Lerp(_from.position.y, step.To.position.y, progress * step.Seconds / step.Fade);

			return new Pose(position, Quaternion.Slerp(_from.rotation, step.To.rotation, moved));
		}

		private void Show()
		{
			if (_steps.Count == 0)
			{
				ClipKey = _isLeaving ? CharacterClipPlayer.IdleKey : _loopKey;
				Fade = CharacterClipPlayer.DefaultFade;
				Rate = 1f;

				return;
			}

			Step step = _steps.Peek();
			step.Degrees = GaitRules.TurnToward(_from.rotation * Vector3.forward, step.To.rotation * Vector3.forward);
			ClipKey = step.ClipKey;
			Fade = step.Fade;
			Rate = step.Track != null ? step.Track.Length / step.Seconds : step.Rate;
		}

		private void TurnTo(Pose from, Pose to)
		{
			float degrees = GaitRules.TurnToward(from.forward, to.forward);
			float distance = Vector3.Distance(from.position, to.position);

			if (Mathf.Abs(degrees) < SmallTurnDegrees && distance <= StepDistance)
			{
				return;
			}

			string key = TurnClips.KeyFor(degrees);
			RootTrack track = TurnClips.IsLarge(degrees) ? _tracks(key) : null;

			if (track != null)
			{
				Add(new Step(key, to, GaitRules.TurnSeconds(track.Length, degrees)) { Track = track });

				return;
			}

			float seconds = Mathf.Max(StepSeconds, Mathf.Abs(degrees) / ShuffleDegreesPerSecond, distance / ShuffleSpeed);
			Add(new Step(CharacterClipPlayer.IdleKey, to, seconds));
		}

		private void MoveTo(Pose from, Pose to, string shortKey)
		{
			float distance = Vector3.Distance(from.position, to.position);

			if (distance > ShuffleDistance)
			{
				float seconds = distance / StepSpeed;
				float clipSpeed = _tracks(CharacterClipPlayer.WalkKey)?.Speed ?? 0f;
				Add(new Step(CharacterClipPlayer.WalkKey, to, seconds) { Rate = GaitRules.PlaybackRate(StepSpeed, clipSpeed) });
			}
			else if (distance > 0f)
			{
				Add(new Step(shortKey, to, Mathf.Max(StepSeconds, distance / ShuffleSpeed)));
			}
		}

		private void AddSeatClip(string key, Pose to, float? seatOffset = null)
		{
			RootTrack track = _tracks(key);
			Add(new Step(key, to, track != null ? track.Length / SeatRate : SwingSeconds) { Track = track, IsOnSeat = true, SeatOffset = seatOffset });
		}

		private void Add(Step step)
		{
			_steps.Enqueue(step);
		}

		private static Pose Behind(Pose pose, float distance)
		{
			return new Pose(pose.position - pose.forward * distance, pose.rotation);
		}

		private static Pose BedsideOf(Pose approach, Pose anchor)
		{
			Vector3 outward = Vector3.ProjectOnPlane(approach.position - anchor.position, Vector3.up).normalized;
			Vector3 position = anchor.position + outward * BedSitOut;
			position.y = approach.position.y;

			return new Pose(position, Quaternion.LookRotation(outward));
		}

		private enum Contact
		{
			Floor,
			Slide,
			Still,
			SwingIn,
			SwingOut,
			Bed
		}

		private sealed class Step
		{
			public Step(string clipKey, Pose to, float seconds)
			{
				ClipKey = clipKey;
				To = to;
				Seconds = seconds;
			}

			public string ClipKey { get; }

			public Pose To { get; }

			public float Seconds { get; }

			public RootTrack Track { get; set; }

			public float Fade { get; set; } = CharacterClipPlayer.DefaultFade;

			public float Rate { get; set; } = 1f;

			public float Degrees { get; set; }

			public bool IsOnSeat { get; set; }

			public Contact Contact { get; set; }

			public float? SeatOffset { get; set; }
		}
	}
}
