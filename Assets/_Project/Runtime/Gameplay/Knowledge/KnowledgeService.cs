using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Characters;

namespace LifeSim.Gameplay.Knowledge
{
	public enum KnowledgeSource
	{
		Participation,
		Observation,
		DirectMessage,
		Conversation,
		PublicNews
	}

	public sealed class KnowledgeEntry
	{
		internal KnowledgeEntry(
			string actorId,
			string factId,
			KnowledgeSource source,
			string sourceActorId,
			long learnedAtTick,
			int reliability,
			KnowledgeShareability shareability)
		{
			ActorId = actorId;
			FactId = factId;
			Source = source;
			SourceActorId = sourceActorId;
			LearnedAtTick = learnedAtTick;
			Reliability = reliability;
			Shareability = shareability;
		}

		public string ActorId { get; }

		public string FactId { get; }

		public KnowledgeSource Source { get; }

		public string SourceActorId { get; }

		public long LearnedAtTick { get; }

		public int Reliability { get; }

		public KnowledgeShareability Shareability { get; }
	}

	[Serializable]
	public sealed class KnowledgeServiceSnapshot
	{
		public KnowledgeEntrySnapshot[] Entries;
	}

	[Serializable]
	public sealed class KnowledgeEntrySnapshot
	{
		public string ActorId;
		public string FactId;
		public KnowledgeSource Source;
		public string SourceActorId;
		public long LearnedAtTick;
		public int Reliability;
		public KnowledgeShareability Shareability;
	}

	public sealed class KnowledgeService
	{
		private readonly CharacterRegistry _characters;
		private readonly WorldFactRegistry _facts;
		private readonly List<KnowledgeEntry> _entries = new List<KnowledgeEntry>();
		private readonly IReadOnlyList<KnowledgeEntry> _readOnlyEntries;

		public KnowledgeService(CharacterRegistry characters, WorldFactRegistry facts)
		{
			_characters = characters ?? throw new ArgumentNullException(nameof(characters));
			_facts = facts ?? throw new ArgumentNullException(nameof(facts));
			_readOnlyEntries = _entries.AsReadOnly();
		}

		public IReadOnlyList<KnowledgeEntry> All => _readOnlyEntries;

		public bool TryGet(string actorId, string factId, out KnowledgeEntry entry)
		{
			int index = FindEntryIndex(_entries, actorId, factId);
			entry = index < 0 ? null : _entries[index];

			return entry != null;
		}

		public bool Knows(string actorId, string factId)
		{
			return TryGet(actorId, factId, out KnowledgeEntry _);
		}

		public bool LearnFromParticipation(string actorId, string factId, long currentTick)
		{
			ValidateActorAndTick(actorId, currentTick);

			if (!_facts.TryGet(factId, out WorldFact fact) || currentTick < fact.GameTick || !ContainsParticipant(fact, actorId))
			{
				return false;
			}

			return Upsert(new KnowledgeEntry(
				actorId,
				fact.Id,
				KnowledgeSource.Participation,
				actorId,
				currentTick,
				100,
				fact.Shareability));
		}

		public bool LearnFromObservation(string actorId, string factId, long currentTick, int reliability)
		{
			ValidateActorAndTick(actorId, currentTick);
			ValidateReliability(reliability);

			if (!_facts.TryGet(factId, out WorldFact fact)
				|| fact.Visibility != WorldFactVisibility.Public
				|| currentTick < fact.GameTick)
			{
				return false;
			}

			return Upsert(new KnowledgeEntry(
				actorId,
				fact.Id,
				KnowledgeSource.Observation,
				actorId,
				currentTick,
				reliability,
				fact.Shareability));
		}

		public bool LearnFromPublicNews(string actorId, string factId, long currentTick, int reliability)
		{
			ValidateActorAndTick(actorId, currentTick);
			ValidateReliability(reliability);

			if (!_facts.TryGet(factId, out WorldFact fact)
				|| fact.Visibility != WorldFactVisibility.Public
				|| (fact.Shareability & KnowledgeShareability.PublicNews) == 0
				|| currentTick < fact.GameTick)
			{
				return false;
			}

			return Upsert(new KnowledgeEntry(
				actorId,
				fact.Id,
				KnowledgeSource.PublicNews,
				string.Empty,
				currentTick,
				reliability,
				fact.Shareability));
		}

		public bool TryDeliverByDirectMessage(string senderActorId, string recipientActorId, string factId, long currentTick)
		{
			return TryDeliver(senderActorId, recipientActorId, factId, currentTick, KnowledgeSource.DirectMessage, KnowledgeShareability.DirectMessage);
		}

		public bool TryDeliverByConversation(string senderActorId, string recipientActorId, string factId, long currentTick)
		{
			return TryDeliver(senderActorId, recipientActorId, factId, currentTick, KnowledgeSource.Conversation, KnowledgeShareability.Conversation);
		}

		public KnowledgeServiceSnapshot CaptureSnapshot()
		{
			KnowledgeEntrySnapshot[] entries = new KnowledgeEntrySnapshot[_entries.Count];

			for (int index = 0; index < _entries.Count; index++)
			{
				KnowledgeEntry entry = _entries[index];
				entries[index] = new KnowledgeEntrySnapshot
				{
					ActorId = entry.ActorId,
					FactId = entry.FactId,
					Source = entry.Source,
					SourceActorId = entry.SourceActorId,
					LearnedAtTick = entry.LearnedAtTick,
					Reliability = entry.Reliability,
					Shareability = entry.Shareability
				};
			}

			return new KnowledgeServiceSnapshot { Entries = entries };
		}

		public bool TryRestoreSnapshot(KnowledgeServiceSnapshot snapshot, long currentTick)
		{
			if (snapshot == null || snapshot.Entries == null || currentTick < 0 || _entries.Count > 0)
			{
				return false;
			}

			List<KnowledgeEntry> restored = new List<KnowledgeEntry>(snapshot.Entries.Length);

			foreach (KnowledgeEntrySnapshot saved in snapshot.Entries)
			{
				if (!IsValidSnapshotEntry(saved, currentTick) || FindEntryIndex(restored, saved.ActorId, saved.FactId) >= 0)
				{
					return false;
				}

				InsertSorted(restored, new KnowledgeEntry(
					saved.ActorId,
					saved.FactId,
					saved.Source,
					saved.SourceActorId,
					saved.LearnedAtTick,
					saved.Reliability,
					 saved.Shareability));
			}

			foreach (KnowledgeEntrySnapshot saved in snapshot.Entries)
			{
				if (saved.Source != KnowledgeSource.DirectMessage && saved.Source != KnowledgeSource.Conversation)
				{
					continue;
				}

				int sourceIndex = FindEntryIndex(restored, saved.SourceActorId, saved.FactId);
				KnowledgeShareability requiredShareability = saved.Source == KnowledgeSource.DirectMessage
					? KnowledgeShareability.DirectMessage
					: KnowledgeShareability.Conversation;

				if (sourceIndex < 0 || (restored[sourceIndex].Shareability & requiredShareability) == 0)
				{
					return false;
				}
			}

			_entries.AddRange(restored);

			return true;
		}

		private bool TryDeliver(
			string senderActorId,
			string recipientActorId,
			string factId,
			long currentTick,
			KnowledgeSource source,
			KnowledgeShareability requiredShareability)
		{
			ValidateActorAndTick(senderActorId, currentTick);
			ValidateActorAndTick(recipientActorId, currentTick);

			if (senderActorId == recipientActorId
				|| !_facts.TryGet(factId, out WorldFact fact)
				|| currentTick < fact.GameTick
				|| !TryGet(senderActorId, factId, out KnowledgeEntry senderEntry)
				|| (senderEntry.Shareability & requiredShareability) == 0)
			{
				return false;
			}

			return Upsert(new KnowledgeEntry(
				recipientActorId,
				fact.Id,
				source,
				senderActorId,
				currentTick,
				senderEntry.Reliability,
				senderEntry.Shareability));
		}

		private bool Upsert(KnowledgeEntry entry)
		{
			int index = FindEntryIndex(_entries, entry.ActorId, entry.FactId);

			if (index < 0)
			{
				InsertSorted(_entries, entry);

				return true;
			}

			KnowledgeEntry previous = _entries[index];

			if (entry.LearnedAtTick < previous.LearnedAtTick)
			{
				throw new ArgumentOutOfRangeException(nameof(entry), "Knowledge time must not move backwards.");
			}

			if (entry.Reliability <= previous.Reliability)
			{
				return false;
			}

			_entries[index] = entry;

			return true;
		}

		private bool IsValidSnapshotEntry(KnowledgeEntrySnapshot entry, long currentTick)
		{
			if (entry == null || string.IsNullOrWhiteSpace(entry.ActorId) || string.IsNullOrWhiteSpace(entry.FactId)
				|| !_characters.Contains(entry.ActorId)
				|| !_facts.TryGet(entry.FactId, out WorldFact fact)
				|| !Enum.IsDefined(typeof(KnowledgeSource), entry.Source)
				|| !WorldFact.IsValidShareability(entry.Shareability)
				|| (entry.Shareability & ~fact.Shareability) != 0
				|| entry.LearnedAtTick < fact.GameTick || entry.LearnedAtTick > currentTick
				|| entry.Reliability < 0 || entry.Reliability > 100)
			{
				return false;
			}

			if (entry.Source == KnowledgeSource.Participation)
			{
				return entry.SourceActorId == entry.ActorId && ContainsParticipant(fact, entry.ActorId);
			}

			if (entry.Source == KnowledgeSource.Observation || entry.Source == KnowledgeSource.PublicNews)
			{
				return entry.SourceActorId == (entry.Source == KnowledgeSource.PublicNews ? string.Empty : entry.ActorId)
					&& fact.Visibility == WorldFactVisibility.Public
					&& (entry.Source != KnowledgeSource.PublicNews || (entry.Shareability & KnowledgeShareability.PublicNews) != 0);
			}

			return !string.IsNullOrWhiteSpace(entry.SourceActorId)
				&& entry.SourceActorId != entry.ActorId
				&& _characters.Contains(entry.SourceActorId)
				&& ((entry.Source == KnowledgeSource.DirectMessage && (entry.Shareability & KnowledgeShareability.DirectMessage) != 0)
					|| (entry.Source == KnowledgeSource.Conversation && (entry.Shareability & KnowledgeShareability.Conversation) != 0));
		}

		private void ValidateActorAndTick(string actorId, long currentTick)
		{
			if (string.IsNullOrWhiteSpace(actorId) || !_characters.Contains(actorId))
			{
				throw new ArgumentException("Actor must be registered.", nameof(actorId));
			}

			if (currentTick < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(currentTick), "Game tick must not be negative.");
			}
		}

		private static void ValidateReliability(int reliability)
		{
			if (reliability < 0 || reliability > 100)
			{
				throw new ArgumentOutOfRangeException(nameof(reliability), "Reliability must be between 0 and 100.");
			}
		}

		private static bool ContainsParticipant(WorldFact fact, string actorId)
		{
			for (int index = 0; index < fact.ParticipantActorIds.Count; index++)
			{
				if (fact.ParticipantActorIds[index] == actorId)
				{
					return true;
				}
			}

			return false;
		}

		private static int FindEntryIndex(List<KnowledgeEntry> entries, string actorId, string factId)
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

		private static void InsertSorted(List<KnowledgeEntry> entries, KnowledgeEntry entry)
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