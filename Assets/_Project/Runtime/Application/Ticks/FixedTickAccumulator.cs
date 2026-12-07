using System;

namespace LifeSim.Application.Ticks
{
	public sealed class FixedTickAccumulator
	{
		public const int DefaultTicksPerSecond = 10;

		private readonly double _secondsPerTick;
		private double _remainderSeconds;

		public FixedTickAccumulator(int ticksPerSecond = DefaultTicksPerSecond)
		{
			if (ticksPerSecond <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(ticksPerSecond), "Ticks per second must be positive.");
			}

			TicksPerSecond = ticksPerSecond;
			_secondsPerTick = 1d / ticksPerSecond;
		}

		public int TicksPerSecond { get; }

		public int Advance(float deltaSeconds)
		{
			if (deltaSeconds <= 0f || float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds))
			{
				return 0;
			}

			_remainderSeconds += deltaSeconds;
			int ticks = (int)(_remainderSeconds / _secondsPerTick);
			_remainderSeconds -= ticks * _secondsPerTick;

			return ticks;
		}

		public void Reset()
		{
			_remainderSeconds = 0d;
		}
	}
}
