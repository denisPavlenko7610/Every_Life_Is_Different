using System;
using RD.Audio;
using UnityEngine;
using UnityEngine.Audio;

namespace LifeSim.Presentation.Audio
{
	[CreateAssetMenu(menuName = "LifeSim/Audio/Clip Definition")]
	public sealed class AudioClipDefinition : ScriptableObject
	{
		[SerializeField] private string _key;
		[SerializeField] private AudioCue _cue;
		[SerializeField] private AudioBus _bus;
		[SerializeField] private AudioMusicState _musicState;
		[SerializeField] private string _actionId;
		[SerializeField] private AudioCueSignal _signal;

		public string Key => _key;

		public AudioCue Cue => _cue;

		public AudioBus Bus => _bus;

		public AudioMusicState MusicState => _musicState;

		public string ActionId => _actionId;

		public AudioCueSignal Signal => _signal;

		public bool TryValidate(out string error)
		{
			if (string.IsNullOrWhiteSpace(_key))
			{
				error = "Audio definition key must not be empty.";

				return false;
			}

			if (_cue == null)
			{
				error = "Audio definition requires an RD.Audio cue.";

				return false;
			}

			if (!Enum.IsDefined(typeof(AudioBus), _bus) || !Enum.IsDefined(typeof(AudioMusicState), _musicState)
				|| !Enum.IsDefined(typeof(AudioCueSignal), _signal))
			{
				error = "Audio definition contains an unknown bus, music state, or signal.";

				return false;
			}

			if (_cue.Output == null || _cue.Output.audioMixer == null)
			{
				error = "Audio cue must route to a group in a project AudioMixer.";

				return false;
			}

			AudioMixerGroup expectedGroup;

			try
			{
				expectedGroup = AudioMixerBuses.FindGroup(_cue.Output.audioMixer, _bus);
			}
			catch (InvalidOperationException exception)
			{
				error = exception.Message;

				return false;
			}

			if (_cue.Output != expectedGroup)
			{
				error = "Audio cue output does not match the definition bus.";

				return false;
			}

			if ((_bus == AudioBus.Music || _bus == AudioBus.Ui)
				&& (_cue.SpatialBlend != 0f || !_cue.IgnoreListenerPause || _cue.Loop))
			{
				error = "Music and UI cues must be 2D, ignore listener pause, and not loop.";

				return false;
			}

			if ((_bus == AudioBus.Ambience || _bus == AudioBus.WorldSfx || _bus == AudioBus.FoleySfx)
				&& (_cue.SpatialBlend <= 0f || _cue.IgnoreListenerPause))
			{
				error = "World audio cues must be spatial and respect listener pause.";

				return false;
			}

			if (_bus == AudioBus.Music && (_cue.Loop || _signal != AudioCueSignal.None || _cue.CooldownSeconds > 0f
				|| _cue.FadeInSeconds <= 0f || _cue.FadeOutSeconds <= 0f))
			{
				error = "Music definitions must use non-looping cues with crossfade times, no cooldown, and no action signal.";

				return false;
			}

			if (_bus == AudioBus.Ambience && (!_cue.Loop || _cue.FadeInSeconds <= 0f || _cue.FadeOutSeconds <= 0f))
			{
				error = "Ambience definitions must use looping cues with fades.";

				return false;
			}

			if (_signal != AudioCueSignal.None && string.IsNullOrWhiteSpace(_actionId))
			{
				error = "Action audio signals require a stable action id.";

				return false;
			}

			if (_signal != AudioCueSignal.None && _signal != AudioCueSignal.ActionStarted && _cue.Loop)
			{
				error = "Action completion and failure cues must be one-shots.";

				return false;
			}

			if (_signal == AudioCueSignal.ActionStarted && _cue.Loop
				&& (_cue.FadeInSeconds <= 0f || _cue.FadeOutSeconds <= 0f))
			{
				error = "Action loop cues must define fade-in and fade-out durations.";

				return false;
			}

			error = null;

			return true;
		}

		private void OnValidate()
		{
			_key = _key?.Trim();
			_actionId = _actionId?.Trim();
		}
	}
}