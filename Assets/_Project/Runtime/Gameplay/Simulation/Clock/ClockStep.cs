namespace LifeSim.Gameplay.Simulation.Clock
{
	public readonly struct ClockStep
	{
		public ClockStep(GameDateTime time, bool hourChanged, bool dayChanged)
		{
			Time = time;
			HourChanged = hourChanged;
			DayChanged = dayChanged;
		}

		public GameDateTime Time { get; }

		public long Tick => Time.Tick;

		public bool HourChanged { get; }

		public bool DayChanged { get; }
	}
}
