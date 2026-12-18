using System;
using UnityEngine;
using UnityEngine.Audio;

namespace LifeSim.Presentation.Audio
{
	public static class AudioMixerBuses
	{
		public const string MasterGroupPath = "Master";
		public const string MusicGroupPath = "Music";
		public const string AmbienceGroupPath = "Ambience";
		public const string SfxGroupPath = "SFX";
		public const string UiGroupPath = "UI";
		public const string MasterVolumeParameter = "MasterVolume";
		public const string MusicVolumeParameter = "MusicVolume";
		public const string AmbienceVolumeParameter = "AmbienceVolume";
		public const string SfxVolumeParameter = "SfxVolume";
		public const string UiVolumeParameter = "UiVolume";

		private const float MinimumDecibels = -80f;

		public static string GroupPath(AudioBus bus)
		{
			return bus switch
			{
				AudioBus.Music => MusicGroupPath,
				AudioBus.Ambience => AmbienceGroupPath,
				AudioBus.WorldSfx => SfxGroupPath + "/World",
				AudioBus.FoleySfx => SfxGroupPath + "/Foley",
				AudioBus.Ui => UiGroupPath,
				_ => throw new ArgumentOutOfRangeException(nameof(bus), bus, "Unknown audio bus.")
			};
		}

		public static string VolumeParameter(AudioBus bus)
		{
			return bus switch
			{
				AudioBus.Music => MusicVolumeParameter,
				AudioBus.Ambience => AmbienceVolumeParameter,
				AudioBus.WorldSfx or AudioBus.FoleySfx => SfxVolumeParameter,
				AudioBus.Ui => UiVolumeParameter,
				_ => throw new ArgumentOutOfRangeException(nameof(bus), bus, "Unknown audio bus.")
			};
		}

		public static float DecibelsFor(float normalizedVolume)
		{
			float volume = Mathf.Clamp01(normalizedVolume);

			return volume <= 0f ? MinimumDecibels : Mathf.Max(MinimumDecibels, 20f * Mathf.Log10(volume));
		}

		public static void SetVolume(AudioMixer mixer, string parameter, float normalizedVolume)
		{
			if (mixer == null)
			{
				throw new ArgumentNullException(nameof(mixer));
			}

			if (string.IsNullOrWhiteSpace(parameter))
			{
				throw new ArgumentException("Mixer parameter must not be empty.", nameof(parameter));
			}

			if (!mixer.SetFloat(parameter, DecibelsFor(normalizedVolume)))
			{
				throw new InvalidOperationException("Audio mixer parameter is unavailable: " + parameter);
			}
		}

		public static AudioMixerGroup FindGroup(AudioMixer mixer, AudioBus bus)
		{
			if (mixer == null)
			{
				throw new ArgumentNullException(nameof(mixer));
			}

			AudioMixerGroup[] groups = mixer.FindMatchingGroups(GroupPath(bus));

			if (groups.Length != 1)
			{
				throw new InvalidOperationException("Audio mixer must contain exactly one group for " + GroupPath(bus) + ".");
			}

			return groups[0];
		}
	}
}