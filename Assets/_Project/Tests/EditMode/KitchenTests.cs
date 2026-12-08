using System.Collections.Generic;
using LifeSim.Editor.Content;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Infrastructure.Content;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class KitchenTests
	{
		private const string Fridge = "fridge.1";
		private const string Player = "account.player";
		private const string Actor = "actor.a";
		private const string Shop = "external.shop";
		private const long Now = 100;

		private Ledger _ledger;
		private Pantry _pantry;
		private KitchenService _kitchen;

		[SetUp]
		public void CreateFixture()
		{
			_ledger = new Ledger();
			_ledger.OpenAccount(Player, Actor, Money.FromUnits(500m), 0);
			_pantry = new Pantry();
			_pantry.Register(Fridge);
			_kitchen = new KitchenService(CreateCatalog(), _ledger, _pantry);
		}

		[Test]
		public void StartingStock_ListsTheDocumentedItemsAndMustExistInTheCatalog()
		{
			_kitchen.AddStartingStock(Fridge, StartingStock.Standard);
			FoodStock stock = _pantry.StockOf(Fridge);

			Assert.That(stock.QuantityOf("bread"), Is.EqualTo(1));
			Assert.That(stock.QuantityOf("cheese"), Is.EqualTo(1));
			Assert.That(stock.QuantityOf("apple"), Is.EqualTo(2));
			Assert.That(stock.QuantityOf("water"), Is.EqualTo(2));
			_pantry.Register("other");
			Assert.Throws<System.ArgumentException>(() => _kitchen.AddStartingStock("other", new[] { new KeyValuePair<string, int>("ghost", 1) }));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => _kitchen.AddStartingStock("other", new[] { new KeyValuePair<string, int>("bread", 1), new KeyValuePair<string, int>("apple", 0) }));
			Assert.That(_pantry.StockOf("other").Items, Is.Empty);
		}

		[Test]
		public void Stock_NeverGoesNegativeAndRemovesAtomically()
		{
			FoodStock stock = _pantry.StockOf(Fridge);
			stock.Add("bread", 1);

			Assert.That(stock.TryRemove("bread", 2), Is.False);
			Assert.That(stock.QuantityOf("bread"), Is.EqualTo(1));
			Assert.That(stock.TryRemove("bread", 1), Is.True);
			Assert.That(stock.Items, Is.Empty);
			Assert.Throws<System.ArgumentOutOfRangeException>(() => stock.Add("bread", 0));
		}

		[Test]
		public void TakeFood_MovesOnePortionAndCannotTakeWhatIsMissing()
		{
			_kitchen.AddStartingStock(Fridge, StartingStock.Standard);

			Assert.That(_kitchen.TakeFood(Actor, Fridge, "cheese"), Is.EqualTo(TakeFoodStatus.Taken));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("cheese"), Is.EqualTo(0));
			Assert.That(_kitchen.CarriedFoodOf(Actor), Is.EqualTo("cheese"));
			Assert.That(_kitchen.TakeFood(Actor, Fridge, "bread"), Is.EqualTo(TakeFoodStatus.HandsFull));

			FoodDefinition eaten = _kitchen.ConsumeCarried(Actor);
			Assert.That(eaten.Id, Is.EqualTo("cheese"));
			Assert.That(_kitchen.ConsumeCarried(Actor), Is.Null);
			Assert.That(_kitchen.TakeFood(Actor, Fridge, "cheese"), Is.EqualTo(TakeFoodStatus.NotInStock));
			Assert.That(_kitchen.TakeFood(Actor, Fridge, "ghost"), Is.EqualTo(TakeFoodStatus.UnknownFood));
		}

		[Test]
		public void PutBackCarried_ReturnsAnUntouchedPortion()
		{
			_kitchen.AddStartingStock(Fridge, StartingStock.Standard);
			_kitchen.TakeFood(Actor, Fridge, "apple");

			_kitchen.PutBackCarried(Actor, Fridge);

			Assert.That(_pantry.StockOf(Fridge).QuantityOf("apple"), Is.EqualTo(2));
			Assert.That(_kitchen.CarriedFoodOf(Actor), Is.Null);
		}

		[Test]
		public void Buy_PaysFromTheLedgerThenAddsStockExactlyOnce()
		{
			BuyStatus first = Buy("buy.1", "bread", 3);
			BuyStatus again = Buy("buy.1", "bread", 3);

			Assert.That(first, Is.EqualTo(BuyStatus.Bought));
			Assert.That(again, Is.EqualTo(BuyStatus.AlreadyBought));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("bread"), Is.EqualTo(3));
			Assert.That(_ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(500m - 18m)));
			Assert.That(_ledger.IsConsistent(), Is.True);
		}

		[Test]
		public void Buy_WithoutEnoughMoneyGivesNothingAndChargesNothing()
		{
			BuyStatus status = Buy("buy.2", "chicken", 40);

			Assert.That(status, Is.EqualTo(BuyStatus.InsufficientFunds));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("chicken"), Is.EqualTo(0));
			Assert.That(_ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(500m)));
			Assert.That(Buy("buy.2", "chicken", 1), Is.EqualTo(BuyStatus.Bought));
		}

		[Test]
		public void Buy_RespectsEditionUnknownFoodAndAccounts()
		{
			Assert.That(_kitchen.Buy("b1", Player, Shop, Fridge, "banana", 1, Now, GameEdition.Demo), Is.EqualTo(BuyStatus.NotInEdition));
			Assert.That(_kitchen.Buy("b2", Player, Shop, Fridge, "banana", 1, Now, GameEdition.Full), Is.EqualTo(BuyStatus.Bought));
			Assert.That(_kitchen.Buy("b3", Player, Shop, Fridge, "ghost", 1, Now, GameEdition.Full), Is.EqualTo(BuyStatus.UnknownFood));
			Assert.That(_kitchen.Buy("b4", "account.ghost", Shop, Fridge, "bread", 1, Now, GameEdition.Full), Is.EqualTo(BuyStatus.UnknownAccount));
			Assert.That(_kitchen.Buy("b5", Player, Shop, Fridge, "free_sample", 1, Now, GameEdition.Full), Is.EqualTo(BuyStatus.NotForSale));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => Buy("b6", "bread", 0));
		}

		[Test]
		public void Cook_ConsumesIngredientsExactlyOnceAtCommit()
		{
			_pantry.StockOf(Fridge).Add("bread", 1);
			_pantry.StockOf(Fridge).Add("cheese", 1);

			CookStartResult start = _kitchen.BeginCook("cook.1", "make_sandwich", Fridge, 0, new[] { "counter_basic" }, GameEdition.Demo);

			Assert.That(start.Started, Is.True);
			Assert.That(start.Run.DurationTicks, Is.EqualTo(10));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("bread"), Is.EqualTo(1));

			Assert.That(_kitchen.CommitCook(start.Run, start.Run.DurationTicks), Is.EqualTo(CookCommitStatus.Committed));
			Assert.That(_kitchen.CommitCook(start.Run, start.Run.DurationTicks), Is.EqualTo(CookCommitStatus.AlreadyCommitted));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("bread"), Is.EqualTo(0));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("cheese"), Is.EqualTo(0));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("sandwich"), Is.EqualTo(1));
		}

		[Test]
		public void Cook_CancelledBeforeCommitKeepsEverything()
		{
			_pantry.StockOf(Fridge).Add("bread", 1);
			_pantry.StockOf(Fridge).Add("cheese", 1);
			CookStartResult start = _kitchen.BeginCook("cook.2", "make_sandwich", Fridge, 0, new[] { "counter_basic" }, GameEdition.Demo);

			_kitchen.CancelCook(start.Run);

			Assert.That(_kitchen.CommitCook(start.Run, start.Run.DurationTicks), Is.EqualTo(CookCommitStatus.NotRunning));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("bread"), Is.EqualTo(1));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("cheese"), Is.EqualTo(1));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("sandwich"), Is.EqualTo(0));
		}

		[Test]
		public void Cook_RechecksIngredientsAtCommit()
		{
			_pantry.StockOf(Fridge).Add("bread", 1);
			_pantry.StockOf(Fridge).Add("cheese", 1);
			CookStartResult start = _kitchen.BeginCook("cook.3", "make_sandwich", Fridge, 0, new[] { "counter_basic" }, GameEdition.Demo);

			Assert.That(_kitchen.TakeFood(Actor, Fridge, "cheese"), Is.EqualTo(TakeFoodStatus.NotInStock));
			Assert.That(_pantry.StockOf(Fridge).TryRemove("cheese", 1), Is.True);
			Assert.That(_kitchen.CommitCook(start.Run, start.Run.DurationTicks), Is.EqualTo(CookCommitStatus.MissingIngredients));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("bread"), Is.EqualTo(1));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("sandwich"), Is.EqualTo(0));
		}

		[Test]
		public void Cook_ReportsEveryReasonItCannotStart()
		{
			_pantry.StockOf(Fridge).Add("pasta", 1);
			_pantry.StockOf(Fridge).Add("tomato", 1);
			string[] stove = { "stove_basic" };

			Assert.That(_kitchen.BeginCook("c1", "ghost", Fridge, 5, stove, GameEdition.Demo).Failure, Is.EqualTo(CookFailure.UnknownRecipe));
			Assert.That(_kitchen.BeginCook("c2", "make_pasta", Fridge, 0, stove, GameEdition.Demo).Failure, Is.EqualTo(CookFailure.SkillTooLow));
			Assert.That(_kitchen.BeginCook("c3", "make_pasta", Fridge, 1, new string[0], GameEdition.Demo).Failure, Is.EqualTo(CookFailure.MissingEquipment));
			Assert.That(_kitchen.BeginCook("c4", "make_sandwich", Fridge, 0, new[] { "counter_basic" }, GameEdition.Demo).Failure, Is.EqualTo(CookFailure.MissingIngredients));
			Assert.That(_kitchen.BeginCook("c5", "make_feast", Fridge, 5, stove, GameEdition.Demo).Failure, Is.EqualTo(CookFailure.NotInEdition));

			CookStartResult ok = _kitchen.BeginCook("c6", "make_pasta", Fridge, 1, stove, GameEdition.Demo);
			Assert.That(ok.Started, Is.True);
			Assert.That(_kitchen.BeginCook("c6", "make_pasta", Fridge, 1, stove, GameEdition.Demo).Failure, Is.EqualTo(CookFailure.DuplicateRun));
		}

		[Test]
		public void Cook_RefusesDraftRecipesBeforeTouchingTheStock()
		{
			_pantry.StockOf(Fridge).Add("bread", 1);
			_pantry.StockOf(Fridge).Add("cheese", 1);
			string[] counter = { "counter_basic" };

			CookStartResult draft = _kitchen.BeginCook("draft.1", "make_draft", Fridge, 5, counter, GameEdition.Full);

			Assert.That(draft.Started, Is.False);
			Assert.That(draft.Failure, Is.EqualTo(CookFailure.Unavailable));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("bread"), Is.EqualTo(1));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("cheese"), Is.EqualTo(1));
			Assert.That(_kitchen.BeginCook("draft.1", "make_sandwich", Fridge, 0, counter, GameEdition.Demo).Started, Is.True);
		}

		[Test]
		public void Assess_GivesTheCheapPathWhenThereIsNoFood()
		{
			Assert.That(_kitchen.Assess(Fridge, Actor, Player, GameEdition.Demo).Situation, Is.EqualTo(FoodSituation.CanBuyCheap));
			Assert.That(_kitchen.Assess(Fridge, Actor, Player, GameEdition.Demo).CheapestFoodId, Is.EqualTo("apple"));

			_pantry.StockOf(Fridge).Add("water", 1);
			Assert.That(_kitchen.Assess(Fridge, Actor, Player, GameEdition.Demo).Situation, Is.EqualTo(FoodSituation.CanBuyCheap));

			_pantry.StockOf(Fridge).Add("bread", 1);
			Assert.That(_kitchen.Assess(Fridge, Actor, Player, GameEdition.Demo).Situation, Is.EqualTo(FoodSituation.HasFood));
		}

		[Test]
		public void Assess_NoFoodNoMoneyAndCarriedFoodCounts()
		{
			_ledger.Post(new Transaction("spend.all", Party.ForAccount(Player), Party.ForExternal(Shop), Money.FromUnits(500m), "test", Now, "empty the wallet"));

			Assert.That(_kitchen.Assess(Fridge, Actor, Player, GameEdition.Demo).Situation, Is.EqualTo(FoodSituation.NoFoodNoMoney));

			_pantry.StockOf(Fridge).Add("apple", 1);
			_kitchen.TakeFood(Actor, Fridge, "apple");
			Assert.That(_kitchen.Assess(Fridge, Actor, Player, GameEdition.Demo).Situation, Is.EqualTo(FoodSituation.HasFood));
		}

		[Test]
		public void RealCatalog_StartingStockExistsAndRecipeDurationsComeFromData()
		{
			GameDataDefinitionImportPlan plan = GameDataDefinitionImporter.CreateProjectPlan();
			GameDataDefinitionsAsset asset = ScriptableObject.CreateInstance<GameDataDefinitionsAsset>();

			try
			{
				asset.ReplaceImportedRows(plan.Rows);
				GameDataCatalog catalog = GameDataDefinitionLoader.Load(asset);
				KitchenService kitchen = new KitchenService(catalog, _ledger, new Pantry());

				kitchen.Pantry.Register(Fridge);
				kitchen.AddStartingStock(Fridge, StartingStock.Standard);
				kitchen.Pantry.StockOf(Fridge).Add("tomato", 1);
				kitchen.Pantry.StockOf(Fridge).Add("lettuce", 1);
				kitchen.Pantry.StockOf(Fridge).Add("cheese", 1);
				CookStartResult salad = kitchen.BeginCook("real.1", "make_salad", Fridge, 0, new[] { "counter_basic" }, GameEdition.Demo);

				Assert.That(salad.Started, Is.True);
				Assert.That(salad.Run.DurationTicks, Is.EqualTo(15));
				Assert.That(kitchen.CommitCook(salad.Run, salad.Run.DurationTicks), Is.EqualTo(CookCommitStatus.Committed));
				Assert.That(kitchen.Pantry.StockOf(Fridge).QuantityOf("salad"), Is.EqualTo(1));
				Assert.That(kitchen.Buy("real.buy", Player, Shop, Fridge, "bread", 2, Now, GameEdition.Demo), Is.EqualTo(BuyStatus.Bought));
				Assert.That(_ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(500m - 12m)));
			}
			finally
			{
				Object.DestroyImmediate(asset);
			}
		}

		[Test]
		public void ReadingUnknownStorageOrAccountCreatesNothing()
		{
			Assert.That(_pantry.Contains("ghost.storage"), Is.False);
			Assert.That(_pantry.TryGet("ghost.storage", out FoodStock _), Is.False);
			Assert.Throws<KeyNotFoundException>(() => _pantry.StockOf("ghost.storage"));
			Assert.That(_kitchen.AvailableOf("ghost.storage", "bread"), Is.EqualTo(0));
			Assert.That(_kitchen.Assess("ghost.storage", Actor, "account.ghost", GameEdition.Demo).Situation, Is.EqualTo(FoodSituation.NoFoodNoMoney));
			Assert.That(_kitchen.TakeFood(Actor, "ghost.storage", "bread"), Is.EqualTo(TakeFoodStatus.UnknownStorage));
			Assert.That(_pantry.Contains("ghost.storage"), Is.False);
			Assert.That(_ledger.HasAccount("account.ghost"), Is.False);
			Assert.That(_ledger.AccountIds.Count, Is.EqualTo(1));
		}

		[Test]
		public void Buy_UnknownOrFullStorageChargesNothingAndGivesNothing()
		{
			_pantry.Register("tiny", 2);

			Assert.That(_kitchen.Buy("u1", Player, Shop, "ghost.storage", "bread", 1, Now, GameEdition.Demo), Is.EqualTo(BuyStatus.UnknownStorage));
			Assert.That(_kitchen.Buy("u2", Player, Shop, "tiny", "bread", 3, Now, GameEdition.Demo), Is.EqualTo(BuyStatus.StorageFull));
			Assert.That(_kitchen.Buy("u3", Player, Shop, Fridge, "bread", int.MaxValue, Now, GameEdition.Demo), Is.EqualTo(BuyStatus.LimitExceeded));
			Assert.That(_ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(500m)));
			Assert.That(_ledger.Entries.Count, Is.EqualTo(1));
			Assert.That(_pantry.StockOf("tiny").Items, Is.Empty);
			Assert.That(_kitchen.Buy("u2", Player, Shop, "tiny", "bread", 2, Now, GameEdition.Demo), Is.EqualTo(BuyStatus.Bought));
			Assert.That(_ledger.IsConsistent(), Is.True);
		}

		[Test]
		public void Buy_SameIdWithAnotherQuantityOrStorageIsAConflictNotARepeat()
		{
			_pantry.Register("pantry.2");

			Assert.That(Buy("same.id", "bread", 2), Is.EqualTo(BuyStatus.Bought));
			Assert.That(Buy("same.id", "bread", 2), Is.EqualTo(BuyStatus.AlreadyBought));
			Assert.That(Buy("same.id", "bread", 3), Is.EqualTo(BuyStatus.IdConflict));
			Assert.That(_kitchen.Buy("same.id", Player, Shop, "pantry.2", "bread", 2, Now, GameEdition.Demo), Is.EqualTo(BuyStatus.IdConflict));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("bread"), Is.EqualTo(2));
			Assert.That(_pantry.StockOf("pantry.2").Items, Is.Empty);
			Assert.That(_ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(500m - 12m)));
		}

		[Test]
		public void Buy_RepeatOfACompletedPurchaseStaysAlreadyBoughtEvenIfStorageIsFullNow()
		{
			_pantry.Register("tiny", 2);

			Assert.That(_kitchen.Buy("r1", Player, Shop, "tiny", "bread", 2, Now, GameEdition.Demo), Is.EqualTo(BuyStatus.Bought));
			Assert.That(_kitchen.Buy("r1", Player, Shop, "tiny", "bread", 2, Now, GameEdition.Demo), Is.EqualTo(BuyStatus.AlreadyBought));
			Assert.That(_pantry.StockOf("tiny").QuantityOf("bread"), Is.EqualTo(2));
		}

		[Test]
		public void PutBack_ToAFullOrUnknownStorageKeepsTheFoodInHands()
		{
			_pantry.Register("tiny", 1);
			_pantry.StockOf("tiny").Add("bread", 1);
			_kitchen.AddStartingStock(Fridge, StartingStock.Standard);
			_kitchen.TakeFood(Actor, Fridge, "apple");

			Assert.That(_kitchen.PutBackCarried(Actor, "tiny"), Is.EqualTo(PutBackStatus.StorageFull));
			Assert.That(_kitchen.PutBackCarried(Actor, "ghost.storage"), Is.EqualTo(PutBackStatus.UnknownStorage));
			Assert.That(_kitchen.CarriedFoodOf(Actor), Is.EqualTo("apple"));
			Assert.That(_kitchen.PutBackCarried(Actor, Fridge), Is.EqualTo(PutBackStatus.PutBack));
			Assert.That(_kitchen.PutBackCarried(Actor, Fridge), Is.EqualTo(PutBackStatus.NothingCarried));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("apple"), Is.EqualTo(2));
		}

		[Test]
		public void Cook_RepeatedIngredientIdsAreAggregatedBeforeTheCheck()
		{
			string[] stove = { "stove_basic" };
			_pantry.StockOf(Fridge).Add("egg", 1);

			Assert.That(_kitchen.BeginCook("o1", "make_omelette", Fridge, 0, stove, GameEdition.Demo).Failure, Is.EqualTo(CookFailure.MissingIngredients));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("egg"), Is.EqualTo(1));

			_pantry.StockOf(Fridge).Add("egg", 1);
			CookStartResult start = _kitchen.BeginCook("o2", "make_omelette", Fridge, 0, stove, GameEdition.Demo);

			Assert.That(start.Started, Is.True);
			Assert.That(_kitchen.CommitCook(start.Run, start.Run.DurationTicks), Is.EqualTo(CookCommitStatus.Committed));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("egg"), Is.EqualTo(0));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("omelette"), Is.EqualTo(1));
		}

		[Test]
		public void Cook_TwoCooksNeverShareTheSameIngredients()
		{
			_pantry.StockOf(Fridge).Add("bread", 1);
			_pantry.StockOf(Fridge).Add("cheese", 1);
			string[] counter = { "counter_basic" };

			CookStartResult first = _kitchen.BeginCook("t1", "make_sandwich", Fridge, 0, counter, GameEdition.Demo);
			CookStartResult second = _kitchen.BeginCook("t2", "make_sandwich", Fridge, 0, counter, GameEdition.Demo);

			Assert.That(first.Started, Is.True);
			Assert.That(second.Failure, Is.EqualTo(CookFailure.MissingIngredients));
			Assert.That(_kitchen.AvailableOf(Fridge, "bread"), Is.EqualTo(0));

			_kitchen.CancelCook(first.Run);
			_kitchen.CancelCook(first.Run);

			Assert.That(_kitchen.AvailableOf(Fridge, "bread"), Is.EqualTo(1));
			Assert.That(_kitchen.BeginCook("t3", "make_sandwich", Fridge, 0, counter, GameEdition.Demo).Started, Is.True);
		}

		[Test]
		public void Cook_CannotCommitBeforeTheRequiredTimeAndNothingChanges()
		{
			_pantry.StockOf(Fridge).Add("bread", 1);
			_pantry.StockOf(Fridge).Add("cheese", 1);
			CookStartResult start = _kitchen.BeginCook("e1", "make_sandwich", Fridge, 0, new[] { "counter_basic" }, GameEdition.Demo);

			Assert.That(_kitchen.CommitCook(start.Run, start.Run.DurationTicks - 1), Is.EqualTo(CookCommitStatus.TooEarly));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("sandwich"), Is.EqualTo(0));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("bread"), Is.EqualTo(1));
			Assert.That(start.Run.State, Is.EqualTo(CookingRunState.Running));
			Assert.That(_kitchen.CommitCook(start.Run, start.Run.DurationTicks), Is.EqualTo(CookCommitStatus.Committed));
		}

		[Test]
		public void Cook_OutputThatDoesNotFitIsRefusedWithoutLosingIngredients()
		{
			_pantry.Register("tiny", 2);
			_pantry.StockOf("tiny").Add("bread", 1);

			CookStartResult start = _kitchen.BeginCook("f1", "make_pack", "tiny", 0, new[] { "counter_basic" }, GameEdition.Demo);

			Assert.That(start.Failure, Is.EqualTo(CookFailure.NoRoomForOutput));
			Assert.That(_pantry.StockOf("tiny").QuantityOf("bread"), Is.EqualTo(1));
			Assert.That(_pantry.StockOf("tiny").QuantityOf("sandwich_pack"), Is.EqualTo(0));
			Assert.That(_kitchen.BeginCook("f2", "make_sandwich", "ghost.storage", 0, new[] { "counter_basic" }, GameEdition.Demo).Failure, Is.EqualTo(CookFailure.UnknownStorage));
		}

		[Test]
		public void Cook_RunFromAnotherKitchenIsNotAccepted()
		{
			_pantry.StockOf(Fridge).Add("bread", 1);
			_pantry.StockOf(Fridge).Add("cheese", 1);
			CookStartResult start = _kitchen.BeginCook("x1", "make_sandwich", Fridge, 0, new[] { "counter_basic" }, GameEdition.Demo);
			KitchenService other = new KitchenService(CreateCatalog(), _ledger, _pantry);

			Assert.That(other.CommitCook(start.Run, start.Run.DurationTicks), Is.EqualTo(CookCommitStatus.UnknownRun));
			other.CancelCook(start.Run);
			Assert.That(start.Run.State, Is.EqualTo(CookingRunState.Running));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("sandwich"), Is.EqualTo(0));
		}

		[Test]
		public void FoodStock_RefusesOverflowAndKeepsItselfUntouched()
		{
			FoodStock stock = new FoodStock(5);
			stock.Add("bread", 3);

			Assert.That(stock.CanAdd("bread", 3), Is.False);
			Assert.Throws<System.InvalidOperationException>(() => stock.Add("bread", 3));
			Assert.That(stock.TryApply(new[] { new KeyValuePair<string, int>("bread", 1) }, new[] { new KeyValuePair<string, int>("cheese", 4) }), Is.False);
			Assert.That(stock.TotalUnits, Is.EqualTo(3));
			Assert.That(stock.QuantityOf("bread"), Is.EqualTo(3));
			Assert.That(stock.QuantityOf("cheese"), Is.EqualTo(0));
			Assert.That(stock.TryApply(new[] { new KeyValuePair<string, int>("bread", 1) }, new[] { new KeyValuePair<string, int>("cheese", 3) }), Is.True);
			Assert.That(stock.TotalUnits, Is.EqualTo(5));
			Assert.That(new FoodStock().CanAdd("bread", int.MaxValue), Is.True);

			FoodStock unlimited = new FoodStock();
			unlimited.Add("bread", int.MaxValue);

			Assert.That(unlimited.CanAdd("bread", 1), Is.False);
			Assert.That(unlimited.QuantityOf("bread"), Is.EqualTo(int.MaxValue));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new FoodStock(0));
		}

		private BuyStatus Buy(string id, string foodId, int quantity)
		{
			return _kitchen.Buy(id, Player, Shop, Fridge, foodId, quantity, Now, GameEdition.Demo);
		}

		private static GameDataCatalog CreateCatalog()
		{
			FoodDefinition[] food =
			{
				new FoodDefinition("bread", "ingredient", 600, 12m, 4m, EditionAvailability.AllEditions),
				new FoodDefinition("cheese", "ingredient", 800, 10m, 7m, EditionAvailability.AllEditions),
				new FoodDefinition("apple", "snack", 400, 10m, 7m, EditionAvailability.AllEditions),
				new FoodDefinition("water", "drink", 200, 0m, null, EditionAvailability.AllEditions),
				new FoodDefinition("chicken", "ingredient", 1400, 0m, 3m, EditionAvailability.AllEditions),
				new FoodDefinition("banana", "snack", 500, 12m, 5m, EditionAvailability.FullOnly),
				new FoodDefinition("pasta", "ingredient", 700, 0m, 60m, EditionAvailability.AllEditions),
				new FoodDefinition("tomato", "ingredient", 400, 6m, 5m, EditionAvailability.AllEditions),
				new FoodDefinition("sandwich", "meal", 1800, 35m, 1m, EditionAvailability.AllEditions),
				new FoodDefinition("pasta_meal", "meal", 2200, 45m, 1m, EditionAvailability.AllEditions),
				new FoodDefinition("free_sample", "snack", 0, 1m, null, EditionAvailability.AllEditions),
				new FoodDefinition("feast", "meal", 9000, 80m, 1m, EditionAvailability.FullOnly),
				new FoodDefinition("egg", "ingredient", 300, 0m, 2m, EditionAvailability.AllEditions),
				new FoodDefinition("omelette", "meal", 1500, 30m, 1m, EditionAvailability.AllEditions),
				new FoodDefinition("sandwich_pack", "meal", 4000, 30m, 1m, EditionAvailability.AllEditions)
			};
			RecipeDefinition[] recipes =
			{
				new RecipeDefinition("make_sandwich", Ingredients("bread", 1, "cheese", 1), Ingredients("sandwich", 1), 0, 10m, new[] { "counter_basic" }, EditionAvailability.AllEditions, ContentStatus.Implemented),
				new RecipeDefinition("make_pasta", Ingredients("pasta", 1, "tomato", 1), Ingredients("pasta_meal", 1), 1, 30m, new[] { "stove_basic" }, EditionAvailability.AllEditions, ContentStatus.Implemented),
				new RecipeDefinition("make_feast", Ingredients("chicken", 1), Ingredients("feast", 1), 0, 60m, new[] { "stove_basic" }, EditionAvailability.FullOnly, ContentStatus.Implemented),
				new RecipeDefinition("make_omelette", Ingredients("egg", 1, "egg", 1), Ingredients("omelette", 1), 0, 10m, new[] { "stove_basic" }, EditionAvailability.AllEditions, ContentStatus.Implemented),
				new RecipeDefinition("make_pack", Ingredients("bread", 1), Ingredients("sandwich_pack", 3), 0, 10m, new[] { "counter_basic" }, EditionAvailability.AllEditions, ContentStatus.Implemented),
				new RecipeDefinition("make_draft", Ingredients("bread", 1, "cheese", 1), Ingredients("sandwich", 1), 0, 10m, new[] { "counter_basic" }, EditionAvailability.AllEditions, ContentStatus.Draft)
			};

			ItemDefinition[] items =
			{
				new ItemDefinition("counter_basic", "kitchen", 10000, 1, 0, 1m, 1m, "floor", new string[0], EditionAvailability.AllEditions),
				new ItemDefinition("stove_basic", "kitchen", 20000, 1, 0, 1m, 1m, "floor", new string[0], EditionAvailability.AllEditions)
			};

			return new GameDataCatalog(items, food, recipes, new LifeSim.Gameplay.Content.ActionDefinition[0], new ParameterDefinition[0]);
		}

		private static RecipeIngredient[] Ingredients(params object[] pairs)
		{
			List<RecipeIngredient> list = new List<RecipeIngredient>();

			for (int index = 0; index < pairs.Length; index += 2)
			{
				list.Add(new RecipeIngredient((string)pairs[index], (int)pairs[index + 1]));
			}

			return list.ToArray();
		}
	}
}
