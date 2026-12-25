using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.Lighting;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class DayLightRulesTests
	{
		private const float Tolerance = 0.001f;
		private const float LargestStepPerMinute = 0.03f;

		[TestCase(8)]
		[TestCase(12)]
		[TestCase(15)]
		public void LampsAreOffInDaylight(int hour)
		{
			Assert.AreEqual(0f, At(hour).Lamps, Tolerance);
		}

		[TestCase(22)]
		[TestCase(0)]
		[TestCase(4)]
		public void NightIsDimWithFullLamps(int hour)
		{
			DayLight night = At(hour);

			Assert.AreEqual(1f, night.Lamps, Tolerance);
			Assert.Less(night.SunIntensity, At(12).SunIntensity * 0.3f);
			Assert.Greater(night.AmbientSky.maxColorComponent, 0.3f);
		}

		[Test]
		public void LightChangesSmoothlyAcrossTheWholeDayAndMidnight()
		{
			for (int minute = 0; minute <= GameCalendar.MinutesPerDay; minute++)
			{
				DayLight before = DayLightRules.At(minute);
				DayLight after = DayLightRules.At(minute + 1);

				Assert.LessOrEqual(Mathf.Abs(after.SunIntensity - before.SunIntensity), LargestStepPerMinute, "Sun at " + minute);
				Assert.LessOrEqual(Mathf.Abs(after.Lamps - before.Lamps), LargestStepPerMinute, "Lamps at " + minute);
				Assert.LessOrEqual(Mathf.Abs(after.Sky.r - before.Sky.r), LargestStepPerMinute, "Sky at " + minute);
				Assert.Greater(before.SunPitch, 0f, "Sun below the ground at " + minute);
			}
		}

		[Test]
		public void TimeWrapsAroundTheDay()
		{
			Assert.AreEqual(At(9).SunIntensity, DayLightRules.At(GameCalendar.MinutesPerDay + 9 * GameCalendar.MinutesPerHour).SunIntensity, Tolerance);
		}

		[Test]
		public void HomeIsSoftlyLitByDayAndWarmerAndBrighterUnderLamps()
		{
			Assert.AreEqual(DayLightRules.HomeDayIntensity, DayLightRules.HomeLightIntensity(At(12).Lamps), Tolerance);
			Assert.AreEqual(DayLightRules.HomeLampIntensity, DayLightRules.HomeLightIntensity(At(23).Lamps), Tolerance);
			Assert.Greater(DayLightRules.HomeLightIntensity(At(19).Lamps), DayLightRules.HomeLightIntensity(At(12).Lamps));

			Color day = DayLightRules.HomeLightColor(At(12).Lamps);
			Color night = DayLightRules.HomeLightColor(At(23).Lamps);

			Assert.Less(night.b / night.r, day.b / day.r);
		}

		private static DayLight At(int hour)
		{
			return DayLightRules.At(hour * GameCalendar.MinutesPerHour);
		}
	}
}
