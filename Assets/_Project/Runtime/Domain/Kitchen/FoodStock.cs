using System;
using System.Collections.Generic;

namespace LifeSim.Domain.Kitchen
{
	public sealed class FoodStock
	{
		private readonly Dictionary<string, int> _quantities = new Dictionary<string, int>(StringComparer.Ordinal);

		public IReadOnlyList<KeyValuePair<string, int>> Items
		{
			get
			{
				List<KeyValuePair<string, int>> items = new List<KeyValuePair<string, int>>(_quantities);
				items.Sort((left, right) => string.CompareOrdinal(left.Key, right.Key));

				return items.AsReadOnly();
			}
		}

		public int QuantityOf(string foodId)
		{
			return foodId != null && _quantities.TryGetValue(foodId, out int quantity) ? quantity : 0;
		}

		public void Add(string foodId, int quantity)
		{
			RequireFood(foodId);
			RequirePositive(quantity);

			_quantities[foodId] = checked(QuantityOf(foodId) + quantity);
		}

		public bool TryRemove(string foodId, int quantity)
		{
			RequireFood(foodId);
			RequirePositive(quantity);

			int current = QuantityOf(foodId);

			if (current < quantity)
			{
				return false;
			}

			if (current == quantity)
			{
				_quantities.Remove(foodId);
			}
			else
			{
				_quantities[foodId] = current - quantity;
			}

			return true;
		}

		private static void RequireFood(string foodId)
		{
			if (string.IsNullOrWhiteSpace(foodId))
			{
				throw new ArgumentException("Food id must not be empty.", nameof(foodId));
			}
		}

		private static void RequirePositive(int quantity)
		{
			if (quantity <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
			}
		}
	}
}
