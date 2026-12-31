using System;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Simulation.Clock;

namespace LifeSim.Gameplay.Simulation
{
	public sealed class SimulationStepper
	{
		private const int TicksPerStep = 1;

		private readonly CharacterRegistry _characters;
		private readonly ActionService _service;
		private readonly ActionQueueService _queue;
		private readonly DailyIncome _dailyIncome;

		public SimulationStepper(CharacterRegistry characters, ActionService service, ActionQueueService queue, DailyIncome dailyIncome = null)
		{
			_characters = characters ?? throw new ArgumentNullException(nameof(characters));
			_service = service ?? throw new ArgumentNullException(nameof(service));
			_queue = queue ?? throw new ArgumentNullException(nameof(queue));
			_dailyIncome = dailyIncome;
		}

		public void Step(ClockStep step)
		{
			foreach (Character character in _characters.All)
			{
				character.Needs.Advance(TicksPerStep, _service.IsPerforming(character.Id, ActionService.SleepActionId));
			}

			_service.Advance(TicksPerStep);

			if (step.DayChanged)
			{
				_dailyIncome?.Pay(step.Tick);
			}

			_queue.Advance(TicksPerStep);
		}
	}
}
