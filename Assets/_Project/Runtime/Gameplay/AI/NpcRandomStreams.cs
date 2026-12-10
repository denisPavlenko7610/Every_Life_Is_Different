using System;
using System.Collections.Generic;
using System.Text;

namespace LifeSim.Gameplay.AI
{
	public sealed class NpcRandomStreams
	{
		public const int AlgorithmVersion = 1;
		private readonly Dictionary<string, NpcRandomStream> _byActor = new Dictionary<string, NpcRandomStream>(StringComparer.Ordinal);

		public NpcRandomStreams(long seed, IEnumerable<string> actorIds)
		{
			if (actorIds == null)
			{
				throw new ArgumentNullException(nameof(actorIds));
			}

			Seed = seed;

			foreach (string actorId in actorIds)
			{
				if (string.IsNullOrWhiteSpace(actorId) || _byActor.ContainsKey(actorId))
				{
					throw new ArgumentException("Actor ids must be non-empty and unique.", nameof(actorIds));
				}

				_byActor.Add(actorId, new NpcRandomStream(seed, actorId));
			}
		}

		public long Seed { get; }

		public NpcRandomStream ForActor(string actorId)
		{
			if (actorId == null || !_byActor.TryGetValue(actorId, out NpcRandomStream stream))
			{
				throw new KeyNotFoundException("NPC random stream for actor '" + actorId + "' does not exist.");
			}

			return stream;
		}

		public NpcRandomStreamsSnapshot CaptureSnapshot()
		{
			List<string> actorIds = new List<string>(_byActor.Keys);
			actorIds.Sort(StringComparer.Ordinal);
			NpcRandomStreamSnapshot[] streams = new NpcRandomStreamSnapshot[actorIds.Count];

			for (int index = 0; index < actorIds.Count; index++)
			{
				string actorId = actorIds[index];
				streams[index] = new NpcRandomStreamSnapshot { ActorId = actorId, State = _byActor[actorId].State };
			}

			return new NpcRandomStreamsSnapshot
			{
				Configured = true,
				AlgorithmVersion = AlgorithmVersion,
				Seed = Seed,
				Streams = streams
			};
		}

		public bool TryRestoreSnapshot(NpcRandomStreamsSnapshot snapshot)
		{
			if (snapshot == null)
			{
				return false;
			}

			if (!snapshot.Configured)
			{
				return _byActor.Count == 0;
			}

			if (snapshot.AlgorithmVersion != AlgorithmVersion || snapshot.Seed != Seed)
			{
				return false;
			}

			if (snapshot.Streams == null)
			{
				return _byActor.Count == 0;
			}

			if (snapshot.Streams.Length != _byActor.Count)
			{
				return false;
			}

			HashSet<string> restored = new HashSet<string>(StringComparer.Ordinal);

			foreach (NpcRandomStreamSnapshot saved in snapshot.Streams)
			{
				if (saved == null || string.IsNullOrWhiteSpace(saved.ActorId) || !restored.Add(saved.ActorId)
					|| saved.State == 0 || !_byActor.ContainsKey(saved.ActorId))
				{
					return false;
				}
			}

			if (restored.Count != _byActor.Count)
			{
				return false;
			}

			foreach (NpcRandomStreamSnapshot saved in snapshot.Streams)
			{
				_byActor[saved.ActorId].TryRestoreState(saved.State);
			}

			return true;
		}
	}

	public sealed class NpcRandomStream
	{
		private const ulong NonZeroFallback = 0x9E3779B97F4A7C15UL;
		private const ulong Multiplier = 2685821657736338717UL;

		public NpcRandomStream(long seed, string actorId)
		{
			if (string.IsNullOrWhiteSpace(actorId))
			{
				throw new ArgumentException("Actor id must not be empty.", nameof(actorId));
			}

			ActorId = actorId;
			_state = CreateState(seed, actorId);
		}

		private long _state;

		public string ActorId { get; }

		public long State => _state;

		public decimal NextUnit()
		{
			ulong value = NextUInt64() >> 11;

			return value / 9007199254740992m;
		}

		public int NextIndex(int exclusiveMaximum)
		{
			if (exclusiveMaximum <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(exclusiveMaximum), "Maximum must be positive.");
			}

			return (int)(NextUInt64() % (uint)exclusiveMaximum);
		}

		public bool TryRestoreState(long state)
		{
			if (state == 0)
			{
				return false;
			}

			_state = state;

			return true;
		}

		private ulong NextUInt64()
		{
			ulong state = unchecked((ulong)_state);
			state ^= state >> 12;
			state ^= state << 25;
			state ^= state >> 27;
			_state = unchecked((long)state);

			return state * Multiplier;
		}

		private static long CreateState(long seed, string actorId)
		{
			ulong hash = 14695981039346656037UL;
			byte[] bytes = Encoding.UTF8.GetBytes(actorId);

			for (int index = 0; index < bytes.Length; index++)
			{
				hash ^= bytes[index];
				hash *= 1099511628211UL;
			}

			ulong state = hash ^ unchecked((ulong)seed);

			if (state == 0)
			{
				state = NonZeroFallback;
			}

			return unchecked((long)state);
		}
	}

	[Serializable]
	public sealed class NpcRandomStreamsSnapshot
	{
		public bool Configured;
		public int AlgorithmVersion;
		public long Seed;
		public NpcRandomStreamSnapshot[] Streams;
	}

	[Serializable]
	public sealed class NpcRandomStreamSnapshot
	{
		public string ActorId;
		public long State;
	}
}