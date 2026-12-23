using System;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.AI;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Housing;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.Knowledge;
using LifeSim.Gameplay.Relationships;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Gameplay.World;

namespace LifeSim.Application.Session
{
	[Serializable]
	public sealed class GameSessionSnapshot
	{
		public SaveHeader Header;
		public string ControlledActorId;
		public GameClockSnapshot Clock;
		public CharacterRegistrySnapshot Characters;
		public RelationshipServiceSnapshot Relationships;
		public WorldFactRegistrySnapshot WorldFacts;
		public KnowledgeServiceSnapshot Knowledge;
		public MemoryServiceSnapshot Memory;
		public LedgerSnapshot Ledger;
		public HomeBuildSnapshot Homes;
		public WorldObjectRegistrySnapshot Objects;
		public PantrySnapshot Pantry;
		public KitchenServiceSnapshot Kitchen;
		public ActionServiceSnapshot Actions;
		public ActionQueueSnapshot Queue;
		public NpcRandomStreamsSnapshot NpcRandomStreams;
		public NpcUtilityPlannerSnapshot UtilityDecisions;
		public NpcUtilityWeightsSnapshot UtilityWeights;
	}

	[Serializable]
	public sealed class NpcUtilityWeightsSnapshot
	{
		public bool Configured;
		public long Need;
		public long Goal;
		public long Schedule;
		public long Trait;
		public long Social;
		public long Emotion;
		public long Time;
		public long Repetition;
		public long Risk;
	}

	[Serializable]
	public sealed class SaveHeader
	{
		public int schemaVersion;
		public string generatorVersion;
		public string contentVersion;
		public string buildVersion;
		public long seed;
		public string saveId;
		public long gameTick;
		public string displayName;
		public string playerActorId;
		public string playerAccountId;
		public string controlledActorId;
		public GameEdition edition;
		public int autonomyCooldownTicks;
	}

	public sealed class SaveMetadata
	{
		public SaveMetadata(long seed, string generatorVersion, string contentVersion, string buildVersion, string saveId, string displayName)
		{
			if (string.IsNullOrWhiteSpace(generatorVersion))
			{
				throw new ArgumentException("Generator version must not be empty.", nameof(generatorVersion));
			}

			if (string.IsNullOrWhiteSpace(contentVersion))
			{
				throw new ArgumentException("Content version must not be empty.", nameof(contentVersion));
			}

			if (string.IsNullOrWhiteSpace(buildVersion))
			{
				throw new ArgumentException("Build version must not be empty.", nameof(buildVersion));
			}

			if (string.IsNullOrWhiteSpace(saveId))
			{
				throw new ArgumentException("Save id must not be empty.", nameof(saveId));
			}

			if (string.IsNullOrWhiteSpace(displayName))
			{
				throw new ArgumentException("Display name must not be empty.", nameof(displayName));
			}

			Seed = seed;
			GeneratorVersion = generatorVersion;
			ContentVersion = contentVersion;
			BuildVersion = buildVersion;
			SaveId = saveId;
			DisplayName = displayName;
		}

		public long Seed { get; }

		public string GeneratorVersion { get; }

		public string ContentVersion { get; }

		public string BuildVersion { get; }

		public string SaveId { get; }

		public string DisplayName { get; }
	}
}