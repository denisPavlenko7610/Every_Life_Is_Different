using LifeSim.Presentation.Navigation;
using UnityEngine;

namespace LifeSim.Presentation.Animation
{
	public static class TurnClips
	{
		public const string LeftQuarter = "turn_left_90";
		public const string RightQuarter = "turn_right_90";
		public const string LeftHalf = "turn_left_180";
		public const string RightHalf = "turn_right_180";

		public static bool IsLarge(float degrees)
		{
			return Mathf.Abs(degrees) > GaitRules.TurnInPlaceDegrees;
		}

		public static string KeyFor(float degrees)
		{
			bool isHalf = Mathf.Abs(degrees) > GaitRules.FullTurnDegrees;

			if (degrees < 0f)
			{
				return isHalf ? LeftHalf : LeftQuarter;
			}

			return isHalf ? RightHalf : RightQuarter;
		}
	}
}
