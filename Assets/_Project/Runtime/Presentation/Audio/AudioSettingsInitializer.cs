using System;
using LifeSim.Presentation.UI.Settings;
using RD.DependencyInjection;

namespace LifeSim.Presentation.Audio
{
	public sealed class AudioSettingsInitializer : IStartable
	{
		private readonly GameSettings _settings;

		public AudioSettingsInitializer(GameSettings settings)
		{
			_settings = settings ?? throw new ArgumentNullException(nameof(settings));
		}

		public void Start()
		{
			_settings.ApplyAudioSettings();
		}
	}
}