using System.Collections.Generic;
using System.Reflection;
using LifeSim.Editor.Content;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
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
		private const string FirstHome = "town.h01.home";
		private const string SecondHome = "town.h02.home";
		private const long Now = 100;

		private Ledger _ledger;
		private Pantry _pantry;
		private GameDataCatalog _catalog;
		private KitchenService _kitchen;

		[SetUp]
		public void CreateFixture()
		{
			_ledger = new Ledger();
			_ledger.OpenAccount(Player, Actor, Money.FromUnits(500m), 0);
			_pantry = new Pantry();
			_pantry.Register(Fridge);
			_catalog = CreateCatalog();
			_kitchen = new KitchenService(_catalog, _ledger, _pantry);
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
		public void RecipeDefinition_RejectsEmptyOutputs()
		{
			Assert.Throws<System.ArgumentException>(() => new RecipeDefinition(
				"recipe.empty_output",
				new[] { new RecipeIngredient("bread", 1) },
				new RecipeIngredient[0],
				0,
				1m,
				new[] { "counter.basic" },
				EditionAvailability.AllEditions,
				ContentStatus.Implemented));
		}

		[Test]
		public void KitchenService_ConstructorRejectsNullDependencies()
		{
			Assert.Throws<System.ArgumentNullException>(() => new KitchenService(null, _ledger, _pantry));
			Assert.Throws<System.ArgumentNullException>(() => new KitchenService(_catalog, null, _pantry));
			Assert.Throws<System.ArgumentNullException>(() => new KitchenService(_catalog, _ledger, null));
		}

		[Test]
		public void WorldObjectRegistry_TryUpdateApproachPositionUpdatesKnownObjectsAndRejectsMissingIds()
		{
			WorldObjectRegistry objects = CreateObjects(_catalog);
			MethodInfo method = typeof(WorldObjectRegistry).GetMethod("TryUpdateApproachPosition", BindingFlags.Instance | BindingFlags.NonPublic);
			WorldPosition position = new WorldPosition(3f, 0f, 0f);
			objects.Register("counter.home", "counter_basic", new[] { "slot.counter.home" }, homeId: FirstHome);

			Assert.That(method, Is.Not.Null);
			Assert.That((bool)method.Invoke(objects, new object[] { "counter.home", position }), Is.True);
			Assert.That(objects.Get("counter.home").HomeId, Is.EqualTo(FirstHome));
			Assert.That((bool)method.Invoke(objects, new object[] { "counter.1", position }), Is.True);
			Assert.That(objects.Get("counter.1").HasApproachPosition, Is.True);
			Assert.That(objects.Get("counter.1").ApproachPosition, Is.EqualTo(position));
			Assert.That((bool)method.Invoke(objects, new object[] { "missing.object", position }), Is.False);
		}

		[Test]
		public void KitchenService_TakeFoodRejectsEmptyActorIds()
		{
			Assert.Throws<System.ArgumentException>(() => _kitchen.TakeFood(null, Fridge, "apple"));
			Assert.Throws<System.ArgumentException>(() => _kitchen.TakeFood(string.Empty, Fridge, "apple"));
			Assert.Throws<System.ArgumentException>(() => _kitchen.TakeFood(" ", Fridge, "apple"));
		}

		[Test]
		public void KitchenService_CanBeginCookRejectsNonPositiveOrFractionalRecipeMinutes()
		{
			GameDataCatalog zeroDurationCatalog = CreateCatalogWithRecipeMinutes(0m);
			KitchenService zeroDurationKitchen = new KitchenService(zeroDurationCatalog, _ledger, _pantry);
			Assert.Throws<System.FormatException>(() => zeroDurationKitchen.CanBeginCook("recipe.test", Fridge, 0, new string[0], GameEdition.Demo));

			GameDataCatalog fractionalDurationCatalog = CreateCatalogWithRecipeMinutes(1.5m);
			KitchenService fractionalDurationKitchen = new KitchenService(fractionalDurationCatalog, _ledger, _pantry);
			Assert.Throws<System.FormatException>(() => fractionalDurationKitchen.CanBeginCook("recipe.test", Fridge, 0, new string[0], GameEdition.Demo));
		}

		[Test]
		public void KitchenService_BeginCookRejectsEmptyRunIdAndCommitRejectsNullRun()
		{
			Assert.Throws<System.ArgumentException>(() => _kitchen.BeginCook(null, "make_sandwich", Fridge, 0, new[] { "counter_basic" }, GameEdition.Demo));
			Assert.Throws<System.ArgumentException>(() => _kitchen.BeginCook(" ", "make_sandwich", Fridge, 0, new[] { "counter_basic" }, GameEdition.Demo));
			Assert.Throws<System.ArgumentNullException>(() => _kitchen.CommitCook(null, 0));
		}

		[Test]
		public void FoodActionHandler_ConstructorRejectsNullDependencies()
		{
			CharacterRegistry characters = CreateCharacters();
			WorldObjectRegistry objects = CreateObjects(_catalog);

			Assert.Throws<System.ArgumentNullException>(() => new FoodActionHandler(null, _kitchen, characters, objects, GameEdition.Demo, () => Now));
			Assert.Throws<System.ArgumentNullException>(() => new FoodActionHandler(_catalog, null, characters, objects, GameEdition.Demo, () => Now));
			Assert.Throws<System.ArgumentNullException>(() => new FoodActionHandler(_catalog, _kitchen, null, objects, GameEdition.Demo, () => Now));
			Assert.Throws<System.ArgumentNullException>(() => new FoodActionHandler(_catalog, _kitchen, characters, null, GameEdition.Demo, () => Now));
			Assert.Throws<System.ArgumentNullException>(() => new FoodActionHandler(_catalog, _kitchen, characters, objects, GameEdition.Demo, null));
		}

		[Test]
		public void FoodActionHandler_IdentifiesRecipePreparationActions()
		{
			Assert.That(FoodActionHandler.IsRecipePreparationActionId(FoodActionHandler.CookActionId), Is.True);
			Assert.That(FoodActionHandler.IsRecipePreparationActionId(FoodActionHandler.PrepareFoodActionId), Is.True);
			Assert.That(FoodActionHandler.IsRecipePreparationActionId(FoodActionHandler.EatActionId), Is.False);
			Assert.That(FoodActionHandler.IsRecipePreparationActionId(null), Is.False);
		}

		[Test]
		public void FoodActionHandler_CreatesPlansEffectsAndUtilityForAvailableFood()
		{
			_kitchen.AddStartingStock(Fridge, StartingStock.Standard);
			CharacterRegistry characters = CreateCharacters();
			WorldObjectRegistry objects = CreateObjects(_catalog);
			FoodActionHandler handler = new FoodActionHandler(_catalog, _kitchen, characters, objects, GameEdition.Demo, () => Now);
			ActionCommand takeCommand = new ActionCommand(Actor, Fridge, "slot.fridge", FoodActionHandler.TakeFoodActionId);

			Assert.That(handler.TryCreatePlan(takeCommand, out FoodActionPlan takePlan), Is.True);
			Assert.That(takePlan.Kind, Is.EqualTo(FoodActionKind.TakeFood));
			Assert.That(handler.EffectsFor(takePlan), Is.Empty);
			Assert.That(handler.UtilityEffectsOf(takeCommand)[0].Amount, Is.EqualTo(10m));

			Assert.That(_kitchen.TakeFood(Actor, Fridge, "apple"), Is.EqualTo(TakeFoodStatus.Taken));
			ActionCommand eatCommand = new ActionCommand(Actor, Fridge, "slot.fridge", FoodActionHandler.EatActionId);
			Assert.That(handler.TryCreatePlan(eatCommand, out FoodActionPlan eatPlan), Is.True);
			Assert.That(handler.EffectsFor(eatPlan)[0].Amount, Is.EqualTo(10m));
			Assert.That(handler.UtilityEffectsOf(eatCommand)[0].Amount, Is.EqualTo(10m));

			ActionCommand missingCommand = new ActionCommand(Actor, Fridge, "slot.fridge", "missing_action");
			Assert.That(handler.TryCreatePlan(missingCommand, out FoodActionPlan missingPlan), Is.False);
			Assert.That(missingPlan, Is.Null);
			Assert.That(handler.UtilityEffectsOf(missingCommand), Is.Null);
			Assert.Throws<System.ArgumentNullException>(() => handler.EffectsFor(null));
		}

		[Test]
		public void FoodActionHandler_NonRecipeLifecycleValidatesItsPlan()
		{
			_kitchen.AddStartingStock(Fridge, StartingStock.Standard);
			CharacterRegistry characters = CreateCharacters();
			WorldObjectRegistry objects = CreateObjects(_catalog);
			FoodActionHandler handler = new FoodActionHandler(_catalog, _kitchen, characters, objects, GameEdition.Demo, () => Now);
			ActionCommand command = new ActionCommand(Actor, Fridge, "slot.fridge", FoodActionHandler.TakeFoodActionId);

			Assert.That(handler.DurationOf(command), Is.EqualTo(1));
			Assert.That(handler.TryCreatePlan(command, out FoodActionPlan plan), Is.True);
			Assert.That(handler.Begin("take#jl019", command, plan), Is.True);
			Assert.That(handler.ValidateActive(plan, command, "take#jl019", 0), Is.True);
			Assert.That(handler.CanCommit(plan, command, "take#jl019", 0), Is.True);

			ActionCommand unknownCommand = new ActionCommand(Actor, Fridge, "slot.fridge", "missing_action");
			ActionCommand mismatchedCommand = new ActionCommand(Actor, Fridge, "slot.fridge", FoodActionHandler.EatActionId);
			Assert.That(handler.DurationOf(unknownCommand), Is.Null);
			Assert.That(handler.Begin("take#jl019", mismatchedCommand, plan), Is.False);
			Assert.That(handler.ValidateActive(plan, mismatchedCommand, "take#jl019", 0), Is.False);
			Assert.That(handler.ValidateActive(null, command, "take#jl019", 0), Is.False);
			Assert.That(handler.CanCommit(null, command, "take#jl019", 0), Is.False);
		}

		[Test]
		public void FoodActionHandler_RecipeLifecycleWaitsForCookingDuration()
		{
			_pantry.StockOf(Fridge).Add("bread", 1);
			_pantry.StockOf(Fridge).Add("cheese", 1);
			CharacterRegistry characters = CreateCharacters();
			WorldObjectRegistry objects = CreateObjects(_catalog);
			FoodActionHandler handler = new FoodActionHandler(_catalog, _kitchen, characters, objects, GameEdition.Demo, () => Now);
			ActionCommand command = new ActionCommand(Actor, "counter.1", "slot.counter", FoodActionHandler.CookActionId);
			const string executionId = "cook#jl019";

			Assert.That(handler.TryCreatePlan(command, out FoodActionPlan plan), Is.True);
			Assert.That(plan.Kind, Is.EqualTo(FoodActionKind.PrepareRecipe));
			Assert.That(handler.DurationOf(command), Is.EqualTo(plan.DurationTicks));
			Assert.That(handler.Begin(executionId, command, plan), Is.True);
			Assert.That(handler.ValidateActive(plan, command, executionId, 0), Is.True);
			Assert.That(handler.CanCommit(plan, command, executionId, 0), Is.False);

			handler.Advance(plan, executionId, plan.DurationTicks);

			Assert.That(handler.ValidateActive(plan, command, executionId, plan.DurationTicks), Is.True);
			Assert.That(handler.ValidateActive(plan, command, executionId, plan.DurationTicks - 1), Is.False);
			Assert.That(handler.CanCommit(plan, command, executionId, plan.DurationTicks), Is.True);
		}

		[Test]
		public void FoodActionHandler_RestoresValidPlanAndRejectsInvalidSnapshots()
		{
			_kitchen.AddStartingStock(Fridge, StartingStock.Standard);
			CharacterRegistry characters = CreateCharacters();
			WorldObjectRegistry objects = CreateObjects(_catalog);
			FoodActionHandler handler = new FoodActionHandler(_catalog, _kitchen, characters, objects, GameEdition.Demo, () => Now);
			ActionCommand command = new ActionCommand(Actor, Fridge, "slot.fridge", FoodActionHandler.TakeFoodActionId);
			Assert.That(handler.TryCreatePlan(command, out FoodActionPlan sourcePlan), Is.True);
			FoodActionPlanSnapshot snapshot = sourcePlan.CaptureSnapshot();

			Assert.That(handler.TryRestorePlan(snapshot, command, "restore#jl020", 0, out FoodActionPlan restoredPlan), Is.True);
			Assert.That(restoredPlan.Kind, Is.EqualTo(sourcePlan.Kind));
			Assert.That(restoredPlan.FoodId, Is.EqualTo(sourcePlan.FoodId));
			Assert.That(restoredPlan.StorageId, Is.EqualTo(sourcePlan.StorageId));
			Assert.That(restoredPlan.DurationTicks, Is.EqualTo(sourcePlan.DurationTicks));

			Assert.That(handler.TryRestorePlan(null, command, "restore#null", 0, out FoodActionPlan nullPlan), Is.False);
			Assert.That(nullPlan, Is.Null);
			Assert.That(handler.TryRestorePlan(new FoodActionPlanSnapshot { EquipmentIds = new string[0] }, command, "restore#unconfigured", 0, out FoodActionPlan unconfiguredPlan), Is.False);
			Assert.That(unconfiguredPlan, Is.Null);

			FoodActionPlanSnapshot missingEquipment = sourcePlan.CaptureSnapshot();
			missingEquipment.EquipmentIds = null;
			Assert.That(handler.TryRestorePlan(missingEquipment, command, "restore#equipment", 0, out FoodActionPlan missingEquipmentPlan), Is.False);
			Assert.That(missingEquipmentPlan, Is.Null);
			Assert.That(handler.TryRestorePlan(snapshot, new ActionCommand(Actor, Fridge, "slot.fridge", FoodActionHandler.EatActionId), "restore#mismatch", 0, out FoodActionPlan mismatchedPlan), Is.False);
			Assert.That(mismatchedPlan, Is.Null);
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

			FoodDefinition eaten = _kitchen.ConsumeCarried(Actor, WorldObject.NoHome);
			Assert.That(eaten.Id, Is.EqualTo("cheese"));
			Assert.That(_kitchen.ConsumeCarried(Actor, WorldObject.NoHome), Is.Null);
			Assert.That(_kitchen.TakeFood(Actor, Fridge, "cheese"), Is.EqualTo(TakeFoodStatus.NotInStock));
			Assert.That(_kitchen.TakeFood(Actor, Fridge, "ghost"), Is.EqualTo(TakeFoodStatus.UnknownFood));
		}

		[Test]
		public void StoreFoodRequiresCarriedFoodAndOnlyReturnsItWhenTheActionCompletes()
		{
			_kitchen.AddStartingStock(Fridge, StartingStock.Standard);
			CharacterRegistry characters = CreateCharacters();
			WorldObjectRegistry objects = CreateObjects(_catalog);
			ActionService service = CreateActionService(characters, objects);
			ActionCommand command = new ActionCommand(Actor, Fridge, "slot.fridge", FoodActionHandler.StoreFoodActionId);
			SubmitResult withoutFood = service.Submit(command);

			Assert.That(withoutFood.Failure, Is.EqualTo(ActionFailure.Unavailable));
			Assert.That(service.SlotOwnerOf("slot.fridge"), Is.Null);
			Assert.That(_kitchen.TakeFood(Actor, Fridge, "apple"), Is.EqualTo(TakeFoodStatus.Taken));

			SubmitResult cancelled = service.Submit(command);

			Assert.That(cancelled.Started, Is.True, cancelled.Failure.ToString());
			Assert.That(service.NotifyArrived(cancelled.Execution.ExecutionId), Is.True);
			Assert.That(service.Cancel(Actor), Is.True);
			Assert.That(_kitchen.CarriedFoodOf(Actor), Is.EqualTo("apple"));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("apple"), Is.EqualTo(1));

			CompleteAction(service, command);

			Assert.That(_kitchen.CarriedFoodOf(Actor), Is.Null);
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("apple"), Is.EqualTo(2));
		}

		[Test]
		public void WashingDishesRequiresDirtyDishesAndOnlyCleansThemWhenTheActionCompletes()
		{
			_kitchen.Pantry.StockOf(Fridge).Add("sandwich", 1);
			CharacterRegistry characters = CreateCharacters();
			WorldObjectRegistry objects = CreateObjects(_catalog);
			ActionService service = CreateActionService(characters, objects);
			ActionCommand command = new ActionCommand(Actor, "sink.kitchen", "slot.sink", FoodActionHandler.WashDishesActionId);

			Assert.That(service.Submit(command).Failure, Is.EqualTo(ActionFailure.Unavailable));
			Assert.That(_kitchen.TakeFood(Actor, Fridge, "sandwich"), Is.EqualTo(TakeFoodStatus.Taken));
			Assert.That(_kitchen.ConsumeCarried(Actor, WorldObject.NoHome).Kind, Is.EqualTo("meal"));
			Assert.That(_kitchen.HasDirtyDishes(WorldObject.NoHome), Is.True);

			KitchenService restored = new KitchenService(_catalog, _ledger, _pantry);
			Assert.That(restored.TryRestoreSnapshot(_kitchen.CaptureSnapshot(), GameEdition.Demo), Is.True);
			Assert.That(restored.HasDirtyDishes(WorldObject.NoHome), Is.True);

			SubmitResult cancelled = service.Submit(command);

			Assert.That(cancelled.Started, Is.True, cancelled.Failure.ToString());
			Assert.That(service.NotifyArrived(cancelled.Execution.ExecutionId), Is.True);
			Assert.That(service.Cancel(Actor), Is.True);
			Assert.That(_kitchen.HasDirtyDishes(WorldObject.NoHome), Is.True);

			CompleteAction(service, command);

			Assert.That(_kitchen.HasDirtyDishes(WorldObject.NoHome), Is.False);
			Assert.That(service.Submit(command).Failure, Is.EqualTo(ActionFailure.Unavailable));
		}

		[Test]
		public void DishesStayInTheHomeWhereTheMealWasEaten()
		{
			_pantry.StockOf(Fridge).Add("sandwich", 1);
			WorldObjectRegistry objects = CreateObjects(_catalog);
			objects.Register("sink.first", "sink_kitchen", new[] { "slot.sink.first" }, homeId: FirstHome);
			objects.Register("sink.second", "sink_kitchen", new[] { "slot.sink.second" }, homeId: SecondHome);
			objects.Register("counter.second", "counter_basic", new[] { "slot.counter.second" }, homeId: SecondHome);
			ActionService service = CreateActionService(CreateCharacters(), objects);
			ActionCommand washFirst = new ActionCommand(Actor, "sink.first", "slot.sink.first", FoodActionHandler.WashDishesActionId);
			ActionCommand washSecond = new ActionCommand(Actor, "sink.second", "slot.sink.second", FoodActionHandler.WashDishesActionId);

			Assert.That(_kitchen.TakeFood(Actor, Fridge, "sandwich"), Is.EqualTo(TakeFoodStatus.Taken));
			CompleteAction(service, new ActionCommand(Actor, "counter.second", "slot.counter.second", FoodActionHandler.EatActionId));

			Assert.That(_kitchen.HasDirtyDishes(FirstHome), Is.False);
			Assert.That(_kitchen.HasDirtyDishes(SecondHome), Is.True);
			Assert.That(_kitchen.HasDirtyDishes(WorldObject.NoHome), Is.False);
			Assert.That(service.Submit(washFirst).Failure, Is.EqualTo(ActionFailure.Unavailable));

			_pantry.StockOf(Fridge).Add("sandwich", 1);
			Assert.That(_kitchen.TakeFood(Actor, Fridge, "sandwich"), Is.EqualTo(TakeFoodStatus.Taken));
			Assert.That(_kitchen.ConsumeCarried(Actor, FirstHome), Is.Not.Null);
			CompleteAction(service, washSecond);

			Assert.That(_kitchen.HasDirtyDishes(FirstHome), Is.True);
			Assert.That(_kitchen.HasDirtyDishes(SecondHome), Is.False);
		}

		[Test]
		public void DirtyDishesSnapshotKeepsEveryHomeAndRejectsBrokenLists()
		{
			_pantry.StockOf(Fridge).Add("sandwich", 1);
			Assert.That(_kitchen.TakeFood(Actor, Fridge, "sandwich"), Is.EqualTo(TakeFoodStatus.Taken));
			Assert.That(_kitchen.ConsumeCarried(Actor, SecondHome), Is.Not.Null);
			KitchenServiceSnapshot snapshot = JsonUtility.FromJson<KitchenServiceSnapshot>(JsonUtility.ToJson(_kitchen.CaptureSnapshot()));
			KitchenService restored = new KitchenService(_catalog, _ledger, _pantry);

			Assert.That(restored.TryRestoreSnapshot(snapshot, GameEdition.Demo), Is.True);
			Assert.That(restored.HasDirtyDishes(SecondHome), Is.True);
			Assert.That(restored.HasDirtyDishes(FirstHome), Is.False);

			foreach (string[] broken in new[] { null, new string[] { null }, new[] { FirstHome, FirstHome } })
			{
				snapshot.DirtyHomes = broken;
				KitchenService untouched = new KitchenService(_catalog, _ledger, _pantry);
				Assert.That(untouched.TryRestoreSnapshot(snapshot, GameEdition.Demo), Is.False);
				Assert.That(untouched.HasDirtyDishes(FirstHome), Is.False);
			}
		}

		[Test]
		public void CookingUsesOnlyTheFridgeAndEquipmentOfTheSameHome()
		{
			const string firstFridge = "fridge.first";
			_pantry.Register(firstFridge);
			_kitchen.AddStartingStock(firstFridge, StartingStock.Standard);
			WorldObjectRegistry objects = new WorldObjectRegistry(_catalog);
			objects.Register(firstFridge, "fridge_basic", new[] { "slot.fridge.first" }, homeId: FirstHome);
			objects.Register("counter.first", "counter_basic", new[] { "slot.counter.first" }, homeId: FirstHome);
			objects.Register("counter.second", "counter_basic", new[] { "slot.counter.second" }, homeId: SecondHome);
			ActionService service = CreateActionService(CreateCharacters(), objects);

			Assert.That(service.Submit(new ActionCommand(Actor, "counter.second", "slot.counter.second", FoodActionHandler.CookActionId)).Failure,
				Is.EqualTo(ActionFailure.Unavailable));
			Assert.That(service.Submit(new ActionCommand(Actor, "counter.first", "slot.counter.first", FoodActionHandler.CookActionId)).Started, Is.True);
		}

		[Test]
		public void RestoreSnapshotCannotOverwriteAnExistingDirtyDishesState()
		{
			_pantry.StockOf(Fridge).Add("sandwich", 1);
			_kitchen.TakeFood(Actor, Fridge, "sandwich");
			_kitchen.ConsumeCarried(Actor, WorldObject.NoHome);
			KitchenServiceSnapshot cleanSnapshot = _kitchen.CaptureSnapshot();
			cleanSnapshot.DirtyHomes = new string[0];

			Assert.That(_kitchen.HasDirtyDishes(WorldObject.NoHome), Is.True);
			Assert.That(_kitchen.TryRestoreSnapshot(cleanSnapshot, GameEdition.Demo), Is.False);
			Assert.That(_kitchen.HasDirtyDishes(WorldObject.NoHome), Is.True);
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
		public void FoodPurchaseRequest_RejectsInvalidPayloadsAndAcceptsEmptyLegacySnapshots()
		{
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new FoodPurchaseRequest(Shop, Fridge, "bread", 0));
			Assert.Throws<System.ArgumentException>(() => new ActionCommand(
				Actor,
				Fridge,
				"slot.fridge",
				FoodActionHandler.EatActionId,
				new FoodPurchaseRequest(Shop, Fridge, "bread", 1)));

			Assert.That(FoodPurchaseRequest.TryRestoreSnapshot(new FoodPurchaseRequestSnapshot(), out FoodPurchaseRequest legacyRequest), Is.True);
			Assert.That(legacyRequest, Is.Null);
			Assert.That(FoodPurchaseRequest.TryRestoreSnapshot(
				new FoodPurchaseRequestSnapshot { SellerId = Shop, StorageId = Fridge, FoodId = "bread", Quantity = 0 },
				out FoodPurchaseRequest invalidRequest), Is.False);
			Assert.That(invalidRequest, Is.Null);
		}

		[Test]
		public void ActionService_PurchaseCookingTakingAndEatingShareOneLifecycle()
		{
			CharacterRegistry characters = CreateCharacters();
			characters.Get(Actor).State.SetHome(FirstHome);
			WorldObjectRegistry objects = CreateObjects(_catalog, FirstHome);
			objects.Register("market.counter", "counter_basic", new[] { "slot.market" });
			ActionService service = CreateActionService(characters, objects);
			FoodPurchaseRequest breadOrder = new FoodPurchaseRequest(Shop, Fridge, "bread", 1);
			ActionCommand breadPurchase = new ActionCommand(Actor, "market.counter", "slot.market", FoodActionHandler.BuyFoodActionId, breadOrder);
			ActionCommand unaffordablePurchase = new ActionCommand(
				Actor,
				"market.counter",
				"slot.market",
				FoodActionHandler.BuyFoodActionId,
				new FoodPurchaseRequest(Shop, Fridge, "bread", int.MaxValue));

			Assert.That(service.Validate(unaffordablePurchase), Is.EqualTo(ActionFailure.Unavailable));
			SubmitResult cancelled = service.Submit(breadPurchase);

			Assert.That(cancelled.Started, Is.True);
			Assert.That(_ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(500m)));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("bread"), Is.Zero);
			Assert.That(service.Cancel(Actor), Is.True);
			Assert.That(_ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(500m)));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("bread"), Is.Zero);

			CompleteAction(service, breadPurchase);
			CompleteAction(service, new ActionCommand(Actor, "counter.1", "slot.counter", FoodActionHandler.CookActionId));

			Assert.That(_pantry.StockOf(Fridge).QuantityOf("bread"), Is.Zero);
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("cheese"), Is.Zero);
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("sandwich_pack"), Is.EqualTo(3));

			CompleteAction(service, new ActionCommand(Actor, Fridge, "slot.fridge", FoodActionHandler.TakeFoodActionId));
			Assert.That(_kitchen.CarriedFoodOf(Actor), Is.EqualTo("sandwich_pack"));
			CompleteAction(service, new ActionCommand(Actor, Fridge, "slot.fridge", FoodActionHandler.EatActionId));

			Assert.That(_kitchen.CarriedFoodOf(Actor), Is.Null);
			Assert.That(_ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(494m)));
			Assert.That(_ledger.IsConsistent(), Is.True);
		}

		[Test]
		public void ActionService_MarketPurchaseWithoutHomeFridgeDoesNotChargeOrStock()
		{
			CharacterRegistry characters = CreateCharacters();
			characters.Get(Actor).State.SetHome(FirstHome);
			WorldObjectRegistry objects = CreateObjects(_catalog, FirstHome);
			objects.Register("market.counter", "counter_basic", new[] { "slot.market" });
			objects.Remove(Fridge);
			ActionService service = CreateActionService(characters, objects);
			ActionCommand order = new ActionCommand(
				Actor,
				"market.counter",
				"slot.market",
				FoodActionHandler.BuyFoodActionId,
				new FoodPurchaseRequest(Shop, Fridge, "bread", 1));
			Money balance = _ledger.BalanceOf(Player);

			Assert.That(service.Validate(order), Is.EqualTo(ActionFailure.Unavailable));
			Assert.That(service.Submit(order).Started, Is.False);
			Assert.That(_ledger.BalanceOf(Player), Is.EqualTo(balance));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("bread"), Is.Zero);
		}

		[Test]
		public void ActionService_MarketPurchaseCannotUseAnotherHouseholdsFridge()
		{
			CharacterRegistry characters = CreateCharacters();
			characters.Get(Actor).State.SetHome(FirstHome);
			WorldObjectRegistry objects = CreateObjects(_catalog, "home.other");
			objects.Register("market.counter", "counter_basic", new[] { "slot.market" });
			ActionService service = CreateActionService(characters, objects);
			ActionCommand order = new ActionCommand(
				Actor,
				"market.counter",
				"slot.market",
				FoodActionHandler.BuyFoodActionId,
				new FoodPurchaseRequest(Shop, Fridge, "bread", 1));

			Assert.That(service.Validate(order), Is.EqualTo(ActionFailure.Unavailable));
			Assert.That(_ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(500m)));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("bread"), Is.Zero);
		}

		[Test]
		public void PurchaseRequest_SurvivesActiveActionAndQueueSnapshots()
		{
			CharacterRegistry characters = CreateCharacters();
			WorldObjectRegistry objects = CreateObjects(_catalog);
			ActionService service = CreateActionService(characters, objects);
			ActionCommand command = new ActionCommand(
				Actor,
				Fridge,
				"slot.fridge",
				FoodActionHandler.BuyFoodActionId,
				new FoodPurchaseRequest(Shop, Fridge, "bread", 2));
			SubmitResult started = service.Submit(command);
			ActionService restoredService = CreateActionService(characters, objects);
			ActionServiceSnapshot actionSnapshot = JsonUtility.FromJson<ActionServiceSnapshot>(JsonUtility.ToJson(service.CaptureSnapshot()));

			Assert.That(started.Started, Is.True);
			Assert.That(restoredService.TryRestoreSnapshot(actionSnapshot), Is.True);
			ActionExecution restoredExecution = restoredService.CurrentOf(Actor);
			AssertPurchaseRequest(restoredExecution.Command.PurchaseRequest);
			Assert.That(service.Cancel(Actor), Is.True);
			Assert.That(restoredService.NotifyArrived(restoredExecution.ExecutionId), Is.True);
			restoredService.Advance(restoredExecution.DurationTicks);

			Assert.That(restoredExecution.Outcome, Is.EqualTo(ActionOutcome.Completed));
			Assert.That(restoredService.NotifyArrived(restoredExecution.ExecutionId), Is.False);
			Assert.That(_ledger.BalanceOf(Player), Is.EqualTo(Money.FromUnits(488m)));
			Assert.That(_pantry.StockOf(Fridge).QuantityOf("bread"), Is.EqualTo(2));

			ActionQueueService queue = new ActionQueueService(service, characters, queued => objects.Contains(queued.TargetId), 0);
			Assert.That(queue.Enqueue(command).Accepted, Is.True);
			ActionQueueService restoredQueue = new ActionQueueService(service, characters, queued => objects.Contains(queued.TargetId), 0);
			ActionQueueSnapshot queueSnapshot = JsonUtility.FromJson<ActionQueueSnapshot>(JsonUtility.ToJson(queue.CaptureSnapshot()));

			Assert.That(restoredQueue.TryRestoreSnapshot(queueSnapshot), Is.True);
			AssertPurchaseRequest(restoredQueue.QueueOf(Actor)[0].Command.PurchaseRequest);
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
		public void KitchenService_CancelAllActiveRunsCancelsAndReleasesReservedIngredients()
		{
			_kitchen.AddStartingStock(Fridge, StartingStock.Standard);
			_kitchen.AddStartingStock(Fridge, StartingStock.Standard);
			CookStartResult first = _kitchen.BeginCook("cancel.1", "make_sandwich", Fridge, 0, new[] { "counter_basic" }, GameEdition.Demo);
			CookStartResult second = _kitchen.BeginCook("cancel.2", "make_sandwich", Fridge, 0, new[] { "counter_basic" }, GameEdition.Demo);

			Assert.That(first.Started, Is.True);
			Assert.That(second.Started, Is.True);
			Assert.That(_kitchen.AvailableOf(Fridge, "bread"), Is.Zero);
			Assert.Throws<System.ArgumentNullException>(() => _kitchen.CancelCook(null));

			_kitchen.CancelAllActiveRuns();

			Assert.That(first.Run.State, Is.EqualTo(CookingRunState.Cancelled));
			Assert.That(second.Run.State, Is.EqualTo(CookingRunState.Cancelled));
			Assert.That(_kitchen.TryGetActiveRun(first.Run.RunId, out CookingRun _), Is.False);
			Assert.That(_kitchen.TryGetActiveRun(second.Run.RunId, out CookingRun _), Is.False);
			Assert.That(_kitchen.AvailableOf(Fridge, "bread"), Is.EqualTo(2));
			_kitchen.CancelAllActiveRuns();
			Assert.That(_kitchen.AvailableOf(Fridge, "bread"), Is.EqualTo(2));
		}

		[Test]
		public void KitchenService_PutBackDishesAndCookChecksReflectCurrentState()
		{
			Assert.That(_kitchen.CanPutBackCarried(Actor, Fridge), Is.False);
			Assert.That(_kitchen.TakeFood(Actor, Fridge, "apple"), Is.EqualTo(TakeFoodStatus.NotInStock));
			_pantry.StockOf(Fridge).Add("apple", 1);
			Assert.That(_kitchen.TakeFood(Actor, Fridge, "apple"), Is.EqualTo(TakeFoodStatus.Taken));
			Assert.That(_kitchen.CanPutBackCarried(Actor, Fridge), Is.True);
			Assert.That(_kitchen.CanPutBackCarried(Actor, "missing.storage"), Is.False);
			Assert.That(_kitchen.PutBackCarried(Actor, Fridge), Is.EqualTo(PutBackStatus.PutBack));
			Assert.That(_kitchen.CanPutBackCarried(Actor, Fridge), Is.False);

			Assert.That(_kitchen.WashDishes(WorldObject.NoHome), Is.False);
			_pantry.StockOf(Fridge).Add("sandwich", 1);
			Assert.That(_kitchen.TakeFood(Actor, Fridge, "sandwich"), Is.EqualTo(TakeFoodStatus.Taken));
			Assert.That(_kitchen.ConsumeCarried(Actor, WorldObject.NoHome), Is.Not.Null);
			Assert.That(_kitchen.WashDishes(WorldObject.NoHome), Is.True);
			Assert.That(_kitchen.WashDishes(WorldObject.NoHome), Is.False);

			_kitchen.AddStartingStock(Fridge, StartingStock.Standard);
			Assert.That(_kitchen.CanBeginCook("make_sandwich", Fridge, 0, new[] { "counter_basic" }, GameEdition.Demo), Is.EqualTo(CookFailure.None));
			Assert.That(_kitchen.CanBeginCook("missing_recipe", Fridge, 0, new string[0], GameEdition.Demo), Is.EqualTo(CookFailure.UnknownRecipe));
			Assert.That(_kitchen.CanBeginCook("make_sandwich", "missing.storage", 0, new[] { "counter_basic" }, GameEdition.Demo), Is.EqualTo(CookFailure.UnknownStorage));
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

		[Test]
		public void FoodStock_HasAllMatchesEveryRequestedQuantity()
		{
			FoodStock stock = new FoodStock();
			stock.Add("bread", 2);
			stock.Add("cheese", 1);

			Assert.That(stock.HasAll(new[]
			{
				new KeyValuePair<string, int>("bread", 2),
				new KeyValuePair<string, int>("cheese", 1)
			}), Is.True);
			Assert.That(stock.HasAll(new[] { new KeyValuePair<string, int>("bread", 3) }), Is.False);
			Assert.That(stock.HasAll(new[] { new KeyValuePair<string, int>("missing", 1) }), Is.False);
			Assert.That(stock.HasAll(new KeyValuePair<string, int>[0]), Is.True);
		}

		private BuyStatus Buy(string id, string foodId, int quantity)
		{
			return _kitchen.Buy(id, Player, Shop, Fridge, foodId, quantity, Now, GameEdition.Demo);
		}

		private ActionService CreateActionService(CharacterRegistry characters, WorldObjectRegistry objects)
		{
			FoodActionHandler foodActionHandler = new FoodActionHandler(_catalog, _kitchen, characters, objects, GameEdition.Demo, () => Now);

			return new ActionService(
				_catalog,
				characters,
				objects,
				GameEdition.Demo,
				ActionService.DefaultApproachTimeoutTicks,
				foodActionHandler.EffectValueOf,
				foodActionHandler,
				_ledger);
		}

		private static CharacterRegistry CreateCharacters()
		{
			CharacterRegistry characters = new CharacterRegistry(ActionTestWorld.Rules());
			characters.Register(Actor, CharacterControl.Player, Player);

			return characters;
		}

		private static WorldObjectRegistry CreateObjects(GameDataCatalog catalog, string fridgeHomeId = WorldObject.NoHome)
		{
			WorldObjectRegistry objects = new WorldObjectRegistry(catalog);
			objects.Register(Fridge, "fridge_basic", new[] { "slot.fridge" }, homeId: fridgeHomeId);
			objects.Register("counter.1", "counter_basic", new[] { "slot.counter" }, homeId: fridgeHomeId);
			objects.Register("sink.kitchen", "sink_kitchen", new[] { "slot.sink" });

			return objects;
		}

		private static void CompleteAction(ActionService service, ActionCommand command)
		{
			SubmitResult result = service.Submit(command);

			Assert.That(result.Started, Is.True, result.Failure.ToString());
			Assert.That(service.NotifyArrived(result.Execution.ExecutionId), Is.True);
			service.Advance(result.Execution.DurationTicks);
			Assert.That(result.Execution.Outcome, Is.EqualTo(ActionOutcome.Completed));
		}

		private static void AssertPurchaseRequest(FoodPurchaseRequest request)
		{
			Assert.That(request.SellerId, Is.EqualTo(Shop));
			Assert.That(request.StorageId, Is.EqualTo(Fridge));
			Assert.That(request.FoodId, Is.EqualTo("bread"));
			Assert.That(request.Quantity, Is.EqualTo(2));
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
				new ItemDefinition("fridge_basic", "kitchen", 20000, 1, 0, 1m, 1m, "floor", new[] { FoodActionHandler.TakeFoodActionId, FoodActionHandler.StoreFoodActionId }, EditionAvailability.AllEditions),
				new ItemDefinition("counter_basic", "kitchen", 10000, 1, 0, 1m, 1m, "floor", new[] { FoodActionHandler.PrepareFoodActionId }, EditionAvailability.AllEditions),
				new ItemDefinition("stove_basic", "kitchen", 20000, 1, 0, 1m, 1m, "floor", new[] { FoodActionHandler.CookActionId }, EditionAvailability.AllEditions),
				new ItemDefinition("sink_kitchen", "kitchen", 8000, 1, 0, 1m, 1m, "floor", new[] { FoodActionHandler.WashDishesActionId }, EditionAvailability.AllEditions)
			};
			ActionDefinition[] actions =
			{
				FoodActionHandler.CreateBuyFoodActionDefinition(),
				new ActionDefinition(FoodActionHandler.TakeFoodActionId, 1, "none", "", "", "none", "fridge", "interact", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(FoodActionHandler.EatActionId, 1, "none", "", "", "none", "food", "eat", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(FoodActionHandler.StoreFoodActionId, 1, "none", "", "", "none", "fridge", "interact", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(FoodActionHandler.WashDishesActionId, 1, "none", "", "", "none", "sink", "interact", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(FoodActionHandler.PrepareFoodActionId, 1, "none", "", "", "none", "counter", "interact", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(FoodActionHandler.CookActionId, 1, "none", "", "", "none", "counter", "cook", EditionAvailability.AllEditions, ContentStatus.Implemented)
			};

			return new GameDataCatalog(items, food, recipes, actions, new ParameterDefinition[0]);
		}

		private static GameDataCatalog CreateCatalogWithRecipeMinutes(decimal minutes)
		{
			FoodDefinition bread = new FoodDefinition("bread", "ingredient", 100, 1m, 1m, EditionAvailability.AllEditions);
			FoodDefinition meal = new FoodDefinition("meal", "meal", 200, 10m, 1m, EditionAvailability.AllEditions);
			RecipeDefinition recipe = new RecipeDefinition(
				"recipe.test",
				new[] { new RecipeIngredient("bread", 1) },
				new[] { new RecipeIngredient("meal", 1) },
				0,
				minutes,
				new string[0],
				EditionAvailability.AllEditions,
				ContentStatus.Implemented);

			return new GameDataCatalog(
				new ItemDefinition[0],
				new[] { bread, meal },
				new[] { recipe },
				new ActionDefinition[0],
				new ParameterDefinition[0]);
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
