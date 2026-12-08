using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Kitchen
{
	public sealed class Pantry
	{
		private readonly Dictionary<string, FoodStock> _storages = new Dictionary<string, FoodStock>(StringComparer.Ordinal);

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

		private static void RequireId(string storageId)
		{
			if (string.IsNullOrWhiteSpace(storageId))
			{
				throw new ArgumentException("Storage id must not be empty.", nameof(storageId));
			}
		}
	}
}
