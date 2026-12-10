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

		public CharacterRegistrySnapshot CaptureSnapshot()
		{
			List<CharacterSnapshot> characters = new List<CharacterSnapshot>();

			foreach (Character character in _ordered)
			{
				characters.Add(new CharacterSnapshot
				{
					Id = character.Id,
					Control = character.Control,
					Definition = character.Definition.CaptureSnapshot(),
					State = character.State.CaptureSnapshot()
				});
			}

			return new CharacterRegistrySnapshot { Characters = characters.ToArray() };
		}

		public bool TryRestoreSnapshot(CharacterRegistrySnapshot snapshot)
		{
			if (snapshot == null || snapshot.Characters == null || _byId.Count > 0)
			{
				return false;
			}

			CharacterRegistry restored = new CharacterRegistry(_needsRules);

			try
			{
				foreach (CharacterSnapshot saved in snapshot.Characters)
				{
					if (saved == null || saved.Definition == null || saved.State == null
						|| !Enum.IsDefined(typeof(CharacterControl), saved.Control)
						|| !CharacterDefinition.TryRestoreSnapshot(saved.Definition, out CharacterDefinition definition)
						|| definition.Id != saved.Id
						|| !CharacterState.TryRestoreSnapshot(_needsRules, saved.State, out CharacterState state))
					{
						return false;
					}

					restored.Register(definition, saved.Control, state);
				}
			}
			catch (ArgumentException)
			{
				return false;
			}
			catch (InvalidOperationException)
			{
				return false;
			}

			_byId.Clear();
			_ordered.Clear();

			foreach (Character character in restored._ordered)
			{
				_byId.Add(character.Id, character);
				_ordered.Add(character);
			}

			return true;
		}

		public Character Register(string id, CharacterControl control, string accountId)
		{
			CharacterDefinition definition = new CharacterDefinition(id, id, CharacterDefinition.UnassignedAppearanceId, new string[0], new string[0], new string[0]);

			return Register(definition, control, accountId);
		}

		public Character Register(CharacterDefinition definition, CharacterControl control, string accountId)
		{
			if (definition == null)
			{
				throw new ArgumentNullException(nameof(definition));
			}

			CharacterState state = new CharacterState(accountId, new NeedsState(_needsRules));

			return Register(definition, control, state);
		}

		private Character Register(CharacterDefinition definition, CharacterControl control, CharacterState state)
		{
			string id = definition.Id;

			if (string.IsNullOrWhiteSpace(id))
			{
				throw new ArgumentException("Character id must not be empty.", nameof(id));
			}

			if (!Enum.IsDefined(typeof(CharacterControl), control))
			{
				throw new ArgumentOutOfRangeException(nameof(control), "Unknown control kind.");
			}

			if (_byId.ContainsKey(id))
			{
				throw new InvalidOperationException("Character '" + id + "' is already registered.");
			}

			Character character = new Character(definition, control, state);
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

	[Serializable]
	public sealed class CharacterRegistrySnapshot
	{
		public CharacterSnapshot[] Characters;
	}

	[Serializable]
	public sealed class CharacterSnapshot
	{
		public string Id;
		public CharacterControl Control;
		public CharacterDefinitionSnapshot Definition;
		public CharacterStateSnapshot State;
		public string AccountId;
		public NeedsStateSnapshot Needs;
	}
}
