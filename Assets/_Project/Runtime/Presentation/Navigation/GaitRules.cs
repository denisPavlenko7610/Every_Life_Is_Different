using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Simulation.Clock;
using UnityEngine;

namespace LifeSim.Presentation.Navigation
{
	public enum Gait
	{
		Walk,
		Jog
	}

	public static class GaitRules
	{
		public const float WalkSpeed = 1.5f;
		public const float JogSpeed = 3f;
		public const float JogDistance = 14f;
		public const float TurnInPlaceDegrees = 50f;
		public const float FullTurnDegrees = 135f;
		public const float TurnRate = 1.6f;
		public const float FastestCatchUp = 1.35f;
		public const float CatchUpDistance = 8f;

		private const float TurnDegreesPerSecond = 110f;
		private const float SlowestPlayback = 0.6f;
		private const float FastestPlayback = 1.6f;

		public static Gait GaitFor(float distance)
		{
			return distance > JogDistance ? Gait.Jog : Gait.Walk;
		}

		public static float SpeedOf(Gait gait)
		{
			return gait == Gait.Jog ? JogSpeed : WalkSpeed;
		}

		public static float UnitsPerTick(Gait gait)
		{
			return SpeedOf(gait) * GameClockSettings.NormalSpeedSecondsPerGameMinute;
		}

		public static float TurnSeconds(float clipLength, float degrees)
		{
			return Mathf.Max(clipLength / TurnRate, Mathf.Abs(degrees) / TurnDegreesPerSecond);
		}

		public static float PlaybackRate(float speed, float clipSpeed)
		{
			return clipSpeed <= 0f ? 1f : Mathf.Clamp(speed / clipSpeed, SlowestPlayback, FastestPlayback);
		}

		public static float CatchUp(float remaining, float expectedRemaining)
		{
			return Mathf.Lerp(1f, FastestCatchUp, (remaining - expectedRemaining) / CatchUpDistance);
		}

		public static float LengthOf(IReadOnlyList<Vector3> corners)
		{
			if (corners == null)
			{
				throw new ArgumentNullException(nameof(corners));
			}

			float length = 0f;

			for (int index = 1; index < corners.Count; index++)
			{
				length += Vector3.Distance(corners[index - 1], corners[index]);
			}

			return length;
		}

		public static float TurnToward(Vector3 forward, Vector3 direction)
		{
			direction.y = 0f;
			forward.y = 0f;

			return direction.sqrMagnitude < Mathf.Epsilon ? 0f : Vector3.SignedAngle(forward, direction, Vector3.up);
		}
	}
}
