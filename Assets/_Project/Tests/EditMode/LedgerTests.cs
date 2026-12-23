using System;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class LedgerTests
	{
		private const string Player = "account.player";
		private const string Npc = "account.npc";
		private const string Employer = "external.employer.cafe";
		private const string Shop = "external.shop";
		private const long StartTick = 0;
		private const long LaterTick = 480;

		[Test]
		public void Money_UsesMinorUnitsAndRoundsOnceAtTheBoundary()
		{
			Assert.That(Money.FromUnits(500m).MinorUnits, Is.EqualTo(50000));
			Assert.That(Money.FromUnits(0.005m).MinorUnits, Is.EqualTo(1));
			Assert.That(Money.FromUnits(-0.005m).MinorUnits, Is.EqualTo(-1));
			Assert.That(Money.FromMinorUnits(1999).Scale(1.35m).MinorUnits, Is.EqualTo(2699));
			Assert.That((Money.FromMinorUnits(7) + Money.FromMinorUnits(5) - Money.FromMinorUnits(2)).MinorUnits, Is.EqualTo(10));
			Assert.That(Money.FromMinorUnits(5) < Money.FromMinorUnits(6), Is.True);
			Assert.That(Money.Zero.IsZero && !Money.Zero.IsNegative && !Money.Zero.IsPositive, Is.True);
			Assert.That(-Money.FromMinorUnits(5), Is.EqualTo(Money.FromMinorUnits(-5)));
		}

		[Test]
		public void Money_IsBounded()
		{
			Money max = Money.FromMinorUnits(Money.MaxMinorUnits);

			Assert.Throws<OverflowException>(() => Money.FromMinorUnits(Money.MaxMinorUnits + 1));
			Assert.Throws<OverflowException>(() => { Money sum = max + Money.FromMinorUnits(1); });
			Assert.Throws<OverflowException>(() => Money.FromUnits(decimal.MaxValue / 1000m));
			Assert.Throws<OverflowException>(() => max.Scale(2m));
		}

		[Test]
		public void OpeningBalance_IsPostedFromAnExternalSourceAndMatchesTheJournal()
		{
			Ledger ledger = CreateLedger();

			Assert.That(ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(500m)));
			Assert.That(ledger.Entries.Single(entry => entry.Debit.IsExternal && entry.Credit.Id == Player).Category, Is.EqualTo(Ledger.OpeningCategory));
			Assert.That(ledger.RecomputeBalance(Player), Is.EqualTo(ledger.BalanceOf(Player)));
			Assert.That(ledger.OwnerOf(Player), Is.EqualTo("actor.a"));
			Assert.That(ledger.AccountIds, Is.EqualTo(new[] { Npc, Player }));
			Assert.That(ledger.OpenAccount(Player, "actor.a", Money.Zero, StartTick), Is.EqualTo(OpenAccountStatus.AlreadyExists));
			Assert.Throws<ArgumentOutOfRangeException>(() => ledger.OpenAccount("x", "y", Money.FromMinorUnits(-1), StartTick));
		}

		[Test]
		public void OpenAccount_FailureNeverLeavesAPartiallyOpenedAccount()
		{
			Ledger ledger = new Ledger();

			Assert.Throws<ArgumentOutOfRangeException>(() => ledger.OpenAccount(Player, "actor.a", Money.FromUnits(10m), -1));
			Assert.Throws<ArgumentOutOfRangeException>(() => ledger.OpenAccount(Npc, "actor.b", Money.Zero, -1));
			Assert.That(ledger.HasAccount(Player), Is.False);
			Assert.That(ledger.HasAccount(Npc), Is.False);
			Assert.That(ledger.AccountIds, Is.Empty);
			Assert.That(ledger.Entries, Is.Empty);


			Assert.That(ledger.OpenAccount(Npc, "actor.b", Money.Zero, StartTick), Is.EqualTo(OpenAccountStatus.Opened));
			Assert.That(ledger.Post(new Transaction(Ledger.OpeningPrefix + Player, Party.ForExternal(Shop), Party.ForAccount(Npc), Money.FromUnits(1m), "test", StartTick, "squat")).IsApplied, Is.True);
			Assert.That(ledger.OpenAccount(Player, "actor.a", Money.FromUnits(10m), StartTick), Is.EqualTo(OpenAccountStatus.IdConflict));
			Assert.That(ledger.HasAccount(Player), Is.False);
			Assert.That(ledger.Entries.Count, Is.EqualTo(1));
			Assert.That(ledger.IsConsistent(), Is.True);
		}

		[Test]
		public void OpenAccount_RepeatedOrConflictingOpeningIsRejectedWithoutChangingTheJournal()
		{
			Ledger ledger = new Ledger();

			Assert.That(ledger.OpenAccount(Player, "actor.a", Money.FromUnits(10m), StartTick), Is.EqualTo(OpenAccountStatus.Opened));
			Assert.That(ledger.OpenAccount(Player, "actor.a", Money.FromUnits(10m), StartTick), Is.EqualTo(OpenAccountStatus.AlreadyExists));
			Assert.That(ledger.Entries.Count, Is.EqualTo(1));
			Assert.That(ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(10m)));
			Assert.That(ledger.FindTransaction(Ledger.OpeningPrefix + Player), Is.Not.Null);
			Assert.That(ledger.FindTransaction("missing"), Is.Null);
			Assert.That(ledger.IsConsistent(), Is.True);
		}

		[Test]
		public void Starting_BalanceComesFromTheParameterSet()
		{
			EconomyRules rules = EconomyRules.FromCatalog(CreateCatalog(500m, 100m));

			Assert.That(rules.StartingBalance.MinorUnits, Is.EqualTo(50000));
			Assert.Throws<ArgumentException>(() => EconomyRules.FromCatalog(CreateCatalog(500m, 1000m)));
			Assert.Throws<ArgumentException>(() => EconomyRules.FromCatalog(CreateCatalog(null, 100m)));
			Assert.Throws<ArgumentNullException>(() => EconomyRules.FromCatalog(null));
		}

		[Test]
		public void EconomyRules_RejectsNegativeStartingBalance()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new EconomyRules(Money.FromUnits(-1m)));
		}

		[Test]
		public void Payment_MovesMoneyBetweenAccountsAtomically()
		{
			Ledger ledger = CreateLedger();
			Transaction pay = Tx("t1", Party.ForAccount(Player), Party.ForAccount(Npc), 120m);

			Assert.That(ledger.Post(pay).IsApplied, Is.True);

			Assert.That(ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(380m)));
			Assert.That(ledger.BalanceOf(Npc), Is.EqualTo(Money.FromUnits(120m)));
			Assert.That(ledger.IsConsistent(), Is.True);
		}

		[Test]
		public void ExternalSourcesAndSinksAreExplicit()
		{
			Ledger ledger = CreateLedger();

			ledger.Post(Tx("wage", Party.ForExternal(Employer), Party.ForAccount(Player), 128m));
			ledger.Post(Tx("rent", Party.ForAccount(Player), Party.ForExternal(Shop), 300m));

			Assert.That(ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(328m)));
			Assert.That(ledger.RecomputeBalance(Player), Is.EqualTo(ledger.BalanceOf(Player)));
			Assert.That(ledger.IsConsistent(), Is.True);
		}

		[Test]
		public void InsufficientFunds_RejectsWithoutAnyPartialChange()
		{
			Ledger ledger = CreateLedger();
			int entriesBefore = ledger.Entries.Count;
			bool itemGiven = false;

			PostResult result = ledger.Post(Tx("buy.computer", Party.ForAccount(Player), Party.ForExternal(Shop), 501m));

			if (result.IsApplied)
			{
				itemGiven = true;
			}

			Assert.That(result.Status, Is.EqualTo(PostStatus.InsufficientFunds));
			Assert.That(itemGiven, Is.False);
			Assert.That(ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(500m)));
			Assert.That(ledger.Entries.Count, Is.EqualTo(entriesBefore));

			Assert.That(ledger.Post(Tx("buy.computer.exact", Party.ForAccount(Player), Party.ForExternal(Shop), 500m)).IsApplied, Is.True);
			Assert.That(ledger.BalanceOf(Player), Is.EqualTo(Money.Zero));
		}

		[Test]
		public void SameTransactionTwice_IsAppliedOnlyOnce()
		{
			Ledger ledger = CreateLedger();
			Transaction pay = Tx("t2", Party.ForAccount(Player), Party.ForExternal(Shop), 40m);

			PostResult first = ledger.Post(pay);
			PostResult second = ledger.Post(Tx("t2", Party.ForAccount(Player), Party.ForExternal(Shop), 40m));

			Assert.That(first.IsApplied, Is.True);
			Assert.That(second.Status, Is.EqualTo(PostStatus.AlreadyPosted));
			Assert.That(second.IsApplied, Is.False);
			Assert.That(ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(460m)));
		}

		[Test]
		public void SameIdWithDifferentContent_IsAConflictAndChangesNothing()
		{
			Ledger ledger = CreateLedger();
			ledger.Post(Tx("t3", Party.ForAccount(Player), Party.ForExternal(Shop), 40m));

			PostResult result = ledger.Post(Tx("t3", Party.ForAccount(Player), Party.ForExternal(Shop), 41m));

			Assert.That(result.Status, Is.EqualTo(PostStatus.IdConflict));
			Assert.That(ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(460m)));
		}

		[Test]
		public void UnknownAccount_IsRejectedBeforeAnythingMoves()
		{
			Ledger ledger = CreateLedger();

			PostResult toUnknown = ledger.Post(Tx("t4", Party.ForAccount(Player), Party.ForAccount("account.ghost"), 10m));
			PostResult fromUnknown = ledger.Post(Tx("t5", Party.ForAccount("account.ghost"), Party.ForAccount(Player), 10m));

			Assert.That(toUnknown.Status, Is.EqualTo(PostStatus.UnknownAccount));
			Assert.That(fromUnknown.Status, Is.EqualTo(PostStatus.UnknownAccount));
			Assert.That(ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(500m)));
			Assert.Throws<KeyNotFoundException>(() => ledger.BalanceOf("account.ghost"));
		}

		[Test]
		public void BalanceLimit_RejectsACreditThatWouldOverflow()
		{
			Ledger ledger = new Ledger();
			ledger.OpenAccount(Player, "actor.a", Money.FromMinorUnits(Money.MaxMinorUnits), StartTick);

			PostResult result = ledger.Post(Tx("t6", Party.ForExternal(Employer), Party.ForAccount(Player), 1m));

			Assert.That(result.Status, Is.EqualTo(PostStatus.LimitExceeded));
			Assert.That(ledger.BalanceOf(Player).MinorUnits, Is.EqualTo(Money.MaxMinorUnits));
		}

		[Test]
		public void Transaction_RejectsInvalidShapes()
		{
			Party player = Party.ForAccount(Player);
			Party shop = Party.ForExternal(Shop);
			Money ten = Money.FromUnits(10m);

			Assert.Throws<ArgumentException>(() => new Transaction("", player, shop, ten, "food", LaterTick, "bread"));
			Assert.Throws<ArgumentException>(() => new Transaction("t", player, player, ten, "food", LaterTick, "bread"));
			Assert.Throws<ArgumentException>(() => new Transaction("t", shop, Party.ForExternal(Employer), ten, "food", LaterTick, "bread"));
			Assert.Throws<ArgumentException>(() => new Transaction("t", default, shop, ten, "food", LaterTick, "bread"));
			Assert.Throws<ArgumentOutOfRangeException>(() => new Transaction("t", player, shop, Money.Zero, "food", LaterTick, "bread"));
			Assert.Throws<ArgumentOutOfRangeException>(() => new Transaction("t", player, shop, -ten, "food", LaterTick, "bread"));
			Assert.Throws<ArgumentOutOfRangeException>(() => new Transaction("t", player, shop, ten, "food", -1, "bread"));
			Assert.Throws<ArgumentException>(() => new Transaction("t", player, shop, ten, " ", LaterTick, "bread"));
			Assert.Throws<ArgumentException>(() => new Transaction("t", player, shop, ten, "food", LaterTick, ""));
			Assert.Throws<ArgumentException>(() => Party.ForAccount(null));
			Assert.Throws<ArgumentNullException>(() => new Ledger().Post(null));
		}

		[Test]
		public void LongRun_BalancesAlwaysMatchTheLedgerAndNeverGoNegative()
		{
			Ledger ledger = CreateLedger();
			int applied = 0;

			for (int index = 0; index < 500; index++)
			{
				bool playerPays = index % 3 != 0;
				Party debit = playerPays ? Party.ForAccount(Player) : Party.ForAccount(Npc);
				Party credit = playerPays ? Party.ForAccount(Npc) : Party.ForAccount(Player);
				Transaction transaction = new Transaction("loop." + index, debit, credit, Money.FromMinorUnits(100 + index * 7 % 1300), "test", index, "cycle");

				if (ledger.Post(transaction).IsApplied)
				{
					applied++;
				}
			}

			Assert.That(applied, Is.GreaterThan(0));
			Assert.That(ledger.IsConsistent(), Is.True);
			Assert.That(ledger.BalanceOf(Player) + ledger.BalanceOf(Npc), Is.EqualTo(Money.FromUnits(500m)));
		}

		private static Ledger CreateLedger()
		{
			Ledger ledger = new Ledger();
			ledger.OpenAccount(Player, "actor.a", EconomyRules.FromCatalog(CreateCatalog(500m, 100m)).StartingBalance, StartTick);
			ledger.OpenAccount(Npc, "actor.b", Money.Zero, StartTick);

			return ledger;
		}

		private static Transaction Tx(string id, Party debit, Party credit, decimal units)
		{
			return new Transaction(id, debit, credit, Money.FromUnits(units), "test", LaterTick, "unit test");
		}

		private static GameDataCatalog CreateCatalog(decimal? startCash, decimal minorUnits)
		{
			List<ParameterDefinition> parameters = new List<ParameterDefinition>
			{
				new ParameterDefinition("economy", "minor_units_per_unit", minorUnits, "minor_units/unit", "PROPOSED_NOT_MEASURED", "int", null, null, "both", "legacy_contract")
			};

			if (startCash.HasValue)
			{
				parameters.Add(new ParameterDefinition("economy", "start_cash", startCash.Value, "units", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "legacy_contract"));
			}

			return new GameDataCatalog(new ItemDefinition[0], new FoodDefinition[0], new RecipeDefinition[0], new LifeSim.Gameplay.Content.ActionDefinition[0], parameters);
		}
	}
}
