using System.Collections.Generic;
using LifeSim.Presentation.Animation;
using LifeSim.Presentation.Characters;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class PoseMotionTests
	{
		private const float Frame = 1f / 60f;
		private const float FrameLimit = 60f * 30f;
		private const float FastestBody = 3f;

		private static readonly Pose Seat = new Pose(new Vector3(4f, 0.1f, 2f), Quaternion.Euler(0f, 90f, 0f));

		[TestCase(0f, 0.7f, SeatSide.Front)]
		[TestCase(-0.7f, 0.1f, SeatSide.Left)]
		[TestCase(0.7f, 0.1f, SeatSide.Right)]
		public void SeatSideFollowsTheApproach(float right, float forward, SeatSide expected)
		{
			Assert.AreEqual(expected, SeatRules.SideOf(Seat, ApproachAt(right, forward).position));
		}

		[TestCase(0f, 0.7f, "sit", "sit_enter", "sit_exit")]
		[TestCase(-0.7f, 0f, "sit", "sit_enter_left", "sit_exit_left")]
		[TestCase(0.7f, 0f, "sit", "sit_enter_right", "sit_exit_right")]
		[TestCase(0f, 0.7f, "type", "sit_enter", "sit_exit")]
		[TestCase(-0.7f, 0f, "eat", "sit_enter_left", "sit_exit_left")]
		[TestCase(0f, 0.7f, "read", "sit_enter", "sit_exit")]
		[TestCase(-0.95f, 0.3f, "lie", "sit_enter", "sit_exit")]
		[TestCase(0f, 0.7f, "interact", null, null)]
		public void BodyReachesTheAnchorAndComesBackWithoutJumps(float right, float forward, string poseKey, string enter, string exit)
		{
			Pose approach = ApproachAt(right, forward);
			string loop = poseKey == "sit" || poseKey == "lie" ? poseKey + PoseMotion.LoopSuffix : poseKey;
			PoseMotion motion = new PoseMotion(approach, approach, Seat, poseKey, loop, TrackOf, false);
			List<string> keys = new List<string>();

			Play(motion, keys, false);

			Assert.AreEqual(loop, motion.ClipKey);
			Assert.Less(Vector3.Distance(Seat.position, motion.Current.position), 0.001f);
			Assert.Less(Quaternion.Angle(Seat.rotation, motion.Current.rotation), 0.1f);

			motion.Leave();
			Play(motion, keys, true);

			Assert.Less(Vector3.Distance(approach.position, motion.Current.position), 0.001f);

			if (enter != null)
			{
				CollectionAssert.Contains(keys, enter);
				CollectionAssert.Contains(keys, exit);
			}
		}

		[TestCase(-0.7f)]
		[TestCase(0.7f)]
		public void ChairIsPulledOutForTheBodyAndClearedOnLeaving(float right)
		{
			SeatPull pull = new SeatPull(0.4f, 0.12f, 0.5f);
			Pose approach = ApproachAt(right, 0f);
			List<string> keys = new List<string>();
			PoseMotion motion = new PoseMotion(approach, approach, Seat, "sit", "sit_loop", TrackOf, false, pull);
			Play(motion, keys, false);

			CollectionAssert.Contains(keys, "sit_enter");
			Assert.AreEqual(pull.Rest, motion.SeatOffset, 0.001f);
			Assert.Less(Vector3.Distance(Seat.position - Seat.forward * pull.Rest, motion.Current.position), 0.001f);

			motion.Leave();
			Play(motion, keys, true);

			Assert.AreEqual(pull.Clearance, motion.SeatOffset, 0.001f);
			Assert.Less(Vector3.Distance(approach.position, motion.Current.position), 0.001f);
		}

		[TestCase("cook")]
		[TestCase("wash")]
		public void WorktopActionsStepUpToTheWorktopAndBack(string poseKey)
		{
			Pose place = new Pose(new Vector3(1f, 0f, 2f), Quaternion.Euler(0f, 90f, 0f));
			PoseMotion motion = new PoseMotion(place, place, place, poseKey, poseKey, TrackOf, false);
			Play(motion, new List<string>(), false);

			Assert.AreEqual(poseKey, motion.ClipKey);
			Assert.Less(Vector3.Distance(place.position + Vector3.right * PoseMotion.WorkStep, motion.Current.position), 0.001f);
			Assert.Less(Vector3.Distance(motion.Current.position, new PoseMotion(place, place, place, poseKey, poseKey, TrackOf, true).Current.position), 0.001f);

			motion.Leave();
			Play(motion, new List<string>(), true);

			Assert.Less(Vector3.Distance(place.position, motion.Current.position), 0.001f);
		}

		[Test]
		public void LeavingHalfwayStillEndsAtTheApproach()
		{
			Pose approach = ApproachAt(0f, 0.7f);
			PoseMotion motion = new PoseMotion(approach, approach, Seat, "sit", "sit_loop", TrackOf, false);
			motion.Advance(0.3f);
			motion.Leave();
			Play(motion, new List<string>(), true);

			Assert.Less(Vector3.Distance(approach.position, motion.Current.position), 0.001f);
		}

		[Test]
		public void ResumedPoseStartsOnTheFurniture()
		{
			Pose approach = ApproachAt(0f, 0.7f);
			PoseMotion motion = new PoseMotion(approach, approach, Seat, "sit", "sit_loop", TrackOf, true);

			Assert.IsTrue(motion.IsSettled);
			Assert.AreEqual("sit_loop", motion.ClipKey);
			Assert.AreEqual(Seat.position, motion.Current.position);
		}

		[Test]
		public void SittingWithoutClipsStillWorks()
		{
			Pose approach = ApproachAt(0f, 0.7f);
			PoseMotion motion = new PoseMotion(approach, approach, Seat, "sit", "idle", key => null, false);
			Play(motion, new List<string>(), false);
			motion.Leave();
			Play(motion, new List<string>(), true);

			Assert.IsTrue(motion.IsDone);
		}

		private static void Play(PoseMotion motion, List<string> keys, bool isLeaving)
		{
			Vector3 previous = motion.Current.position;

			for (int frame = 0; frame < FrameLimit && !(isLeaving ? motion.IsDone : motion.IsSettled); frame++)
			{
				if (keys.Count == 0 || keys[keys.Count - 1] != motion.ClipKey)
				{
					keys.Add(motion.ClipKey);
				}

				motion.Advance(Frame);

				Assert.Less(Vector3.Distance(previous, motion.Current.position) / Frame, FastestBody, motion.ClipKey);
				previous = motion.Current.position;
			}

			Assert.IsTrue(isLeaving ? motion.IsDone : motion.IsSettled);
		}

		private static Pose ApproachAt(float right, float forward)
		{
			Vector3 position = Seat.position + Seat.rotation * new Vector3(right, 0f, forward);
			position.y = 0f;

			return new Pose(position, Quaternion.LookRotation(Vector3.ProjectOnPlane(Seat.position - position, Vector3.up)));
		}

		private static RootTrack TrackOf(string key)
		{
			switch (key)
			{
				case "sit_enter":
					return Track(new Vector2(0f, -0.4f), 0f);
				case "sit_enter_left":
					return Track(new Vector2(0f, 0.6f), -90f);
				case "sit_enter_right":
					return Track(new Vector2(0f, 0.6f), 90f);
				case "sit_exit":
					return Track(new Vector2(0f, 0.4f), 0f);
				case "sit_exit_left":
					return Track(new Vector2(-0.5f, 0f), -90f);
				case "sit_exit_right":
					return Track(new Vector2(0.5f, 0f), 90f);
				case TurnClips.LeftQuarter:
					return Track(Vector2.zero, -90f);
				case TurnClips.RightQuarter:
					return Track(Vector2.zero, 90f);
				case TurnClips.LeftHalf:
					return Track(Vector2.zero, -180f);
				case TurnClips.RightHalf:
					return Track(Vector2.zero, 180f);
				default:
					return null;
			}
		}

		private static RootTrack Track(Vector2 travel, float yaw)
		{
			return new RootTrack(2f, travel, yaw, AnimationCurve.EaseInOut(0f, 0f, 1f, 1f), AnimationCurve.EaseInOut(0f, 0f, 1f, 1f));
		}
	}
}
