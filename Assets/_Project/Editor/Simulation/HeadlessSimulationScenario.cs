using System;
using LifeSim.Gameplay.AI;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;

namespace LifeSim.Editor.Simulation
{
	[Serializable]
	public sealed class HeadlessSimulationScenario
	{
		public const int CurrentSchemaVersion = 1;

		public int SchemaVersion = CurrentSchemaVersion;
		public string DefinitionsAssetPath = string.Empty;
		public string GeneratorVersion = string.Empty;
		public long Seed;
		public int StartHour = 8;
		public int DurationDays = 30;
		public GameSpeed Speed = GameSpeed.Normal;
		public GameEdition Edition = GameEdition.Full;
		public int AutonomyCooldownTicks = 60;
		public float TravelSpeedUnitsPerTick = 1f;
		public string PlayerActorId = string.Empty;
		public string PlayerAccountId = string.Empty;
		public HeadlessActorSetup[] Actors = new HeadlessActorSetup[0];
		public HeadlessWorldObjectSetup[] WorldObjects = new HeadlessWorldObjectSetup[0];
		public HeadlessTraceCommand[] Commands = new HeadlessTraceCommand[0];
		public HeadlessNpcUtilityWeights NpcUtilityWeights;
	}

	[Serializable]
	public sealed class HeadlessActorSetup
	{
		public string Id = string.Empty;
		public string DisplayName = string.Empty;
		public string AppearanceId = CharacterDefinition.UnassignedAppearanceId;
		public string[] Traits = new string[0];
		public string[] Values = new string[0];
		public string[] Interests = new string[0];
		public bool IsNpc;
		public float PositionX;
		public float PositionY;
		public float PositionZ;
	}

	[Serializable]
	public sealed class HeadlessWorldObjectSetup
	{
		public string InstanceId = string.Empty;
		public string DefinitionId = string.Empty;
		public string[] SlotIds = new string[0];
		public float ApproachX;
		public float ApproachY;
		public float ApproachZ;
	}

	public enum HeadlessTraceCommandKind
	{
		SubmitAction,
		CancelAction
	}

	[Serializable]
	public sealed class HeadlessTraceCommand
	{
		public long TickOffset;
		public HeadlessTraceCommandKind Kind;
		public string ActorId = string.Empty;
		public string TargetId = string.Empty;
		public string SlotId = string.Empty;
		public string ActionId = string.Empty;
	}

	[Serializable]
	public sealed class HeadlessNpcUtilityWeights
	{
		public long Need;
		public long Goal;
		public long Schedule;
		public long Trait;
		public long Social;
		public long Emotion;
		public long Time;
		public long Repetition;
		public long Risk;

		public NpcUtilityWeights ToDomain()
		{
			return new NpcUtilityWeights(
				NpcUtilitySnapshotValue.Decode(Need),
				NpcUtilitySnapshotValue.Decode(Goal),
				NpcUtilitySnapshotValue.Decode(Schedule),
				NpcUtilitySnapshotValue.Decode(Trait),
				NpcUtilitySnapshotValue.Decode(Social),
				NpcUtilitySnapshotValue.Decode(Emotion),
				NpcUtilitySnapshotValue.Decode(Time),
				NpcUtilitySnapshotValue.Decode(Repetition),
				NpcUtilitySnapshotValue.Decode(Risk));
		}
	}
}