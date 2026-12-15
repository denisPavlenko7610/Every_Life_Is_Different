using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Characters;

namespace LifeSim.Gameplay.Knowledge
{
	public enum WorldFactVisibility
	{
		Private,
		Public
	}

	[Flags]
	public enum KnowledgeShareability
	{
		None = 0,
		DirectMessage = 1,
		Conversation = 2,
		PublicNews = 4
	}

	public sealed class WorldFact
	{
		private readonly IReadOnlyList<string> _participantActorIds;

		public WorldFact(
			string id,
			string type,
			string payload,
			long gameTick,
			IReadOnlyList<string> participantActorIds,
			WorldFactVisibility visibility,
			KnowledgeShareability shareability)
		{
			Validate(id, type, payload, gameTick, participantActorIds, visibility, shareability);

			Id = id;
			Type = type;
			Payload = payload;
			GameTick = gameTick;
			Visibility = visibility;
			Shareability = shareability;
			_participantActorIds = Array.AsReadOnly(CopyParticipants(participantActorIds));
		}

		public string Id { get; }

		public string Type { get; }

		public string Payload { get; }

		public long GameTick { get; }

		public IReadOnlyList<string> ParticipantActorIds => _participantActorIds;

		public WorldFactVisibility Visibility { get; }

		public KnowledgeShareability Shareability { get; }

		internal static bool IsValidShareability(KnowledgeShareability shareability)
		{
			const KnowledgeShareability allChannels = KnowledgeShareability.DirectMessage
				| KnowledgeShareability.Conversation
				| KnowledgeShareability.PublicNews;

			return (shareability & ~allChannels) == 0;
		}

		private static void Validate(
			string id,
			string type,
			string payload,
			long gameTick,
			IReadOnlyList<string> participantActorIds,
			WorldFactVisibility visibility,
			KnowledgeShareability shareability)
		{
			if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(type) || string.IsNullOrWhiteSpace(payload))
			{
				throw new ArgumentException("Fact id, type, and payload must not be empty.");
			}

			if (gameTick < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(gameTick), "Fact tick must not be negative.");
			}

			if (participantActorIds == null)
			{
				throw new ArgumentNullException(nameof(participantActorIds));
			}

			if (!Enum.IsDefined(typeof(WorldFactVisibility), visibility))
			{
				throw new ArgumentOutOfRangeException(nameof(visibility), "Unknown fact visibility.");
			}

			if (!IsValidShareability(shareability))
			{
				throw new ArgumentOutOfRangeException(nameof(shareability), "Unknown knowledge shareability channel.");
			}

			if (visibility == WorldFactVisibility.Private && participantActorIds.Count == 0)
			{
				throw new ArgumentException("Private facts require at least one participant.", nameof(participantActorIds));
			}

			HashSet<string> uniqueParticipants = new HashSet<string>(StringComparer.Ordinal);

			foreach (string actorId in participantActorIds)
			{
				if (string.IsNullOrWhiteSpace(actorId) || !uniqueParticipants.Add(actorId))
				{
					throw new ArgumentException("Participant ids must be non-empty and unique.", nameof(participantActorIds));
				}
			}
		}

		private static string[] CopyParticipants(IReadOnlyList<string> participantActorIds)
		{
			string[] copy = new string[participantActorIds.Count];

			for (int index = 0; index < participantActorIds.Count; index++)
			{
				copy[index] = participantActorIds[index];
			}

			return copy;
		}
	}

	[Serializable]
	public sealed class WorldFactRegistrySnapshot
	{
		public WorldFactSnapshot[] Facts;
	}

	[Serializable]
	public sealed class WorldFactSnapshot
	{
		public string Id;
		public string Type;
		public string Payload;
		public long GameTick;
		public string[] ParticipantActorIds;
		public WorldFactVisibility Visibility;
		public KnowledgeShareability Shareability;
	}

	public sealed class WorldFactRegistry
	{
		private readonly CharacterRegistry _characters;
		private readonly List<WorldFact> _facts = new List<WorldFact>();
		private readonly IReadOnlyList<WorldFact> _readOnlyFacts;

		public WorldFactRegistry(CharacterRegistry characters)
		{
			_characters = characters ?? throw new ArgumentNullException(nameof(characters));
			_readOnlyFacts = _facts.AsReadOnly();
		}

		public IReadOnlyList<WorldFact> All => _readOnlyFacts;

		public bool TryGet(string factId, out WorldFact fact)
		{
			int index = FindFactIndex(_facts, factId);
			fact = index < 0 ? null : _facts[index];

			return fact != null;
		}

		public bool Contains(string factId)
		{
			return FindFactIndex(_facts, factId) >= 0;
		}

		public void Register(WorldFact fact)
		{
			if (fact == null)
			{
				throw new ArgumentNullException(nameof(fact));
			}

			if (Contains(fact.Id))
			{
				throw new InvalidOperationException("Fact id is already registered.");
			}

			foreach (string participantActorId in fact.ParticipantActorIds)
			{
				if (!_characters.Contains(participantActorId))
				{
					throw new ArgumentException("Fact participant is not registered: " + participantActorId, nameof(fact));
				}
			}

			InsertSorted(_facts, fact);
		}

		public WorldFactRegistrySnapshot CaptureSnapshot()
		{
			WorldFactSnapshot[] facts = new WorldFactSnapshot[_facts.Count];

			for (int index = 0; index < _facts.Count; index++)
			{
				WorldFact fact = _facts[index];
				string[] participantActorIds = new string[fact.ParticipantActorIds.Count];

				for (int participantIndex = 0; participantIndex < participantActorIds.Length; participantIndex++)
				{
					participantActorIds[participantIndex] = fact.ParticipantActorIds[participantIndex];
				}

				facts[index] = new WorldFactSnapshot
				{
					Id = fact.Id,
					Type = fact.Type,
					Payload = fact.Payload,
					GameTick = fact.GameTick,
					ParticipantActorIds = participantActorIds,
					Visibility = fact.Visibility,
					Shareability = fact.Shareability
				};
			}

			return new WorldFactRegistrySnapshot { Facts = facts };
		}

		public bool TryRestoreSnapshot(WorldFactRegistrySnapshot snapshot, long currentTick)
		{
			if (snapshot == null || snapshot.Facts == null || currentTick < 0 || _facts.Count > 0)
			{
				return false;
			}

			List<WorldFact> restored = new List<WorldFact>(snapshot.Facts.Length);

			foreach (WorldFactSnapshot saved in snapshot.Facts)
			{
				if (saved == null || saved.GameTick > currentTick || saved.ParticipantActorIds == null || FindFactIndex(restored, saved.Id) >= 0)
				{
					return false;
				}

				foreach (string participantActorId in saved.ParticipantActorIds)
				{
					if (string.IsNullOrWhiteSpace(participantActorId) || !_characters.Contains(participantActorId))
					{
						return false;
					}
				}

				try
				{
					WorldFact fact = new WorldFact(
						saved.Id,
						saved.Type,
						saved.Payload,
						saved.GameTick,
						Array.AsReadOnly(saved.ParticipantActorIds),
						saved.Visibility,
						saved.Shareability);

					InsertSorted(restored, fact);
				}
				catch (ArgumentException)
				{
					return false;
				}
			}

			_facts.AddRange(restored);

			return true;
		}

		private static int FindFactIndex(List<WorldFact> facts, string factId)
		{
			for (int index = 0; index < facts.Count; index++)
			{
				if (facts[index].Id == factId)
				{
					return index;
				}
			}

			return -1;
		}

		private static void InsertSorted(List<WorldFact> facts, WorldFact fact)
		{
			for (int index = 0; index < facts.Count; index++)
			{
				if (string.CompareOrdinal(facts[index].Id, fact.Id) > 0)
				{
					facts.Insert(index, fact);

					return;
				}
			}

			facts.Add(fact);
		}
	}
}