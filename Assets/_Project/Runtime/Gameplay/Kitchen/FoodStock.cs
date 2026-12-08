using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Kitchen
{
	public sealed class FoodStock
	{
		public const int Unlimited = int.MaxValue;

		private static readonly IReadOnlyCollection<KeyValuePair<string, int>> NoChanges = new KeyValuePair<string, int>[0];

		private readonly Dictionary<string, int> _quantities = new Dictionary<string, int>(StringComparer.Ordinal);

		private long _totalUnits;

		public FoodStock(int capacity = Unlimited)
		{
			if (capacity <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be positive.");
			}

			Capacity = capacity;
		}

		public int Capacity { get; }

		public long TotalUnits => _totalUnits;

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

		public bool CanAdd(string foodId, int quantity)
		{
			RequireFood(foodId);
			RequirePositive(quantity);

			return CanApply(NoChanges, new[] { new KeyValuePair<string, int>(foodId, quantity) });
		}

		public void Add(string foodId, int quantity)
		{
			RequireFood(foodId);
			RequirePositive(quantity);

			if (!TryApply(NoChanges, new[] { new KeyValuePair<string, int>(foodId, quantity) }))
			{
				throw new InvalidOperationException("The stock cannot hold " + quantity + " of '" + foodId + "'.");
			}
		}

		public bool TryRemove(string foodId, int quantity)
		{
			RequireFood(foodId);
			RequirePositive(quantity);

			return TryApply(new[] { new KeyValuePair<string, int>(foodId, quantity) }, NoChanges);
		}

		public bool HasAll(IReadOnlyCollection<KeyValuePair<string, int>> quantities)
		{
			return CanApply(quantities, NoChanges);
		}

		public bool CanApply(IReadOnlyCollection<KeyValuePair<string, int>> removals, IReadOnlyCollection<KeyValuePair<string, int>> additions)
		{
			return Plan(removals, additions, out Dictionary<string, int> _, out long _);
		}

		public bool TryApply(IReadOnlyCollection<KeyValuePair<string, int>> removals, IReadOnlyCollection<KeyValuePair<string, int>> additions)
		{
			if (!Plan(removals, additions, out Dictionary<string, int> result, out long total))
			{
				return false;
			}

			foreach (KeyValuePair<string, int> entry in result)
			{
				if (entry.Value == 0)
				{
					_quantities.Remove(entry.Key);
				}
				else
				{
					_quantities[entry.Key] = entry.Value;
				}
			}

			_totalUnits = total;

			return true;
		}

		private bool Plan(IReadOnlyCollection<KeyValuePair<string, int>> removals, IReadOnlyCollection<KeyValuePair<string, int>> additions, out Dictionary<string, int> result, out long total)
		{
			if (removals == null)
			{
				throw new ArgumentNullException(nameof(removals));
			}

			if (additions == null)
			{
				throw new ArgumentNullException(nameof(additions));
			}

			result = new Dictionary<string, int>(StringComparer.Ordinal);
			total = _totalUnits;

			foreach (KeyValuePair<string, int> removal in removals)
			{
				RequireFood(removal.Key);
				RequirePositive(removal.Value);
				int current = result.TryGetValue(removal.Key, out int planned) ? planned : QuantityOf(removal.Key);

				if (current < removal.Value)
				{
					return false;
				}

				result[removal.Key] = current - removal.Value;
				total -= removal.Value;
			}

			foreach (KeyValuePair<string, int> addition in additions)
			{
				RequireFood(addition.Key);
				RequirePositive(addition.Value);
				long current = result.TryGetValue(addition.Key, out int planned) ? planned : QuantityOf(addition.Key);
				long updated = current + addition.Value;

				if (updated > int.MaxValue)
				{
					return false;
				}

				result[addition.Key] = (int)updated;
				total += addition.Value;
			}

			return total <= Capacity;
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
