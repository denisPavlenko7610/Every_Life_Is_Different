using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Needs;

namespace LifeSim.Gameplay.Characters
{
	public sealed class CharacterRegistry
	{
		private readonly NeedsRules _needsRules;
		private readonly Dictionary<string, Character> _byId = new Dictionary<string, Character>(StringComparer.Ordinal);
		private readonly List<Character> _ordered = new List<Character>();

		public CharacterRegistry(NeedsRules needsRules)
		{
			_needsRules = needsRules ?? throw new ArgumentNullException(nameof(needsRules));
		}

		public IReadOnlyList<Character> All => _ordered;

		public Character Register(string id, CharacterControl control, string accountId)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				throw new ArgumentException("Character id must not be empty.", nameof(id));
			}

			if (string.IsNullOrWhiteSpace(accountId))
			{
				throw new ArgumentException("Account id must not be empty.", nameof(accountId));
			}

			if (!Enum.IsDefined(typeof(CharacterControl), control))
			{
				throw new ArgumentOutOfRangeException(nameof(control), "Unknown control kind.");
			}

			if (_byId.ContainsKey(id))
			{
				throw new InvalidOperationException("Character '" + id + "' is already registered.");
			}

			Character character = new Character(id, control, accountId, new NeedsState(_needsRules));
			_byId.Add(id, character);
			int index = _ordered.FindIndex(existing => string.CompareOrdinal(existing.Id, id) > 0);

			if (index < 0)
			{
				_ordered.Add(character);
			}
			else
			{
				_ordered.Insert(index, character);
			}

			return character;
		}

		public bool Contains(string id)
		{
			return id != null && _byId.ContainsKey(id);
		}

		public bool TryGet(string id, out Character character)
		{
			character = null;

			return id != null && _byId.TryGetValue(id, out character);
		}

		public Character Get(string id)
		{
			if (!TryGet(id, out Character character))
			{
				throw new KeyNotFoundException("Character '" + id + "' is not registered.");
			}

			return character;
		}
	}
}
