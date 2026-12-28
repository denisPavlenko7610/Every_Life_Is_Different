using System;
using System.Collections.Generic;
using UnityEngine;

namespace LifeSim.Presentation.Characters
{
	public sealed class CharacterCatalog : ScriptableObject
	{
		public enum Sex
		{
			Female,
			Male
		}

		public enum Age
		{
			Child,
			Adult,
			OlderAdult
		}

		public enum Role
		{
			Casual,
			Party,
			Business,
			Chef,
			Construction,
			Delivery,
			Firefighter,
			Gardener,
			Medical,
			Military,
			Pilot,
			Police,
			Security,
			Sports,
			Woodworker
		}

		[Serializable]
		public sealed class Entry
		{
			[SerializeField] private string _id;
			[SerializeField] private GameObject _prefab;
			[SerializeField] private Sex _sex;
			[SerializeField] private Age _age;
			[SerializeField] private Role _role;
			[SerializeField] private bool _playerEligible;

			public string Id => _id;
			public GameObject Prefab => _prefab;
			public Sex ModelSex => _sex;
			public Age AgeGroup => _age;
			public Role OutfitRole => _role;
			public bool PlayerEligible => _playerEligible;
		}

		[SerializeField] private Entry[] _entries = Array.Empty<Entry>();

		public IReadOnlyList<Entry> Entries => Array.AsReadOnly(_entries);

		public Entry Get(string id)
		{
			foreach (Entry entry in _entries)
			{
				if (string.Equals(entry.Id, id, StringComparison.Ordinal))
				{
					return entry;
				}
			}

			throw new KeyNotFoundException("Unknown character preset: " + id);
		}
	}
}