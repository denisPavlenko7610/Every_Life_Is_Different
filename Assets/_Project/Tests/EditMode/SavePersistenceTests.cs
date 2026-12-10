using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.Needs;
using LifeSim.Infrastructure.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class SavePersistenceTests
	{
		private const string PlayerId = "actor.player";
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

		private GameDataCatalog _catalog;
		private GameSession _session;
		private MemorySaveFileSystem _fileSystem;
		private SaveSlotStore _store;
		private SaveMetadata _metadata;

		[SetUp]
		public void SetUp()
		{
			_catalog = CreateCatalog();
			GameSessionSettings settings = new GameSessionSettings(PlayerId, PlayerAccountId, StartHour, GameEdition.Full, 60);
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
			invalid.Characters.Characters[0].Needs.Units[0] = -1;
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
			ItemDefinition bed = new ItemDefinition("bed_basic", "furniture", 0, 1, 0, 1m, 2m, "floor", new[] { "sleep" }, EditionAvailability.AllEditions);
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

			return new GameDataCatalog(new[] { bed }, new[] { bread, meal }, new[] { recipe }, new[] { sleep }, parameters);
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

			public void Put(string path, string contents)
			{
				_files[path] = contents;
			}

			public string Get(string path)
			{
				return _files[path];
			}
		}
	}
}