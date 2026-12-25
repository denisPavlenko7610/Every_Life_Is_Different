using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Housing;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.Knowledge;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Relationships;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
using LifeSim.Infrastructure.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class SavePersistenceTests
	{
		private const string PlayerId = "actor.player";
		private const string ActorBId = "actor.second";
		private const string PlayerAccountId = "account.player";
		private const string BedId = "bed.instance";
		private const string BedSlotId = "bed.slot";
		private const string StorageId = "storage.home";
		private const string SlotId = "slot-main";
		private const string GeneratorVersion = "generator-1";
		private const string ContentVersion = "content-1";
		private const string BuildVersion = "build-1";
		private const string SaveId = "world-stable-id";
		private const int StartHour = 8;

		private sealed class TestSaveMigration : ISaveMigration
		{
			public TestSaveMigration(int fromVersion, int toVersion)
			{
				FromVersion = fromVersion;
				ToVersion = toVersion;
			}

			public int FromVersion { get; }

			public int ToVersion { get; }

			public bool TryMigrate(GameSessionSnapshot snapshot)
			{
				return snapshot != null;
			}
		}

		private GameDataCatalog _catalog;
		private GameSession _session;
		private MemorySaveFileSystem _fileSystem;
		private SaveSlotStore _store;
		private SaveMetadata _metadata;

		[SetUp]
		public void SetUp()
		{
			_catalog = CreateCatalog();
			GameSessionSettings settings = new GameSessionSettings(PlayerId, PlayerAccountId, StartHour, GameEdition.Full, 60, seed: 12345);
			_session = GameSession.StartNew(settings, _catalog);
			_session.Objects.Register(BedId, "bed_basic", new[] { BedSlotId });
			_session.Pantry.Register(StorageId, 10);
			_session.Kitchen.AddStartingStock(StorageId, new[]
			{
				new KeyValuePair<string, int>("bread", 1),
				new KeyValuePair<string, int>("meal", 1)
			});
			CookStartResult cooking = _session.Kitchen.BeginCook("cook.1", "make_meal", StorageId, 0, new string[0], GameEdition.Full);
			Assert.That(cooking.Started, Is.True);
			cooking.Run.AdvanceTo(1);
			Assert.That(_session.Kitchen.TakeFood(PlayerId, StorageId, "meal"), Is.EqualTo(TakeFoodStatus.Taken));
			Assert.That(_session.Ledger.Post(new Transaction(
				"payment.once",
				Party.ForAccount(PlayerAccountId),
				Party.ForExternal("external.shop"),
				Money.FromUnits(10m),
				"groceries",
				_session.Clock.Tick,
				"test payment")).Status, Is.EqualTo(PostStatus.Posted));
			_fileSystem = new MemorySaveFileSystem();
			_store = new SaveSlotStore(Path.Combine(Path.GetTempPath(), "LifeSimSaveTests"), _catalog, GeneratorVersion, ContentVersion, _fileSystem);
			_metadata = new SaveMetadata(12345, GeneratorVersion, ContentVersion, BuildVersion, SaveId, "First life");
		}

		[Test]
		public void SaveSlotStore_ConstructorRejectsInvalidDependenciesAndVersions()
		{
			Assert.Throws<ArgumentException>(() => new SaveSlotStore(null, _catalog, GeneratorVersion, ContentVersion, _fileSystem));
			Assert.Throws<ArgumentException>(() => new SaveSlotStore(" ", _catalog, GeneratorVersion, ContentVersion, _fileSystem));
			Assert.Throws<ArgumentNullException>(() => new SaveSlotStore("root", null, GeneratorVersion, ContentVersion, _fileSystem));
			Assert.Throws<ArgumentException>(() => new SaveSlotStore("root", _catalog, null, ContentVersion, _fileSystem));
			Assert.Throws<ArgumentException>(() => new SaveSlotStore("root", _catalog, GeneratorVersion, string.Empty, _fileSystem));
			Assert.Throws<ArgumentNullException>(() => new SaveSlotStore("root", _catalog, GeneratorVersion, ContentVersion, null));
			Assert.That(new SaveSlotStore("root", _catalog, GeneratorVersion, ContentVersion, _fileSystem), Is.Not.Null);
		}

		[Test]
		public void ParameterDefinition_RejectsInvalidValueBounds()
		{
			Assert.Throws<ArgumentException>(() => new ParameterDefinition(
				"needs",
				"bounded_value",
				5m,
				"points",
				"test",
				"decimal",
				10m,
				0m,
				"both",
				"test"));
			Assert.Throws<ArgumentOutOfRangeException>(() => new ParameterDefinition(
				"needs",
				"below_minimum",
				5m,
				"points",
				"test",
				"decimal",
				6m,
				null,
				"both",
				"test"));
			Assert.Throws<ArgumentOutOfRangeException>(() => new ParameterDefinition(
				"needs",
				"above_maximum",
				5m,
				"points",
				"test",
				"decimal",
				null,
				4m,
				"both",
				"test"));
		}

		[Test]
		public void SaveMigrationRunner_ConstructorRejectsInvalidMigrationSequences()
		{
			Assert.Throws<ArgumentNullException>(() => new SaveMigrationRunner(null));
			Assert.Throws<ArgumentException>(() => new SaveMigrationRunner(new ISaveMigration[] { null }));
			Assert.Throws<ArgumentException>(() => new SaveMigrationRunner(new[] { new TestSaveMigration(0, 2) }));
			Assert.Throws<ArgumentException>(() => new SaveMigrationRunner(new[] { new TestSaveMigration(0, 1), new TestSaveMigration(0, 1) }));
			Assert.That(new SaveMigrationRunner(new[] { new TestSaveMigration(0, 1), new TestSaveMigration(1, 2) }), Is.Not.Null);
		}

		[TearDown]
		public void TearDown()
		{
			_session?.Dispose();
		}

		[Test]
		public void SaveLoad_RestoresActiveActionCookingReservationsAndResumesExactlyOnce()
		{
			SubmitResult submitted = _session.Actions.Submit(new ActionCommand(PlayerId, BedId, BedSlotId, "sleep"));
			Assert.That(submitted.Started, Is.True);
			Assert.That(_session.Actions.NotifyArrived(submitted.Execution.ExecutionId), Is.True);
			_session.Runner.Advance(1f);
			GameSessionSnapshot before = _session.CaptureSnapshot(_metadata);

			Assert.That(_store.Save(SlotId, before).Succeeded, Is.True);
			SaveSlotLoadResult loaded = _store.Load(SlotId);
			Assert.That(loaded.Status, Is.EqualTo(SaveLoadStatus.Loaded));
			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, loaded.Snapshot, out GameSession restored), Is.True);

			using (restored)
			{
				Assert.That(restored.Clock.IsPaused, Is.True);
				Assert.That(restored.Actions.CurrentOf(PlayerId).ExecutionId, Is.EqualTo(submitted.Execution.ExecutionId));
				Assert.That(restored.Actions.SlotOwnerOf(BedSlotId), Is.EqualTo(submitted.Execution.ExecutionId));
				Assert.That(restored.Characters.Get(PlayerId).Needs.PointsOf(NeedKind.Energy), Is.EqualTo(_session.Characters.Get(PlayerId).Needs.PointsOf(NeedKind.Energy)));
				Assert.That(restored.Pantry.StockOf(StorageId).QuantityOf("bread"), Is.EqualTo(1));
				Assert.That(restored.Kitchen.CarriedFoodOf(PlayerId), Is.EqualTo("meal"));
				Assert.That(restored.Kitchen.TryGetActiveRun("cook.1", out CookingRun resumedCook), Is.True);
				Assert.That(resumedCook.PerformedTicks, Is.EqualTo(1));
				Assert.That(restored.Kitchen.BeginCook("cook.2", "make_meal", StorageId, 0, new string[0], GameEdition.Full).Failure, Is.EqualTo(CookFailure.MissingIngredients));

				restored.Clock.ReleasePause(GameSession.LoadPauseOwnerId);
				_session.Runner.Advance(1f);
				restored.Runner.Advance(1f);

				GameSessionSnapshot expected = _session.CaptureSnapshot(_metadata);
				GameSessionSnapshot actual = restored.CaptureSnapshot(_metadata);
				Assert.That(JsonUtility.ToJson(actual), Is.EqualTo(JsonUtility.ToJson(expected)));

				Money balance = restored.Ledger.BalanceOf(PlayerAccountId);
				Transaction originalPayment = restored.Ledger.FindTransaction("payment.once");
				Assert.That(originalPayment, Is.Not.Null);
				PostResult duplicate = restored.Ledger.Post(originalPayment);

				Assert.That(duplicate.Status, Is.EqualTo(PostStatus.AlreadyPosted));
				Assert.That(restored.Ledger.BalanceOf(PlayerAccountId), Is.EqualTo(balance));
				Assert.That(restored.Ledger.IsConsistent(), Is.True);
			}
		}

		[Test]
		public void SaveLoad_PreservesActiveTravelRouteAndLogicalPosition()
		{
			WorldPosition origin = new WorldPosition(0f, 0f, 0f);
			WorldPosition corner = new WorldPosition(0f, 0f, 2f);
			WorldPosition destination = new WorldPosition(3f, 0f, 2f);
			FixedTravelRouteProvider routeProvider = new FixedTravelRouteProvider(corner, 2f);
			GameSessionSettings settings = new GameSessionSettings(PlayerId, PlayerAccountId, StartHour, GameEdition.Full, 60, seed: 12345);

			using (GameSession moving = GameSession.StartNewWithRouteProvider(settings, _catalog, routeProvider))
			{
				moving.Characters.Get(PlayerId).State.SetPosition(origin);
				moving.Objects.Register(BedId, "bed_basic", new[] { BedSlotId }, approachPosition: destination);
				SubmitResult submitted = moving.Actions.Submit(new ActionCommand(PlayerId, BedId, BedSlotId, "sleep"));
				Assert.That(submitted.Started, Is.True);
				Assert.That(moving.Runner.Advance(1f), Is.EqualTo(1));

				GameSessionSnapshot snapshot = moving.CaptureSnapshot(_metadata);
				Assert.That(_store.Save(SlotId, snapshot).Succeeded, Is.True);
				SaveSlotLoadResult loaded = _store.Load(SlotId);
				Assert.That(loaded.Status, Is.EqualTo(SaveLoadStatus.Loaded));
				Assert.That(GameSession.TryCreateFromSnapshot(_catalog, loaded.Snapshot, out GameSession restored, routeProvider), Is.True);

				using (restored)
				{
					ActionExecution execution = restored.Actions.CurrentOf(PlayerId);
					Assert.That(execution.Stage, Is.EqualTo(ActionStage.Approach));
					Assert.That(execution.StageTicks, Is.EqualTo(1));
					Assert.That(execution.Route.DurationTicks, Is.EqualTo(3));
					Assert.That(restored.Characters.Get(PlayerId).State.Position, Is.EqualTo(corner));
					Assert.That(restored.Clock.ReleasePause(GameSession.LoadPauseOwnerId), Is.True);
					Assert.That(restored.Runner.Advance(2f), Is.EqualTo(2));
					Assert.That(restored.Actions.CurrentOf(PlayerId).Stage, Is.EqualTo(ActionStage.Perform));
					Assert.That(restored.Characters.Get(PlayerId).State.Position, Is.EqualTo(destination));
				}
			}
		}

		[Test]
		public void SaveLoad_JsonRestoresGroupedActiveAndQueuedReservations()
		{
			const string secondBedId = "bed.secondary";
			const string secondBedSlotId = "bed.secondary.slot";
			_session.Objects.Register(secondBedId, "bed_basic", new[] { secondBedSlotId });
			ActionCommand grouped = new ActionCommand(PlayerId, new[]
			{
				new ActionReservation(BedId, BedSlotId),
				new ActionReservation(secondBedId, secondBedSlotId)
			}, "sleep");
			Assert.That(_session.Queue.Enqueue(grouped).Accepted, Is.True);
			SubmitResult submitted = _session.Actions.Submit(grouped);
			Assert.That(submitted.Started, Is.True);
			Assert.That(_session.Actions.NotifyArrived(submitted.Execution.ExecutionId), Is.True);
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			GameSessionSnapshot serializedSnapshot = JsonUtility.FromJson<GameSessionSnapshot>(JsonUtility.ToJson(snapshot));

			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, serializedSnapshot, out GameSession restored), Is.True);

			using (restored)
			{
				Assert.That(restored.Actions.CurrentOf(PlayerId).Command.Reservations.Count, Is.EqualTo(2));
				Assert.That(restored.Actions.SlotOwnerOf(BedSlotId), Is.EqualTo(submitted.Execution.ExecutionId));
				Assert.That(restored.Actions.SlotOwnerOf(secondBedSlotId), Is.EqualTo(submitted.Execution.ExecutionId));
				Assert.That(restored.Queue.QueueOf(PlayerId).Count, Is.EqualTo(1));
				Assert.That(restored.Queue.QueueOf(PlayerId)[0].Command.Reservations.Count, Is.EqualTo(2));
			}
		}

		[Test]
		public void SaveLoad_PreservesQueuedSlotWaitDeadline()
		{
			_session.Characters.Register(ActorBId, CharacterControl.Player, PlayerAccountId);
			SubmitResult occupied = _session.Actions.Submit(new ActionCommand(PlayerId, BedId, BedSlotId, "sleep_long"));
			Assert.That(occupied.Started, Is.True);
			Assert.That(_session.Actions.NotifyArrived(occupied.Execution.ExecutionId), Is.True);
			Assert.That(_session.Queue.Enqueue(new ActionCommand(ActorBId, BedId, BedSlotId, "sleep")).Accepted, Is.True);
			Assert.That(_session.Runner.Advance(1f), Is.EqualTo(1));

			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			Assert.That(_store.Save(SlotId, snapshot).Succeeded, Is.True);
			SaveSlotLoadResult loaded = _store.Load(SlotId);
			Assert.That(loaded.Status, Is.EqualTo(SaveLoadStatus.Loaded));
			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, loaded.Snapshot, out GameSession restored), Is.True);

			using (restored)
			{
				Assert.That(restored.Queue.QueueOf(ActorBId), Has.Count.EqualTo(1));
				Assert.That(restored.Queue.QueueOf(ActorBId)[0].SlotWaitStartedAtTick, Is.EqualTo(1));
				Assert.That(restored.Actions.SlotOwnerOf(BedSlotId), Is.EqualTo(occupied.Execution.ExecutionId));
				Assert.That(restored.Clock.ReleasePause(GameSession.LoadPauseOwnerId), Is.True);

				for (int tick = 0; tick < ActionService.DefaultApproachTimeoutTicks - 1; tick++)
				{
					Assert.That(restored.Runner.Advance(1f), Is.EqualTo(1), "Tick " + tick);
				}

				Assert.That(restored.Queue.QueueOf(ActorBId), Has.Count.EqualTo(1));
				Assert.That(restored.Runner.Advance(1f), Is.EqualTo(1));
				Assert.That(restored.Queue.QueueOf(ActorBId), Is.Empty);
				Assert.That(restored.Actions.SlotOwnerOf(BedSlotId), Is.EqualTo(occupied.Execution.ExecutionId));
			}
		}

		[Test]
		public void QueueSnapshot_LegacyWithoutSlotWaitStartedAtTickLoadsAsNotWaiting()
		{
			Assert.That(_session.Queue.Enqueue(new ActionCommand(PlayerId, BedId, BedSlotId, "sleep")).Accepted, Is.True);
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			string serialized = JsonUtility.ToJson(snapshot);
			const string waitTickField = ",\"SlotWaitStartedAtTick\":0";
			Assert.That(serialized.Contains(waitTickField), Is.True);
			string legacySerialized = serialized.Replace(waitTickField, string.Empty);
			Assert.That(legacySerialized.Contains("SlotWaitStartedAtTick"), Is.False);
			GameSessionSnapshot legacySnapshot = JsonUtility.FromJson<GameSessionSnapshot>(legacySerialized);

			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, legacySnapshot, out GameSession restored), Is.True);

			using (restored)
			{
				Assert.That(restored.Queue.QueueOf(PlayerId), Has.Count.EqualTo(1));
				Assert.That(restored.Queue.QueueOf(PlayerId)[0].SlotWaitStartedAtTick, Is.EqualTo(0));
			}
		}

		[Test]
		public void SaveLoad_RestoresCharacterDefinitionAndMutableState()
		{
			Character character = _session.Characters.Get(PlayerId);
			character.State.SetSkillLevel("cooking", 37);
			character.State.SetHome("unit.home.01");
			character.State.SetPlans(new[] { "goal.learn.cooking" });
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);

			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, snapshot, out GameSession restored), Is.True);

			using (restored)
			{
				Character restoredCharacter = restored.Characters.Get(PlayerId);
				Assert.That(restoredCharacter.Definition.Name, Is.EqualTo(character.Definition.Name));
				Assert.That(restoredCharacter.AppearanceId, Is.EqualTo(character.AppearanceId));
				Assert.That(restoredCharacter.State.SkillLevels["cooking"], Is.EqualTo(37));
				Assert.That(restoredCharacter.State.HomeId, Is.EqualTo("unit.home.01"));
				Assert.That(restoredCharacter.State.Plans, Is.EqualTo(new[] { "goal.learn.cooking" }));
			}
		}

		[Test]
		public void CharacterSnapshot_JsonRoundTripRestoresDefinitionAndState()
		{
			Character character = _session.Characters.Get(PlayerId);
			character.State.SetSkillLevel("cooking", 37);
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			string json = JsonUtility.ToJson(snapshot);
			GameSessionSnapshot serializedSnapshot = JsonUtility.FromJson<GameSessionSnapshot>(json);

			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, serializedSnapshot, out GameSession restored), Is.True, json);

			using (restored)
			{
				Assert.That(restored.Characters.Get(PlayerId).State.SkillLevels["cooking"], Is.EqualTo(37));
				Assert.That(restored.Characters.Get(PlayerId).State.HomeId, Is.Null);
			}
		}

		[Test]
		public void CharacterSnapshot_RejectsWhitespaceHomeId()
		{
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			snapshot.Characters.Characters[0].State.HomeId = " ";

			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, snapshot, out GameSession rejected), Is.False);
			Assert.That(rejected, Is.Null);
		}

		[Test]
		public void SaveLoad_OneHundredRoundTripsDoNotDuplicateTransactionsOrRunIds()
		{
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);

			for (int index = 0; index < 100; index++)
			{
				Assert.That(_store.Save(SlotId, snapshot).Succeeded, Is.True, "Save " + index);
				SaveSlotLoadResult loaded = _store.Load(SlotId);
				Assert.That(loaded.Status, Is.EqualTo(SaveLoadStatus.Loaded), "Load " + index);
				Assert.That(GameSession.TryCreateFromSnapshot(_catalog, loaded.Snapshot, out GameSession restored), Is.True, "Restore " + index);

				using (restored)
				{
					Assert.That(restored.Ledger.Entries.Count, Is.EqualTo(snapshot.Ledger.Transactions.Length));
					Assert.That(restored.Ledger.FindTransaction("payment.once"), Is.Not.Null);
					Assert.That(restored.Kitchen.TryGetActiveRun("cook.1", out CookingRun _), Is.True);
				}
			}

			Assert.That(snapshot.Kitchen.UsedRunIds, Is.EqualTo(new[] { "cook.1" }));
		}

		[Test]
		public void CorruptMainFile_LoadsThePreviousValidBackup()
		{
			GameSessionSnapshot first = _session.CaptureSnapshot(_metadata);
			Assert.That(_store.Save(SlotId, first).Succeeded, Is.True);
			_session.Runner.Advance(1f);
			GameSessionSnapshot second = _session.CaptureSnapshot(_metadata);
			Assert.That(_store.Save(SlotId, second).Succeeded, Is.True);
			_fileSystem.Put(SlotPath(SaveSlotStore.MainFileName), "{");

			SaveSlotLoadResult loaded = _store.Load(SlotId);

			Assert.That(loaded.Status, Is.EqualTo(SaveLoadStatus.Loaded));
			Assert.That(loaded.UsedBackup, Is.True);
			Assert.That(loaded.Snapshot.Header.gameTick, Is.EqualTo(first.Header.gameTick));
		}

		[Test]
		public void FailedWriteOrReplace_LeavesThePreviousMainSaveUntouched()
		{
			GameSessionSnapshot first = _session.CaptureSnapshot(_metadata);
			Assert.That(_store.Save(SlotId, first).Succeeded, Is.True);
			string mainPath = SlotPath(SaveSlotStore.MainFileName);
			string originalContents = _fileSystem.Get(mainPath);
			_session.Characters.Get(PlayerId).Needs.Change(NeedKind.Hunger, -10m);
			GameSessionSnapshot second = _session.CaptureSnapshot(_metadata);
			_fileSystem.FailWrites = true;

			Assert.That(_store.Save(SlotId, second).Status, Is.EqualTo(SaveWriteStatus.WriteFailed));
			Assert.That(_fileSystem.Get(mainPath), Is.EqualTo(originalContents));

			_fileSystem.FailWrites = false;
			_fileSystem.FailReplace = true;
			Assert.That(_store.Save(SlotId, second).Status, Is.EqualTo(SaveWriteStatus.WriteFailed));
			Assert.That(_fileSystem.Get(mainPath), Is.EqualTo(originalContents));
		}

		[Test]
		public void PhysicalSaveFileSystem_ReplacesMainAndKeepsThePreviousValidBackup()
		{
			string rootPath = Path.Combine(Path.GetTempPath(), "LifeSimSave-" + Guid.NewGuid().ToString("N"));
			SaveSlotStore physicalStore = new SaveSlotStore(rootPath, _catalog, GeneratorVersion, ContentVersion, new PhysicalSaveFileSystem());

			try
			{
				GameSessionSnapshot first = _session.CaptureSnapshot(_metadata);
				Assert.That(physicalStore.Save(SlotId, first).Succeeded, Is.True);
				_session.Runner.Advance(1f);
				GameSessionSnapshot second = _session.CaptureSnapshot(_metadata);
				Assert.That(physicalStore.Save(SlotId, second).Succeeded, Is.True);

				string slotDirectory = Path.Combine(Path.GetFullPath(rootPath), SlotId);
				string mainPath = Path.Combine(slotDirectory, SaveSlotStore.MainFileName);
				string backupPath = Path.Combine(slotDirectory, SaveSlotStore.BackupFileName);
				Assert.That(File.Exists(mainPath), Is.True);
				Assert.That(File.Exists(backupPath), Is.True);
				File.WriteAllText(mainPath, "{");

				SaveSlotLoadResult loaded = physicalStore.Load(SlotId);

				Assert.That(loaded.Status, Is.EqualTo(SaveLoadStatus.Loaded));
				Assert.That(loaded.UsedBackup, Is.True);
				Assert.That(loaded.Snapshot.Header.gameTick, Is.EqualTo(first.Header.gameTick));
			}
			finally
			{
				if (Directory.Exists(rootPath))
				{
					Directory.Delete(rootPath, true);
				}
			}
		}

		[Test]
		public void SlotIdsRejectTraversalAndMigrationAppliesTheFirstSchemaFixture()
		{
			Assert.That(SaveSlotStore.IsValidSlotId("slot_01-a"), Is.True);
			Assert.That(SaveSlotStore.IsValidSlotId("..\\outside"), Is.False);
			Assert.That(SaveSlotStore.IsValidSlotId("slot/name"), Is.False);

			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			snapshot.Header.schemaVersion = 0;
			SaveMigrationRunner migrations = SaveMigrationRunner.CreateDefault();

			Assert.That(migrations.TryMigrate(snapshot, GameSession.SaveSchemaVersion, out string errorCode), Is.True);
			Assert.That(errorCode, Is.Null);
			Assert.That(snapshot.Header.schemaVersion, Is.EqualTo(GameSession.SaveSchemaVersion));
		}

		[Test]
		public void SchemaOneMigration_ConvertsLegacyCharacterDataWithoutLosingNeedsOrAccount()
		{
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			CharacterSnapshot character = snapshot.Characters.Characters[0];
			string accountId = character.State.AccountId;
			NeedsStateSnapshot needs = character.State.Needs;
			character.Definition = null;
			character.State = null;
			character.AccountId = accountId;
			character.Needs = needs;
			snapshot.Header.schemaVersion = 1;

			SaveMigrationRunner migrations = SaveMigrationRunner.CreateDefault();

			Assert.That(migrations.TryMigrate(snapshot, GameSession.SaveSchemaVersion, out string errorCode), Is.True);
			Assert.That(errorCode, Is.Null);
			Assert.That(snapshot.Characters.Characters[0].Definition.Name, Is.EqualTo(PlayerId));
			Assert.That(snapshot.Characters.Characters[0].Definition.AppearanceId, Is.EqualTo(CharacterDefinition.UnassignedAppearanceId));
			Assert.That(snapshot.Characters.Characters[0].State.AccountId, Is.EqualTo(accountId));
			Assert.That(snapshot.Characters.Characters[0].State.Needs.Units, Is.EqualTo(needs.Units));
			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, snapshot, out GameSession restored), Is.True);

			using (restored)
			{
				Assert.That(restored.Characters.Get(PlayerId).AccountId, Is.EqualTo(accountId));
			}
		}

		[Test]
		public void SchemaTwoMigration_AddsAnEmptyRelationshipSnapshotForLegacySaves()
		{
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			snapshot.Header.schemaVersion = 2;
			snapshot.Relationships = null;
			snapshot.WorldFacts = null;
			snapshot.Knowledge = null;
			snapshot.Memory = null;
			SaveMigrationRunner migrations = SaveMigrationRunner.CreateDefault();

			Assert.That(migrations.TryMigrate(snapshot, GameSession.SaveSchemaVersion, out string errorCode), Is.True);
			Assert.That(errorCode, Is.Null);
			Assert.That(snapshot.Header.schemaVersion, Is.EqualTo(GameSession.SaveSchemaVersion));
			Assert.That(snapshot.Relationships, Is.Not.Null);
			Assert.That(snapshot.Relationships.Edges, Is.Empty);
			Assert.That(snapshot.WorldFacts.Facts, Is.Empty);
			Assert.That(snapshot.Knowledge.Entries, Is.Empty);
			Assert.That(snapshot.Memory.Entries, Is.Empty);
			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, snapshot, out GameSession restored), Is.True);

			using (restored)
			{
				Assert.That(restored.Relationships.All, Is.Empty);
			}
		}

		[Test]
		public void SchemaThreeMigration_AddsEmptyKnowledgeAndMemorySnapshots()
		{
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			snapshot.Header.schemaVersion = 3;
			snapshot.WorldFacts = null;
			snapshot.Knowledge = null;
			snapshot.Memory = null;
			SaveMigrationRunner migrations = SaveMigrationRunner.CreateDefault();

			Assert.That(migrations.TryMigrate(snapshot, GameSession.SaveSchemaVersion, out string errorCode), Is.True);
			Assert.That(errorCode, Is.Null);
			Assert.That(snapshot.Header.schemaVersion, Is.EqualTo(GameSession.SaveSchemaVersion));
			Assert.That(snapshot.WorldFacts.Facts, Is.Empty);
			Assert.That(snapshot.Knowledge.Entries, Is.Empty);
			Assert.That(snapshot.Memory.Entries, Is.Empty);
			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, snapshot, out GameSession restored), Is.True);

			using (restored)
			{
				Assert.That(restored.WorldFacts.All, Is.Empty);
				Assert.That(restored.Knowledge.All, Is.Empty);
				Assert.That(restored.Memory.All, Is.Empty);
			}
		}

		[Test]
		public void SchemaFourMigration_AddsAnEmptyHomeSnapshot()
		{
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			snapshot.Header.schemaVersion = 4;
			snapshot.Homes = null;

			Assert.That(SaveMigrationRunner.CreateDefault().TryMigrate(snapshot, GameSession.SaveSchemaVersion, out string errorCode), Is.True);
			Assert.That(errorCode, Is.Null);
			Assert.That(snapshot.Homes.Homes, Is.Empty);
			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, snapshot, out GameSession restored), Is.True);
			restored.Dispose();
		}

		[Test]
		public void SchemaFiveMigration_KeepsTheHouseAndAddsAnEmptyYard()
		{
			const string homeId = "town.h01.home";
			_session.Homes.Register(homeId, PlayerAccountId, new HomePlan(20, 20));
			Assert.That(_session.Homes.Apply(homeId, HomeEdit.Room(2, 2, 8, 8), HomeSurroundings.Empty).IsAccepted, Is.True);
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			snapshot.Header.schemaVersion = 5;
			snapshot.Homes.Homes[0].Plan.Fences = null;
			snapshot.Homes.Homes[0].Plan.Ground = null;
			snapshot.Homes.Homes[0].Plan.Plants = null;

			Assert.That(SaveMigrationRunner.CreateDefault().TryMigrate(snapshot, GameSession.SaveSchemaVersion, out string errorCode), Is.True);
			Assert.That(errorCode, Is.Null);
			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, snapshot, out GameSession restored), Is.True);

			using (restored)
			{
				Assert.That(restored.Homes.PlanOf(homeId).HasSameContent(_session.Homes.PlanOf(homeId)), Is.True);
			}
		}

		[Test]
		public void SchemaNineMigration_KeepsTheHouseWithBareWalls()
		{
			const string homeId = "town.h01.home";
			_session.Homes.Register(homeId, PlayerAccountId, new HomePlan(20, 20));
			Assert.That(_session.Homes.Apply(homeId, HomeEdit.Room(2, 2, 8, 8), HomeSurroundings.Empty).IsAccepted, Is.True);
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			snapshot.Header.schemaVersion = 9;
			snapshot.Homes.Homes[0].Plan.Finishes = null;

			Assert.That(SaveMigrationRunner.CreateDefault().TryMigrate(snapshot, GameSession.SaveSchemaVersion, out string errorCode), Is.True);
			Assert.That(errorCode, Is.Null);
			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, snapshot, out GameSession restored), Is.True);

			using (restored)
			{
				Assert.That(restored.Homes.PlanOf(homeId).HasSameContent(_session.Homes.PlanOf(homeId)), Is.True);
				Assert.That(restored.Homes.PlanOf(homeId).SortedFinishedFaces(), Is.Empty);
			}
		}

		[Test]
		public void SchemaSixMigration_KeepsTheHouseWithoutFurniture()
		{
			const string homeId = "town.h01.home";
			_session.Homes.Register(homeId, PlayerAccountId, new HomePlan(20, 20));
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			snapshot.Header.schemaVersion = 6;
			snapshot.Homes.Homes[0].Plan.Items = null;

			Assert.That(SaveMigrationRunner.CreateDefault().TryMigrate(snapshot, GameSession.SaveSchemaVersion, out string errorCode), Is.True);
			Assert.That(errorCode, Is.Null);
			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, snapshot, out GameSession restored), Is.True);

			using (restored)
			{
				Assert.That(restored.Homes.PlanOf(homeId).SortedItems(), Is.Empty);
			}
		}

		[Test]
		public void SchemaSevenMigration_KeepsFurnitureOnTheFloor()
		{
			const string homeId = "town.h01.home";
			HomePlan plan = new HomePlan(20, 20);
			plan.SetItem(new HomeFurnishing("table_basic", "table_basic", 300, 300, 1));
			_session.Homes.Register(homeId, PlayerAccountId, plan);
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			snapshot.Header.schemaVersion = 7;
			snapshot.Homes.Homes[0].Plan.Items[0].Support = "unknown";

			Assert.That(SaveMigrationRunner.CreateDefault().TryMigrate(snapshot, GameSession.SaveSchemaVersion, out string errorCode), Is.True);
			Assert.That(errorCode, Is.Null);
			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, snapshot, out GameSession restored), Is.True);

			using (restored)
			{
				Assert.That(restored.Homes.PlanOf(homeId).HasSameContent(plan), Is.True);
			}
		}

		[TestCase(true)]
		[TestCase(false)]
		public void SchemaEightMigration_MovesDirtyDishesAndFurnitureToTheHome(bool isDirty)
		{
			const string homeId = "town.h01.home";
			const string homeBedId = "town.h01.bed_basic";
			_session.Homes.Register(homeId, PlayerAccountId, new HomePlan(20, 20));
			_session.Objects.Register(homeBedId, "bed_basic", new[] { "town.h01.bed_basic.slot" }, homeId: homeId);
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			snapshot.Header.schemaVersion = 8;
			snapshot.Kitchen.DirtyHomes = null;
			snapshot.Kitchen.DishesDirty = isDirty;

			foreach (WorldObjectSnapshot worldObject in snapshot.Objects.Objects)
			{
				worldObject.HomeId = null;
			}

			snapshot = JsonUtility.FromJson<GameSessionSnapshot>(JsonUtility.ToJson(snapshot));

			Assert.That(SaveMigrationRunner.CreateDefault().TryMigrate(snapshot, GameSession.SaveSchemaVersion, out string errorCode), Is.True);
			Assert.That(errorCode, Is.Null);
			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, snapshot, out GameSession restored), Is.True);

			using (restored)
			{
				Assert.That(restored.Kitchen.HasDirtyDishes(homeId), Is.EqualTo(isDirty));
				Assert.That(restored.Kitchen.HasDirtyDishes(WorldObject.NoHome), Is.False);
				Assert.That(restored.Objects.Get(homeBedId).HomeId, Is.EqualTo(homeId));
				Assert.That(restored.Objects.Get(BedId).HomeId, Is.EqualTo(WorldObject.NoHome));
			}
		}

		[Test]
		public void SchemaEightMigration_KeepsDirtyDishesWithoutARegisteredHome()
		{
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(_metadata);
			snapshot.Header.schemaVersion = 8;
			snapshot.Kitchen.DirtyHomes = null;
			snapshot.Kitchen.DishesDirty = true;

			Assert.That(SaveMigrationRunner.CreateDefault().TryMigrate(snapshot, GameSession.SaveSchemaVersion, out string _), Is.True);
			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, snapshot, out GameSession restored), Is.True);

			using (restored)
			{
				Assert.That(restored.Kitchen.HasDirtyDishes(WorldObject.NoHome), Is.True);
			}
		}

		[Test]
		public void Load_RejectsFurnitureOfAnUnknownHome()
		{
			_session.Objects.Register("town.h09.bed_basic", "bed_basic", new[] { "town.h09.bed_basic.slot" }, homeId: "town.h09.home");

			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, _session.CaptureSnapshot(_metadata), out GameSession _), Is.False);
		}

		[Test]
		public void SaveLoad_PreservesTheBuiltHome()
		{
			const string homeId = "town.h01.home";
			_session.Homes.Register(homeId, PlayerAccountId, new HomePlan(20, 20));
			Assert.That(_session.Homes.Apply(homeId, HomeEdit.Room(2, 2, 8, 8), HomeSurroundings.Empty).IsAccepted, Is.True);
			Assert.That(_session.Homes.Apply(homeId, HomeEdit.Door(new HomeEdge(4, 2, HomeAxis.X)), HomeSurroundings.Empty).IsAccepted, Is.True);
			Assert.That(_session.Ledger.Post(new Transaction("test.savings", Party.ForExternal("test"), Party.ForAccount(PlayerAccountId), Money.FromMinorUnits(2000000), "test", 0, "test")).IsApplied, Is.True);
			Assert.That(_session.Homes.Apply(homeId, HomeEdit.PaintGround(10, 2, 15, 7, HomeGround.Pool), HomeSurroundings.Empty).IsAccepted, Is.True);
			Assert.That(_session.Homes.Apply(homeId, HomeEdit.FenceLine(0, 16, 20, 16, HomeFence.Board), HomeSurroundings.Empty).IsAccepted, Is.True);
			Assert.That(_session.Homes.Apply(homeId, HomeEdit.PlantAt(12, 12, HomePlant.Pine), HomeSurroundings.Empty).IsAccepted, Is.True);
			string json = JsonUtility.ToJson(_session.CaptureSnapshot(_metadata));
			GameSessionSnapshot loaded = JsonUtility.FromJson<GameSessionSnapshot>(json);

			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, loaded, out GameSession restored), Is.True);

			using (restored)
			{
				Assert.That(restored.Homes.PlanOf(homeId).HasSameContent(_session.Homes.PlanOf(homeId)), Is.True);
				Assert.That(restored.Ledger.BalanceOf(PlayerAccountId), Is.EqualTo(_session.Ledger.BalanceOf(PlayerAccountId)));
			}
		}

		[Test]
		public void SaveLoad_PreservesDirectedRelationshipAndRepeatCounter()
		{
			CharacterDefinition[] definitions =
			{
				new CharacterDefinition(PlayerId, "Player", CharacterDefinition.UnassignedAppearanceId, new string[0], new string[0], new string[0]),
				new CharacterDefinition(ActorBId, "Second", CharacterDefinition.UnassignedAppearanceId, new string[0], new string[0], new string[0])
			};
			GameSessionSettings settings = new GameSessionSettings(PlayerId, PlayerAccountId, StartHour, GameEdition.Full, 60, seed: 12345);

			using (GameSession original = GameSession.StartNew(settings, _catalog, definitions))
			{
				long gameTick = original.Clock.Tick;
				RelationshipChange change = new RelationshipChange(16, 8, 0, 0, 0);
				original.Relationships.ApplyInteraction(PlayerId, ActorBId, "compliment", gameTick, change);
				RelationshipApplicationResult repeated = original.Relationships.ApplyInteraction(PlayerId, ActorBId, "compliment", gameTick, change);

				Assert.That(repeated.RepeatIndex, Is.EqualTo(1));
				Assert.That(repeated.AppliedChange.Liking, Is.EqualTo(8));
				Assert.That(original.Relationships.TryGet(ActorBId, PlayerId, out RelationshipEdge _), Is.False);

				GameSessionSnapshot snapshot = original.CaptureSnapshot(_metadata);

				Assert.That(snapshot.Header.schemaVersion, Is.EqualTo(GameSession.SaveSchemaVersion));
				Assert.That(_store.Save(SlotId, snapshot).Succeeded, Is.True);
				SaveSlotLoadResult loaded = _store.Load(SlotId);
				Assert.That(loaded.Status, Is.EqualTo(SaveLoadStatus.Loaded));
				Assert.That(GameSession.TryCreateFromSnapshot(_catalog, loaded.Snapshot, out GameSession restored), Is.True);

				using (restored)
				{
					Assert.That(restored.Relationships.TryGet(PlayerId, ActorBId, out RelationshipEdge edge), Is.True);
					Assert.That(edge.Liking, Is.EqualTo(24));
					Assert.That(edge.Trust, Is.EqualTo(12));
					Assert.That(edge.LastContactTick, Is.EqualTo(gameTick));
					Assert.That(restored.Relationships.TryGet(ActorBId, PlayerId, out RelationshipEdge _), Is.False);

					RelationshipApplicationResult afterLoad = restored.Relationships.ApplyInteraction(PlayerId, ActorBId, "compliment", gameTick, change);

					Assert.That(afterLoad.RepeatIndex, Is.EqualTo(2));
					Assert.That(afterLoad.AppliedChange.Liking, Is.EqualTo(4));
				}
			}
		}

		[Test]
		public void SaveLoad_PreservesPrivateKnowledgeAndMemoryState()
		{
			CharacterDefinition[] definitions =
			{
				new CharacterDefinition(PlayerId, "Player", CharacterDefinition.UnassignedAppearanceId, new string[0], new string[0], new string[0]),
				new CharacterDefinition(ActorBId, "Second", CharacterDefinition.UnassignedAppearanceId, new string[0], new string[0], new string[0]),
				new CharacterDefinition("actor.third", "Third", CharacterDefinition.UnassignedAppearanceId, new string[0], new string[0], new string[0])
			};
			GameSessionSettings settings = new GameSessionSettings(PlayerId, PlayerAccountId, StartHour, GameEdition.Full, 60, seed: 12345);

			using (GameSession original = GameSession.StartNew(settings, _catalog, definitions))
			{
				long gameTick = original.Clock.Tick;
				WorldFact privateConversation = new WorldFact(
					"fact.conversation.private",
					"conversation.closed",
					"conversation.payload.private",
					gameTick,
					new[] { PlayerId, ActorBId },
					WorldFactVisibility.Private,
					KnowledgeShareability.None);
				original.WorldFacts.Register(privateConversation);

				Assert.IsTrue(original.Knowledge.LearnFromParticipation(PlayerId, privateConversation.Id, gameTick));
				Assert.IsTrue(original.Knowledge.LearnFromParticipation(ActorBId, privateConversation.Id, gameTick));
				Assert.IsFalse(original.Knowledge.LearnFromParticipation("actor.third", privateConversation.Id, gameTick));
				Assert.IsFalse(original.Knowledge.TryDeliverByConversation(ActorBId, "actor.third", privateConversation.Id, gameTick));
				Assert.IsTrue(original.Memory.Remember(PlayerId, privateConversation.Id, gameTick, 30, 2));

				GameSessionSnapshot snapshot = original.CaptureSnapshot(_metadata);

				Assert.That(_store.Save(SlotId, snapshot).Succeeded, Is.True);
				SaveSlotLoadResult loaded = _store.Load(SlotId);
				Assert.That(loaded.Status, Is.EqualTo(SaveLoadStatus.Loaded));
				Assert.That(GameSession.TryCreateFromSnapshot(_catalog, loaded.Snapshot, out GameSession restored), Is.True);

				using (restored)
				{
					Assert.That(restored.WorldFacts.All, Has.Count.EqualTo(1));
					Assert.That(restored.Knowledge.Knows(PlayerId, privateConversation.Id), Is.True);
					Assert.That(restored.Knowledge.Knows(ActorBId, privateConversation.Id), Is.True);
					Assert.That(restored.Knowledge.Knows("actor.third", privateConversation.Id), Is.False);
					Assert.That(restored.Knowledge.TryDeliverByDirectMessage(ActorBId, "actor.third", privateConversation.Id, gameTick), Is.False);
					Assert.That(restored.Memory.TryGet(PlayerId, privateConversation.Id, out MemoryEntry memory), Is.True);
					Assert.That(memory.ImportanceAt(gameTick + 4), Is.EqualTo(22));
				}
			}
		}

		[Test]
		public void Load_RejectsIncompatibleVersionsAndOversizedFiles()
		{
			GameSessionSnapshot incompatible = _session.CaptureSnapshot(_metadata);
			incompatible.Header.contentVersion = "content-old";
			_fileSystem.Put(SlotPath(SaveSlotStore.MainFileName), JsonUtility.ToJson(incompatible));

			Assert.That(_store.Load(SlotId).Status, Is.EqualTo(SaveLoadStatus.Incompatible));

			_fileSystem.Put(SlotPath(SaveSlotStore.MainFileName), new string('x', SaveSlotStore.MaximumSaveBytes + 1));

			Assert.That(_store.Load(SlotId).Status, Is.EqualTo(SaveLoadStatus.Corrupt));
		}

		[Test]
		public void RestoreFailure_DoesNotMutateTheCurrentSession()
		{
			GameSessionSnapshot invalid = _session.CaptureSnapshot(_metadata);
			invalid.Characters.Characters[0].State.Needs.Units[0] = -1;
			Money balance = _session.Ledger.BalanceOf(PlayerAccountId);
			decimal hunger = _session.Characters.Get(PlayerId).Needs.PointsOf(NeedKind.Hunger);

			Assert.That(GameSession.TryCreateFromSnapshot(_catalog, invalid, out GameSession rejected), Is.False);
			Assert.That(rejected, Is.Null);
			Assert.That(_session.Ledger.BalanceOf(PlayerAccountId), Is.EqualTo(balance));
			Assert.That(_session.Characters.Get(PlayerId).Needs.PointsOf(NeedKind.Hunger), Is.EqualTo(hunger));
			Assert.That(_session.Kitchen.TryGetActiveRun("cook.1", out CookingRun _), Is.True);
		}

		private string SlotPath(string fileName)
		{
			return Path.Combine(Path.GetFullPath(Path.Combine(Path.GetTempPath(), "LifeSimSaveTests")), SlotId, fileName);
		}

		private static GameDataCatalog CreateCatalog()
		{
			List<ParameterDefinition> parameters = new List<ParameterDefinition>
			{
				new ParameterDefinition("needs", "hunger_decay", 3m, "points", "test", "decimal", null, null, "both", "test"),
				new ParameterDefinition("needs", "energy_decay", 4m, "points", "test", "decimal", null, null, "both", "test"),
				new ParameterDefinition("needs", "hygiene_decay", 2.5m, "points", "test", "decimal", null, null, "both", "test"),
				new ParameterDefinition("needs", "social_decay", 2m, "points", "test", "decimal", null, null, "both", "test"),
				new ParameterDefinition("needs", "fun_decay", 2.5m, "points", "test", "decimal", null, null, "both", "test"),
				new ParameterDefinition("needs", "warning_threshold", 30m, "points", "test", "decimal", null, null, "both", "test"),
				new ParameterDefinition("needs", "critical_threshold", 15m, "points", "test", "decimal", null, null, "both", "test"),
				new ParameterDefinition("needs", "initial_value", 75m, "points", "test", "decimal", null, null, "both", "test"),
				new ParameterDefinition("economy", "minor_units_per_unit", 100m, "minor_units/unit", "test", "int", null, null, "both", "test"),
				new ParameterDefinition("economy", "start_cash", 500m, "units", "test", "decimal", null, null, "both", "test")
			};
			ActionDefinition sleep = new ActionDefinition("sleep", 2, "energy:+10", "", "", "none", "bed", "", EditionAvailability.AllEditions, ContentStatus.Implemented);
			ActionDefinition longSleep = new ActionDefinition("sleep_long", ActionService.DefaultApproachTimeoutTicks + 2, "energy:+10", "", "", "none", "bed", "", EditionAvailability.AllEditions, ContentStatus.Implemented);
			ItemDefinition bed = new ItemDefinition("bed_basic", "furniture", 0, 1, 0, 1m, 2m, "floor", new[] { "sleep", "sleep_long" }, EditionAvailability.AllEditions);
			FoodDefinition bread = new FoodDefinition("bread", "ingredient", 100, 0m, 3m, EditionAvailability.AllEditions);
			FoodDefinition meal = new FoodDefinition("meal", "meal", 200, 30m, null, EditionAvailability.AllEditions);
			RecipeDefinition recipe = new RecipeDefinition(
				"make_meal",
				new[] { new RecipeIngredient("bread", 1) },
				new[] { new RecipeIngredient("meal", 1) },
				0,
				3m,
				new string[0],
				EditionAvailability.AllEditions,
				ContentStatus.Implemented);

			return new GameDataCatalog(new[] { bed }, new[] { bread, meal }, new[] { recipe }, new[] { sleep, longSleep }, parameters);
		}

		[Test]
		public void SlotsByNewest_OrdersReadableSlotsAndSkipsForeignFolders()
		{
			string root = Path.Combine(Path.GetTempPath(), "LifeSimSaveTests");
			DateTime start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
			PutSlot(root, "older", SaveSlotStore.MainFileName, start);
			PutSlot(root, "newest", SaveSlotStore.MainFileName, start.AddHours(2));
			PutSlot(root, "backup-only", SaveSlotStore.BackupFileName, start.AddHours(1));
			PutSlot(root, "bad name", SaveSlotStore.MainFileName, start.AddHours(3));
			PutSlot(root, "unfinished", SaveSlotStore.TemporaryFileName, start.AddHours(4));

			Assert.That(_store.SlotsByNewest(), Is.EqualTo(new[] { "newest", "backup-only", "older" }));
		}

		[Test]
		public void SlotsByNewest_IsEmptyWithoutASavesFolder()
		{
			string root = Path.Combine(Path.GetTempPath(), "LifeSimMissing-" + Guid.NewGuid().ToString("N"));
			SaveSlotStore store = new SaveSlotStore(root, _catalog, GeneratorVersion, ContentVersion, new PhysicalSaveFileSystem());

			Assert.That(store.SlotsByNewest(), Is.Empty);
			Assert.That(Directory.Exists(root), Is.False);
		}

		[Test]
		public void LifeSlots_KeepLivesApartAndUseValidNames()
		{
			string first = LifeSlots.NewLifeId();
			string second = LifeSlots.NewLifeId();

			Assert.That(first, Is.Not.EqualTo(second));
			Assert.That(LifeSlots.ManualOf(first), Is.Not.EqualTo(LifeSlots.AutosaveOf(first)));

			foreach (string slot in new[] { LifeSlots.ManualOf(first), LifeSlots.AutosaveOf(first) })
			{
				Assert.That(SaveSlotStore.IsValidSlotId(slot), Is.True, slot);
				Assert.That(LifeSlots.BelongsTo(slot, first), Is.True, slot);
				Assert.That(LifeSlots.BelongsTo(slot, second), Is.False, slot);
			}
		}

		private void PutSlot(string root, string slotId, string fileName, DateTime savedAt)
		{
			string path = Path.Combine(Path.GetFullPath(root), slotId, fileName);
			_fileSystem.Put(path, "{}");
			_fileSystem.WriteTimes[path] = savedAt;
		}

		private sealed class MemorySaveFileSystem : ISaveFileSystem
		{
			private readonly Dictionary<string, string> _files = new Dictionary<string, string>(StringComparer.Ordinal);

			public bool FailWrites { get; set; }

			public bool FailReplace { get; set; }

			public void EnsureDirectory(string path)
			{
			}

			public bool Exists(string path)
			{
				return _files.ContainsKey(path);
			}

			public long Length(string path)
			{
				return Encoding.UTF8.GetByteCount(_files[path]);
			}

			public string ReadAllText(string path, int maximumBytes)
			{
				string contents = _files[path];

				if (Encoding.UTF8.GetByteCount(contents) > maximumBytes)
				{
					throw new InvalidDataException();
				}

				return contents;
			}

			public void WriteAllTextAndFlush(string path, string contents)
			{
				if (FailWrites)
				{
					throw new IOException("Simulated write failure.");
				}

				_files[path] = contents;
			}

			public void Move(string sourcePath, string destinationPath)
			{
				_files.Add(destinationPath, _files[sourcePath]);
				_files.Remove(sourcePath);
			}

			public void Replace(string sourcePath, string destinationPath, string backupPath)
			{
				if (FailReplace)
				{
					throw new IOException("Simulated replacement failure.");
				}

				string previous = _files[destinationPath];

				if (backupPath != null)
				{
					_files[backupPath] = previous;
				}

				_files[destinationPath] = _files[sourcePath];
				_files.Remove(sourcePath);
			}

			public void Delete(string path)
			{
				_files.Remove(path);
			}

			public Dictionary<string, DateTime> WriteTimes { get; } = new Dictionary<string, DateTime>(StringComparer.Ordinal);

			public string[] DirectoryNames(string path)
			{
				HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);

				foreach (string file in _files.Keys)
				{
					if (file.StartsWith(path, StringComparison.Ordinal))
					{
						names.Add(Path.GetFileName(Path.GetDirectoryName(file)));
					}
				}

				string[] result = new string[names.Count];
				names.CopyTo(result);

				return result;
			}

			public DateTime LastWriteUtc(string path)
			{
				return WriteTimes.TryGetValue(path, out DateTime time) ? time : DateTime.MinValue;
			}

			public void Put(string path, string contents)
			{
				_files[path] = contents;
			}

			public string Get(string path)
			{
				return _files[path];
			}
		}

		private sealed class FixedTravelRouteProvider : ITravelRouteProvider
		{
			private readonly WorldPosition _corner;
			private readonly float _speed;

			public FixedTravelRouteProvider(WorldPosition corner, float speed)
			{
				_corner = corner;
				_speed = speed;
			}

			public bool TryCreateRoute(string actorId, WorldPosition origin, WorldPosition destination, out TravelRoute route)
			{
				route = new TravelRoute(new[] { origin, _corner, destination }, _speed);

				return true;
			}
		}
	}
}