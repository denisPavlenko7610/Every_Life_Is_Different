namespace LifeSim.Gameplay.Simulation.Clock
{
	public readonly struct GameDateTime
	{
		public GameDateTime(long tick, long day, int hour, int minute, GameDayOfWeek dayOfWeek, DayPhase phase)
		{
			Tick = tick;
			Day = day;
			Hour = hour;
			Minute = minute;
			DayOfWeek = dayOfWeek;
			Phase = phase;
		}

		public long Tick { get; }

		public long Day { get; }

		public int Hour { get; }

		public int Minute { get; }

		public int MinuteOfDay => Hour * GameCalendar.MinutesPerHour + Minute;

		public GameDayOfWeek DayOfWeek { get; }

		public DayPhase Phase { get; }
	}
}
