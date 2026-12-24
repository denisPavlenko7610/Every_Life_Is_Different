using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Content;
using UnityEngine;

namespace LifeSim.Infrastructure.Persistence
{
	public enum SaveWriteStatus
	{
		Saved,
		InvalidSlot,
		Incompatible,
		InvalidSnapshot,
		SlotIdentityMismatch,
		TooLarge,
		WriteFailed
	}

	public readonly struct SaveWriteResult
	{
		public SaveWriteResult(SaveWriteStatus status, string errorCode = null)
		{
			Status = status;
			ErrorCode = errorCode;
		}

		public SaveWriteStatus Status { get; }

		public string ErrorCode { get; }

		public bool Succeeded => Status == SaveWriteStatus.Saved;
	}

	public enum SaveLoadStatus
	{
		Loaded,
		Missing,
		Corrupt,
		Incompatible,
		IoFailure
	}

	public sealed class SaveSlotLoadResult
	{
		public SaveSlotLoadResult(SaveLoadStatus status, GameSessionSnapshot snapshot = null, bool usedBackup = false, string errorCode = null)
		{
			Status = status;
			Snapshot = snapshot;
			UsedBackup = usedBackup;
			ErrorCode = errorCode;
		}

		public SaveLoadStatus Status { get; }

		public GameSessionSnapshot Snapshot { get; }

		public bool UsedBackup { get; }

		public string ErrorCode { get; }

		public bool Succeeded => Status == SaveLoadStatus.Loaded;
	}

	public sealed class SaveSlotStore
	{
		public const int MaximumSaveBytes = 8 * 1024 * 1024;
		public const string MainFileName = "world.json";
		public const string BackupFileName = "world.bak";
		public const string TemporaryFileName = "world.tmp";

		private readonly string _rootPath;
		private readonly GameDataCatalog _catalog;
		private readonly string _generatorVersion;
		private readonly string _contentVersion;
		private readonly ISaveFileSystem _fileSystem;
		private readonly SaveMigrationRunner _migrations;
		private readonly object _writeLock = new object();

		public SaveSlotStore(string rootPath, GameDataCatalog catalog, string generatorVersion, string contentVersion, ISaveFileSystem fileSystem, SaveMigrationRunner migrations = null)
		{
			if (string.IsNullOrWhiteSpace(rootPath))
			{
				throw new ArgumentException("Save root path must not be empty.", nameof(rootPath));
			}

			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			if (string.IsNullOrWhiteSpace(generatorVersion) || string.IsNullOrWhiteSpace(contentVersion))
			{
				throw new ArgumentException("Current generator and content versions must not be empty.");
			}

			_rootPath = Path.GetFullPath(rootPath);
			_catalog = catalog;
			_generatorVersion = generatorVersion;
			_contentVersion = contentVersion;
			_fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
			_migrations = migrations ?? SaveMigrationRunner.CreateDefault();
		}

		public static SaveSlotStore CreateDefault(GameDataCatalog catalog, string generatorVersion, string contentVersion)
		{
			string savesPath = Path.Combine(UnityEngine.Application.persistentDataPath, "Saves");

			return new SaveSlotStore(savesPath, catalog, generatorVersion, contentVersion, new PhysicalSaveFileSystem());
		}

		public SaveWriteResult Save(string slotId, GameSessionSnapshot snapshot)
		{
			lock (_writeLock)
			{
				return SaveInternal(slotId, snapshot);
			}
		}

		private SaveWriteResult SaveInternal(string slotId, GameSessionSnapshot snapshot)
		{
			if (!IsValidSlotId(slotId))
			{
				return new SaveWriteResult(SaveWriteStatus.InvalidSlot, "save.slot.invalid_id");
			}

			if (!IsCurrentVersion(snapshot?.Header))
			{
				return new SaveWriteResult(SaveWriteStatus.Incompatible, "save.version.incompatible");
			}

			if (!TryValidateSnapshot(snapshot))
			{
				return new SaveWriteResult(SaveWriteStatus.InvalidSnapshot, "save.snapshot.invalid");
			}

			string json;

			try
			{
				json = JsonUtility.ToJson(snapshot);
			}
			catch (ArgumentException)
			{
				return new SaveWriteResult(SaveWriteStatus.InvalidSnapshot, "save.snapshot.serialize_failed");
			}

			if (Encoding.UTF8.GetByteCount(json) > MaximumSaveBytes)
			{
				return new SaveWriteResult(SaveWriteStatus.TooLarge, "save.file.too_large");
			}

			string slotDirectory = GetSlotDirectory(slotId);
			string mainPath = Path.Combine(slotDirectory, MainFileName);
			string backupPath = Path.Combine(slotDirectory, BackupFileName);
			string temporaryPath = Path.Combine(slotDirectory, TemporaryFileName);

			try
			{
				_fileSystem.EnsureDirectory(slotDirectory);
				_fileSystem.Delete(temporaryPath);
				_fileSystem.WriteAllTextAndFlush(temporaryPath, json);

				SaveSlotLoadResult temporary = ReadPath(temporaryPath);

				if (!temporary.Succeeded || temporary.Snapshot.Header.saveId != snapshot.Header.saveId)
				{
					DeleteTemporary(temporaryPath);

					return new SaveWriteResult(SaveWriteStatus.WriteFailed, "save.file.verify_failed");
				}

				SaveSlotLoadResult current = _fileSystem.Exists(mainPath) ? ReadPath(mainPath) : new SaveSlotLoadResult(SaveLoadStatus.Missing);
				SaveSlotLoadResult backup = _fileSystem.Exists(backupPath) ? ReadPath(backupPath) : new SaveSlotLoadResult(SaveLoadStatus.Missing);

				if (current.Status == SaveLoadStatus.IoFailure || backup.Status == SaveLoadStatus.IoFailure)
				{
					DeleteTemporary(temporaryPath);

					return new SaveWriteResult(SaveWriteStatus.WriteFailed, "save.file.read_failed");
				}

				if ((current.Succeeded && current.Snapshot.Header.saveId != snapshot.Header.saveId)
					|| (backup.Succeeded && backup.Snapshot.Header.saveId != snapshot.Header.saveId))
				{
					DeleteTemporary(temporaryPath);

					return new SaveWriteResult(SaveWriteStatus.SlotIdentityMismatch, "save.slot.identity_mismatch");
				}

				if (current.Status == SaveLoadStatus.Incompatible || backup.Status == SaveLoadStatus.Incompatible)
				{
					DeleteTemporary(temporaryPath);

					return new SaveWriteResult(SaveWriteStatus.Incompatible, "save.version.incompatible");
				}

				if (_fileSystem.Exists(mainPath))
				{
					string rotationBackup = current.Succeeded ? backupPath : null;
					_fileSystem.Replace(temporaryPath, mainPath, rotationBackup);
				}
				else
				{
					_fileSystem.Move(temporaryPath, mainPath);
				}

				return new SaveWriteResult(SaveWriteStatus.Saved);
			}
			catch (IOException)
			{
				DeleteTemporary(temporaryPath);

				return new SaveWriteResult(SaveWriteStatus.WriteFailed, "save.file.write_failed");
			}
			catch (UnauthorizedAccessException)
			{
				DeleteTemporary(temporaryPath);

				return new SaveWriteResult(SaveWriteStatus.WriteFailed, "save.file.access_denied");
			}
			catch (NotSupportedException)
			{
				DeleteTemporary(temporaryPath);

				return new SaveWriteResult(SaveWriteStatus.WriteFailed, "save.file.atomic_replace_unsupported");
			}
			catch (ArgumentException)
			{
				DeleteTemporary(temporaryPath);

				return new SaveWriteResult(SaveWriteStatus.WriteFailed, "save.file.path_invalid");
			}
		}

		public SaveSlotLoadResult Load(string slotId)
		{
			if (!IsValidSlotId(slotId))
			{
				return new SaveSlotLoadResult(SaveLoadStatus.Corrupt, errorCode: "save.slot.invalid_id");
			}

			string slotDirectory = GetSlotDirectory(slotId);
			string mainPath = Path.Combine(slotDirectory, MainFileName);
			string backupPath = Path.Combine(slotDirectory, BackupFileName);
			SaveSlotLoadResult main = _fileSystem.Exists(mainPath) ? ReadPath(mainPath) : new SaveSlotLoadResult(SaveLoadStatus.Missing);

			if (main.Succeeded)
			{
				return main;
			}

			SaveSlotLoadResult backup = _fileSystem.Exists(backupPath) ? ReadPath(backupPath) : new SaveSlotLoadResult(SaveLoadStatus.Missing);

			if (backup.Succeeded)
			{
				return new SaveSlotLoadResult(SaveLoadStatus.Loaded, backup.Snapshot, true);
			}

			if (main.Status == SaveLoadStatus.Incompatible || backup.Status == SaveLoadStatus.Incompatible)
			{
				return new SaveSlotLoadResult(SaveLoadStatus.Incompatible, errorCode: "save.version.incompatible");
			}

			if (main.Status == SaveLoadStatus.IoFailure || backup.Status == SaveLoadStatus.IoFailure)
			{
				return new SaveSlotLoadResult(SaveLoadStatus.IoFailure, errorCode: "save.file.read_failed");
			}

			if (main.Status == SaveLoadStatus.Missing && backup.Status == SaveLoadStatus.Missing)
			{
				return new SaveSlotLoadResult(SaveLoadStatus.Missing);
			}

			return new SaveSlotLoadResult(SaveLoadStatus.Corrupt, errorCode: "save.file.corrupt");
		}

		public IReadOnlyList<string> SlotsByNewest()
		{
			List<KeyValuePair<DateTime, string>> slots = new List<KeyValuePair<DateTime, string>>();

			try
			{
				foreach (string slotId in _fileSystem.DirectoryNames(_rootPath))
				{
					if (IsValidSlotId(slotId) && TryGetSavedTime(slotId, out DateTime savedAt))
					{
						slots.Add(new KeyValuePair<DateTime, string>(savedAt, slotId));
					}
				}
			}
			catch (IOException)
			{
				return Array.Empty<string>();
			}
			catch (UnauthorizedAccessException)
			{
				return Array.Empty<string>();
			}

			slots.Sort((first, second) => first.Key == second.Key
				? string.CompareOrdinal(first.Value, second.Value)
				: second.Key.CompareTo(first.Key));

			return slots.ConvertAll(slot => slot.Value);
		}

		private bool TryGetSavedTime(string slotId, out DateTime savedAt)
		{
			savedAt = default;

			foreach (string fileName in new[] { MainFileName, BackupFileName })
			{
				string path = Path.Combine(GetSlotDirectory(slotId), fileName);

				if (_fileSystem.Exists(path))
				{
					savedAt = _fileSystem.LastWriteUtc(path);

					return true;
				}
			}

			return false;
		}

		public static bool IsValidSlotId(string slotId)
		{
			if (string.IsNullOrEmpty(slotId) || slotId.Length > 64)
			{
				return false;
			}

			foreach (char character in slotId)
			{
				if (!((character >= 'a' && character <= 'z') || (character >= 'A' && character <= 'Z')
					|| (character >= '0' && character <= '9') || character == '-' || character == '_'))
				{
					return false;
				}
			}

			return true;
		}

		private SaveSlotLoadResult ReadPath(string path)
		{
			try
			{
				if (!_fileSystem.Exists(path))
				{
					return new SaveSlotLoadResult(SaveLoadStatus.Missing);
				}

				long fileLength = _fileSystem.Length(path);

				if (fileLength <= 0 || fileLength > MaximumSaveBytes)
				{
					return new SaveSlotLoadResult(SaveLoadStatus.Corrupt, errorCode: "save.file.invalid_size");
				}

				string json = _fileSystem.ReadAllText(path, MaximumSaveBytes);
				GameSessionSnapshot snapshot = JsonUtility.FromJson<GameSessionSnapshot>(json);

				if (snapshot == null || snapshot.Header == null || snapshot.Header.schemaVersion < 0)
				{
					return new SaveSlotLoadResult(SaveLoadStatus.Corrupt, errorCode: "save.file.invalid_json");
				}

				if (snapshot.Header.schemaVersion > GameSession.SaveSchemaVersion)
				{
					return new SaveSlotLoadResult(SaveLoadStatus.Incompatible, errorCode: "save.schema.future");
				}

				if (!_migrations.TryMigrate(snapshot, GameSession.SaveSchemaVersion, out string migrationError))
				{
					return new SaveSlotLoadResult(SaveLoadStatus.Incompatible, errorCode: migrationError);
				}

				if (!IsCurrentVersion(snapshot.Header))
				{
					return new SaveSlotLoadResult(SaveLoadStatus.Incompatible, errorCode: "save.version.incompatible");
				}

				if (!GameSession.TryCreateFromSnapshot(_catalog, snapshot, out GameSession validationSession))
				{
					return new SaveSlotLoadResult(SaveLoadStatus.Corrupt, errorCode: "save.snapshot.invalid");
				}

				validationSession.Dispose();

				return new SaveSlotLoadResult(SaveLoadStatus.Loaded, snapshot);
			}
			catch (InvalidDataException)
			{
				return new SaveSlotLoadResult(SaveLoadStatus.Corrupt, errorCode: "save.file.invalid_size");
			}
			catch (UnauthorizedAccessException)
			{
				return new SaveSlotLoadResult(SaveLoadStatus.IoFailure, errorCode: "save.file.access_denied");
			}
			catch (IOException)
			{
				return new SaveSlotLoadResult(SaveLoadStatus.IoFailure, errorCode: "save.file.read_failed");
			}
			catch (ArgumentException)
			{
				return new SaveSlotLoadResult(SaveLoadStatus.Corrupt, errorCode: "save.file.invalid_json");
			}
		}

		private bool TryValidateSnapshot(GameSessionSnapshot snapshot)
		{
			if (snapshot == null || !IsCurrentVersion(snapshot.Header))
			{
				return false;
			}

			if (!GameSession.TryCreateFromSnapshot(_catalog, snapshot, out GameSession validationSession))
			{
				return false;
			}

			validationSession.Dispose();

			return true;
		}

		private bool IsCurrentVersion(SaveHeader header)
		{
			return header != null
				&& header.generatorVersion == _generatorVersion
				&& header.contentVersion == _contentVersion;
		}

		private string GetSlotDirectory(string slotId)
		{
			return Path.Combine(_rootPath, slotId);
		}

		private void DeleteTemporary(string path)
		{
			try
			{
				_fileSystem.Delete(path);
			}
			catch (IOException)
			{
			}
			catch (UnauthorizedAccessException)
			{
			}
		}
	}
}