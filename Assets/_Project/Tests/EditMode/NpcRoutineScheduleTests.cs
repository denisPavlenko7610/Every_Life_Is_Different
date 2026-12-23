using System;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Application.Session;
using LifeSim.Gameplay.AI;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Gameplay.World;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class NpcRoutineScheduleTests
	{
		private const string PlayerId = "actor.routine.player";
		private const string PlayerAccountId = "account.routine.player";
		private const string NpcId = "actor.routine.npc";
		private const string BedObjectId = "object.routine.bed";
		private const string MealObjectId = "object.routine.meal";
		private const string ShowerObjectId = "object.routine.shower";
		private const string LeisureObjectId = "object.routine.leisure";
		private const string BedSlotId = "slot.routine.bed";
		private const string MealSlotId = "slot.routine.meal";
		private const string ShowerSlotId = "slot.routine.shower";
		private const string LeisureSlotId = "slot.routine.leisure";
		private const int DaysToSimulate = 7;
		private const int FramesPerGameDayAtFastestSpeed = 576;

		[Test]
		public void Score_RejectsNullActor()
		{
			Assert.Throws<ArgumentNullException>(() => NpcRoutineSchedule.Score(null, "sleep", null, 0));
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void Score_RejectsEmptyActionId(string actionId)
		{
			using (GameSession session = CreateSession(12, new string[0]))
			{
				Character npc = session.Characters.Get(NpcId);

				Assert.Throws<ArgumentException>(() => NpcRoutineSchedule.Score(npc, actionId, null, 0));
			}
		}

		[Test]
		public void Score_RejectsNegativeCurrentTick()
		{
			using (GameSession session = CreateSession(12, new string[0]))
			{
				Character npc = session.Characters.Get(NpcId);

				Assert.Throws<ArgumentOutOfRangeException>(() => NpcRoutineSchedule.Score(npc, "sleep", null, -1));
			}
		}

		[Test]
		public void Score_IncludesSleepWindowStartAndExcludesItsEnd()
		{
			using (GameSession session = CreateSession(12, new string[0]))
			{
				Character npc = session.Characters.Get(NpcId);
				npc.Needs.SetPoints(NeedKind.Energy, 60m);
				ActionEffect[] effects = { new ActionEffect(ActionEffectKind.Need, NeedKind.Energy, 1m) };

				Assert.That(NpcRoutineSchedule.Score(npc, "sleep", effects, 22 * GameCalendar.MinutesPerHour), Is.EqualTo(1m));
				Assert.That(NpcRoutineSchedule.Score(npc, "sleep", effects, 6 * GameCalendar.MinutesPerHour), Is.EqualTo(-1m));
			}
		}

		[Test]
		public void Choose_PrioritizesSleepDuringNightWindow()
		{
			using (GameSession session = CreateSession(22, new[] { "reliable" }))
			{
				Character npc = session.Characters.Get(NpcId);
				npc.Needs.SetPoints(NeedKind.Energy, 80m);
				npc.Needs.SetPoints(NeedKind.Fun, 10m);

				UtilityDecision decision = session.UtilityPlanner.Choose(NpcId, session.Clock.Tick);

				Assert.That(decision.HasAction, Is.True);
				Assert.That(decision.Command.ActionId, Is.EqualTo("sleep"));
				Assert.That(decision.Candidates.Single(candidate => candidate.Command.ActionId == "sleep").SchedulePressure, Is.GreaterThan(0m));
			}
		}

		[Test]
		public void Choose_PrefersMealsInWindowsAndSuppressesRoutineMealsOutsideThem()
		{
			using (GameSession session = CreateSession(12, new string[0]))
			{
				session.Characters.Get(NpcId).Needs.SetPoints(NeedKind.Hunger, 60m);

				UtilityDecision decision = session.UtilityPlanner.Choose(NpcId, session.Clock.Tick);

				Assert.That(decision.Candidates.Single(candidate => candidate.Command.ActionId == "meal").SchedulePressure, Is.GreaterThan(0m));
			}

			using (GameSession session = CreateSession(10, new string[0]))
			{
				session.Characters.Get(NpcId).Needs.SetPoints(NeedKind.Hunger, 60m);

				UtilityDecision decision = session.UtilityPlanner.Choose(NpcId, session.Clock.Tick);

				Assert.That(decision.Candidates.Single(candidate => candidate.Command.ActionId == "meal").SchedulePressure, Is.LessThan(0m));
			}
		}

		[Test]
		public void Choose_ReliableTraitIncreasesScheduledActionTraitBias()
		{
			using (GameSession reliableSession = CreateSession(22, new[] { "reliable" }))
			using (GameSession otherSession = CreateSession(22, new string[0]))
			{
				reliableSession.Characters.Get(NpcId).Needs.SetPoints(NeedKind.Energy, 80m);
				otherSession.Characters.Get(NpcId).Needs.SetPoints(NeedKind.Energy, 80m);

				UtilityCandidateEvaluation reliableSleep = reliableSession.UtilityPlanner.Choose(NpcId, reliableSession.Clock.Tick)
					.Candidates.Single(candidate => candidate.Command.ActionId == "sleep");
				UtilityCandidateEvaluation otherSleep = otherSession.UtilityPlanner.Choose(NpcId, otherSession.Clock.Tick)
					.Candidates.Single(candidate => candidate.Command.ActionId == "sleep");

				Assert.That(reliableSleep.TraitBias, Is.GreaterThan(otherSleep.TraitBias));
			}
		}

		[Test]
		public void Choose_AppliesAuthoredTraitPreferenceToMatchingActivity()
		{
			using (GameSession session = CreateSession(12, new[] { "creative" }))
			{
				UtilityCandidateEvaluation leisure = session.UtilityPlanner.Choose(NpcId, session.Clock.Tick)
					.Candidates.Single(candidate => candidate.Command.ActionId == "leisure");

				Assert.That(leisure.TraitBias, Is.EqualTo(1m));
			}
		}

		[Test]
		public void SevenDayHeadlessRun_NpcSleepsEatsAndShowersOnSchedule()
		{
			using (GameSession session = CreateSession(0, new[] { "reliable" }))
			{
				Character npc = session.Characters.Get(NpcId);
				npc.Needs.SetPoints(NeedKind.Energy, 75m);
				npc.Needs.SetPoints(NeedKind.Hunger, 50m);
				npc.Needs.SetPoints(NeedKind.Hygiene, 50m);
				List<ActionStart> starts = new List<ActionStart>();
				session.Queue.Changed += change =>
				{
					if (change.Kind == QueueChangeKind.Started && change.Source == QueueSource.Autonomy && change.ActorId == NpcId)
					{
						ActionExecution execution = session.Actions.CurrentOf(NpcId);

						if (execution != null)
						{
							starts.Add(new ActionStart(session.Clock.Tick, execution.Command.ActionId));
						}
					}
				};

				session.Clock.SetSpeed(GameSpeed.Fastest);
				long endTick = GameCalendar.MinutesPerDay * DaysToSimulate;

				for (int frame = 0; frame < FramesPerGameDayAtFastestSpeed * DaysToSimulate && session.Clock.Tick < endTick; frame++)
				{
					session.Runner.Advance(0.25f);
				}

				Assert.That(session.Clock.Tick, Is.GreaterThanOrEqualTo(endTick));

				for (int day = 0; day < DaysToSimulate; day++)
				{
					ActionStart[] dailyStarts = starts.Where(start => start.Tick / GameCalendar.MinutesPerDay == day).ToArray();
					string dailySummary = string.Join(", ", dailyStarts.Select(start => start.ActionId + "@" + start.Tick % GameCalendar.MinutesPerDay).ToArray());
					int sleepCount = dailyStarts.Count(start => start.ActionId == "sleep" && IsNight(start.Tick));
					int mealCount = dailyStarts.Count(start => start.ActionId == "meal");
					int showerCount = dailyStarts.Count(start => start.ActionId == "shower");

					Assert.That(sleepCount, Is.GreaterThanOrEqualTo(1), "Expected a night sleep on day " + day + ". Starts: " + dailySummary);
					Assert.That(mealCount, Is.InRange(2, 3), "Expected two or three meals on day " + day + ". Starts: " + dailySummary);
					Assert.That(showerCount, Is.EqualTo(1), "Expected one shower on day " + day + ". Starts: " + dailySummary);
				}
			}
		}

		private static GameSession CreateSession(int startHour, IEnumerable<string> traits)
		{
			NpcUtilityWeights weights = new NpcUtilityWeights(1m, 0m, 10m, 1m, 0m, 0m, 1m, 0m, 0m);
			GameSessionSettings settings = new GameSessionSettings(
				PlayerId,
				PlayerAccountId,
				startHour,
				GameEdition.Full,
				60,
				148239,
				new[] { NpcId },
				weights);
			CharacterDefinition[] characters =
			{
				new CharacterDefinition(PlayerId, "Player", CharacterDefinition.UnassignedAppearanceId, new string[0], new string[0], new string[0]),
				new CharacterDefinition(NpcId, "NPC", CharacterDefinition.UnassignedAppearanceId, traits, new string[0], new string[0])
			};
			GameSession session = GameSession.StartNew(settings, CreateCatalog(), characters, new RoutineTestTravelRouteProvider(1f));
			session.Characters.Get(PlayerId).State.SetInitialPosition(new WorldPosition(0f, 0f, 0f));
			session.Characters.Get(NpcId).State.SetInitialPosition(new WorldPosition(0f, 0f, 0f));

			session.Objects.Register(BedObjectId, "bed_basic", new[] { BedSlotId }, WorldObjectAccess.Accessible, new WorldPosition(1f, 0f, 0f));
			session.Objects.Register(MealObjectId, "meal_station", new[] { MealSlotId }, WorldObjectAccess.Accessible, new WorldPosition(2f, 0f, 0f));
			session.Objects.Register(ShowerObjectId, "shower_basic", new[] { ShowerSlotId }, WorldObjectAccess.Accessible, new WorldPosition(3f, 0f, 0f));
			session.Objects.Register(LeisureObjectId, "leisure_station", new[] { LeisureSlotId }, WorldObjectAccess.Accessible, new WorldPosition(4f, 0f, 0f));

			return session;
		}

		private static GameDataCatalog CreateCatalog()
		{
			ActionDefinition[] actions =
			{
				Action("sleep", 480, "energy:+100", "bed"),
				Action("meal", 5, "hunger:+50", "meal"),
				Action("shower", 5, "hygiene:+100", "shower"),
				Action("leisure", 10, "fun:+50", "leisure", "creative")
			};
			ItemDefinition[] items =
			{
				Item("bed_basic", "furniture", "sleep"),
				Item("meal_station", "furniture", "meal"),
				Item("shower_basic", "furniture", "shower"),
				Item("leisure_station", "furniture", "leisure")
			};
			List<ParameterDefinition> parameters = new List<ParameterDefinition>
			{
				Parameter("hunger_decay", 3m),
				Parameter("energy_decay", 4m),
				Parameter("hygiene_decay", 2.5m),
				Parameter("social_decay", 2m),
				Parameter("fun_decay", 2.5m),
				Parameter("warning_threshold", 30m),
				Parameter("critical_threshold", 15m),
				Parameter("initial_value", 75m),
				new ParameterDefinition("economy", "minor_units_per_unit", 100m, "minor_units/unit", "PROPOSED_NOT_MEASURED", "int", null, null, "both", "routine_test"),
				new ParameterDefinition("economy", "start_cash", 500m, "units", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "routine_test")
			};

			return new GameDataCatalog(items, new FoodDefinition[0], new RecipeDefinition[0], actions, parameters);
		}

		private static ActionDefinition Action(string id, int minutes, string effectHint, string target, string preferredTraitId = "")
		{
			return new ActionDefinition(id, minutes, effectHint, string.Empty, string.Empty, string.Empty, target, string.Empty, EditionAvailability.AllEditions, ContentStatus.Implemented, 0, preferredTraitId);
		}

		private static ItemDefinition Item(string id, string category, string actionId)
		{
			return new ItemDefinition(id, category, 0, 1, 0, 1m, 1m, "floor", new[] { actionId }, EditionAvailability.AllEditions);
		}

		private static ParameterDefinition Parameter(string key, decimal value)
		{
			return new ParameterDefinition("needs", key, value, "points", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "routine_test");
		}

		private static bool IsNight(long tick)
		{
			int minuteOfDay = (int)(tick % GameCalendar.MinutesPerDay);

			return minuteOfDay >= 22 * GameCalendar.MinutesPerHour || minuteOfDay < 6 * GameCalendar.MinutesPerHour;
		}

		private sealed class ActionStart
		{
			public ActionStart(long tick, string actionId)
			{
				Tick = tick;
				ActionId = actionId;
			}

			public long Tick { get; }

			public string ActionId { get; }
		}

		private sealed class RoutineTestTravelRouteProvider : ITravelRouteProvider
		{
			private readonly float _speedUnitsPerTick;

			public RoutineTestTravelRouteProvider(float speedUnitsPerTick)
			{
				_speedUnitsPerTick = speedUnitsPerTick;
			}

			public bool TryCreateRoute(string actorId, WorldPosition origin, WorldPosition destination, out TravelRoute route)
			{
				route = new TravelRoute(new[] { origin, destination }, _speedUnitsPerTick);

				return true;
			}
		}
	}
}