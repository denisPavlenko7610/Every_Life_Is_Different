using System.Linq;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.World;
using LifeSim.Editor.Content;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Infrastructure.Content;
using LifeSim.Presentation.UI.Interaction;
using NUnit.Framework;
using UnityEditor;

namespace LifeSim.Tests
{
	public sealed class KitchenMenuTests
	{
		private const string ActorId = "actor.a";
		private const string AccountId = "account.actor.a";
		private const string FridgeId = "fridge_basic";
		private const string FridgeSlotId = "fridge_basic.slot";
		private const string CounterId = "counter_basic";
		private const string CounterSlotId = "counter_basic.slot";
		private const string MarketCounterId = "counter.market";
		private const string MarketCounterSlotId = "counter.market.slot";
		private const string SandwichRecipeId = "make_sandwich";
		private const string SaladRecipeId = "make_salad";

		private GameDataCatalog _catalog;
		private GameSession _session;
		private KitchenMenu _menu;

		[SetUp]
		public void SetUp()
		{
			GameDataDefinitionsAsset asset = AssetDatabase.LoadAssetAtPath<GameDataDefinitionsAsset>(GameDataDefinitionImporter.AssetPath);
			_catalog = GameDataDefinitionLoader.Load(asset, sceneAction: FoodActionHandler.CreateBuyFoodActionDefinition());
			GameSessionSettings settings = new GameSessionSettings(ActorId, AccountId, 8, GameEdition.Full, 60, seed: 1);
			_session = GameSession.StartNew(settings, _catalog);
			_session.Characters.Get(ActorId).State.SetHome("home.test");
			_session.Objects.Register(FridgeId, FridgeId, new[] { FridgeSlotId }, homeId: "home.test");
			_session.Objects.Register(CounterId, CounterId, new[] { CounterSlotId }, homeId: "home.test");
			_session.Objects.Register(MarketCounterId, CounterId, new[] { MarketCounterSlotId });
			_session.Pantry.Register(FridgeId);
			_menu = new KitchenMenu(_session);
		}

		[TearDown]
		public void TearDown()
		{
			_session.Dispose();
		}

		[Test]
		public void BoughtFoodIsPaidOnceAndStored()
		{
			ActionCommand buy = KitchenMenu.Buy(FridgeCommand(FoodActionHandler.BuyFoodActionId), "bread");
			Money before = _session.Ledger.BalanceOf(AccountId);
			Money price = Money.FromMinorUnits(_catalog.TryGetFood("bread", out FoodDefinition bread) ? bread.PriceMinorUnits : 0);

			SubmitResult result = _session.Actions.Submit(buy);
			Assert.That(result.Started, Is.True, result.Failure.ToString());
			Assert.That(_session.Actions.NotifyArrived(result.Execution.ExecutionId), Is.True);
			_session.Actions.Advance(result.Execution.DurationTicks);

			Assert.That(_session.Ledger.BalanceOf(AccountId), Is.EqualTo(before - price));
			Assert.That(_session.Kitchen.AvailableOf(FridgeId, "bread"), Is.EqualTo(1));
		}

		[Test]
		public void PurchasesListUsableFoodAndSayWhatIsUnaffordable()
		{
			Assert.That(_menu.Purchases(ActorId, FridgeId).Select(option => option.FoodId), Does.Contain("bread"));
			Assert.That(_menu.Purchases(ActorId, "missing.fridge").All(option => option.Status == BuyStatus.UnknownStorage), Is.True);

			Money balance = _session.Ledger.BalanceOf(AccountId);
			Assert.That(_session.Ledger.Post(new Transaction("test.spend", Party.ForAccount(AccountId), Party.ForExternal("test"), balance,
				"test", 0, "test")).Status, Is.EqualTo(PostStatus.Posted));

			Assert.That(_menu.Purchases(ActorId, FridgeId).All(option => option.Status == BuyStatus.InsufficientFunds), Is.True);
		}

		[Test]
		public void PurchasesAtMarketUseTheHouseholdFridge()
		{
			PurchaseOption bread = _menu.Purchases(ActorId, MarketCounterId).Single(option => option.FoodId == "bread");

			Assert.That(bread.StorageId, Is.EqualTo(FridgeId));
			Assert.That(bread.Status, Is.EqualTo(BuyStatus.Bought));
		}

		[Test]
		public void PurchasesAtMarketExplainWhenTheHouseholdHasNoFridge()
		{
			_session.Objects.Remove(FridgeId);
			PurchaseOption bread = _menu.Purchases(ActorId, MarketCounterId).Single(option => option.FoodId == "bread");

			Assert.That(bread.StorageId, Is.Null);
			Assert.That(bread.Status, Is.EqualTo(BuyStatus.UnknownStorage));
			Assert.That(KitchenReasons.For(bread.Status).ReasonKey, Is.EqualTo(KitchenReasons.NoFridgeKey));
		}

		[Test]
		public void CityCatalogCanLoadVisitAndFoodActionsTogether()
		{
			GameDataDefinitionsAsset asset = AssetDatabase.LoadAssetAtPath<GameDataDefinitionsAsset>(GameDataDefinitionImporter.AssetPath);
			GameDataCatalog catalog = GameDataDefinitionLoader.LoadWithSceneDefinitions(
				asset,
				TownVisits.EntranceItem(),
				TownVisits.VisitAction(),
				FoodActionHandler.CreateBuyFoodActionDefinition());

			Assert.That(catalog.TryGetAction(TownVisits.VisitAction().Id, out ActionDefinition _), Is.True);
			Assert.That(catalog.TryGetAction(FoodActionHandler.BuyFoodActionId, out ActionDefinition _), Is.True);
		}

		[Test]
		public void ChosenRecipeIsCookedInsteadOfTheAutomaticOne()
		{
			Stock("bread", "cheese", "tomato", "lettuce");
			ActionCommand counter = CounterCommand();

			foreach (string recipeId in new[] { SandwichRecipeId, SaladRecipeId })
			{
				ActionCommand cook = KitchenMenu.Cook(counter, recipeId);
				SubmitResult result = _session.Actions.Submit(cook);

				Assert.That(result.Started, Is.True, recipeId);
				Assert.That(_session.Kitchen.TryGetActiveRun(result.Execution.ExecutionId, out CookingRun run), Is.True);
				Assert.That(run.Recipe.Id, Is.EqualTo(recipeId));
				_session.Actions.Cancel(ActorId);
			}
		}

		[Test]
		public void RecipesSayThatIngredientsAreMissing()
		{
			Stock("bread", "cheese");

			RecipeOption[] options = _menu.Recipes(CounterCommand()).ToArray();

			Assert.That(options.Single(option => option.Recipe.Id == SandwichRecipeId).Failure, Is.EqualTo(CookFailure.None));
			Assert.That(options.Single(option => option.Recipe.Id == SaladRecipeId).Failure, Is.EqualTo(CookFailure.MissingIngredients));
			Assert.That(_session.Actions.Validate(KitchenMenu.Cook(CounterCommand(), SaladRecipeId)), Is.Not.EqualTo(ActionFailure.None));
		}

		[Test]
		public void QueuedChoiceSurvivesASnapshot()
		{
			Stock("bread", "cheese", "tomato", "lettuce");
			Assert.That(_session.Queue.Enqueue(KitchenMenu.Cook(CounterCommand(), SandwichRecipeId)).Accepted, Is.True);

			string[] recipeIds = _session.Queue.CaptureSnapshot().Actors
				.SelectMany(actor => actor.Items)
				.Select(item => item.RecipeId)
				.Concat(_session.Actions.CaptureSnapshot().ActiveActions.Select(active => active.Execution.RecipeId))
				.ToArray();

			Assert.That(recipeIds, Does.Contain(SandwichRecipeId));
		}

		[Test]
		public void EveryRefusalHasItsOwnReason()
		{
			Assert.That(KitchenReasons.For(BuyStatus.Bought).IsAvailable, Is.True);
			Assert.That(KitchenReasons.For(BuyStatus.InsufficientFunds).ReasonKey, Is.EqualTo(ActionAvailability.MoneyReasonKey));
			Assert.That(KitchenReasons.For(BuyStatus.StorageFull).ReasonKey, Is.EqualTo(KitchenReasons.StorageFullKey));
			Assert.That(KitchenReasons.For(CookFailure.None).IsAvailable, Is.True);
			Assert.That(KitchenReasons.For(CookFailure.MissingIngredients).ReasonKey, Is.EqualTo(KitchenReasons.MissingIngredientsKey));
			Assert.That(KitchenReasons.For(CookFailure.SkillTooLow).ReasonKey, Is.EqualTo(KitchenReasons.SkillTooLowKey));
		}

		private void Stock(params string[] foodIds)
		{
			_session.Kitchen.AddStartingStock(FridgeId, foodIds.Select(id => new System.Collections.Generic.KeyValuePair<string, int>(id, 1)));
		}

		private static ActionCommand FridgeCommand(string actionId)
		{
			return new ActionCommand(ActorId, FridgeId, FridgeSlotId, actionId);
		}

		private static ActionCommand CounterCommand()
		{
			return new ActionCommand(ActorId, CounterId, CounterSlotId, FoodActionHandler.PrepareFoodActionId);
		}
	}
}
