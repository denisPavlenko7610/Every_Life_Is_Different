using System;
using System.Collections.Generic;
using RD.Audio;
using UnityEngine;

namespace LifeSim.Presentation.Audio
{
	public sealed class AudioLoopRegistry : IDisposable
	{
		private readonly AudioService _audio;
		private readonly Dictionary<string, AudioVoiceHandle> _loops = new Dictionary<string, AudioVoiceHandle>(StringComparer.Ordinal);
		private bool _paused;
		private bool _disposed;

		public AudioLoopRegistry(AudioService audio)
		{
			_audio = audio ?? throw new ArgumentNullException(nameof(audio));
		}

		public int ActiveCount => _loops.Count;

		public bool TryStart(string ownerId, AudioCue cue, Vector3 position)
		{
			ThrowIfDisposed();

			if (string.IsNullOrWhiteSpace(ownerId))
			{
				throw new ArgumentException("Audio loop owner id must not be empty.", nameof(ownerId));
			}

			if (cue == null || !cue.Loop)
			{
				return false;
			}

			StopImmediately(ownerId);

			if (!_audio.TryPlayAt(cue, position, out AudioVoiceHandle handle))
			{
				return false;
			}

			_loops.Add(ownerId, handle);

			if (_paused)
			{
				handle.Pause();
			}

			return true;
		}

		public bool Stop(string ownerId)
		{
			return Stop(ownerId, null);
		}

		public bool Stop(string ownerId, float fadeOutSeconds)
		{
			if (float.IsNaN(fadeOutSeconds) || float.IsInfinity(fadeOutSeconds) || fadeOutSeconds < 0f)
			{
				throw new ArgumentOutOfRangeException(nameof(fadeOutSeconds));
			}

			return Stop(ownerId, (float?)fadeOutSeconds);
		}

		private bool Stop(string ownerId, float? fadeOutSeconds)
		{
			if (string.IsNullOrWhiteSpace(ownerId) || !_loops.TryGetValue(ownerId, out AudioVoiceHandle handle))
			{
				return false;
			}

			_loops.Remove(ownerId);

			if (handle.IsValid)
			{
				if (_paused || fadeOutSeconds == 0f)
				{
					handle.Stop(0f);
				}
				else if (fadeOutSeconds.HasValue)
				{
					handle.Stop(fadeOutSeconds.Value);
				}
				else
				{
					handle.Stop();
				}
			}

			return true;
		}

		private void StopImmediately(string ownerId)
		{
			Stop(ownerId, 0f);
		}

		public bool IsPlaying(string ownerId)
		{
			return ownerId != null && _loops.TryGetValue(ownerId, out AudioVoiceHandle handle) && handle.IsPlaying;
		}

		public void SetPaused(bool paused)
		{
			ThrowIfDisposed();

			if (_paused == paused)
			{
				return;
			}

			_paused = paused;
			List<string> stale = null;

			foreach (KeyValuePair<string, AudioVoiceHandle> pair in _loops)
			{
				if (!pair.Value.IsValid)
				{
					stale ??= new List<string>();
					stale.Add(pair.Key);
					continue;
				}

				if (paused)
				{
					pair.Value.Pause();
				}
				else
				{
					pair.Value.Resume();
				}
			}

			if (stale != null)
			{
				foreach (string ownerId in stale)
				{
					_loops.Remove(ownerId);
				}
			}
		}

		public void StopAll()
		{
			if (_loops.Count == 0)
			{
				return;
			}

			string[] ownerIds = new string[_loops.Count];
			_loops.Keys.CopyTo(ownerIds, 0);

			foreach (string ownerId in ownerIds)
			{
				StopImmediately(ownerId);
			}
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			StopAll();
			_disposed = true;
		}

		private void ThrowIfDisposed()
		{
			if (_disposed)
			{
				throw new ObjectDisposedException(nameof(AudioLoopRegistry));
			}
		}
	}
}