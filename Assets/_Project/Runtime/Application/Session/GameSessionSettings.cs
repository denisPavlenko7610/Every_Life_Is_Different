using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using LifeSim.Gameplay.AI;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation.Clock;

namespace LifeSim.Application.Session
{
	public sealed class GameSessionSettings
	{
		private readonly HashSet<string> _npcActorIdSet;

		public GameSessionSettings(
			string playerActorId,
			string playerAccountId,
			int startHour,
			GameEdition edition,
			int autonomyCooldownTicks,
			long seed = 0,
			IEnumerable<string> npcActorIds = null,
			NpcUtilityWeights utilityWeights = null)
		{
			if (string.IsNullOrWhiteSpace(playerActorId))
			{
				throw new ArgumentException("Player actor id must not be empty.", nameof(playerActorId));
			}

			if (string.IsNullOrWhiteSpace(playerAccountId))
			{
				throw new ArgumentException("Player account id must not be empty.", nameof(playerAccountId));
			}

			if (startHour < 0 || startHour >= GameCalendar.HoursPerDay)
			{
				throw new ArgumentOutOfRangeException(nameof(startHour), "Start hour must be within one day.");
			}

			if (autonomyCooldownTicks < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(autonomyCooldownTicks), "Autonomy cooldown must not be negative.");
			}

			if (!Enum.IsDefined(typeof(GameEdition), edition))
			{
				throw new ArgumentOutOfRangeException(nameof(edition), "Unknown game edition.");
			}

			List<string> copiedNpcIds = new List<string>();
			_npcActorIdSet = new HashSet<string>(StringComparer.Ordinal);

			if (npcActorIds != null)
			{
				foreach (string npcActorId in npcActorIds)
				{
					if (string.IsNullOrWhiteSpace(npcActorId) || npcActorId == playerActorId || !_npcActorIdSet.Add(npcActorId))
					{
						throw new ArgumentException("NPC actor ids must be non-empty, unique, and differ from the player.", nameof(npcActorIds));
					}

					copiedNpcIds.Add(npcActorId);
				}
			}

			copiedNpcIds.Sort(StringComparer.Ordinal);

			if (copiedNpcIds.Count > 0 && utilityWeights == null)
			{
				throw new ArgumentNullException(nameof(utilityWeights), "NPC sessions require an explicit utility weight profile.");
			}

			PlayerActorId = playerActorId;
			PlayerAccountId = playerAccountId;
			StartHour = startHour;
			Edition = edition;
			AutonomyCooldownTicks = autonomyCooldownTicks;
			Seed = seed;
			NpcActorIds = new ReadOnlyCollection<string>(copiedNpcIds);
			UtilityWeights = utilityWeights;
		}

		public string PlayerActorId { get; }

		public string PlayerAccountId { get; }

		public int StartHour { get; }

		public GameEdition Edition { get; }

		public int AutonomyCooldownTicks { get; }

		public long Seed { get; }

		public IReadOnlyList<string> NpcActorIds { get; }

		public NpcUtilityWeights UtilityWeights { get; }

		public bool IsNpcActor(string actorId)
		{
			return actorId != null && _npcActorIdSet.Contains(actorId);
		}
	}
}
