using System;
using LifeSim.Presentation.Animation;
using UnityEngine;

namespace LifeSim.Presentation.Characters
{
	public enum SeatSide
	{
		Front,
		Left,
		Right
	}

	public static class SeatRules
	{
		private const string EnterPrefix = "sit_enter";
		private const string ExitPrefix = "sit_exit";
		private const string LeftSuffix = "_left";
		private const string RightSuffix = "_right";

		private static readonly string[] SeatedPoses = { PoseMotion.SitPose, "eat", "type", "read" };

		public static bool IsSeated(string poseKey)
		{
			return Array.IndexOf(SeatedPoses, poseKey) >= 0;
		}

		public static string PostureOf(string poseKey)
		{
			return IsSeated(poseKey) ? PoseMotion.SitPose : poseKey;
		}

		public static SeatSide SideOf(Pose seat, Vector3 approach)
		{
			Vector3 local = Quaternion.Inverse(seat.rotation) * (approach - seat.position);

			if (local.z >= Mathf.Abs(local.x))
			{
				return SeatSide.Front;
			}

			return local.x < 0f ? SeatSide.Left : SeatSide.Right;
		}

		public static string EnterKey(SeatSide side)
		{
			return EnterPrefix + SuffixOf(side);
		}

		public static string ExitKey(SeatSide side)
		{
			return ExitPrefix + SuffixOf(side);
		}

		public static Pose StandingPose(Pose seat, RootTrack enter, float floor)
		{
			if (enter == null)
			{
				return new Pose(new Vector3(seat.position.x, floor, seat.position.z), seat.rotation);
			}

			Quaternion rotation = seat.rotation * Quaternion.Euler(0f, -enter.Yaw, 0f);
			Vector3 position = seat.position - rotation * new Vector3(enter.Travel.x, 0f, enter.Travel.y);
			position.y = floor;

			return new Pose(position, rotation);
		}

		public static Pose LeavingPose(Pose seat, RootTrack exit, float floor)
		{
			if (exit == null)
			{
				return new Pose(new Vector3(seat.position.x, floor, seat.position.z), seat.rotation);
			}

			Vector3 position = seat.position + seat.rotation * new Vector3(exit.Travel.x, 0f, exit.Travel.y);
			position.y = floor;

			return new Pose(position, seat.rotation * Quaternion.Euler(0f, exit.Yaw, 0f));
		}

		private static string SuffixOf(SeatSide side)
		{
			switch (side)
			{
				case SeatSide.Left:
					return LeftSuffix;
				case SeatSide.Right:
					return RightSuffix;
				default:
					return string.Empty;
			}
		}
	}
}
