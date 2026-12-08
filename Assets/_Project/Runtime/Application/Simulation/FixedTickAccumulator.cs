using System;

namespace LifeSim.Application.Simulation
{
	public sealed class FixedTickAccumulator
	{
		public const int DefaultTicksPerSecond = 10;

		private double _remainderTicks;

		public FixedTickAccumulator(int ticksPerSecond = DefaultTicksPerSecond)
		{
			if (ticksPerSecond <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(ticksPerSecond), "Ticks per second must be positive.");
			}

			TicksPerSecond = ticksPerSecond;
		}

		public int TicksPerSecond { get; }

		public int Advance(float deltaSeconds)
		{
			if (deltaSeconds <= 0f || float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds))
			{
				return 0;
			}

			_remainderTicks += (double)deltaSeconds * TicksPerSecond;
			int ticks = (int)_remainderTicks;
			_remainderTicks -= ticks;

			return ticks;
		}

		public void Reset()
		{
			_remainderTicks = 0d;
		}
	}
}
