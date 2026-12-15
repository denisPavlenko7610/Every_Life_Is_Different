using System;
using System.Collections.Generic;
using LifeSim.Editor.Simulation;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation.Clock;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class HeadlessSimulationRunnerTests
	{
		private const string Player = "actor.headless";
		private const string PlayerAccount = "account.headless";
		private const string BedDefinition = "bed_basic";
		private const string BedInstance = "bed.headless";
		private const string BedSlot = "bed.headless.slot0";
		private const long Seed = 1729;
		private const int StartHour = 8;
		private const int AutonomyCooldownTicks = 60;
		private const int ThirtyDays = 30;

		[Test]
		public void ThirtyDayRunsHaveStableFingerprintAcrossSeedRepeatsAndSpeeds()
		{
			HeadlessSimulationRunReport normal = Run(Seed, GameSpeed.Normal, ThirtyDays);
			HeadlessSimulationRunReport repeated = Run(Seed, GameSpeed.Normal, ThirtyDays);
			HeadlessSimulationRunReport fastest = Run(Seed, GameSpeed.Fastest, ThirtyDays);

			Assert.That(normal.Status, Is.EqualTo("PASS"));
			Assert.That(repeated.Status, Is.EqualTo("PASS"));
			Assert.That(fastest.Status, Is.EqualTo("PASS"));
			Assert.That(normal.InitialStateFingerprint, Is.EqualTo(repeated.InitialStateFingerprint));
			Assert.That(normal.InitialStateFingerprint, Is.EqualTo(fastest.InitialStateFingerprint));
			Assert.That(normal.StateFingerprint, Is.EqualTo(repeated.StateFingerprint));
			Assert.That(normal.StateFingerprint, Is.EqualTo(fastest.StateFingerprint));
			Assert.That(normal.EndTick - normal.StartTick, Is.EqualTo((long)ThirtyDays * GameCalendar.MinutesPerDay));
			Assert.That(fastest.EndTick, Is.EqualTo(normal.EndTick));
			Assert.That(normal.Metrics.CompletedActionCount, Is.EqualTo(1));
			Assert.That(normal.Metrics.FailedActionCount, Is.Zero);
			Assert.That(normal.Metrics.CancelledActionCount, Is.Zero);
			Assert.That(normal.Metrics.CommittedEffectCount, Is.EqualTo(1));
			Assert.That(normal.Metrics.ActiveActionCount, Is.Zero);
			Assert.That(normal.CommandTrace, Has.Length.EqualTo(1));
			Assert.That(normal.CommandTrace[0].Status, Is.EqualTo("PASS"));
			Assert.That(normal.CommandTrace[0].Outcome, Is.EqualTo("Completed"));
			Assert.That(normal.VisualVerificationStatus, Is.EqualTo("NOT RUN"));
			Assert.That(normal.RouteModel, Is.EqualTo("straight-line"));
			Assert.That(normal.ElapsedSeconds, Is.GreaterThan(0d));
			Assert.That(normal.GameDaysPerSecond, Is.GreaterThan(0d));
			Assert.That(normal.BuildVersion, Is.EqualTo("test-build"));
			Assert.That(normal.UnityVersion, Is.EqualTo("7000.0.0a23"));
			Assert.That(normal.ContentFingerprint, Is.EqualTo("test-content"));
			Assert.That(normal.GeneratorVersion, Is.EqualTo("test-generator-1"));
			Assert.That(normal.SaveSchemaVersion, Is.GreaterThan(0));
			Assert.That(normal.RandomAlgorithmVersion, Is.GreaterThan(0));
			Assert.That(normal.FingerprintVersion, Is.EqualTo(HeadlessSimulationRunReport.CurrentFingerprintVersion));

			HeadlessSimulationRunReport differentSeed = Run(Seed + 1, GameSpeed.Normal, 1);

			Assert.That(differentSeed.InitialStateFingerprint, Is.Not.EqualTo(normal.InitialStateFingerprint));
			Assert.That(differentSeed.StateFingerprint, Is.Not.EqualTo(normal.StateFingerprint));
		}

		[Test]
		public void RejectedCommandProducesFailReportAndKeepsTheFailureTrace()
		{
			HeadlessSimulationScenario scenario = CreateScenario(Seed, GameSpeed.Normal, 1);
			scenario.Commands[0].ActionId = "missing_action";

			HeadlessSimulationRunReport report = HeadlessSimulationRunner.Run(scenario, CreateCatalog(), Versions());

			Assert.That(report.Status, Is.EqualTo("FAIL"));
			Assert.That(report.Failures, Has.Length.EqualTo(1));
			Assert.That(report.Failures[0].Code, Is.EqualTo("UnknownAction"));
			Assert.That(report.CommandTrace, Has.Length.EqualTo(1));
			Assert.That(report.CommandTrace[0].Status, Is.EqualTo("FAIL"));
			Assert.That(report.EndTick, Is.EqualTo(report.TargetTick));
		}

		[Test]
		public void CancelTraceCommandCancelsApproachingActionWithoutEffects()
		{
			HeadlessSimulationScenario scenario = CreateScenario(Seed, GameSpeed.Normal, 1);
			scenario.Commands = new[]
			{
				scenario.Commands[0],
				new HeadlessTraceCommand
				{
					TickOffset = 1,
					Kind = HeadlessTraceCommandKind.CancelAction,
					ActorId = Player
				}
			};

			HeadlessSimulationRunReport report = HeadlessSimulationRunner.Run(scenario, CreateCatalog(), Versions());

			Assert.That(report.Status, Is.EqualTo("PASS"));
			Assert.That(report.CommandTrace, Has.Length.EqualTo(2));
			Assert.That(report.CommandTrace[0].Outcome, Is.EqualTo("Cancelled"));
			Assert.That(report.CommandTrace[1].Status, Is.EqualTo("PASS"));
			Assert.That(report.CommandTrace[1].Outcome, Is.EqualTo("Cancelled"));
			Assert.That(report.Metrics.CompletedActionCount, Is.Zero);
			Assert.That(report.Metrics.CancelledActionCount, Is.EqualTo(1));
			Assert.That(report.Metrics.CommittedEffectCount, Is.Zero);
			Assert.That(report.Metrics.ActiveActionCount, Is.Zero);
		}

		[Test]
		public void UnorderedTraceIsRejectedBeforeTheSimulationStarts()
		{
			HeadlessSimulationScenario scenario = CreateScenario(Seed, GameSpeed.Normal, 1);
			scenario.Commands = new[]
			{
				scenario.Commands[0],
				new HeadlessTraceCommand
				{
					TickOffset = 2,
					Kind = HeadlessTraceCommandKind.CancelAction,
					ActorId = Player
				}
			};
			scenario.Commands[0].TickOffset = 10;

			Assert.Throws<ArgumentException>(() => HeadlessSimulationRunner.Run(scenario, CreateCatalog(), Versions()));
		}

		private static HeadlessSimulationRunReport Run(long seed, GameSpeed speed, int days)
		{
			return HeadlessSimulationRunner.Run(CreateScenario(seed, speed, days), CreateCatalog(), Versions());
		}

		private static HeadlessSimulationScenario CreateScenario(long seed, GameSpeed speed, int days)
		{
			return new HeadlessSimulationScenario
			{
				SchemaVersion = HeadlessSimulationScenario.CurrentSchemaVersion,
				GeneratorVersion = "test-generator-1",
				Seed = seed,
				StartHour = StartHour,
				DurationDays = days,
				Speed = speed,
				Edition = GameEdition.Full,
				AutonomyCooldownTicks = AutonomyCooldownTicks,
				TravelSpeedUnitsPerTick = 1f,
				PlayerActorId = Player,
				PlayerAccountId = PlayerAccount,
				Actors = new[]
				{
					new HeadlessActorSetup
					{
						Id = Player,
						DisplayName = "Alex",
						AppearanceId = "appearance.test",
						PositionX = 0f
					}
				},
				WorldObjects = new[]
				{
					new HeadlessWorldObjectSetup
					{
						InstanceId = BedInstance,
						DefinitionId = BedDefinition,
						SlotIds = new[] { BedSlot },
						ApproachX = 2f
					}
				},
				Commands = new[]
				{
					new HeadlessTraceCommand
					{
						TickOffset = 0,
						Kind = HeadlessTraceCommandKind.SubmitAction,
						ActorId = Player,
						TargetId = BedInstance,
						SlotId = BedSlot,
						ActionId = "sleep"
					}
				}
			};
		}

		private static HeadlessSimulationVersionInfo Versions()
		{
			return new HeadlessSimulationVersionInfo("test-build", "7000.0.0a23", "test-content");
		}

		private static GameDataCatalog CreateCatalog()
		{
			List<ParameterDefinition> parameters = new List<ParameterDefinition>();
			AddNeed(parameters, "hunger_decay", 3m);
			AddNeed(parameters, "energy_decay", 4m);
			AddNeed(parameters, "hygiene_decay", 2.5m);
			AddNeed(parameters, "social_decay", 2m);
			AddNeed(parameters, "fun_decay", 2.5m);
			AddNeed(parameters, "warning_threshold", 30m);
			AddNeed(parameters, "critical_threshold", 15m);
			AddNeed(parameters, "initial_value", 75m);
			parameters.Add(new ParameterDefinition("economy", "minor_units_per_unit", 100m, "minor_units/unit", "PROPOSED_NOT_MEASURED", "int", null, null, "both", "legacy_contract"));
			parameters.Add(new ParameterDefinition("economy", "start_cash", 500m, "units", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "legacy_contract"));

			ActionDefinition sleep = new ActionDefinition("sleep", 480, "energy:+85", string.Empty, string.Empty, "none", "bed", string.Empty, EditionAvailability.AllEditions, ContentStatus.Implemented);
			ItemDefinition bed = new ItemDefinition(BedDefinition, "furniture", 0, 1, 0, 1m, 2m, "floor", new[] { "sleep" }, EditionAvailability.AllEditions);

			return new GameDataCatalog(new[] { bed }, new FoodDefinition[0], new RecipeDefinition[0], new[] { sleep }, parameters);
		}

		private static void AddNeed(List<ParameterDefinition> parameters, string key, decimal value)
		{
			parameters.Add(new ParameterDefinition("needs", key, value, "points", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "legacy_contract"));
		}
	}
}