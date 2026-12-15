using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Characters;

namespace LifeSim.Gameplay.Knowledge
{
	public sealed class MemoryEntry
	{
		internal MemoryEntry(string actorId, string factId, long createdAtTick, int importance, int decayPerTick)
		{
			ActorId = actorId;
			FactId = factId;
			CreatedAtTick = createdAtTick;
			Importance = importance;
			DecayPerTick = decayPerTick;
		}

		public string ActorId { get; }

		public string FactId { get; }

		public long CreatedAtTick { get; }

		public int Importance { get; }

		public int DecayPerTick { get; }

		public int ImportanceAt(long gameTick)
		{
			if (gameTick < CreatedAtTick)
			{
				throw new ArgumentOutOfRangeException(nameof(gameTick), "Memory cannot be read before it was created.");
			}

			if (DecayPerTick == 0 || Importance == 0)
			{
				return Importance;
			}

			long elapsedTicks = gameTick - CreatedAtTick;

			if (elapsedTicks >= (Importance + (long)DecayPerTick - 1) / DecayPerTick)
			{
				return 0;
			}

			return Importance - (int)(elapsedTicks * DecayPerTick);
		}
	}

	[Serializable]
	public sealed class MemoryServiceSnapshot
	{
		public MemoryEntrySnapshot[] Entries;
	}

	[Serializable]
	public sealed class MemoryEntrySnapshot
	{
		public string ActorId;
		public string FactId;
		public long CreatedAtTick;
		public int Importance;
		public int DecayPerTick;
	}

	public sealed class MemoryService
	{
		private readonly CharacterRegistry _characters;
		private readonly WorldFactRegistry _facts;
		private readonly KnowledgeService _knowledge;
		private readonly List<MemoryEntry> _entries = new List<MemoryEntry>();
		private readonly IReadOnlyList<MemoryEntry> _readOnlyEntries;

		public MemoryService(CharacterRegistry characters, WorldFactRegistry facts, KnowledgeService knowledge)
		{
			_characters = characters ?? throw new ArgumentNullException(nameof(characters));
			_facts = facts ?? throw new ArgumentNullException(nameof(facts));
			_knowledge = knowledge ?? throw new ArgumentNullException(nameof(knowledge));
			_readOnlyEntries = _entries.AsReadOnly();
		}

		public IReadOnlyList<MemoryEntry> All => _readOnlyEntries;

		public bool TryGet(string actorId, string factId, out MemoryEntry memory)
		{
			int index = FindEntryIndex(_entries, actorId, factId);
			memory = index < 0 ? null : _entries[index];

			return memory != null;
		}

		public bool Remember(string actorId, string factId, long gameTick, int importance, int decayPerTick)
		{
			ValidateActorAndTick(actorId, gameTick);

			if (!_facts.TryGet(factId, out WorldFact fact)
				|| !_knowledge.TryGet(actorId, factId, out KnowledgeEntry knowledge)
				|| gameTick < fact.GameTick || gameTick < knowledge.LearnedAtTick)
			{
				return false;
			}

			ValidateMemoryValues(importance, decayPerTick);
			MemoryEntry entry = new MemoryEntry(actorId, factId, gameTick, importance, decayPerTick);
			int index = FindEntryIndex(_entries, actorId, factId);

			if (index < 0)
			{
				InsertSorted(_entries, entry);

				return true;
			}

			if (gameTick < _entries[index].CreatedAtTick)
			{
				throw new ArgumentOutOfRangeException(nameof(gameTick), "Memory time must not move backwards.");
			}

			_entries[index] = entry;

			return true;
		}

		public MemoryServiceSnapshot CaptureSnapshot()
		{
			MemoryEntrySnapshot[] entries = new MemoryEntrySnapshot[_entries.Count];

			for (int index = 0; index < _entries.Count; index++)
			{
				MemoryEntry entry = _entries[index];
				entries[index] = new MemoryEntrySnapshot
				{
					ActorId = entry.ActorId,
					FactId = entry.FactId,
					CreatedAtTick = entry.CreatedAtTick,
					Importance = entry.Importance,
					DecayPerTick = entry.DecayPerTick
				};
			}

			return new MemoryServiceSnapshot { Entries = entries };
		}

		public bool TryRestoreSnapshot(MemoryServiceSnapshot snapshot, long currentTick)
		{
			if (snapshot == null || snapshot.Entries == null || currentTick < 0 || _entries.Count > 0)
			{
				return false;
			}

			List<MemoryEntry> restored = new List<MemoryEntry>(snapshot.Entries.Length);

			foreach (MemoryEntrySnapshot saved in snapshot.Entries)
			{
				if (saved == null || string.IsNullOrWhiteSpace(saved.ActorId) || string.IsNullOrWhiteSpace(saved.FactId)
					|| !_characters.Contains(saved.ActorId)
					|| !_facts.Contains(saved.FactId)
					|| !_knowledge.TryGet(saved.ActorId, saved.FactId, out KnowledgeEntry knowledge)
					|| saved.CreatedAtTick < knowledge.LearnedAtTick || saved.CreatedAtTick > currentTick
					|| !IsValidMemoryValues(saved.Importance, saved.DecayPerTick)
					|| FindEntryIndex(restored, saved.ActorId, saved.FactId) >= 0)
				{
					return false;
				}

				InsertSorted(restored, new MemoryEntry(saved.ActorId, saved.FactId, saved.CreatedAtTick, saved.Importance, saved.DecayPerTick));
			}

			_entries.AddRange(restored);

			return true;
		}

		private void ValidateActorAndTick(string actorId, long gameTick)
		{
			if (string.IsNullOrWhiteSpace(actorId) || !_characters.Contains(actorId))
			{
				throw new ArgumentException("Actor must be registered.", nameof(actorId));
			}

			if (gameTick < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(gameTick), "Game tick must not be negative.");
			}
		}

		private static void ValidateMemoryValues(int importance, int decayPerTick)
		{
			if (!IsValidMemoryValues(importance, decayPerTick))
			{
				throw new ArgumentOutOfRangeException(nameof(importance), "Importance must be between 0 and 100 and decay must not be negative.");
			}
		}

		private static bool IsValidMemoryValues(int importance, int decayPerTick)
		{
			return importance >= 0 && importance <= 100 && decayPerTick >= 0;
		}

		private static int FindEntryIndex(List<MemoryEntry> entries, string actorId, string factId)
		{
			for (int index = 0; index < entries.Count; index++)
			{
				if (entries[index].ActorId == actorId && entries[index].FactId == factId)
				{
					return index;
				}
			}

			return -1;
		}

		private static void InsertSorted(List<MemoryEntry> entries, MemoryEntry entry)
		{
			for (int index = 0; index < entries.Count; index++)
			{
				int comparison = string.CompareOrdinal(entries[index].ActorId, entry.ActorId);

				if (comparison == 0)
				{
					comparison = string.CompareOrdinal(entries[index].FactId, entry.FactId);
				}

				if (comparison > 0)
				{
					entries.Insert(index, entry);

					return;
				}
			}

			entries.Add(entry);
		}
	}
}