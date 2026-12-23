using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Kitchen
{
	public sealed class Pantry
	{
		private readonly Dictionary<string, FoodStock> _storages = new Dictionary<string, FoodStock>(StringComparer.Ordinal);

		public PantrySnapshot CaptureSnapshot()
		{
			List<string> storageIds = new List<string>(_storages.Keys);
			storageIds.Sort(StringComparer.Ordinal);
			List<PantryStorageSnapshot> storages = new List<PantryStorageSnapshot>();

			foreach (string storageId in storageIds)
			{
				FoodStock stock = _storages[storageId];
				storages.Add(new PantryStorageSnapshot
				{
					StorageId = storageId,
					Stock = stock.CaptureSnapshot()
				});
			}

			return new PantrySnapshot { Storages = storages.ToArray() };
		}

		public IReadOnlyList<string> StorageIds
		{
			get
			{
				List<string> storageIds = new List<string>(_storages.Keys);
				storageIds.Sort(StringComparer.Ordinal);

				return storageIds.AsReadOnly();
			}
		}

		public bool TryRestoreSnapshot(PantrySnapshot snapshot)
		{
			if (snapshot == null || snapshot.Storages == null || _storages.Count > 0)
			{
				return false;
			}

			Pantry restored = new Pantry();

			try
			{
				foreach (PantryStorageSnapshot storage in snapshot.Storages)
				{
					if (storage == null || storage.Stock == null)
					{
						return false;
					}

					FoodStock stock = restored.Register(storage.StorageId, storage.Stock.Capacity);

					if (!stock.TryRestoreSnapshot(storage.Stock))
					{
						return false;
					}
				}
			}
			catch (ArgumentException)
			{
				return false;
			}
			catch (InvalidOperationException)
			{
				return false;
			}

			foreach (KeyValuePair<string, FoodStock> storage in restored._storages)
			{
				_storages.Add(storage.Key, storage.Value);
			}

			return true;
		}

		public FoodStock Register(string storageId, int capacity = FoodStock.Unlimited)
		{
			RequireId(storageId);

			if (_storages.ContainsKey(storageId))
			{
				throw new InvalidOperationException("Storage '" + storageId + "' is already registered.");
			}

			FoodStock stock = new FoodStock(capacity);
			_storages.Add(storageId, stock);

			return stock;
		}

		public bool Contains(string storageId)
		{
			return storageId != null && _storages.ContainsKey(storageId);
		}

		public bool TryGet(string storageId, out FoodStock stock)
		{
			stock = null;

			return storageId != null && _storages.TryGetValue(storageId, out stock);
		}

		public FoodStock StockOf(string storageId)
		{
			RequireId(storageId);

			if (!_storages.TryGetValue(storageId, out FoodStock stock))
			{
				throw new KeyNotFoundException("Storage '" + storageId + "' is not registered.");
			}

			return stock;
		}

		public bool TryMoveAll(string fromStorageId, string toStorageId)
		{
			FoodStock source = StockOf(fromStorageId);
			FoodStock target = StockOf(toStorageId);
			IReadOnlyList<KeyValuePair<string, int>> food = source.Items;
			KeyValuePair<string, int>[] nothing = new KeyValuePair<string, int>[0];

			if (ReferenceEquals(source, target) || food.Count == 0 || !target.TryApply(nothing, food))
			{
				return false;
			}

			source.TryApply(food, nothing);

			return true;
		}

		private static void RequireId(string storageId)
		{
			if (string.IsNullOrWhiteSpace(storageId))
			{
				throw new ArgumentException("Storage id must not be empty.", nameof(storageId));
			}
		}
	}

	[Serializable]
	public sealed class PantrySnapshot
	{
		public PantryStorageSnapshot[] Storages;
	}

	[Serializable]
	public sealed class PantryStorageSnapshot
	{
		public string StorageId;
		public FoodStockSnapshot Stock;
	}
}
