using System;
using System.Collections.Generic;
using UnityEngine;

namespace LifeSim.Infrastructure.Localization
{
	[CreateAssetMenu(fileName = "StringTable", menuName = "LifeSim/String Table")]
	public sealed class StringTable : ScriptableObject
	{
		[SerializeField] private List<Entry> _entries = new List<Entry>();

		public IReadOnlyList<Entry> Entries => _entries;

		public bool TryAdd(string key, string russian, string english)
		{
			foreach (Entry entry in _entries)
			{
				if (entry.Key == key)
				{
					return false;
				}
			}

			_entries.Add(new Entry(key, russian, english));

			return true;
		}

		[Serializable]
		public struct Entry
		{
			[SerializeField] private string _key;
			[SerializeField] private string _russian;
			[SerializeField] private string _english;

			public Entry(string key, string russian, string english)
			{
				_key = key;
				_russian = russian;
				_english = english;
			}

			public string Key => _key;

			public string Russian => _russian;

			public string English => _english;
		}
	}
}
