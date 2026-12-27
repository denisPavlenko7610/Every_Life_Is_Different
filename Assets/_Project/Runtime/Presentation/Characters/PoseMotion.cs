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

		public const float BedSitOut = 0.42f;
		public const float WorkStep = 0.18f;

		private const float SmallTurnDegrees = 8f;
		private const float QuickTurnSeconds = 0.35f;
		private const float SwingSeconds = 1.1f;
		private const float StepSeconds = 0.3f;
		private const float StepSpeed = 1.2f;
		private const float SeatRate = 1.35f;
		private const float StepDistance = 0.04f;

		private static readonly string[] WorktopPoses = { "cook", "wash" };

		private readonly Func<string, RootTrack> _tracks;
		private readonly Pose _approach;
		private readonly Pose _anchor;
		private readonly string _loopKey;
		private readonly Queue<Step> _steps = new Queue<Step>();
		private readonly bool _isLying;
		private readonly bool _isSeat;
		private readonly SeatSide _side;
		private readonly Pose _seat;
		private readonly Pose _stand;
		private readonly Pose _leaving;
		private Pose _from;
		private float _elapsed;
		private bool _isOnSeat;
		private bool _isLeaving;

		public PoseMotion(Pose current, Pose approach, Pose anchor, string poseKey, string loopKey, Func<string, RootTrack> tracks, bool isResumed)
		{
			_tracks = tracks ?? throw new ArgumentNullException(nameof(tracks));
			_approach = approach;
			_anchor = Array.IndexOf(WorktopPoses, poseKey) >= 0 ? new Pose(anchor.position + anchor.forward * WorkStep, anchor.rotation) : anchor;
			_loopKey = loopKey;
			_isLying = poseKey == LiePose;
			_isSeat = _isLying || SeatRules.IsSeated(poseKey);
			_seat = _isLying ? BedsideOf(approach, anchor) : anchor;
			_side = _isLying ? SeatSide.Front : SeatRules.SideOf(anchor, approach.position);
			_stand = _isSeat ? SeatRules.StandingPose(_seat, tracks(SeatRules.EnterKey(_side)), approach.position.y) : new Pose(approach.position, anchor.rotation);
			_leaving = _isSeat ? SeatRules.LeavingPose(_seat, tracks(SeatRules.ExitKey(_side)), approach.position.y) : _stand;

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

				return;
			}

			TurnTo(current, _stand);

			if (_isSeat)
			{
				string enterKey = SeatRules.EnterKey(_side);
				Add(enterKey, _seat, tracks(enterKey), true);
			}

			if (_isLying)
			{
				Add(new Step(loopKey, _anchor, SwingSeconds, null, SwingSeconds, true));
			}
			else if (!_isSeat)
			{
				bool isStep = Vector3.Distance(_stand.position, _anchor.position) > StepDistance;
				Add(new Step(isStep ? CharacterClipPlayer.WalkKey : loopKey, _anchor, StepSecondsOf(_stand, _anchor), null, CharacterClipPlayer.DefaultFade, false));
			}

			_from = Current;
			Show();
		}

		public Pose Current { get; private set; }

		public string ClipKey { get; private set; }

		public float Fade { get; private set; }

		public float Rate { get; private set; } = 1f;

		public bool IsSettled => _steps.Count == 0 && !_isLeaving;

		public bool IsDone => _steps.Count == 0 && _isLeaving;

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
			Pose resting = Current;

			if (_isOnSeat)
			{
				if (_isLying)
				{
					Add(new Step(SitPose + LoopSuffix, _seat, SwingSeconds, null, SwingSeconds, true));
				}

				string exitKey = SeatRules.ExitKey(_side);
				resting = _leaving;
				Add(exitKey, _leaving, _tracks(exitKey), true);
			}

			Pose end = new Pose(_approach.position, resting.rotation);

			if (resting.position != end.position)
			{
				bool isStep = Vector3.Distance(resting.position, end.position) > StepDistance;
				Add(new Step(isStep ? CharacterClipPlayer.WalkKey : CharacterClipPlayer.IdleKey, end, StepSecondsOf(resting, end), null, CharacterClipPlayer.DefaultFade, false));
			}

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
				float moved = step.Track != null ? step.Track.TravelAt(progress) : RootTrack.Eased(progress);
				float turned = step.Track != null ? step.Track.YawAt(progress) : RootTrack.Eased(progress);
				Current = new Pose(Vector3.LerpUnclamped(_from.position, step.To.position, moved), TurnBetween(step, turned));

				if (_elapsed < step.Seconds)
				{
					return;
				}

				_steps.Dequeue();
				Current = step.To;
				_from = step.To;
				_elapsed = 0f;
				Show();
			}
		}

		private Quaternion TurnBetween(Step step, float turned)
		{
			if (step.Degrees == 0f)
			{
				return Quaternion.SlerpUnclamped(_from.rotation, step.To.rotation, turned);
			}

			return _from.rotation * Quaternion.Euler(0f, step.Degrees * turned, 0f);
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
			ClipKey = step.ClipKey;
			Fade = step.Fade;
			Rate = step.Track != null ? step.Track.Length / step.Seconds : 1f;
		}

		private void TurnTo(Pose from, Pose to)
		{
			float degrees = GaitRules.TurnToward(from.forward, to.forward);

			if (Mathf.Abs(degrees) < SmallTurnDegrees)
			{
				if (Vector3.Distance(from.position, to.position) > StepDistance)
				{
					Add(new Step(CharacterClipPlayer.WalkKey, to, StepSecondsOf(from, to), null, CharacterClipPlayer.DefaultFade, false));
				}

				return;
			}

			string key = TurnClips.KeyFor(degrees);
			RootTrack track = TurnClips.IsLarge(degrees) ? _tracks(key) : null;
			float seconds = track != null ? track.Length / GaitRules.TurnRate : QuickTurnSeconds;
			_steps.Enqueue(new Step(track != null ? key : CharacterClipPlayer.IdleKey, to, seconds, track, CharacterClipPlayer.DefaultFade, false, degrees));
		}

		private void Add(string key, Pose to, RootTrack track, bool isOnSeat)
		{
			Add(new Step(key, to, track != null ? track.Length / SeatRate : SwingSeconds, track, CharacterClipPlayer.DefaultFade, isOnSeat));
		}

		private void Add(Step step)
		{
			_steps.Enqueue(step);
		}

		private static float StepSecondsOf(Pose from, Pose to)
		{
			return Mathf.Max(StepSeconds, Vector3.Distance(from.position, to.position) / StepSpeed);
		}

		private static Pose BedsideOf(Pose approach, Pose anchor)
		{
			Vector3 outward = Vector3.ProjectOnPlane(approach.position - anchor.position, Vector3.up).normalized;
			Vector3 position = anchor.position + outward * BedSitOut;
			position.y = approach.position.y;

			return new Pose(position, Quaternion.LookRotation(outward));
		}

		private readonly struct Step
		{
			public readonly string ClipKey;
			public readonly Pose To;
			public readonly float Seconds;
			public readonly RootTrack Track;
			public readonly float Fade;
			public readonly bool IsOnSeat;
			public readonly float Degrees;

			public Step(string clipKey, Pose to, float seconds, RootTrack track, float fade, bool isOnSeat, float degrees = 0f)
			{
				ClipKey = clipKey;
				To = to;
				Seconds = seconds;
				Track = track;
				Fade = fade;
				IsOnSeat = isOnSeat;
				Degrees = degrees;
			}
		}
	}
}
