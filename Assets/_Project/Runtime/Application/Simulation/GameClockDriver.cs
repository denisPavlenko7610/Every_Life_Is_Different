using System;
using LifeSim.Gameplay.Simulation.Clock;

namespace LifeSim.Application.Simulation
{
	public sealed class GameClockDriver
	{
		public const int DefaultMaxStepsPerFrame = 20;

		private readonly GameClock _clock;
		private readonly FixedTickAccumulator _fixedSteps;
		private readonly int _maxStepsPerFrame;

		public GameClockDriver(GameClock clock, int maxStepsPerFrame = DefaultMaxStepsPerFrame)
		{
			if (maxStepsPerFrame <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(maxStepsPerFrame), "Steps per frame must be positive.");
			}

			_clock = clock ?? throw new ArgumentNullException(nameof(clock));
			_fixedSteps = new FixedTickAccumulator(clock.Settings.FixedStepsPerSecond);
			_maxStepsPerFrame = maxStepsPerFrame;
		}

		public GameClock Clock => _clock;

		public int Advance(float deltaSeconds, Action<ClockStep> onStep)
		{
			if (onStep == null)
			{
				throw new ArgumentNullException(nameof(onStep));
			}

			_clock.AccrueFixedSteps(_fixedSteps.Advance(deltaSeconds));

			int processed = 0;

			while (processed < _maxStepsPerFrame && _clock.TryStep(out ClockStep step))
			{
				onStep(step);
				processed++;
			}

			return processed;
		}
	}
}
