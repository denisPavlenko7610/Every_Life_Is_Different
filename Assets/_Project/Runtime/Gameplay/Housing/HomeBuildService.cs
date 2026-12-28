using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Economy;

namespace LifeSim.Gameplay.Housing
{
	public readonly struct HomeQuote
	{
		public HomeQuote(HomeEditFailure failure, Money cost, HomePlan plan)
		{
			Failure = failure;
			Cost = cost;
			Plan = plan;
		}

		public HomeEditFailure Failure { get; }

		public Money Cost { get; }

		public HomePlan Plan { get; }

		public bool IsAccepted => Failure == HomeEditFailure.None;
	}

	public sealed class HomeBuildService
	{
		public const string Contractor = "external.construction";
		public const string Category = "home_build";

		private const string BuildCause = "home construction";

		private readonly Ledger _ledger;
		private readonly Func<long> _tick;
		private HomeGoods _goods = HomeGoods.Empty;
		private readonly SortedDictionary<string, HomeState> _homes = new SortedDictionary<string, HomeState>(StringComparer.Ordinal);

		public HomeBuildService(Ledger ledger, Func<long> tick)
		{
			_ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
			_tick = tick ?? throw new ArgumentNullException(nameof(tick));
		}

		public event Action<string> Changed;

		public HomeGoods Goods => _goods;

		public void UseGoods(HomeGoods goods)
		{
			_goods = goods ?? throw new ArgumentNullException(nameof(goods));
		}

		public void Register(string homeId, string accountId, HomePlan plan)
		{
			if (string.IsNullOrWhiteSpace(homeId))
			{
				throw new ArgumentException("Home id must not be empty.", nameof(homeId));
			}

			if (!_ledger.HasAccount(accountId))
			{
				throw new ArgumentException("The home owner has no account.", nameof(accountId));
			}

			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			if (_homes.ContainsKey(homeId))
			{
				throw new InvalidOperationException("Home '" + homeId + "' is already registered.");
			}

			_homes.Add(homeId, new HomeState(accountId, plan.Clone(), 0));
		}

		public bool Contains(string homeId)
		{
			return homeId != null && _homes.ContainsKey(homeId);
		}

		public HomePlan PlanOf(string homeId)
		{
			return Require(homeId).Plan.Clone();
		}

		public bool CanUndo(string homeId)
		{
			return Require(homeId).Undo.Count > 0;
		}

		public bool CanRedo(string homeId)
		{
			return Require(homeId).Redo.Count > 0;
		}

		public HomeQuote Check(string homeId, HomeEdit edit, HomeSurroundings surroundings)
		{
			HomeState home = Require(homeId);

			if (edit.Kind == HomeEditKind.PlaceItem && !_goods.TryGet(edit.Item, out HomeGood _))
			{
				throw new ArgumentException("The good '" + edit.Item + "' is not in the catalogue.", nameof(edit));
			}

			HomeEditFailure failure = HomeEditor.TryEdit(home.Plan, edit, home.Operations + 1, out HomePlan plan);

			return failure == HomeEditFailure.None
				? Quote(home, plan, HomePrices.CostOf(home.Plan, plan, _goods), surroundings)
				: new HomeQuote(failure, Money.Zero, null);
		}

		public HomeQuote Apply(string homeId, HomeEdit edit, HomeSurroundings surroundings)
		{
			HomeQuote quote = Check(homeId, edit, surroundings);

			if (!quote.IsAccepted)
			{
				return quote;
			}

			HomeState home = Require(homeId);
			HomePlan before = home.Plan;
			quote = Commit(homeId, home, quote);

			if (quote.IsAccepted)
			{
				home.Undo.Push(new HomeRevision(before, quote.Cost));
				home.Redo.Clear();
				Changed?.Invoke(homeId);
			}

			return quote;
		}

		public bool SetLight(string homeId, string itemId, HomeLightMode light)
		{
			HomeState home = Require(homeId);

			if (!home.Plan.TryGetItem(itemId, out HomeFurnishing item) || item.Light == light)
			{
				return false;
			}

			HomePlan plan = home.Plan.Clone();
			plan.SetItem(item.WithLight(light));
			home.Plan = plan;
			Changed?.Invoke(homeId);

			return true;
		}

		public HomeQuote Undo(string homeId, HomeSurroundings surroundings)
		{
			HomeState home = Require(homeId);

			return Travel(homeId, home, home.Undo, home.Redo, surroundings);
		}

		public HomeQuote Redo(string homeId, HomeSurroundings surroundings)
		{
			HomeState home = Require(homeId);

			return Travel(homeId, home, home.Redo, home.Undo, surroundings);
		}

		public HomeBuildSnapshot CaptureSnapshot()
		{
			List<HomeSnapshot> homes = new List<HomeSnapshot>();

			foreach (KeyValuePair<string, HomeState> pair in _homes)
			{
				homes.Add(new HomeSnapshot
				{
					Id = pair.Key,
					AccountId = pair.Value.AccountId,
					Operations = pair.Value.Operations,
					Plan = pair.Value.Plan.CaptureSnapshot()
				});
			}

			return new HomeBuildSnapshot { Homes = homes.ToArray() };
		}

		public bool TryRestoreSnapshot(HomeBuildSnapshot snapshot)
		{
			if (snapshot == null || snapshot.Homes == null || _homes.Count > 0)
			{
				return false;
			}

			Dictionary<string, HomeState> restored = new Dictionary<string, HomeState>(StringComparer.Ordinal);

			foreach (HomeSnapshot home in snapshot.Homes)
			{
				if (home == null || string.IsNullOrWhiteSpace(home.Id) || restored.ContainsKey(home.Id) || home.Operations < 0
					|| !_ledger.HasAccount(home.AccountId) || !HomePlan.TryRestore(home.Plan, out HomePlan plan))
				{
					return false;
				}

				restored.Add(home.Id, new HomeState(home.AccountId, plan, home.Operations));
			}

			foreach (KeyValuePair<string, HomeState> pair in restored)
			{
				_homes.Add(pair.Key, pair.Value);
			}

			return true;
		}

		private HomeQuote Travel(string homeId, HomeState home, Stack<HomeRevision> from, Stack<HomeRevision> to, HomeSurroundings surroundings)
		{
			if (from.Count == 0)
			{
				return new HomeQuote(HomeEditFailure.NothingToChange, Money.Zero, null);
			}

			HomeRevision revision = from.Peek();
			HomePlan before = home.Plan;
			HomeQuote quote = Quote(home, WithLightsOf(before, revision.Plan), -revision.Cost, surroundings);

			if (quote.IsAccepted)
			{
				quote = Commit(homeId, home, quote);
			}

			if (quote.IsAccepted)
			{
				from.Pop();
				to.Push(new HomeRevision(before, quote.Cost));
				Changed?.Invoke(homeId);
			}

			return quote;
		}

		private static HomePlan WithLightsOf(HomePlan current, HomePlan target)
		{
			HomePlan plan = target.Clone();

			foreach (HomeFurnishing item in current.SortedItems())
			{
				if (plan.TryGetItem(item.Id, out HomeFurnishing restored))
				{
					plan.SetItem(restored.WithLight(item.Light));
				}
			}

			return plan;
		}

		private HomeQuote Quote(HomeState home, HomePlan plan, Money cost, HomeSurroundings surroundings)
		{
			HomeEditFailure failure = HomeSiteRules.Check(home.Plan, plan, surroundings, _goods);

			if (failure == HomeEditFailure.None && _ledger.BalanceOf(home.AccountId) < cost)
			{
				failure = HomeEditFailure.NotEnoughMoney;
			}

			return new HomeQuote(failure, cost, plan);
		}

		private HomeQuote Commit(string homeId, HomeState home, HomeQuote quote)
		{
			if (!quote.Cost.IsZero)
			{
				Party owner = Party.ForAccount(home.AccountId);
				Party contractor = Party.ForExternal(Contractor);
				bool pays = quote.Cost.IsPositive;
				Transaction transaction = new Transaction(
					"build:" + homeId + ":" + (home.Operations + 1),
					pays ? owner : contractor,
					pays ? contractor : owner,
					pays ? quote.Cost : -quote.Cost,
					Category,
					_tick(),
					BuildCause);

				if (!_ledger.Post(transaction).IsApplied)
				{
					return new HomeQuote(HomeEditFailure.NotEnoughMoney, quote.Cost, quote.Plan);
				}
			}

			home.Operations++;
			home.Plan = quote.Plan;

			return quote;
		}

		private HomeState Require(string homeId)
		{
			if (homeId == null || !_homes.TryGetValue(homeId, out HomeState home))
			{
				throw new KeyNotFoundException("Home '" + homeId + "' is not registered.");
			}

			return home;
		}

		private readonly struct HomeRevision
		{
			public HomeRevision(HomePlan plan, Money cost)
			{
				Plan = plan;
				Cost = cost;
			}

			public HomePlan Plan { get; }

			public Money Cost { get; }
		}

		private sealed class HomeState
		{
			public HomeState(string accountId, HomePlan plan, long operations)
			{
				AccountId = accountId;
				Plan = plan;
				Operations = operations;
			}

			public string AccountId { get; }

			public HomePlan Plan { get; set; }

			public long Operations { get; set; }

			public Stack<HomeRevision> Undo { get; } = new Stack<HomeRevision>();

			public Stack<HomeRevision> Redo { get; } = new Stack<HomeRevision>();
		}
	}

	[Serializable]
	public sealed class HomeBuildSnapshot
	{
		public HomeSnapshot[] Homes;
	}

	[Serializable]
	public sealed class HomeSnapshot
	{
		public string Id;
		public string AccountId;
		public long Operations;
		public HomePlanSnapshot Plan;
	}
}
