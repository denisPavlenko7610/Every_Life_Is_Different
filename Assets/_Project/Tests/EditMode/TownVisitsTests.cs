using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Application.World;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class TownVisitsTests
	{
		private const string Player = "actor.a";
		private const string City = "town_test";
		private const string HomeDwelling = "town_test.h01.home";
		private const string HomeEntrance = "town_test.h01.entrance_home";
		private const string NeighbourEntrance = "town_test.h02.entrance_home";
		private const string ParkPlace = "town_test.park.place";
		private const string ParkEntrance = "town_test.park.entrance_n";
		private const string CafePlace = "town_test.cafe.place";
		private const string CafeEntrance = "town_test.cafe.entrance_w";

		private GameSession _session;
		private TownVisits _visits;

		[SetUp]
		public void StartTown()
		{
			GameSessionSettings settings = new GameSessionSettings(Player, "account." + Player, 8, GameEdition.Full, 60);
			_session = GameSession.StartNew(settings, Catalog());
			_visits = new TownVisits(_session, CityOf(), Entrances(), HomeDwelling);
		}

		[TearDown]
		public void Dispose()
		{
			_session.Dispose();
		}

		[Test]
		public void HomeAndPublicPlacesAreReachableWhilePrivateAndClosedLotsAreNot()
		{
			Assert.AreEqual(HomeEntrance, _visits.DestinationFor(Lot("h01")).Id);
			Assert.AreEqual(ParkEntrance, _visits.DestinationFor(Lot("park")).Id);
			Assert.IsNull(_visits.DestinationFor(Lot("h02")));
			Assert.IsNull(_visits.DestinationFor(Lot("cafe")));
			Assert.IsTrue(_visits.IsHome(Lot("h01")));
			Assert.IsFalse(_visits.IsHome(Lot("h02")));
		}

		[Test]
		public void VisitQueuesTheEntranceThroughTheSharedQueueWithoutMovingTheActor()
		{
			WorldPosition before = _session.Characters.Get(Player).State.Position;

			EnqueueResult result = _visits.Visit(ParkPlace, ParkEntrance);

			Assert.AreEqual(ActionFailure.None, result.Failure);
			IReadOnlyList<QueuedAction> queue = _session.Queue.QueueOf(Player);
			Assert.AreEqual(1, queue.Count);
			Assert.AreEqual(ParkEntrance, queue[0].Command.TargetId);
			Assert.AreEqual(TownVisits.ActionId, queue[0].Command.ActionId);
			Assert.AreEqual(before, _session.Characters.Get(Player).State.Position);
			Assert.IsTrue(_session.Actions.IsContentAvailable(TownVisits.ActionId));
		}

		[Test]
		public void RestoredSessionKeepsItsEntrancesAndCanBeVisitedAgain()
		{
			SaveMetadata metadata = new SaveMetadata(_session.Settings.Seed, "generator", "content", "build", "life", "Life");
			GameSessionSnapshot snapshot = _session.CaptureSnapshot(metadata);
			Assert.IsTrue(GameSession.TryCreateFromSnapshot(Catalog(), snapshot, out GameSession restored));

			using (restored)
			{
				TownVisits visits = new TownVisits(restored, CityOf(), Entrances(), HomeDwelling);

				Assert.AreEqual(ActionFailure.None, visits.Visit(ParkPlace, ParkEntrance).Failure);
				Assert.AreEqual(ActionFailure.Unavailable, visits.Visit(CafePlace, CafeEntrance).Failure);
			}
		}

		[Test]
		public void PrivateClosedMismatchedAndUnknownVisitsAreRefusedWithoutQueueing()
		{
			Assert.AreEqual(ActionFailure.Unavailable, _visits.Visit("town_test.h02.home", NeighbourEntrance).Failure);
			Assert.AreEqual(ActionFailure.Unavailable, _visits.Visit(CafePlace, CafeEntrance).Failure);
			Assert.AreEqual(ActionFailure.UnknownTarget, _visits.Visit(ParkPlace, HomeEntrance).Failure);
			Assert.AreEqual(ActionFailure.UnknownTarget, _visits.Visit(ParkPlace, "town_test.park.missing").Failure);
			Assert.IsEmpty(_session.Queue.QueueOf(Player));
		}

		[Test]
		public void OnlyTheHomeListsTheKnownPlayerAsResident()
		{
			Assert.AreEqual(Player, _visits.KnownResidentsOf(Lot("h01"))[0].Id);
			Assert.IsEmpty(_visits.KnownResidentsOf(Lot("h02")));
			Assert.IsEmpty(_visits.KnownResidentsOf(Lot("park")));
		}

		[Test]
		public void TargetLabelKeyReturnsHomeAndLotLabelsOrNullWhenMissing()
		{
			Assert.That(_visits.TargetLabelKey(HomeEntrance), Is.EqualTo("home.current"));
			Assert.That(_visits.TargetLabelKey(ParkEntrance), Is.EqualTo("map.place.park"));
			Assert.That(_visits.TargetLabelKey("town_test.missing.entrance"), Is.Null);
		}

		[Test]
		public void RemovedLotAndDisposedSessionStopOfferingVisits()
		{
			_visits.RemoveLot("town_test.park");

			Assert.IsNull(_visits.DestinationFor(Lot("park")));
			Assert.IsFalse(_session.Objects.Contains(ParkEntrance));

			_session.Dispose();

			Assert.IsNull(_visits.DestinationFor(Lot("h01")));
			Assert.AreEqual(ActionFailure.Unavailable, _visits.Visit(HomeDwelling, HomeEntrance).Failure);
			Assert.IsEmpty(_visits.KnownResidentsOf(Lot("h01")));
		}

		private LotDefinition Lot(string id)
		{
			foreach (LotDefinition lot in _visits.City.Lots)
			{
				if (lot.Id == City + "." + id)
				{
					return lot;
				}
			}

			return null;
		}

		private static CityDefinition CityOf()
		{
			return new CityDefinition(City, 1, new TownBounds(-100, 100, -100, 100), new[]
			{
				new LotDefinition(City, "h01", "a", new TownBounds(-60, -40, 40, 60), null,
					new[] { new DwellingDefinition(City + ".h01", "home", "studio_basic", EditionAvailability.AllEditions) }),
				new LotDefinition(City, "h02", "b", new TownBounds(-30, -10, 40, 60), null,
					new[] { new DwellingDefinition(City + ".h02", "home", "studio_basic", EditionAvailability.AllEditions) }),
				new LotDefinition(City, "park", "park", new TownBounds(-10, 10, -10, 10), "place", new DwellingDefinition[0], "map.place.park"),
				new LotDefinition(City, "cafe", "cafe", new TownBounds(40, 60, -10, 10), "place", new DwellingDefinition[0], "map.place.cafe")
			});
		}

		private static IEnumerable<TownEntrance> Entrances()
		{
			return new[]
			{
				new TownEntrance(City + ".h01", "entrance_home", HomeDwelling, HomeDwelling, false, new WorldPosition(-50f, 0f, 38f)),
				new TownEntrance(City + ".h02", "entrance_home", "town_test.h02.home", "town_test.h02.home", false, new WorldPosition(-20f, 0f, 38f)),
				new TownEntrance(City + ".park", "entrance_n", ParkPlace, null, true, new WorldPosition(0f, 0f, 12f)),
				new TownEntrance(City + ".cafe", "entrance_w", CafePlace, null, false, new WorldPosition(38f, 0f, 0f))
			};
		}

		private static GameDataCatalog Catalog()
		{
			List<ParameterDefinition> parameters = new List<ParameterDefinition>();

			foreach (string key in new[] { "hunger_decay", "energy_decay", "hygiene_decay", "social_decay", "fun_decay" })
			{
				parameters.Add(Need(key, 2m));
			}

			parameters.Add(Need("warning_threshold", 30m));
			parameters.Add(Need("critical_threshold", 15m));
			parameters.Add(Need("initial_value", 75m));
			parameters.Add(new ParameterDefinition("economy", "minor_units_per_unit", 100m, "minor_units/unit", "PROPOSED_NOT_MEASURED", "int", null, null, "both", "legacy_contract"));
			parameters.Add(new ParameterDefinition("economy", "start_cash", 500m, "units", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "legacy_contract"));

			return new GameDataCatalog(new[] { TownVisits.EntranceItem() }, new FoodDefinition[0], new RecipeDefinition[0],
				new[] { TownVisits.VisitAction() }, parameters);
		}

		private static ParameterDefinition Need(string key, decimal value)
		{
			return new ParameterDefinition("needs", key, value, "points", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "legacy_contract");
		}
	}
}
