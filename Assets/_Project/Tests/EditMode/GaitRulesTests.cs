using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.Animation;
using LifeSim.Presentation.Navigation;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class GaitRulesTests
	{
		[Test]
		public void ShortTripsAreWalkedAndLongOnesAreJogged()
		{
			Assert.AreEqual(Gait.Walk, GaitRules.GaitFor(GaitRules.JogDistance));
			Assert.AreEqual(Gait.Jog, GaitRules.GaitFor(GaitRules.JogDistance + 0.1f));
		}

		[Test]
		public void TravelTicksTakeAsLongAsTheBodyNeeds()
		{
			const float Distance = 12f;
			float ticks = Distance / GaitRules.UnitsPerTick(Gait.Walk);
			float seconds = ticks * GameClockSettings.NormalSpeedSecondsPerGameMinute;

			Assert.AreEqual(Distance / GaitRules.WalkSpeed, seconds, 0.001f);
		}

		[Test]
		public void LateBodyHurriesWithinReasonAndEarlyBodyKeepsItsPace()
		{
			Assert.AreEqual(1f, GaitRules.CatchUp(5f, 5f), 0.001f);
			Assert.AreEqual(1f, GaitRules.CatchUp(3f, 5f), 0.001f);
			Assert.Greater(GaitRules.CatchUp(7f, 5f), 1f);
			Assert.AreEqual(GaitRules.FastestCatchUp, GaitRules.CatchUp(100f, 5f), 0.001f);
		}

		[Test]
		public void PlaybackFollowsSpeedWithinReason()
		{
			Assert.AreEqual(1f, GaitRules.PlaybackRate(1.3f, 1.3f), 0.001f);
			Assert.AreEqual(1f, GaitRules.PlaybackRate(1.3f, 0f), 0.001f);
			Assert.Less(GaitRules.PlaybackRate(0f, 1.3f), 1f);
			Assert.Greater(GaitRules.PlaybackRate(0f, 1.3f), 0f);
			Assert.Less(GaitRules.PlaybackRate(100f, 1.3f), 2f);
		}

		[TestCase(-60f, TurnClips.LeftQuarter)]
		[TestCase(60f, TurnClips.RightQuarter)]
		[TestCase(-170f, TurnClips.LeftHalf)]
		[TestCase(170f, TurnClips.RightHalf)]
		public void TurnClipMatchesTheTurn(float degrees, string expected)
		{
			Vector3 direction = Quaternion.Euler(0f, degrees, 0f) * Vector3.forward;

			Assert.AreEqual(degrees, GaitRules.TurnToward(Vector3.forward, direction), 0.01f);
			Assert.AreEqual(expected, TurnClips.KeyFor(degrees));
			Assert.IsTrue(TurnClips.IsLarge(degrees));
		}

		[Test]
		public void QuickChangesOfClipNeverLoseThePose()
		{
			float[] weights = { 1f, 0f, 0f };
			int[] targets = { 1, 2, 0, 2, 1 };

			foreach (int target in targets)
			{
				for (int step = 0; step < 3; step++)
				{
					ClipWeights.Advance(weights, target, 0.2f);

					Assert.AreEqual(1f, weights[0] + weights[1] + weights[2], 0.001f);
				}
			}

			for (int step = 0; step < 5; step++)
			{
				ClipWeights.Advance(weights, 1, 0.2f);
			}

			Assert.AreEqual(1f, weights[1], 0.001f);
		}
	}
}
