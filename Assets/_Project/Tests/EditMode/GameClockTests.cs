using System;
using System.Collections.Generic;
using LifeSim.Application.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class GameClockTests
	{
		private const float FrameQuarterSecond = 0.25f;
		private const float FrameEighthSecond = 0.125f;
		private const float FrameSecond = 1f;
		private const float FullBacklogSeconds = 10f;
		private const string PlayerOwner = "player";
		private const string DialogOwner = "dialog";

		[Test]
		public void Calendar_MapsTicksToDaysTimeAndWeekdays()
		{
			GameDateTime start = GameCalendar.At(0, GameDayOfWeek.Monday);
			GameDateTime lastMinute = GameCalendar.At(GameCalendar.MinutesPerDay - 1, GameDayOfWeek.Monday);
			GameDateTime nextDay = GameCalendar.At(GameCalendar.MinutesPerDay, GameDayOfWeek.Monday);
			GameDateTime nextWeek = GameCalendar.At((long)GameCalendar.MinutesPerDay * GameCalendar.DaysPerWeek, GameDayOfWeek.Monday);
			GameDateTime shifted = GameCalendar.At(GameCalendar.MinutesPerDay, GameDayOfWeek.Sunday);

			Assert.That((start.Day, start.Hour, start.Minute, start.DayOfWeek), Is.EqualTo((0L, 0, 0, GameDayOfWeek.Monday)));
			Assert.That((lastMinute.Day, lastMinute.Hour, lastMinute.Minute), Is.EqualTo((0L, 23, 59)));
			Assert.That((nextDay.Day, nextDay.Hour, nextDay.Minute, nextDay.DayOfWeek), Is.EqualTo((1L, 0, 0, GameDayOfWeek.Tuesday)));
			Assert.That((nextWeek.Day, nextWeek.DayOfWeek), Is.EqualTo((7L, GameDayOfWeek.Monday)));
			Assert.That(shifted.DayOfWeek, Is.EqualTo(GameDayOfWeek.Monday));
			Assert.That(lastMinute.MinuteOfDay, Is.EqualTo(GameCalendar.MinutesPerDay - 1));
		}

		[Test]
		public void Calendar_PhasesChangeExactlyAtNamedHours()
		{
			Assert.That(GameCalendar.PhaseOfHour(GameCalendar.MorningStartHour - 1), Is.EqualTo(DayPhase.Night));
			Assert.That(GameCalendar.PhaseOfHour(GameCalendar.MorningStartHour), Is.EqualTo(DayPhase.Morning));
			Assert.That(GameCalendar.PhaseOfHour(GameCalendar.AfternoonStartHour - 1), Is.EqualTo(DayPhase.Morning));
			Assert.That(GameCalendar.PhaseOfHour(GameCalendar.AfternoonStartHour), Is.EqualTo(DayPhase.Afternoon));
			Assert.That(GameCalendar.PhaseOfHour(GameCalendar.EveningStartHour - 1), Is.EqualTo(DayPhase.Afternoon));
			Assert.That(GameCalendar.PhaseOfHour(GameCalendar.EveningStartHour), Is.EqualTo(DayPhase.Evening));
			Assert.That(GameCalendar.PhaseOfHour(GameCalendar.NightStartHour - 1), Is.EqualTo(DayPhase.Evening));
			Assert.That(GameCalendar.PhaseOfHour(GameCalendar.NightStartHour), Is.EqualTo(DayPhase.Night));
			Assert.That(GameCalendar.PhaseOfHour(GameCalendar.HoursPerDay - 1), Is.EqualTo(DayPhase.Night));
		}

		[Test]
		public void Calendar_RejectsInvalidInput()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.At(-1, GameDayOfWeek.Monday));
			Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.At(0, (GameDayOfWeek)99));
			Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.PhaseOfHour(GameCalendar.HoursPerDay));
		}

		[Test]
		public void Calendar_IdentifiesHourAndDayBoundariesAndValidatesWeekdays()
		{
			Assert.That(GameCalendar.IsHourBoundary(0), Is.True);
			Assert.That(GameCalendar.IsHourBoundary(GameCalendar.MinutesPerHour), Is.True);
			Assert.That(GameCalendar.IsHourBoundary(GameCalendar.MinutesPerHour - 1), Is.False);
			Assert.That(GameCalendar.IsDayBoundary(0), Is.True);
			Assert.That(GameCalendar.IsDayBoundary(GameCalendar.MinutesPerDay), Is.True);
			Assert.That(GameCalendar.IsDayBoundary(GameCalendar.MinutesPerDay - 1), Is.False);

			GameCalendar.RequireDayOfWeek(GameDayOfWeek.Monday);
			GameCalendar.RequireDayOfWeek(GameDayOfWeek.Sunday);
			Assert.Throws<ArgumentOutOfRangeException>(() => GameCalendar.RequireDayOfWeek((GameDayOfWeek)99));
		}

		[Test]
		public void RestoreSnapshotRestoresClockStateAndPauseOwner()
		{
			GameClockSettings settings = new GameClockSettings(startTick: 5, limitTick: 100, maxPendingTicks: 8);
			GameClock source = new GameClock(settings);
			GameClockSnapshot snapshot = source.CaptureSnapshot();
			snapshot.PendingTicks = 2;
			snapshot.ProgressUnits = 3;
			snapshot.Speed = GameSpeed.Fast;
			snapshot.DiscardedTicks = 1;
			GameClock restored = new GameClock(settings);

			restored.RestoreSnapshot(snapshot, "save.restore");

			Assert.That(restored.Tick, Is.EqualTo(5));
			Assert.That(restored.LimitTick, Is.EqualTo(100));
			Assert.That(restored.PendingTicks, Is.EqualTo(2));
			Assert.That(restored.Speed, Is.EqualTo(GameSpeed.Fast));
			Assert.That(restored.DiscardedTicks, Is.EqualTo(1));
			Assert.That(restored.IsPausedBy("save.restore"), Is.True);
		}

		[Test]
		public void RestoreSnapshotRejectsMissingOwnerAndInvalidSnapshots()
		{
			GameClock clock = new GameClock(new GameClockSettings(startTick: 5, limitTick: 100, maxPendingTicks: 8));
			GameClockSnapshot snapshot = clock.CaptureSnapshot();

			Assert.Throws<ArgumentNullException>(() => clock.RestoreSnapshot(null, "save.restore"));
			Assert.Throws<ArgumentException>(() => clock.RestoreSnapshot(snapshot, null));
			Assert.Throws<ArgumentException>(() => clock.RestoreSnapshot(snapshot, " "));

			GameClockSnapshot incompatible = clock.CaptureSnapshot();
			incompatible.StartTick = 0;
			Assert.Throws<ArgumentException>(() => clock.RestoreSnapshot(incompatible, "save.restore"));

			GameClockSnapshot invalidTick = clock.CaptureSnapshot();
			invalidTick.Tick = 4;
			Assert.Throws<ArgumentException>(() => clock.RestoreSnapshot(invalidTick, "save.restore"));

			GameClockSnapshot invalidPending = clock.CaptureSnapshot();
			invalidPending.PendingTicks = 9;
			Assert.Throws<ArgumentException>(() => clock.RestoreSnapshot(invalidPending, "save.restore"));

			GameClockSnapshot invalidSpeed = clock.CaptureSnapshot();
			invalidSpeed.Speed = (GameSpeed)99;
			Assert.Throws<ArgumentException>(() => clock.RestoreSnapshot(invalidSpeed, "save.restore"));
			Assert.That(clock.Tick, Is.EqualTo(5));
			Assert.That(clock.IsPaused, Is.False);
		}

		[Test]
		public void TryStepHandlesEmptyPausedPendingAndLimitStates()
		{
			GameClock clock = new GameClock(new GameClockSettings(limitTick: 1, maxPendingTicks: 8));
			Assert.That(clock.TryStep(out ClockStep step), Is.False);
			Assert.That(step.Tick, Is.Zero);

			clock.AccrueFixedSteps(20);
			Assert.That(clock.PendingTicks, Is.EqualTo(2));
			clock.RequestPause(PlayerOwner);
			Assert.That(clock.TryStep(out step), Is.False);
			Assert.That(clock.PendingTicks, Is.EqualTo(2));
			clock.ReleasePause(PlayerOwner);

			Assert.That(clock.TryStep(out step), Is.True);
			Assert.That(step.Tick, Is.EqualTo(1));
			Assert.That(clock.TryStep(out step), Is.False);
			Assert.That(step.Tick, Is.Zero);
			Assert.That(clock.PendingTicks, Is.Zero);
		}

		[Test]
		public void LiveTimeControlsToggleOwnPauseAndSelectSpeedPreservesOtherOwners()
		{
			GameClock clock = new GameClock(new GameClockSettings());
			LiveTimeControls controls = new LiveTimeControls(clock);

			controls.TogglePause();
			Assert.That(clock.IsPausedBy(LiveTimeControls.PauseOwnerId), Is.True);
			controls.TogglePause();
			Assert.That(clock.IsPausedBy(LiveTimeControls.PauseOwnerId), Is.False);

			controls.TogglePause();
			clock.RequestPause(DialogOwner);
			controls.TogglePause();
			Assert.That(clock.IsPausedBy(LiveTimeControls.PauseOwnerId), Is.False);
			Assert.That(clock.IsPausedBy(DialogOwner), Is.True);
			Assert.That(clock.IsPaused, Is.True);

			controls.SelectSpeed(GameSpeed.Fast);
			Assert.That(clock.Speed, Is.EqualTo(GameSpeed.Fast));
			Assert.That(clock.IsPausedBy(LiveTimeControls.PauseOwnerId), Is.False);
			Assert.That(clock.IsPausedBy(DialogOwner), Is.True);
			Assert.That(clock.IsPaused, Is.True);
		}

		[Test]
		public void Settings_RejectInvalidValues()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameClockSettings(startTick: -1));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameClockSettings(startTick: 10, limitTick: 10));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameClockSettings(fixedStepsPerSecond: 0));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameClockSettings(maxPendingTicks: 0));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameClockSettings(epochDayOfWeek: (GameDayOfWeek)99));
			Assert.Throws<ArgumentNullException>(() => new GameClock(null));
		}

		[Test]
		public void Speeds_ConvertFixedStepsToGameMinutes()
		{
			GameClock clock = new GameClock(new GameClockSettings());

			clock.AccrueFixedSteps(10);
			Assert.That(clock.PendingTicks, Is.EqualTo(1));

			clock.SetSpeed(GameSpeed.Fast);
			clock.AccrueFixedSteps(10);
			Assert.That(clock.PendingTicks, Is.EqualTo(4));

			clock.SetSpeed(GameSpeed.Fastest);
			clock.AccrueFixedSteps(10);
			Assert.That(clock.PendingTicks, Is.EqualTo(14));
		}

		[Test]
		public void Speeds_KeepFractionalProgressBetweenCalls()
		{
			GameClock clock = new GameClock(new GameClockSettings());
			clock.SetSpeed(GameSpeed.Fast);

			clock.AccrueFixedSteps(3);
			Assert.That(clock.PendingTicks, Is.EqualTo(0));

			clock.AccrueFixedSteps(1);
			Assert.That(clock.PendingTicks, Is.EqualTo(1));

			clock.AccrueFixedSteps(3);
			Assert.That(clock.PendingTicks, Is.EqualTo(2));
		}

		[Test]
		public void Driver_RealTimeSecondsGiveSpeedMultipleOfGameMinutes()
		{
			Assert.That(RunSeconds(GameSpeed.Normal, 5f), Is.EqualTo(5));
			Assert.That(RunSeconds(GameSpeed.Fast, 5f), Is.EqualTo(15));
			Assert.That(RunSeconds(GameSpeed.Fastest, 5f), Is.EqualTo(50));
		}

		[Test]
		public void Driver_FastestSpeedNeverSkipsDomainTicks()
		{
			GameClock clock = new GameClock(new GameClockSettings());
			clock.SetSpeed(GameSpeed.Fastest);
			GameClockDriver driver = new GameClockDriver(clock, maxStepsPerFrame: 3);
			List<ClockStep> steps = new List<ClockStep>();

			int firstFrame = driver.Advance(FrameSecond, steps.Add);

			Assert.That(firstFrame, Is.EqualTo(3));
			Assert.That(clock.PendingTicks, Is.EqualTo(7));

			while (driver.Advance(0f, steps.Add) > 0)
			{
			}

			Assert.That(steps.Count, Is.EqualTo(10));

			for (int index = 0; index < steps.Count; index++)
			{
				Assert.That(steps[index].Tick, Is.EqualTo(index + 1));
			}

			Assert.That(clock.PendingTicks, Is.EqualTo(0));
		}

		[Test]
		public void Pause_StopsWorldAndDoesNotBankRealTime()
		{
			GameClock clock = new GameClock(new GameClockSettings());
			GameClockDriver driver = new GameClockDriver(clock);
			clock.RequestPause(PlayerOwner);

			int whilePaused = driver.Advance(30f, _ => { });

			Assert.That(whilePaused, Is.EqualTo(0));
			Assert.That(clock.Tick, Is.EqualTo(0));
			Assert.That(clock.PendingTicks, Is.EqualTo(0));

			clock.ReleasePause(PlayerOwner);
			int afterResume = driver.Advance(FrameSecond, _ => { });

			Assert.That(afterResume, Is.EqualTo(1));
			Assert.That(clock.Tick, Is.EqualTo(1));
		}

		[Test]
		public void Pause_HasSeveralOwnersAndResumesOnlyWhenAllRelease()
		{
			GameClock clock = new GameClock(new GameClockSettings());

			Assert.That(clock.RequestPause(PlayerOwner), Is.True);
			Assert.That(clock.RequestPause(PlayerOwner), Is.False);
			Assert.That(clock.RequestPause(DialogOwner), Is.True);
			Assert.That(clock.PauseOwners, Is.EqualTo(new[] { DialogOwner, PlayerOwner }));

			Assert.That(clock.ReleasePause(PlayerOwner), Is.True);
			Assert.That(clock.IsPaused, Is.True);
			Assert.That(clock.IsPausedBy(DialogOwner), Is.True);
			Assert.That(clock.ReleasePause(PlayerOwner), Is.False);

			Assert.That(clock.ReleasePause(DialogOwner), Is.True);
			Assert.That(clock.IsPaused, Is.False);
			Assert.Throws<ArgumentException>(() => clock.RequestPause(" "));
			Assert.Throws<ArgumentException>(() => clock.ReleasePause(null));
		}

		[Test]
		public void Pause_RequestedInsideAFrameStopsTheNextTick()
		{
			GameClock clock = new GameClock(new GameClockSettings());
			clock.SetSpeed(GameSpeed.Fastest);
			GameClockDriver driver = new GameClockDriver(clock);
			List<long> ticks = new List<long>();

			int processed = driver.Advance(FrameSecond, step =>
			{
				ticks.Add(step.Tick);

				if (step.Tick == 4)
				{
					clock.RequestPause(DialogOwner);
				}
			});

			Assert.That(processed, Is.EqualTo(4));
			Assert.That(ticks, Is.EqualTo(new long[] { 1, 2, 3, 4 }));
			Assert.That(clock.PendingTicks, Is.EqualTo(6));

			clock.ReleasePause(DialogOwner);
			driver.Advance(0f, step => ticks.Add(step.Tick));

			Assert.That(ticks.Count, Is.EqualTo(10));
			Assert.That(ticks[ticks.Count - 1], Is.EqualTo(10));
		}

		[Test]
		public void Result_DoesNotDependOnFrameRate()
		{
			List<ClockStep> perSecond = RunFrames(GameSpeed.Fastest, FrameSecond, 10);
			List<ClockStep> perQuarter = RunFrames(GameSpeed.Fastest, FrameQuarterSecond, 40);
			List<ClockStep> perEighth = RunFrames(GameSpeed.Fastest, FrameEighthSecond, 80);

			Assert.That(perSecond.Count, Is.EqualTo(100));
			AssertSameSteps(perSecond, perQuarter);
			AssertSameSteps(perSecond, perEighth);
		}

		[Test]
		public void Result_IsTheSameAtEverySpeedAndWithPauses()
		{
			const int TargetTick = 180;
			List<ClockStep> normal = RunUntilTick(GameSpeed.Normal, TargetTick, pauseEveryFrames: 0);
			List<ClockStep> fast = RunUntilTick(GameSpeed.Fast, TargetTick, pauseEveryFrames: 0);
			List<ClockStep> fastest = RunUntilTick(GameSpeed.Fastest, TargetTick, pauseEveryFrames: 0);
			List<ClockStep> paused = RunUntilTick(GameSpeed.Fastest, TargetTick, pauseEveryFrames: 3);

			Assert.That(normal.Count, Is.EqualTo(TargetTick));
			AssertSameSteps(normal, fast);
			AssertSameSteps(normal, fastest);
			AssertSameSteps(normal, paused);
		}

		[Test]
		public void Steps_FlagHourAndDayChangesInOrder()
		{
			const int StartMinuteOfDay = 8 * GameCalendar.MinutesPerHour;
			const int Rounds = 15;
			GameClock clock = new GameClock(new GameClockSettings(startTick: StartMinuteOfDay));
			clock.SetSpeed(GameSpeed.Fastest);
			GameClockDriver driver = new GameClockDriver(clock, maxStepsPerFrame: 1000);
			List<ClockStep> steps = new List<ClockStep>();

			for (int round = 0; round < Rounds; round++)
			{
				driver.Advance(FullBacklogSeconds, steps.Add);
			}

			List<long> hourTicks = new List<long>();
			List<long> dayTicks = new List<long>();

			foreach (ClockStep step in steps)
			{
				if (step.HourChanged)
				{
					hourTicks.Add(step.Tick);
				}

				if (step.DayChanged)
				{
					dayTicks.Add(step.Tick);
				}
			}

			Assert.That(steps.Count, Is.EqualTo(Rounds * GameClockSettings.DefaultMaxPendingTicks));
			Assert.That(steps[0].Tick, Is.EqualTo(StartMinuteOfDay + 1));
			Assert.That(hourTicks[0], Is.EqualTo(9 * GameCalendar.MinutesPerHour));
			Assert.That(dayTicks, Is.EqualTo(new long[] { GameCalendar.MinutesPerDay }));
			Assert.That(hourTicks.Contains(GameCalendar.MinutesPerDay), Is.True);

			ClockStep dayStep = steps.Find(step => step.DayChanged);
			Assert.That((dayStep.Time.Day, dayStep.Time.Hour, dayStep.Time.Minute, dayStep.Time.DayOfWeek), Is.EqualTo((1L, 0, 0, GameDayOfWeek.Tuesday)));
		}

		[Test]
		public void Limit_IsNeverCrossedEvenByOneHugeFrame()
		{
			const int LimitTicks = 120;
			GameClock clock = new GameClock(new GameClockSettings(limitTick: LimitTicks));
			clock.SetSpeed(GameSpeed.Fastest);
			GameClockDriver driver = new GameClockDriver(clock, maxStepsPerFrame: 1000);
			int processed = 0;

			for (int frame = 0; frame < 20; frame++)
			{
				processed += driver.Advance(FrameSecond * 5f, _ => { });
			}

			Assert.That(processed, Is.EqualTo(LimitTicks));
			Assert.That(clock.Tick, Is.EqualTo(LimitTicks));
			Assert.That(clock.IsAtLimit, Is.True);
			Assert.That(clock.PendingTicks, Is.EqualTo(0));
			Assert.That(driver.Advance(FrameSecond * 5f, _ => { }), Is.EqualTo(0));
			Assert.That(clock.Tick, Is.EqualTo(LimitTicks));
		}

		[Test]
		public void Limit_CanBeExtendedAfterwards()
		{
			GameClock clock = new GameClock(new GameClockSettings(limitTick: 5));
			clock.SetSpeed(GameSpeed.Fastest);
			GameClockDriver driver = new GameClockDriver(clock);

			driver.Advance(FrameSecond, _ => { });
			Assert.That(clock.IsAtLimit, Is.True);
			Assert.Throws<ArgumentOutOfRangeException>(() => clock.SetLimit(5));

			clock.SetLimit(8);
			driver.Advance(FrameSecond, _ => { });

			Assert.That(clock.Tick, Is.EqualTo(8));
		}

		[Test]
		public void Backlog_IsBoundedByDroppingRealTimeNotDomainTicks()
		{
			const int Cap = 25;
			GameClock clock = new GameClock(new GameClockSettings(maxPendingTicks: Cap));
			clock.SetSpeed(GameSpeed.Fastest);
			GameClockDriver driver = new GameClockDriver(clock, maxStepsPerFrame: 1000);
			List<ClockStep> steps = new List<ClockStep>();

			driver.Advance(1000f, steps.Add);

			Assert.That(steps.Count, Is.EqualTo(Cap));
			Assert.That(clock.DiscardedTicks, Is.GreaterThan(0));

			for (int index = 0; index < steps.Count; index++)
			{
				Assert.That(steps[index].Tick, Is.EqualTo(index + 1));
			}
		}

		[Test]
		public void Driver_RejectsInvalidArguments()
		{
			GameClock clock = new GameClock(new GameClockSettings());

			Assert.Throws<ArgumentNullException>(() => new GameClockDriver(null));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameClockDriver(clock, 0));
			Assert.Throws<ArgumentNullException>(() => new GameClockDriver(clock).Advance(FrameSecond, null));
			Assert.Throws<ArgumentOutOfRangeException>(() => clock.AccrueFixedSteps(-1));
			Assert.Throws<ArgumentOutOfRangeException>(() => clock.SetSpeed((GameSpeed)2));
		}

		private static int RunSeconds(GameSpeed speed, float seconds)
		{
			GameClock clock = new GameClock(new GameClockSettings());
			clock.SetSpeed(speed);
			GameClockDriver driver = new GameClockDriver(clock, maxStepsPerFrame: 1000);

			return driver.Advance(seconds, _ => { });
		}

		private static List<ClockStep> RunFrames(GameSpeed speed, float frameSeconds, int frames)
		{
			GameClock clock = new GameClock(new GameClockSettings());
			clock.SetSpeed(speed);
			GameClockDriver driver = new GameClockDriver(clock, maxStepsPerFrame: 1000);
			List<ClockStep> steps = new List<ClockStep>();

			for (int frame = 0; frame < frames; frame++)
			{
				driver.Advance(frameSeconds, steps.Add);
			}

			return steps;
		}

		private static List<ClockStep> RunUntilTick(GameSpeed speed, int targetTick, int pauseEveryFrames)
		{
			GameClock clock = new GameClock(new GameClockSettings(limitTick: targetTick + 1));
			clock.SetSpeed(speed);
			GameClockDriver driver = new GameClockDriver(clock, maxStepsPerFrame: 7);
			List<ClockStep> steps = new List<ClockStep>();
			int frame = 0;

			while (clock.Tick < targetTick && frame < 100000)
			{
				bool pausedThisFrame = pauseEveryFrames > 0 && frame % pauseEveryFrames == 0;

				if (pausedThisFrame)
				{
					clock.RequestPause(PlayerOwner);
				}

				driver.Advance(FrameEighthSecond, steps.Add);

				if (pausedThisFrame)
				{
					clock.ReleasePause(PlayerOwner);
				}

				frame++;
			}

			return steps.GetRange(0, targetTick);
		}

		private static void AssertSameSteps(IReadOnlyList<ClockStep> expected, IReadOnlyList<ClockStep> actual)
		{
			Assert.That(actual.Count, Is.EqualTo(expected.Count));

			for (int index = 0; index < expected.Count; index++)
			{
				Assert.That(actual[index].Tick, Is.EqualTo(expected[index].Tick));
				Assert.That(actual[index].HourChanged, Is.EqualTo(expected[index].HourChanged));
				Assert.That(actual[index].DayChanged, Is.EqualTo(expected[index].DayChanged));
				Assert.That(actual[index].Time.Hour, Is.EqualTo(expected[index].Time.Hour));
				Assert.That(actual[index].Time.Minute, Is.EqualTo(expected[index].Time.Minute));
			}
		}
	}
}
