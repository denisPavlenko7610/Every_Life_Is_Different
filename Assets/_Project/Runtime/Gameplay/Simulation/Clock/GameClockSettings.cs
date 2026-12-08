using System;

namespace LifeSim.Gameplay.Simulation.Clock
{
	public sealed class GameClockSettings
	{
		public const long NoLimit = long.MaxValue;
		public const int DefaultFixedStepsPerSecond = 10;
		public const int DefaultMaxPendingTicks = 100;
		public const int NormalSpeedSecondsPerGameMinute = 1;

		public GameClockSettings(
			long startTick = 0,
			GameDayOfWeek epochDayOfWeek = GameDayOfWeek.Monday,
			long limitTick = NoLimit,
			int fixedStepsPerSecond = DefaultFixedStepsPerSecond,
			int maxPendingTicks = DefaultMaxPendingTicks)
		{
			if (startTick < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(startTick), "Start tick must not be negative.");
			}

			GameCalendar.RequireDayOfWeek(epochDayOfWeek);

			if (limitTick <= startTick)
			{
				throw new ArgumentOutOfRangeException(nameof(limitTick), "Limit tick must be after the start tick.");
			}

			if (fixedStepsPerSecond <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(fixedStepsPerSecond), "Fixed steps per second must be positive.");
			}

			if (maxPendingTicks <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(maxPendingTicks), "Pending tick limit must be positive.");
			}

			StartTick = startTick;
			EpochDayOfWeek = epochDayOfWeek;
			LimitTick = limitTick;
			FixedStepsPerSecond = fixedStepsPerSecond;
			MaxPendingTicks = maxPendingTicks;
		}

		public long StartTick { get; }

		public GameDayOfWeek EpochDayOfWeek { get; }

		public long LimitTick { get; }

		public int FixedStepsPerSecond { get; }

		public int MaxPendingTicks { get; }

		public int FixedStepsPerGameMinute => FixedStepsPerSecond * NormalSpeedSecondsPerGameMinute;
	}
}
