using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Housing;
using LifeSim.Gameplay.Knowledge;
using LifeSim.Gameplay.Relationships;

namespace LifeSim.Infrastructure.Persistence
{
	public interface ISaveMigration
	{
		int FromVersion { get; }

		int ToVersion { get; }

		bool TryMigrate(GameSessionSnapshot snapshot);
	}

	public sealed class SaveMigrationRunner
	{
		private readonly Dictionary<int, ISaveMigration> _migrations = new Dictionary<int, ISaveMigration>();

		public SaveMigrationRunner(IEnumerable<ISaveMigration> migrations)
		{
			if (migrations == null)
			{
				throw new ArgumentNullException(nameof(migrations));
			}

			foreach (ISaveMigration migration in migrations)
			{
				if (migration == null || migration.ToVersion != migration.FromVersion + 1 || _migrations.ContainsKey(migration.FromVersion))
				{
					throw new ArgumentException("Migrations must form unique, consecutive schema steps.", nameof(migrations));
				}

				_migrations.Add(migration.FromVersion, migration);
			}
		}

		public static SaveMigrationRunner CreateDefault()
		{
			return new SaveMigrationRunner(new ISaveMigration[]
			{
				new SaveSchemaZeroToOneMigration(),
				new SaveSchemaOneToTwoMigration(),
				new SaveSchemaTwoToThreeMigration(),
				new SaveSchemaThreeToFourMigration(),
				new SaveSchemaFourToFiveMigration(),
				new SaveSchemaFiveToSixMigration(),
				new SaveSchemaSixToSevenMigration(),
				new SaveSchemaSevenToEightMigration()
			});
		}

		public bool TryMigrate(GameSessionSnapshot snapshot, int targetVersion, out string errorCode)
		{
			errorCode = null;

			if (snapshot == null || snapshot.Header == null || targetVersion < 1 || snapshot.Header.schemaVersion < 0)
			{
				errorCode = "save.migration.invalid";

				return false;
			}

			while (snapshot.Header.schemaVersion < targetVersion)
			{
				int currentVersion = snapshot.Header.schemaVersion;

				if (!_migrations.TryGetValue(currentVersion, out ISaveMigration migration)
					|| migration.ToVersion != currentVersion + 1
					|| !migration.TryMigrate(snapshot))
				{
					errorCode = "save.migration.unsupported";

					return false;
				}

				snapshot.Header.schemaVersion = migration.ToVersion;
			}

			if (snapshot.Header.schemaVersion != targetVersion)
			{
				errorCode = "save.migration.future";

				return false;
			}

			return true;
		}
	}

	public sealed class SaveSchemaZeroToOneMigration : ISaveMigration
	{
		public int FromVersion => 0;

		public int ToVersion => 1;

		public bool TryMigrate(GameSessionSnapshot snapshot)
		{
			return snapshot != null && snapshot.Header != null && snapshot.Header.schemaVersion == FromVersion;
		}
	}

	public sealed class SaveSchemaOneToTwoMigration : ISaveMigration
	{
		public int FromVersion => 1;

		public int ToVersion => 2;

		public bool TryMigrate(GameSessionSnapshot snapshot)
		{
			if (snapshot == null || snapshot.Header == null || snapshot.Header.schemaVersion != FromVersion
				|| snapshot.Characters == null || snapshot.Characters.Characters == null)
			{
				return false;
			}

			foreach (CharacterSnapshot character in snapshot.Characters.Characters)
			{
				if (character == null)
				{
					return false;
				}

				if (character.Definition == null)
				{
					if (string.IsNullOrWhiteSpace(character.Id))
					{
						return false;
					}

					character.Definition = new CharacterDefinitionSnapshot
					{
						Id = character.Id,
						Name = character.Id,
						AppearanceId = CharacterDefinition.UnassignedAppearanceId,
						Traits = new string[0],
						Values = new string[0],
						Interests = new string[0]
					};
				}

				if (character.State == null)
				{
					if (string.IsNullOrWhiteSpace(character.AccountId) || character.Needs == null)
					{
						return false;
					}

					character.State = new CharacterStateSnapshot
					{
						AccountId = character.AccountId,
						Needs = character.Needs,
						Skills = new SkillLevelSnapshot[0],
						HomeId = null,
						Plans = new string[0]
					};
				}
			}

			return true;
		}
	}

	public sealed class SaveSchemaTwoToThreeMigration : ISaveMigration
	{
		public int FromVersion => 2;

		public int ToVersion => 3;

		public bool TryMigrate(GameSessionSnapshot snapshot)
		{
			if (snapshot == null || snapshot.Header == null || snapshot.Header.schemaVersion != FromVersion)
			{
				return false;
			}

			if (snapshot.Relationships == null)
			{
				snapshot.Relationships = new RelationshipServiceSnapshot
				{
					Edges = new RelationshipEdgeSnapshot[0]
				};
			}
			else if (snapshot.Relationships.Edges == null)
			{
				return false;
			}

			return true;
		}
	}

	public sealed class SaveSchemaFourToFiveMigration : ISaveMigration
	{
		public int FromVersion => 4;

		public int ToVersion => 5;

		public bool TryMigrate(GameSessionSnapshot snapshot)
		{
			if (snapshot == null || snapshot.Header == null || snapshot.Header.schemaVersion != FromVersion)
			{
				return false;
			}

			snapshot.Homes = new HomeBuildSnapshot { Homes = new HomeSnapshot[0] };

			return true;
		}
	}

	public sealed class SaveSchemaFiveToSixMigration : ISaveMigration
	{
		private const char Lawn = '0';

		public int FromVersion => 5;

		public int ToVersion => 6;

		public bool TryMigrate(GameSessionSnapshot snapshot)
		{
			if (snapshot == null || snapshot.Header == null || snapshot.Header.schemaVersion != FromVersion
				|| snapshot.Homes == null || snapshot.Homes.Homes == null)
			{
				return false;
			}

			foreach (HomeSnapshot home in snapshot.Homes.Homes)
			{
				HomePlanSnapshot plan = home?.Plan;

				if (plan == null || plan.Width <= 0 || plan.Width > HomePlan.MaxCells || plan.Depth <= 0 || plan.Depth > HomePlan.MaxCells)
				{
					return false;
				}

				plan.Fences = new HomeFenceSnapshot[0];
				plan.Plants = new HomePlantSnapshot[0];
				plan.Ground = new string[plan.Depth];
				Array.Fill(plan.Ground, new string(Lawn, plan.Width));
			}

			return true;
		}
	}

	public sealed class SaveSchemaSixToSevenMigration : ISaveMigration
	{
		public int FromVersion => 6;

		public int ToVersion => 7;

		public bool TryMigrate(GameSessionSnapshot snapshot)
		{
			if (snapshot == null || snapshot.Header == null || snapshot.Header.schemaVersion != FromVersion
				|| snapshot.Homes == null || snapshot.Homes.Homes == null)
			{
				return false;
			}

			foreach (HomeSnapshot home in snapshot.Homes.Homes)
			{
				if (home?.Plan == null)
				{
					return false;
				}

				home.Plan.Items = new HomeItemSnapshot[0];
			}

			return true;
		}
	}

	public sealed class SaveSchemaSevenToEightMigration : ISaveMigration
	{
		public int FromVersion => 7;

		public int ToVersion => 8;

		public bool TryMigrate(GameSessionSnapshot snapshot)
		{
			if (snapshot == null || snapshot.Header == null || snapshot.Header.schemaVersion != FromVersion
				|| snapshot.Homes == null || snapshot.Homes.Homes == null)
			{
				return false;
			}

			foreach (HomeSnapshot home in snapshot.Homes.Homes)
			{
				if (home?.Plan?.Items == null)
				{
					return false;
				}

				foreach (HomeItemSnapshot item in home.Plan.Items)
				{
					if (item == null)
					{
						return false;
					}

					item.Support = null;
				}
			}

			return true;
		}
	}

	public sealed class SaveSchemaThreeToFourMigration : ISaveMigration
	{
		public int FromVersion => 3;

		public int ToVersion => 4;

		public bool TryMigrate(GameSessionSnapshot snapshot)
		{
			if (snapshot == null || snapshot.Header == null || snapshot.Header.schemaVersion != FromVersion)
			{
				return false;
			}

			snapshot.WorldFacts = snapshot.WorldFacts ?? new WorldFactRegistrySnapshot { Facts = new WorldFactSnapshot[0] };
			snapshot.Knowledge = snapshot.Knowledge ?? new KnowledgeServiceSnapshot { Entries = new KnowledgeEntrySnapshot[0] };
			snapshot.Memory = snapshot.Memory ?? new MemoryServiceSnapshot { Entries = new MemoryEntrySnapshot[0] };

			return snapshot.WorldFacts.Facts != null && snapshot.Knowledge.Entries != null && snapshot.Memory.Entries != null;
		}
	}
}