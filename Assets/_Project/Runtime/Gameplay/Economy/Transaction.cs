using System;

namespace LifeSim.Gameplay.Economy
{
	public sealed class Transaction
	{
		public Transaction(string id, Party debit, Party credit, Money amount, string category, long time, string cause)
		{
			RequireText(id, nameof(id));
			RequireText(category, nameof(category));
			RequireText(cause, nameof(cause));

			if (debit.Id == null || credit.Id == null)
			{
				throw new ArgumentException("Both parties are required.");
			}

			if (debit.Equals(credit))
			{
				throw new ArgumentException("Debit and credit must be different parties.");
			}

			if (debit.IsExternal && credit.IsExternal)
			{
				throw new ArgumentException("A transaction needs at least one account.");
			}

			if (!amount.IsPositive)
			{
				throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be positive.");
			}

			if (time < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(time), "Time must not be negative.");
			}

			Id = id;
			Debit = debit;
			Credit = credit;
			Amount = amount;
			Category = category;
			Time = time;
			Cause = cause;
		}

		public string Id { get; }

		public Party Debit { get; }

		public Party Credit { get; }

		public Money Amount { get; }

		public string Category { get; }

		public long Time { get; }

		public string Cause { get; }

		public bool HasSameContent(Transaction other)
		{
			return other != null
				&& Debit.Equals(other.Debit)
				&& Credit.Equals(other.Credit)
				&& Amount == other.Amount
				&& string.Equals(Category, other.Category, StringComparison.Ordinal)
				&& Time == other.Time
				&& string.Equals(Cause, other.Cause, StringComparison.Ordinal);
		}

		private static void RequireText(string value, string name)
		{
			if (string.IsNullOrWhiteSpace(value))
			{
				throw new ArgumentException("Value must not be empty.", name);
			}
		}
	}
}
