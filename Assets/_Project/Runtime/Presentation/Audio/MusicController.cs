using System;
using System.Collections.Generic;
using RD.Audio;

namespace LifeSim.Presentation.Audio
{
	public sealed class MusicController : IDisposable
	{
		private readonly AudioService _audio;
		private readonly AudioCueCatalog _catalog;
		private readonly Dictionary<AudioMusicState, int> _nextTrack = new Dictionary<AudioMusicState, int>();
		private AudioVoiceHandle _activeHandle;
		private AudioClipDefinition _activeDefinition;
		private AudioMusicState? _state;
		private bool _advancePending;
		private bool _disposed;

		public MusicController(AudioService audio, AudioCueCatalog catalog)
		{
			_audio = audio ?? throw new ArgumentNullException(nameof(audio));
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_audio.VoiceCompleted += OnVoiceCompleted;
		}

		public AudioMusicState? State => _state;

		public string CurrentTrackKey => _activeDefinition?.Key;

		public void SetState(AudioMusicState state)
		{
			ThrowIfDisposed();

			if (!Enum.IsDefined(typeof(AudioMusicState), state))
			{
				throw new ArgumentOutOfRangeException(nameof(state), state, "Unknown music state.");
			}

			if (_state == state)
			{
				return;
			}

			_state = state;
			_advancePending = false;
			StartNextTrack(state);
		}

		public void Tick()
		{
			if (_disposed || !_advancePending || !_state.HasValue)
			{
				return;
			}

			_advancePending = false;
			StartNextTrack(_state.Value);
		}

		public void Stop()
		{
			ThrowIfDisposed();
			StopCurrent(_activeDefinition == null ? 0f : _activeDefinition.Cue.FadeOutSeconds);
		}

		public void Stop(float fadeOutSeconds)
		{
			ThrowIfDisposed();
			StopCurrent(fadeOutSeconds);
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_audio.VoiceCompleted -= OnVoiceCompleted;
			StopCurrent(0f);
			_disposed = true;
		}

		private void StartNextTrack(AudioMusicState state)
		{
			AudioClipDefinition definition = NextTrack(state);

			if (definition == null)
			{
				Stop();

				return;
			}

			if (_activeDefinition != null && _activeDefinition.Key == definition.Key && _activeHandle.IsValid)
			{
				return;
			}

			if (!_audio.TryPlay(definition.Cue, out AudioVoiceHandle nextHandle))
			{
				Stop();

				return;
			}

			AudioVoiceHandle previousHandle = _activeHandle;
			AudioClipDefinition previousDefinition = _activeDefinition;
			_activeHandle = nextHandle;
			_activeDefinition = definition;

			if (previousHandle.IsValid && previousDefinition != null)
			{
				previousHandle.Stop(previousDefinition.Cue.FadeOutSeconds);
			}
		}

		private AudioClipDefinition NextTrack(AudioMusicState state)
		{
			IReadOnlyList<AudioClipDefinition> tracks = _catalog.MusicFor(state);

			if (tracks.Count == 0)
			{
				return null;
			}

			_nextTrack.TryGetValue(state, out int index);
			AudioClipDefinition selected = tracks[index % tracks.Count];
			_nextTrack[state] = (index + 1) % tracks.Count;

			return selected;
		}

		private void StopCurrent(float fadeOutSeconds)
		{
			_advancePending = false;

			if (_activeHandle.IsValid)
			{
				_activeHandle.Stop(fadeOutSeconds);
			}

			_activeHandle = default;
			_activeDefinition = null;
		}

		private void OnVoiceCompleted(AudioVoiceEvent voiceEvent)
		{
			if (!_disposed && _activeHandle.Equals(voiceEvent.Handle))
			{
				_activeHandle = default;
				_activeDefinition = null;
				_advancePending = true;
			}
		}

		private void ThrowIfDisposed()
		{
			if (_disposed)
			{
				throw new ObjectDisposedException(nameof(MusicController));
			}
		}
	}
}