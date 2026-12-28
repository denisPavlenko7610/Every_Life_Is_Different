using LifeSim.Gameplay.Simulation.Clock;

namespace LifeSim.Application.Simulation
{
	public sealed class LiveTimeControls
	{
		public const string PauseOwnerId = "hud.pause";

		private readonly GameClock _clock;

		public LiveTimeControls(GameClock clock)
		{
			_clock = clock;
		}

		public event System.Action Changed;

		public void TogglePause()
		{
			if (_clock.IsPausedBy(PauseOwnerId))
			{
				_clock.ReleasePause(PauseOwnerId);
			}
			else
			{
				_clock.RequestPause(PauseOwnerId);
			}

			Changed?.Invoke();
		}

		public void SelectSpeed(GameSpeed speed)
		{
			_clock.SetSpeed(speed);
			_clock.ReleasePause(PauseOwnerId);
			Changed?.Invoke();
		}
	}
}
