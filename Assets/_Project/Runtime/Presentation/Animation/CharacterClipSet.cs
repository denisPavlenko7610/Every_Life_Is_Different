using System;
using System.Collections.Generic;
using UnityEngine;

namespace LifeSim.Presentation.Animation
{
	public sealed class CharacterClipSet : ScriptableObject
	{
		[SerializeField] private Entry[] _entries = Array.Empty<Entry>();

		public IReadOnlyList<Entry> Entries => _entries;

		public void Configure(Entry[] entries)
		{
			_entries = entries ?? throw new ArgumentNullException(nameof(entries));
		}

		public int IndexOf(string key)
		{
			return Array.FindIndex(_entries, entry => entry.Key == key);
		}

		[Serializable]
		public struct Entry
		{
			public string Key;
			public AnimationClip Clip;
			public RootTrack Root;
			public Vector3 Offset;
		}
	}
}
