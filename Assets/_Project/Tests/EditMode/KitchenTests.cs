using System.Collections.Generic;
using LifeSim.Domain.Content;
using LifeSim.Domain.Economy;
using LifeSim.Domain.Kitchen;
using LifeSim.Editor.Content;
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
			Assert.Throws<System.ArgumentException>(() => _kitchen.AddStartingStock("other", new[] { new KeyValuePair<string, int>("ghost", 1) }));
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

			Assert.That(_kitchen.CommitCook(start.Run), Is.EqualTo(CookCommitStatus.Committed));
			Assert.That(_kitchen.CommitCook(start.Run), Is.EqualTo(CookCommitStatus.AlreadyCommitted));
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

			Assert.That(_kitchen.CommitCook(start.Run), Is.EqualTo(CookCommitStatus.NotRunning));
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
			_kitchen.TakeFood(Actor, Fridge, "cheese");

			Assert.That(_kitchen.CommitCook(start.Run), Is.EqualTo(CookCommitStatus.MissingIngredients));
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

				kitchen.AddStartingStock(Fridge, StartingStock.Standard);
				kitchen.Pantry.StockOf(Fridge).Add("tomato", 1);
				kitchen.Pantry.StockOf(Fridge).Add("lettuce", 1);
				kitchen.Pantry.StockOf(Fridge).Add("cheese", 1);
				CookStartResult salad = kitchen.BeginCook("real.1", "make_salad", Fridge, 0, new[] { "counter_basic" }, GameEdition.Demo);

				Assert.That(salad.Started, Is.True);
				Assert.That(salad.Run.DurationTicks, Is.EqualTo(15));
				Assert.That(kitchen.CommitCook(salad.Run), Is.EqualTo(CookCommitStatus.Committed));
				Assert.That(kitchen.Pantry.StockOf(Fridge).QuantityOf("salad"), Is.EqualTo(1));
				Assert.That(kitchen.Buy("real.buy", Player, Shop, Fridge, "bread", 2, Now, GameEdition.Demo), Is.EqualTo(BuyStatus.Bought));
				Assert.That(_ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(500m - 12m)));
			}
			finally
			{
				Object.DestroyImmediate(asset);
			}
		}

		private BuyStatus Buy(string id, string foodId, int quantity)
		{
			return _kitchen.Buy(id, Player, Shop, Fridge, foodId, quantity, Now, GameEdition.Demo);
		}

		private static GameDataCatalog CreateCatalog()
		{
			FoodDefinition[] food =
			{
				new FoodDefinition("bread", "Bread", "Хлеб", "ingredient", 600, 12m, 4m, EditionAvailability.AllEditions),
				new FoodDefinition("cheese", "Cheese", "Сыр", "ingredient", 800, 10m, 7m, EditionAvailability.AllEditions),
				new FoodDefinition("apple", "Apple", "Яблоко", "snack", 400, 10m, 7m, EditionAvailability.AllEditions),
				new FoodDefinition("water", "Water", "Вода", "drink", 200, 0m, null, EditionAvailability.AllEditions),
				new FoodDefinition("chicken", "Chicken", "Курица", "ingredient", 1400, 0m, 3m, EditionAvailability.AllEditions),
				new FoodDefinition("banana", "Banana", "Банан", "snack", 500, 12m, 5m, EditionAvailability.FullOnly),
				new FoodDefinition("pasta", "Pasta", "Паста", "ingredient", 700, 0m, 60m, EditionAvailability.AllEditions),
				new FoodDefinition("tomato", "Tomato", "Томат", "ingredient", 400, 6m, 5m, EditionAvailability.AllEditions),
				new FoodDefinition("sandwich", "Sandwich", "Бутерброд", "meal", 1800, 35m, 1m, EditionAvailability.AllEditions),
				new FoodDefinition("pasta_meal", "Pasta", "Паста", "meal", 2200, 45m, 1m, EditionAvailability.AllEditions),
				new FoodDefinition("free_sample", "Sample", "Проба", "snack", 0, 1m, null, EditionAvailability.AllEditions),
				new FoodDefinition("feast", "Feast", "Пир", "meal", 9000, 80m, 1m, EditionAvailability.FullOnly)
			};
			RecipeDefinition[] recipes =
			{
				new RecipeDefinition("make_sandwich", "Sandwich", "Бутерброд", Ingredients("bread", 1, "cheese", 1), Ingredients("sandwich", 1), 0, 10m, new[] { "counter_basic" }, EditionAvailability.AllEditions),
				new RecipeDefinition("make_pasta", "Pasta", "Паста", Ingredients("pasta", 1, "tomato", 1), Ingredients("pasta_meal", 1), 1, 30m, new[] { "stove_basic" }, EditionAvailability.AllEditions),
				new RecipeDefinition("make_feast", "Feast", "Пир", Ingredients("chicken", 1), Ingredients("feast", 1), 0, 60m, new[] { "stove_basic" }, EditionAvailability.FullOnly)
			};

			ItemDefinition[] items =
			{
				new ItemDefinition("counter_basic", "Counter", "Стойка", "kitchen", 10000, 1, 0, 1m, 1m, "floor", new string[0], EditionAvailability.AllEditions),
				new ItemDefinition("stove_basic", "Stove", "Плита", "kitchen", 20000, 1, 0, 1m, 1m, "floor", new string[0], EditionAvailability.AllEditions)
			};

			return new GameDataCatalog(items, food, recipes, new LifeSim.Domain.Content.ActionDefinition[0], new ParameterDefinition[0]);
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
