using LifeSim.Application.Simulation;
using UnityEngine;
using RD.DependencyInjection;

namespace LifeSim.Bootstrap
{
	public sealed class SimulationTicker : ITickable
	{
		public const float MaxFrameSeconds = 0.25f;

		private readonly SimulationRunner _runner;

		public SimulationTicker(SimulationRunner runner)
		{
			_runner = runner;
		}

		public void Tick()
		{
			_runner.Advance(Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds));
		}
	}
}
