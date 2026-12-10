using System.Collections.Generic;
using LifeSim.Application.Simulation;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using NUnit.Framework;

using ContentAction = LifeSim.Gameplay.Content.ActionDefinition;

namespace LifeSim.Tests
{
	public sealed class SimulationBoundaryTests
	{
		private const string Actor = "actor.a";
		private const string Bed = "bed_basic";
		private const string BedSlot = "bed_basic.slot0";
		private const string PauseOwner = "test.pause";
		private const int MinutesPerHour = GameCalendar.MinutesPerHour;
		private const int MinutesPerDay = GameCalendar.MinutesPerDay;
		private const int SleepMinutes = 480;
		private const int DriverStepsPerFrame = 20;
		private const int FramesAfterTheLimit = 20;
		private const int LimitExtension = 10;
		private const int MaximumFrames = 400000;
		private const decimal HourlyDrain = 0.06m;
		private const decimal DrainPerMinute = 0.001m;
		private const decimal StartPoints = 75m;
		private const decimal SleepEnergy = 85m;
		private const float FrameSeconds = 0.25f;

		private static readonly float[] UnevenFrames = { 0.05f, 0.4f, 0.25f, 0.11f, 0.5f, 0.02f };
		private static readonly GameSpeed[] SpeedCycle = { GameSpeed.Normal, GameSpeed.Fast, GameSpeed.Fastest };

		[Test]
		public void EveryMinuteReachesTheWorldExactlyOnceAcrossDaysUnevenFramesPausesAndSpeedChanges()
		{
			const int StartMinute = 22 * MinutesPerHour;
			const int PauseEveryFrames = 37;
			const int SpeedEveryFrames = 53;
			World world = new World(StartMinute, GameClockSettings.NoLimit);
			long target = StartMinute + 3L * MinutesPerDay;
			int frame = 0;

			while (world.Clock.Tick < target)
			{
				Assert.That(frame++, Is.LessThan(MaximumFrames), "The clock stopped advancing.");

				if (frame % SpeedEveryFrames == 0)
				{
					world.Clock.SetSpeed(SpeedCycle[(frame / SpeedEveryFrames) % SpeedCycle.Length]);
				}

				if (frame % PauseEveryFrames == 0)
				{
					long pausedAt = world.Clock.Tick;
					world.Clock.RequestPause(PauseOwner);
					world.Runner.Advance(FrameSeconds);
					world.Runner.Advance(FrameSeconds);

					Assert.That(world.Clock.Tick, Is.EqualTo(pausedAt));
					world.Clock.ReleasePause(PauseOwner);
				}

				world.Runner.Advance(UnevenFrames[frame % UnevenFrames.Length]);

				Assert.That(world.Hunger, Is.EqualTo(StartPoints - (world.Clock.Tick - StartMinute) * DrainPerMinute), "The world is out of step with the clock at tick " + world.Clock.Tick);
			}
		}

		[Test]
		public void BoundaryFlagsAppearOnceOnTheirOwnTicksEvenWhenAnObserverPausesOnThem()
		{
			const long ObserverPausesAt = 2 * MinutesPerHour;
			const long Target = MinutesPerDay + MinutesPerHour + 30;
			World world = new World(0, GameClockSettings.NoLimit);
			world.Clock.SetSpeed(GameSpeed.Fastest);
			List<ClockStep> steps = new List<ClockStep>();
			bool paused = false;
			int frame = 0;

			while (world.Clock.Tick < Target)
			{
				Assert.That(frame++, Is.LessThan(MaximumFrames), "The clock stopped advancing.");

				if (paused)
				{
					world.Driver.Advance(FrameSeconds, steps.Add);
					world.Driver.Advance(FrameSeconds, steps.Add);

					Assert.That(world.Clock.Tick, Is.EqualTo(ObserverPausesAt));
					world.Clock.ReleasePause(PauseOwner);
					paused = false;
				}

				world.Driver.Advance(FrameSeconds, step =>
				{
					steps.Add(step);

					if (step.Tick == ObserverPausesAt && step.HourChanged)
					{
						world.Clock.RequestPause(PauseOwner);
						paused = true;
					}
				});
			}

			AssertFlagsMatchTicks(steps, 1, world.Clock.Tick);
			Assert.That(steps.FindAll(step => step.Tick == ObserverPausesAt).Count, Is.EqualTo(1));
			Assert.That(steps.FindAll(step => step.DayChanged).Count, Is.EqualTo(1));
		}

		[Test]
		public void StartingExactlyOnABoundaryDoesNotReportItAndTheNextOnesFollow()
		{
			World world = new World(MinutesPerDay, GameClockSettings.NoLimit);
			world.Clock.SetSpeed(GameSpeed.Fastest);
			List<ClockStep> steps = new List<ClockStep>();

			for (int frame = 0; frame < 200; frame++)
			{
				world.Driver.Advance(FrameSeconds, steps.Add);
			}

			Assert.That(steps[0].Tick, Is.EqualTo(MinutesPerDay + 1));
			Assert.That(steps[0].HourChanged, Is.False);
			Assert.That(steps[0].DayChanged, Is.False);
			AssertFlagsMatchTicks(steps, MinutesPerDay + 1, world.Clock.Tick);
			Assert.That(steps.FindAll(step => step.HourChanged).Count, Is.GreaterThan(0));
		}

		[TestCase(MinutesPerHour)]
		[TestCase(MinutesPerDay)]
		[TestCase(2 * MinutesPerDay)]
		[TestCase(MinutesPerDay + 17)]
		public void TheLimitDeliversItsOwnBoundaryOnceThenTheWorldStopsAndExtendingContinues(long limit)
		{
			World world = new World(0, limit);
			world.Clock.SetSpeed(GameSpeed.Fastest);
			List<ClockStep> steps = new List<ClockStep>();

			while (!world.Clock.IsAtLimit)
			{
				world.Run(FrameSeconds, steps);
			}

			for (int frame = 0; frame < FramesAfterTheLimit; frame++)
			{
				world.Run(FrameSeconds, steps);
			}

			Assert.That(steps.Count, Is.EqualTo(limit));
			Assert.That(steps[steps.Count - 1].Tick, Is.EqualTo(limit));
			Assert.That(steps[steps.Count - 1].HourChanged, Is.EqualTo(limit % MinutesPerHour == 0));
			Assert.That(steps[steps.Count - 1].DayChanged, Is.EqualTo(limit % MinutesPerDay == 0));
			AssertFlagsMatchTicks(steps, 1, limit);
			Assert.That(world.Hunger, Is.EqualTo(StartPoints - limit * DrainPerMinute));
			Assert.That(world.Clock.PendingTicks, Is.EqualTo(0));

			long discarded = world.Clock.DiscardedTicks;
			world.Run(FrameSeconds * 8, steps);

			Assert.That(steps.Count, Is.EqualTo(limit));
			Assert.That(world.Clock.DiscardedTicks, Is.EqualTo(discarded));

			world.Clock.SetLimit(limit + LimitExtension);

			for (int frame = 0; frame < FramesAfterTheLimit; frame++)
			{
				world.Run(FrameSeconds, steps);
			}

			Assert.That(steps.Count, Is.EqualTo(limit + LimitExtension));
			Assert.That(steps[(int)limit].Tick, Is.EqualTo(limit + 1));
			AssertFlagsMatchTicks(steps, 1, limit + LimitExtension);
			Assert.That(world.Hunger, Is.EqualTo(StartPoints - (limit + LimitExtension) * DrainPerMinute));
		}

		[Test]
		public void AnActionAcrossMidnightRunsItsFullDurationOnceAndDrainResumesAfterwards()
		{
			const int StartMinute = 23 * MinutesPerHour;
			const int AfterwardsMinutes = 2 * MinutesPerHour;
			const decimal EnergyBefore = 10m;
			World world = new World(StartMinute, GameClockSettings.NoLimit);
			world.Characters.Get(Actor).Needs.SetPoints(NeedKind.Energy, EnergyBefore);
			List<long> finishedAt = new List<long>();
			world.Service.ExecutionChanged += execution =>
			{
				if (execution.Stage == ActionStage.Finished)
				{
					finishedAt.Add(world.Clock.Tick);
				}
			};
			ActionExecution sleep = world.Service.Submit(new ActionCommand(Actor, Bed, BedSlot, "sleep")).Execution;
			world.Service.NotifyArrived(sleep.ExecutionId);

			world.RunUntilTick(MinutesPerDay);

			Assert.That(sleep.PerformedTicks, Is.EqualTo(MinutesPerDay - StartMinute));
			Assert.That(sleep.Stage, Is.EqualTo(ActionStage.Perform));
			Assert.That(world.Hunger, Is.EqualTo(StartPoints), "Sleep freezes the drain, midnight must not change that.");

			world.RunUntilTick(StartMinute + SleepMinutes - 1);

			Assert.That(sleep.Stage, Is.EqualTo(ActionStage.Perform));
			Assert.That(finishedAt, Is.Empty);

			world.RunUntilTick(StartMinute + SleepMinutes);

			Assert.That(sleep.Outcome, Is.EqualTo(ActionOutcome.Completed));
			Assert.That(sleep.PerformedTicks, Is.EqualTo(SleepMinutes));
			Assert.That(finishedAt, Is.EqualTo(new long[] { StartMinute + SleepMinutes }));
			Assert.That(world.Service.CurrentOf(Actor), Is.Null);
			Assert.That(world.Characters.Get(Actor).Needs.PointsOf(NeedKind.Energy), Is.EqualTo(EnergyBefore + SleepEnergy));

			world.RunUntilTick(StartMinute + SleepMinutes + AfterwardsMinutes);

			Assert.That(world.Hunger, Is.EqualTo(StartPoints - AfterwardsMinutes * DrainPerMinute));
			Assert.That(world.Characters.Get(Actor).Needs.PointsOf(NeedKind.Energy), Is.EqualTo(EnergyBefore + SleepEnergy - AfterwardsMinutes * DrainPerMinute));
			Assert.That(finishedAt.Count, Is.EqualTo(1));
		}

		[Test]
		public void ALimitInTheMiddleOfAnActionFreezesItWithoutCompletingAndExtendingFinishesItOnTime()
		{
			const int Limit = 100;
			const decimal EnergyBefore = 10m;
			World world = new World(0, Limit);
			world.Characters.Get(Actor).Needs.SetPoints(NeedKind.Energy, EnergyBefore);
			List<long> finishedAt = new List<long>();
			world.Service.ExecutionChanged += execution =>
			{
				if (execution.Stage == ActionStage.Finished)
				{
					finishedAt.Add(world.Clock.Tick);
				}
			};
			ActionExecution sleep = world.Service.Submit(new ActionCommand(Actor, Bed, BedSlot, "sleep")).Execution;
			world.Service.NotifyArrived(sleep.ExecutionId);
			world.Clock.SetSpeed(GameSpeed.Fastest);

			for (int frame = 0; frame < 200; frame++)
			{
				world.Runner.Advance(FrameSeconds);
			}

			Assert.That(world.Clock.Tick, Is.EqualTo(Limit));
			Assert.That(sleep.PerformedTicks, Is.EqualTo(Limit));
			Assert.That(sleep.Stage, Is.EqualTo(ActionStage.Perform));
			Assert.That(sleep.Outcome, Is.EqualTo(ActionOutcome.None));
			Assert.That(finishedAt, Is.Empty);

			world.Clock.SetLimit(GameClockSettings.NoLimit);
			world.Clock.SetSpeed(GameSpeed.Normal);
			world.RunUntilTick(SleepMinutes);

			Assert.That(finishedAt, Is.EqualTo(new long[] { SleepMinutes }));
			Assert.That(sleep.Outcome, Is.EqualTo(ActionOutcome.Completed));
			Assert.That(world.Characters.Get(Actor).Needs.PointsOf(NeedKind.Energy), Is.EqualTo(EnergyBefore + SleepEnergy));
		}

		private static void AssertFlagsMatchTicks(List<ClockStep> steps, long firstTick, long lastTick)
		{
			Assert.That(steps.Count, Is.EqualTo(lastTick - firstTick + 1), "A logical minute was skipped or repeated.");

			for (int index = 0; index < steps.Count; index++)
			{
				long tick = firstTick + index;

				Assert.That(steps[index].Tick, Is.EqualTo(tick));
				Assert.That(steps[index].HourChanged, Is.EqualTo(tick % MinutesPerHour == 0), "Hour flag at tick " + tick);
				Assert.That(steps[index].DayChanged, Is.EqualTo(tick % MinutesPerDay == 0), "Day flag at tick " + tick);
			}
		}

		private sealed class World
		{
			private readonly SimulationStepper _stepper;

			public World(long startTick, long limitTick)
			{
				Clock = new GameClock(new GameClockSettings(startTick: startTick, limitTick: limitTick));
				Characters = new CharacterRegistry(new NeedsRules(new[] { HourlyDrain, HourlyDrain, HourlyDrain, HourlyDrain, HourlyDrain }, 30m, 15m, StartPoints));
				Characters.Register(Actor, CharacterControl.Npc, "account." + Actor);
				Service = new ActionService(CreateCatalog(), Characters, ActionTestWorld.Objects((Bed, BedSlot)), GameEdition.Full);
				ActionQueueService queue = new ActionQueueService(Service, Characters, _ => true, 0);
				_stepper = new SimulationStepper(Characters, Service, queue);
				Driver = new GameClockDriver(Clock, DriverStepsPerFrame);
				Runner = new SimulationRunner(Driver, _stepper);
			}

			public GameClock Clock { get; }

			public CharacterRegistry Characters { get; }

			public ActionService Service { get; }

			public GameClockDriver Driver { get; }

			public SimulationRunner Runner { get; }

			public decimal Hunger => Characters.Get(Actor).Needs.PointsOf(NeedKind.Hunger);

			public int Run(float seconds, List<ClockStep> steps)
			{
				return Driver.Advance(seconds, step =>
				{
					steps.Add(step);
					_stepper.Step(step);
				});
			}

			public void RunUntilTick(long tick)
			{
				int frame = 0;

				while (Clock.Tick < tick)
				{
					Assert.That(frame++, Is.LessThan(MaximumFrames), "The clock stopped advancing.");
					Runner.Advance(FrameSeconds);
				}

				Assert.That(Clock.Tick, Is.EqualTo(tick), "The run overshot the requested tick.");
			}

			private static GameDataCatalog CreateCatalog()
			{
				ContentAction sleep = new ContentAction("sleep", SleepMinutes, "energy:+85", "", "", "none", "bed", "", EditionAvailability.AllEditions, ContentStatus.Implemented);

				return new GameDataCatalog(new ItemDefinition[0], new FoodDefinition[0], new RecipeDefinition[0], new[] { sleep }, new ParameterDefinition[0]);
			}
		}
	}
}
