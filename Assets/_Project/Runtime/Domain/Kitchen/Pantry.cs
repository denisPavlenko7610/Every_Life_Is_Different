using System;
using System.Collections.Generic;

namespace LifeSim.Domain.Kitchen
{
	public sealed class Pantry
	{
		private readonly Dictionary<string, FoodStock> _storages = new Dictionary<string, FoodStock>(StringComparer.Ordinal);

		public FoodStock StockOf(string storageId)
		{
			if (string.IsNullOrWhiteSpace(storageId))
			{
				throw new ArgumentException("Storage id must not be empty.", nameof(storageId));
			}

			if (!_storages.TryGetValue(storageId, out FoodStock stock))
			{
				stock = new FoodStock();
				_storages.Add(storageId, stock);
			}

			return stock;
		}
	}
}
