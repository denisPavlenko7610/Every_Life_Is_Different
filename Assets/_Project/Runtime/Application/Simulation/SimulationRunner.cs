using System;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;

namespace LifeSim.Application.Simulation
{
	public sealed class SimulationRunner
	{
		private readonly GameClockDriver _driver;
		private readonly SimulationStepper _stepper;

		private bool _isClosed;

		public SimulationRunner(GameClockDriver driver, SimulationStepper stepper)
		{
			_driver = driver ?? throw new ArgumentNullException(nameof(driver));
			_stepper = stepper ?? throw new ArgumentNullException(nameof(stepper));
		}

		public GameClock Clock => _driver.Clock;

		public bool IsClosed => _isClosed;

		public float TimeScale => _isClosed || Clock.IsPaused ? 0f : (int)Clock.Speed;

		public void Close()
		{
			_isClosed = true;
		}

		public int Advance(float deltaSeconds)
		{
			if (_isClosed)
			{
				return 0;
			}

			return _driver.Advance(deltaSeconds, _stepper.Step);
		}
	}
}
