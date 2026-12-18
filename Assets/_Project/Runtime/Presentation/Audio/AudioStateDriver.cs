using System;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.UI.Common;
using RD.DependencyInjection;

namespace LifeSim.Presentation.Audio
{
	public sealed class AudioStateDriver : IStartable, ITickable
	{
		private readonly GameClock _clock;
		private readonly UiRouter _router;
		private readonly MusicController _music;
		private readonly AudioLoopRegistry _loops;
		private AudioMusicState? _musicState;
		private bool? _paused;

		public AudioStateDriver(GameClock clock, UiRouter router, MusicController music, AudioLoopRegistry loops)
		{
			_clock = clock ?? throw new ArgumentNullException(nameof(clock));
			_router = router ?? throw new ArgumentNullException(nameof(router));
			_music = music ?? throw new ArgumentNullException(nameof(music));
			_loops = loops ?? throw new ArgumentNullException(nameof(loops));
		}

		public void Start()
		{
			UpdateState();
		}

		public void Tick()
		{
			UpdateState();
		}


		public static AudioMusicState StateForHour(int hour)
		{
			if (hour < 0 || hour >= 24)
			{
				throw new ArgumentOutOfRangeException(nameof(hour));
			}

			if (hour < 6 || hour >= 22)
			{
				return AudioMusicState.Night;
			}

			if (hour < 12)
			{
				return AudioMusicState.Morning;
			}

			return hour < 18 ? AudioMusicState.Day : AudioMusicState.Evening;
		}

		private void UpdateState()
		{
			AudioMusicState state = _router.Current == UiRoute.Build ? AudioMusicState.BuildMode : StateForHour(_clock.Now.Hour);

			if (_musicState != state)
			{
				_music.SetState(state);
				_musicState = state;
			}

			if (_paused != _clock.IsPaused)
			{
				_loops.SetPaused(_clock.IsPaused);
				_paused = _clock.IsPaused;
			}

			_music.Tick();
		}
	}
}