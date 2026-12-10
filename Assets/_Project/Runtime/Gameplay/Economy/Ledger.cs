using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Economy
{
	public sealed class Ledger
	{
		public const string OpeningCategory = "opening";
		public const string OpeningSource = "external.opening";
		public const string OpeningCause = "opening balance";
		public const string OpeningPrefix = "open:";

		private readonly Dictionary<string, AccountState> _accounts = new Dictionary<string, AccountState>(StringComparer.Ordinal);
		private readonly Dictionary<string, Transaction> _byId = new Dictionary<string, Transaction>(StringComparer.Ordinal);
		private readonly List<Transaction> _entries = new List<Transaction>();

		public IReadOnlyList<Transaction> Entries => _entries.AsReadOnly();

		public IReadOnlyList<string> AccountIds
		{
			get
			{
				List<string> ids = new List<string>(_accounts.Keys);
				ids.Sort(StringComparer.Ordinal);

				return ids.AsReadOnly();
			}
		}

		public OpenAccountStatus OpenAccount(string accountId, string ownerId, Money opening, long time)
		{
			if (string.IsNullOrWhiteSpace(accountId))
			{
				throw new ArgumentException("Account id must not be empty.", nameof(accountId));
			}

			if (string.IsNullOrWhiteSpace(ownerId))
			{
				throw new ArgumentException("Owner id must not be empty.", nameof(ownerId));
			}

			if (opening.IsNegative)
			{
				throw new ArgumentOutOfRangeException(nameof(opening), "Opening balance must not be negative.");
			}

			Transaction transaction = opening.IsPositive
				? new Transaction(OpeningPrefix + accountId, Party.ForExternal(OpeningSource), Party.ForAccount(accountId), opening, OpeningCategory, time, OpeningCause)
				: null;

			if (time < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(time), "Time must not be negative.");
			}

			if (_accounts.ContainsKey(accountId))
			{
				return OpenAccountStatus.AlreadyExists;
			}

			if (transaction != null && _byId.ContainsKey(transaction.Id))
			{
				return OpenAccountStatus.IdConflict;
			}

			_accounts.Add(accountId, new AccountState(ownerId));

			if (transaction == null)
			{
				return OpenAccountStatus.Opened;
			}

			PostResult result = Post(transaction);

			if (result.IsApplied)
			{
				return OpenAccountStatus.Opened;
			}

			_accounts.Remove(accountId);

			return result.Status == PostStatus.LimitExceeded ? OpenAccountStatus.LimitExceeded : OpenAccountStatus.IdConflict;
		}

		public Transaction FindTransaction(string transactionId)
		{
			return transactionId != null && _byId.TryGetValue(transactionId, out Transaction transaction) ? transaction : null;
		}

		public bool HasAccount(string accountId)
		{
			return accountId != null && _accounts.ContainsKey(accountId);
		}

		public string OwnerOf(string accountId)
		{
			return Require(accountId).OwnerId;
		}

		public Money BalanceOf(string accountId)
		{
			return Require(accountId).Balance;
		}

		public Money RecomputeBalance(string accountId)
		{
			Require(accountId);
			Money balance = Money.Zero;

			foreach (Transaction entry in _entries)
			{
				if (!entry.Credit.IsExternal && entry.Credit.Id == accountId)
				{
					balance += entry.Amount;
				}

				if (!entry.Debit.IsExternal && entry.Debit.Id == accountId)
				{
					balance -= entry.Amount;
				}
			}

			return balance;
		}

		public bool IsConsistent()
		{
			foreach (KeyValuePair<string, AccountState> pair in _accounts)
			{
				if (pair.Value.Balance != RecomputeBalance(pair.Key) || pair.Value.Balance.IsNegative)
				{
					return false;
				}
			}

			return true;
		}

		public LedgerSnapshot CaptureSnapshot()
		{
			List<LedgerAccountSnapshot> accounts = new List<LedgerAccountSnapshot>();

			foreach (string accountId in AccountIds)
			{
				accounts.Add(new LedgerAccountSnapshot
				{
					Id = accountId,
					OwnerId = OwnerOf(accountId),
					BalanceMinorUnits = BalanceOf(accountId).MinorUnits
				});
			}

			List<LedgerTransactionSnapshot> transactions = new List<LedgerTransactionSnapshot>();

			foreach (Transaction entry in _entries)
			{
				transactions.Add(new LedgerTransactionSnapshot
				{
					Id = entry.Id,
					DebitKind = entry.Debit.Kind,
					DebitId = entry.Debit.Id,
					CreditKind = entry.Credit.Kind,
					CreditId = entry.Credit.Id,
					AmountMinorUnits = entry.Amount.MinorUnits,
					Category = entry.Category,
					Time = entry.Time,
					Cause = entry.Cause
				});
			}

			return new LedgerSnapshot
			{
				Accounts = accounts.ToArray(),
				Transactions = transactions.ToArray()
			};
		}

		public bool TryRestoreSnapshot(LedgerSnapshot snapshot)
		{
			if (snapshot == null || snapshot.Accounts == null || snapshot.Transactions == null)
			{
				return false;
			}

			Ledger restored = new Ledger();

			try
			{
				foreach (LedgerAccountSnapshot account in snapshot.Accounts)
				{
					if (account == null || restored.OpenAccount(account.Id, account.OwnerId, Money.Zero, 0) != OpenAccountStatus.Opened)
					{
						return false;
					}
				}

				foreach (LedgerTransactionSnapshot transaction in snapshot.Transactions)
				{
					if (transaction == null)
					{
						return false;
					}

					Party debit = PartyOf(transaction.DebitKind, transaction.DebitId);
					Party credit = PartyOf(transaction.CreditKind, transaction.CreditId);
					Transaction entry = new Transaction(
						transaction.Id,
						debit,
						credit,
						Money.FromMinorUnits(transaction.AmountMinorUnits),
						transaction.Category,
						transaction.Time,
						transaction.Cause);

					if (restored.Post(entry).Status != PostStatus.Posted)
					{
						return false;
					}
				}

				if (!restored.IsConsistent())
				{
					return false;
				}

				foreach (LedgerAccountSnapshot account in snapshot.Accounts)
				{
					if (restored.BalanceOf(account.Id).MinorUnits != account.BalanceMinorUnits)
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
			catch (OverflowException)
			{
				return false;
			}

			_accounts.Clear();
			_byId.Clear();
			_entries.Clear();

			foreach (KeyValuePair<string, AccountState> account in restored._accounts)
			{
				_accounts.Add(account.Key, new AccountState(account.Value.OwnerId) { Balance = account.Value.Balance });
			}

			foreach (Transaction transaction in restored._entries)
			{
				_entries.Add(transaction);
				_byId.Add(transaction.Id, transaction);
			}

			return true;
		}

		public PostResult Post(Transaction transaction)
		{
			if (transaction == null)
			{
				throw new ArgumentNullException(nameof(transaction));
			}

			if (_byId.TryGetValue(transaction.Id, out Transaction existing))
			{
				return new PostResult(existing.HasSameContent(transaction) ? PostStatus.AlreadyPosted : PostStatus.IdConflict);
			}

			AccountState payer = null;
			AccountState payee = null;

			if (!TryResolve(transaction.Debit, out payer) || !TryResolve(transaction.Credit, out payee))
			{
				return new PostResult(PostStatus.UnknownAccount);
			}

			if (payer != null && payer.Balance < transaction.Amount)
			{
				return new PostResult(PostStatus.InsufficientFunds);
			}

			Money payeeBalance;

			try
			{
				payeeBalance = payee == null ? Money.Zero : payee.Balance + transaction.Amount;
			}
			catch (OverflowException)
			{
				return new PostResult(PostStatus.LimitExceeded);
			}

			if (payer != null)
			{
				payer.Balance -= transaction.Amount;
			}

			if (payee != null)
			{
				payee.Balance = payeeBalance;
			}

			_byId.Add(transaction.Id, transaction);
			_entries.Add(transaction);

			return new PostResult(PostStatus.Posted);
		}

		private bool TryResolve(Party party, out AccountState state)
		{
			state = null;

			if (party.IsExternal)
			{
				return true;
			}

			return _accounts.TryGetValue(party.Id, out state);
		}

		private AccountState Require(string accountId)
		{
			if (accountId == null || !_accounts.TryGetValue(accountId, out AccountState state))
			{
				throw new KeyNotFoundException("Account '" + accountId + "' does not exist.");
			}

			return state;
		}

		private static Party PartyOf(PartyKind kind, string id)
		{
			if (kind == PartyKind.Account)
			{
				return Party.ForAccount(id);
			}

			if (kind == PartyKind.External)
			{
				return Party.ForExternal(id);
			}

			throw new ArgumentOutOfRangeException(nameof(kind), "Unknown party kind.");
		}

		private sealed class AccountState
		{
			public AccountState(string ownerId)
			{
				OwnerId = ownerId;
			}

			public string OwnerId { get; }

			public Money Balance { get; set; }
		}
	}

	[Serializable]
	public sealed class LedgerSnapshot
	{
		public LedgerAccountSnapshot[] Accounts;
		public LedgerTransactionSnapshot[] Transactions;
	}

	[Serializable]
	public sealed class LedgerAccountSnapshot
	{
		public string Id;
		public string OwnerId;
		public long BalanceMinorUnits;
	}

	[Serializable]
	public sealed class LedgerTransactionSnapshot
	{
		public string Id;
		public PartyKind DebitKind;
		public string DebitId;
		public PartyKind CreditKind;
		public string CreditId;
		public long AmountMinorUnits;
		public string Category;
		public long Time;
		public string Cause;
	}
}
