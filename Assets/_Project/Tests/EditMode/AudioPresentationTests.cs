using System;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.Audio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Audio;

namespace LifeSim.EditModeTests
{
	public sealed class AudioPresentationTests
	{
		private const string MixerPath = "Assets/_Project/Settings/Audio/GameAudio.mixer";

		[TestCase(0, AudioMusicState.Night)]
		[TestCase(5, AudioMusicState.Night)]
		[TestCase(6, AudioMusicState.Morning)]
		[TestCase(11, AudioMusicState.Morning)]
		[TestCase(12, AudioMusicState.Day)]
		[TestCase(17, AudioMusicState.Day)]
		[TestCase(18, AudioMusicState.Evening)]
		[TestCase(21, AudioMusicState.Evening)]
		[TestCase(22, AudioMusicState.Night)]
		[TestCase(23, AudioMusicState.Night)]
		public void MusicStateForHour_UsesStableDaypartBoundaries(int hour, AudioMusicState expected)
		{
			Assert.AreEqual(expected, AudioStateDriver.StateForHour(hour));
		}

		[TestCase(-1)]
		[TestCase(24)]
		public void MusicStateForHour_RejectsInvalidHours(int hour)
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => AudioStateDriver.StateForHour(hour));
		}

		[Test]
		public void VolumeConversion_ClampsNormalizedValuesAndProvidesMute()
		{
			Assert.AreEqual(-80f, AudioMixerBuses.DecibelsFor(0f));
			Assert.AreEqual(0f, AudioMixerBuses.DecibelsFor(1f));
			Assert.AreEqual(-80f, AudioMixerBuses.DecibelsFor(-1f));
			Assert.AreEqual(0f, AudioMixerBuses.DecibelsFor(2f));
			Assert.AreEqual(-6.0206f, AudioMixerBuses.DecibelsFor(0.5f), 0.001f);
		}

		[TestCase(0.2f, GameSpeed.Normal, 0.2f)]
		[TestCase(0.2f, GameSpeed.Fast, 0.6f)]
		[TestCase(0.2f, GameSpeed.Fastest, 2f)]
		public void ActionCueCooldown_ScalesWithGameSpeed(float baseSeconds, GameSpeed speed, float expectedSeconds)
		{
			Assert.AreEqual(expectedSeconds, AudioActionSignalBridge.CooldownFor(baseSeconds, speed), 0.001f);
		}

		[Test]
		public void ActionCueCooldown_RejectsInvalidInputs()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => AudioActionSignalBridge.CooldownFor(-1f, GameSpeed.Normal));
			Assert.Throws<ArgumentOutOfRangeException>(() => AudioActionSignalBridge.CooldownFor(float.NaN, GameSpeed.Normal));
			Assert.Throws<ArgumentOutOfRangeException>(() => AudioActionSignalBridge.CooldownFor(1f, (GameSpeed)0));
		}

		[Test]
		public void Mixer_ContainsRoutedGroupsAndEveryExposedVolumeParameter()
		{
			AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);

			Assert.IsNotNull(mixer);
			Assert.IsNotNull(AudioMixerBuses.FindGroup(mixer, AudioBus.Music));
			Assert.IsNotNull(AudioMixerBuses.FindGroup(mixer, AudioBus.Ambience));
			Assert.IsNotNull(AudioMixerBuses.FindGroup(mixer, AudioBus.WorldSfx));
			Assert.IsNotNull(AudioMixerBuses.FindGroup(mixer, AudioBus.FoleySfx));
			Assert.IsNotNull(AudioMixerBuses.FindGroup(mixer, AudioBus.Ui));

			string[] parameters =
			{
				AudioMixerBuses.MasterVolumeParameter,
				AudioMixerBuses.MusicVolumeParameter,
				AudioMixerBuses.AmbienceVolumeParameter,
				AudioMixerBuses.SfxVolumeParameter,
				AudioMixerBuses.UiVolumeParameter
			};

			foreach (string parameter in parameters)
			{
				Assert.IsTrue(mixer.GetFloat(parameter, out _), parameter);
			}
		}

		[Test]
		public void CueCatalog_EmptyCatalogHasNoMusicOrActionCues()
		{
			AudioCueCatalog catalog = new AudioCueCatalog(null);

			Assert.AreEqual(0, catalog.Definitions.Count);
			Assert.AreEqual(0, catalog.MusicFor(AudioMusicState.Morning).Count);
			Assert.IsFalse(catalog.TryGetActionCue("cook", AudioCueSignal.ActionStarted, out _));
			Assert.IsFalse(catalog.TryGetActionCue("cook", AudioCueSignal.None, out _));
		}

		[Test]
		public void CueCatalog_RejectsNullDefinitionEntries()
		{
			Assert.Throws<ArgumentException>(() => new AudioCueCatalog(new AudioClipDefinition[] { null }));
		}
	}
}