using System;
using RD.DependencyInjection;

namespace LifeSim.Presentation.Audio
{
	public sealed class MainMenuAudioInitializer : IStartable, ITickable
	{
		private readonly MusicController _music;

		public MainMenuAudioInitializer(MusicController music)
		{
			_music = music ?? throw new ArgumentNullException(nameof(music));
		}

		public void Start()
		{
			_music.SetState(AudioMusicState.MainMenu);
		}

		public void Tick()
		{
			_music.Tick();
		}
	}
}