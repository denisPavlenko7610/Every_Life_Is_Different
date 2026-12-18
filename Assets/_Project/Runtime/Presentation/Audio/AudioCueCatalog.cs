using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LifeSim.Presentation.Audio
{
	public sealed class AudioCueCatalog
	{
		private readonly Dictionary<AudioMusicState, List<AudioClipDefinition>> _musicByState = new Dictionary<AudioMusicState, List<AudioClipDefinition>>();
		private readonly Dictionary<string, AudioClipDefinition> _actionCues = new Dictionary<string, AudioClipDefinition>(StringComparer.Ordinal);
		private readonly AudioClipDefinition[] _definitions;
		private readonly ReadOnlyCollection<AudioClipDefinition> _readOnlyDefinitions;

		public AudioCueCatalog(AudioClipDefinition[] definitions)
		{
			_definitions = definitions == null ? Array.Empty<AudioClipDefinition>() : (AudioClipDefinition[])definitions.Clone();
			_readOnlyDefinitions = Array.AsReadOnly(_definitions);
			HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);

			foreach (AudioClipDefinition definition in _definitions)
			{
				if (definition == null)
				{
					throw new ArgumentException("Audio definition list cannot contain null entries.", nameof(definitions));
				}

				if (!definition.TryValidate(out string error))
				{
					throw new ArgumentException("Invalid audio definition '" + definition.name + "': " + error, nameof(definitions));
				}

				if (!keys.Add(definition.Key))
				{
					throw new ArgumentException("Audio definition keys must be unique: " + definition.Key, nameof(definitions));
				}

				if (definition.Bus == AudioBus.Music)
				{
					if (!_musicByState.TryGetValue(definition.MusicState, out List<AudioClipDefinition> tracks))
					{
						tracks = new List<AudioClipDefinition>();
						_musicByState.Add(definition.MusicState, tracks);
					}

					tracks.Add(definition);
				}

				if (definition.Signal != AudioCueSignal.None)
				{
					string actionCueKey = ActionCueKey(definition.ActionId, definition.Signal);

					if (_actionCues.ContainsKey(actionCueKey))
					{
						throw new ArgumentException("Action audio signal is duplicated for " + definition.ActionId + ".", nameof(definitions));
					}

					_actionCues.Add(actionCueKey, definition);
				}
			}
		}

		public IReadOnlyList<AudioClipDefinition> Definitions => _readOnlyDefinitions;

		public IReadOnlyList<AudioClipDefinition> MusicFor(AudioMusicState state)
		{
			return _musicByState.TryGetValue(state, out List<AudioClipDefinition> tracks) ? tracks.AsReadOnly() : Array.Empty<AudioClipDefinition>();
		}

		public bool TryGetActionCue(string actionId, AudioCueSignal signal, out AudioClipDefinition definition)
		{
			definition = null;

			return !string.IsNullOrWhiteSpace(actionId) && signal != AudioCueSignal.None
				&& _actionCues.TryGetValue(ActionCueKey(actionId, signal), out definition);
		}

		private static string ActionCueKey(string actionId, AudioCueSignal signal)
		{
			return actionId + "\u001f" + (int)signal;
		}
	}
}