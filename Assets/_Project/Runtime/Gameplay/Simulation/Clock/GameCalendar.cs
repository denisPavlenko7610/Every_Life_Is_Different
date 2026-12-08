using System;

namespace LifeSim.Gameplay.Simulation.Clock
{
	public static class GameCalendar
	{
		public const int MinutesPerHour = 60;
		public const int HoursPerDay = 24;
		public const int MinutesPerDay = MinutesPerHour * HoursPerDay;
		public const int DaysPerWeek = 7;

		public const int MorningStartHour = 6;
		public const int AfternoonStartHour = 12;
		public const int EveningStartHour = 18;
		public const int NightStartHour = 22;

		public static GameDateTime At(long tick, GameDayOfWeek epochDayOfWeek)
		{
			if (tick < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(tick), "Game tick must not be negative.");
			}

			RequireDayOfWeek(epochDayOfWeek);

			long day = tick / MinutesPerDay;
			int minuteOfDay = (int)(tick % MinutesPerDay);
			int hour = minuteOfDay / MinutesPerHour;
			int minute = minuteOfDay % MinutesPerHour;
			GameDayOfWeek dayOfWeek = (GameDayOfWeek)(((long)epochDayOfWeek + day) % DaysPerWeek);

			return new GameDateTime(tick, day, hour, minute, dayOfWeek, PhaseOfHour(hour));
		}

		public static DayPhase PhaseOfHour(int hour)
		{
			if (hour < 0 || hour >= HoursPerDay)
			{
				throw new ArgumentOutOfRangeException(nameof(hour), "Hour must be within a day.");
			}

			if (hour >= NightStartHour || hour < MorningStartHour)
			{
				return DayPhase.Night;
			}

			if (hour < AfternoonStartHour)
			{
				return DayPhase.Morning;
			}

			return hour < EveningStartHour ? DayPhase.Afternoon : DayPhase.Evening;
		}

		public static bool IsHourBoundary(long tick)
		{
			return tick % MinutesPerHour == 0;
		}

		public static bool IsDayBoundary(long tick)
		{
			return tick % MinutesPerDay == 0;
		}

		public static void RequireDayOfWeek(GameDayOfWeek dayOfWeek)
		{
			if (!Enum.IsDefined(typeof(GameDayOfWeek), dayOfWeek))
			{
				throw new ArgumentOutOfRangeException(nameof(dayOfWeek), "Unknown day of week.");
			}
		}
	}
}
