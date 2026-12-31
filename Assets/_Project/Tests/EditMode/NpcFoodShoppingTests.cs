using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.AI;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Housing;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.World;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class NpcFoodShoppingTests
	{
		private const string PlayerId = "actor.player";
		private const string PlayerAccountId = "account.actor.player";
		private const string FirstNpcId = "actor.npc.a";
		private const string SecondNpcId = "actor.npc.b";
		private const string HomeId = "home.npc";
		private const string FridgeId = "home.npc.fridge";
		private const string ShopId = "shop.counter";
		private const string BedId = "home.npc.bed";
		private const long Seed = 41;
		private const int DailyIncomeUnits = 35;

		[Test]
		public void EmptyFridge_SendsOneResidentToTheShopAndPaysThroughTheLedger()
		{
			using (GameSession session = CreateSession())
			{
				Money before = session.Ledger.BalanceOf(AccountOf(session, FirstNpcId));
				session.Queue.Advance(1);

				ActionExecution shopping = session.Actions.CurrentOf(FirstNpcId);
				Assert.That(shopping.Command.ActionId, Is.EqualTo(FoodPurchaseRequest.ActionId));
				Assert.That(shopping.Command.TargetId, Is.EqualTo(ShopId));
				Assert.That(shopping.Command.PurchaseRequest.StorageId, Is.EqualTo(FridgeId));
				Assert.That(session.Actions.CurrentOf(SecondNpcId)?.Command.ActionId, Is.Not.EqualTo(FoodPurchaseRequest.ActionId));

				FoodPurchaseRequest request = shopping.Command.PurchaseRequest;
				Assert.That(session.Actions.NotifyArrived(shopping.ExecutionId), Is.True);
				session.Actions.Advance(1);

				Assert.That(session.Pantry.StockOf(FridgeId).QuantityOf(request.FoodId), Is.EqualTo(request.Quantity));
				Assert.That(session.Ledger.BalanceOf(AccountOf(session, FirstNpcId)), Is.LessThan(before));
				Assert.That(session.Ledger.FindTransaction(shopping.ExecutionId), Is.Not.Null);
				Assert.That(session.Ledger.IsConsistent(), Is.True);
			}
		}

		[Test]
		public void StockedFridge_DoesNotSendAnyoneToTheShop()
		{
			using (GameSession session = CreateSession())
			{
				session.Kitchen.AddStartingStock(FridgeId, new[] { new KeyValuePair<string, int>("sandwich", 3) });

				UtilityDecision decision = session.UtilityPlanner.Choose(FirstNpcId, session.Clock.Tick);

				foreach (UtilityCandidateEvaluation candidate in decision.Candidates)
				{
					Assert.That(candidate.Command.ActionId, Is.Not.EqualTo(FoodPurchaseRequest.ActionId));
				}
			}
		}

		[Test]
		public void SaveDuringTheTrip_ContinuesTheSamePurchase()
		{
			using (GameSession session = CreateSession())
			{
				session.Queue.Advance(1);
				ActionExecution shopping = session.Actions.CurrentOf(FirstNpcId);
				SaveMetadata metadata = new SaveMetadata(Seed, "generator", "content", "build", "save.shopping", "Shopping");
				GameSessionSnapshot snapshot = JsonUtility.FromJson<GameSessionSnapshot>(JsonUtility.ToJson(session.CaptureSnapshot(metadata)));

				Assert.That(GameSession.TryCreateFromSnapshot(session.Catalog, snapshot, out GameSession restored), Is.True);

				using (restored)
				{
					ActionExecution resumed = restored.Actions.CurrentOf(FirstNpcId);
					Assert.That(resumed.ExecutionId, Is.EqualTo(shopping.ExecutionId));
					Assert.That(resumed.Command.PurchaseRequest.Matches(shopping.Command.PurchaseRequest), Is.True);
					Assert.That(restored.UtilityPlanner.TryGetLastDecision(FirstNpcId, out UtilityDecision decision), Is.True);
					Assert.That(decision.Command.PurchaseRequest.Matches(shopping.Command.PurchaseRequest), Is.True);
				}
			}
		}

		[Test]
		public void DailyIncome_IsPaidOncePerDayAndOnlyBelowTheStartingBalance()
		{
			using (GameSession session = CreateSession())
			{
				string accountId = AccountOf(session, FirstNpcId);
				Money price = Money.FromUnits(100m);
				session.Ledger.Post(new Transaction("test.spend", Party.ForAccount(accountId), Party.ForExternal("external.test"), price, "test", 0, "test"));
				Money before = session.Ledger.BalanceOf(accountId);
				string otherAccountId = AccountOf(session, SecondNpcId);
				Money otherBefore = session.Ledger.BalanceOf(otherAccountId);
				DailyIncome income = new DailyIncome(session.Ledger, session.Characters, EconomyRules.FromCatalog(session.Catalog));

				income.Pay(1440);
				income.Pay(1440);

				Assert.That(session.Ledger.BalanceOf(accountId), Is.EqualTo(before + Money.FromUnits(DailyIncomeUnits)));
				Assert.That(session.Ledger.BalanceOf(otherAccountId), Is.EqualTo(otherBefore));
			}
		}

		[TestCase(80, -1)]
		[TestCase(25, 0)]
		public void Nap_IsSuppressedUntilTheActorIsTired(int energy, int expectedPressure)
		{
			using (GameSession session = CreateSession())
			{
				Character actor = session.Characters.Get(FirstNpcId);
				actor.Needs.SetPoints(NeedKind.Energy, energy);

				decimal pressure = NpcRoutineSchedule.Score(actor, "nap", ActionEffectParser.Parse("energy:+12"), session.Clock.Tick);

				Assert.That(pressure, Is.EqualTo((decimal)expectedPressure));
			}
		}

		private static string AccountOf(GameSession session, string actorId)
		{
			return session.Characters.Get(actorId).AccountId;
		}

		private static GameSession CreateSession()
		{
			GameSessionSettings settings = new GameSessionSettings(
				PlayerId,
				PlayerAccountId,
				10,
				GameEdition.Full,
				60,
				Seed,
				new[] { FirstNpcId, SecondNpcId },
				new NpcUtilityWeights(1m, 0m, 1m, 0.15m, 0m, 0m, 0.05m, 0.15m, 0m));
			GameSession session = GameSession.StartNew(settings, CreateCatalog(), new[] { Person(PlayerId), Person(FirstNpcId), Person(SecondNpcId) });
			session.Characters.Get(FirstNpcId).State.SetHome(HomeId);
			session.Characters.Get(SecondNpcId).State.SetHome(HomeId);
			session.Homes.Register(HomeId, AccountOf(session, FirstNpcId), new HomePlan(100, 100));
			session.Objects.Register(FridgeId, "fridge_basic", new[] { FridgeId + ".slot" }, WorldObjectAccess.Accessible, homeId: HomeId);
			session.Objects.Register(ShopId, "counter_basic", new[] { ShopId + ".slot" });
			session.Pantry.Register(FridgeId);

			return session;
		}

		private static GameDataCatalog CreateCatalog()
		{
			ItemDefinition[] items =
			{
				Item("fridge_basic"),
				Item("counter_basic")
			};
			FoodDefinition[] food =
			{
				new FoodDefinition("sandwich", "meal", 1800, 35m, null, EditionAvailability.AllEditions),
				new FoodDefinition("potato_meal", "meal", 1600, 40m, null, EditionAvailability.AllEditions)
			};
			List<ParameterDefinition> parameters = new List<ParameterDefinition>
			{
				Parameter("needs", "hunger_decay", 3m),
				Parameter("needs", "energy_decay", 4m),
				Parameter("needs", "hygiene_decay", 2.5m),
				Parameter("needs", "social_decay", 2m),
				Parameter("needs", "fun_decay", 2.5m),
				Parameter("needs", "warning_threshold", 30m),
				Parameter("needs", "critical_threshold", 15m),
				Parameter("needs", "initial_value", 75m),
				Parameter("economy", "minor_units_per_unit", 100m),
				Parameter("economy", "start_cash", 500m),
				Parameter("economy", "food_target_high", DailyIncomeUnits)
			};

			return new GameDataCatalog(items, food, new RecipeDefinition[0], new[] { FoodActionHandler.CreateBuyFoodActionDefinition() }, parameters);
		}

		private static ItemDefinition Item(string id)
		{
			return new ItemDefinition(id, "furniture", 0, 1, 0, 1m, 1m, "floor", new string[0], EditionAvailability.AllEditions);
		}

		private static ParameterDefinition Parameter(string system, string key, decimal value)
		{
			return new ParameterDefinition(system, key, value, "units", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "test_fixture");
		}

		private static CharacterDefinition Person(string id)
		{
			return new CharacterDefinition(id, id, CharacterDefinition.UnassignedAppearanceId, new string[0], new string[0], new string[0]);
		}
	}
}
