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
	public sealed class SimulationStepperTests
	{
		private const string Actor = "actor.a";
		private const string Bed = "bed_basic";
		private const string BedSlot = "bed_basic.slot0";
		private const string PauseOwner = "test.pause";
		private const float OneGameMinuteSeconds = 1f;
		private const float FrameSeconds = 0.25f;
		private const decimal HungerPerHour = 3m;

		private GameClock _clock;
		private ActionService _service;
		private CharacterRegistry _characters;
		private SimulationRunner _runner;

		[SetUp]
		public void CreateStepper()
		{
			_runner = CreateIndependentRunner(out _characters, out _service, out _clock);
		}

		[Test]
		public void SimulationStepper_ConstructorRejectsNullDependencies()
		{
			ActionQueueService queue = new ActionQueueService(_service, _characters, _ => true, 0);

			Assert.Throws<System.ArgumentNullException>(() => new SimulationStepper(null, _service, queue));
			Assert.Throws<System.ArgumentNullException>(() => new SimulationStepper(_characters, null, queue));
			Assert.Throws<System.ArgumentNullException>(() => new SimulationStepper(_characters, _service, null));
			Assert.That(new SimulationStepper(_characters, _service, queue), Is.Not.Null);
		}

		[Test]
		public void SimulationRunner_ConstructorRejectsNullDependencies()
		{
			GameClockDriver driver = new GameClockDriver(_clock);
			ActionQueueService queue = new ActionQueueService(_service, _characters, _ => true, 0);
			SimulationStepper stepper = new SimulationStepper(_characters, _service, queue);

			Assert.Throws<System.ArgumentNullException>(() => new SimulationRunner(null, stepper));
			Assert.Throws<System.ArgumentNullException>(() => new SimulationRunner(driver, null));
			Assert.That(new SimulationRunner(driver, stepper), Is.Not.Null);
		}

		[Test]
		public void OneHourOfClockTimeDrainsNeedsByTheirHourlyRate()
		{
			RunSeconds(60f * OneGameMinuteSeconds);

			NeedsState needs = _characters.Get(Actor).Needs;
			Assert.That(_clock.Tick, Is.EqualTo(60));
			Assert.That(needs.PointsOf(NeedKind.Hunger), Is.EqualTo(75m - HungerPerHour));
		}

		[Test]
		public void SpeedChangesHowFastTheSameGameTimePasses()
		{
			_clock.SetSpeed(GameSpeed.Fastest);
			RunSeconds(6f);

			Assert.That(_clock.Tick, Is.EqualTo(60));
			Assert.That(_characters.Get(Actor).Needs.PointsOf(NeedKind.Hunger), Is.EqualTo(75m - HungerPerHour));
		}

		[Test]
		public void TemporarySpeedStopsOnTheExactCompletionTick()
		{
			ActionQueueService queue = new ActionQueueService(_service, _characters, _ => true, 0);
			SimulationRunner runner = new SimulationRunner(new GameClockDriver(_clock), new SimulationStepper(_characters, _service, queue));
			LiveTimeControls controls = new LiveTimeControls(_clock);
			ActionExecution execution = _service.Submit(new ActionCommand(Actor, Bed, BedSlot, "sleep")).Execution;
			_service.NotifyArrived(execution.ExecutionId);
			const string neighbour = "actor.b";
			_characters.Register(neighbour, CharacterControl.Npc, "account." + neighbour);
			runner.Advance(1f);
			_clock.SetSpeed(GameSpeed.Fast);
			controls.ToggleUntilActionEnds(_service, queue, Actor);

			Assert.That(_clock.Speed, Is.EqualTo(GameSpeed.Fastest));

			double longestStepMilliseconds = 0;
			System.Diagnostics.Stopwatch stopwatch = new System.Diagnostics.Stopwatch();

			for (int frame = 0; frame <= execution.DurationTicks && controls.IsAccelerating; frame++)
			{
				stopwatch.Restart();
				runner.Advance(1f);
				stopwatch.Stop();
				longestStepMilliseconds = System.Math.Max(longestStepMilliseconds, stopwatch.Elapsed.TotalMilliseconds);
			}

			Assert.That(execution.Outcome, Is.EqualTo(ActionOutcome.Completed));
			Assert.That(_clock.Tick, Is.EqualTo(execution.DurationTicks));
			Assert.That(_clock.PendingTicks, Is.Zero);
			Assert.That(_clock.Speed, Is.EqualTo(GameSpeed.Fast));

			SimulationRunner normal = CreateIndependentRunner(out CharacterRegistry normalCharacters, out ActionService normalActions, out GameClock normalClock);
			normalCharacters.Register(neighbour, CharacterControl.Npc, "account." + neighbour);
			ActionExecution normalExecution = normalActions.Submit(new ActionCommand(Actor, Bed, BedSlot, "sleep")).Execution;
			normalActions.NotifyArrived(normalExecution.ExecutionId);

			while (normalClock.Tick < execution.DurationTicks)
			{
				normal.Advance(1f);
			}

			Assert.That(normalExecution.Outcome, Is.EqualTo(execution.Outcome));
			Assert.That(_characters.Get(Actor).Needs.PointsOf(NeedKind.Energy),
				Is.EqualTo(normalCharacters.Get(Actor).Needs.PointsOf(NeedKind.Energy)));
			Assert.That(_characters.Get(neighbour).Needs.PointsOf(NeedKind.Hunger),
				Is.EqualTo(normalCharacters.Get(neighbour).Needs.PointsOf(NeedKind.Hunger)));
			TestContext.WriteLine($"Longest accelerated simulation advance: {longestStepMilliseconds:F3} ms");
		}

		[Test]
		public void TemporarySpeedEndsOnPauseCriticalNeedAndCancellation()
		{
			ActionQueueService queue = new ActionQueueService(_service, _characters, _ => true, 0);
			LiveTimeControls controls = new LiveTimeControls(_clock);
			ActionExecution execution = _service.Submit(new ActionCommand(Actor, Bed, BedSlot, "sleep")).Execution;
			_service.NotifyArrived(execution.ExecutionId);
			controls.ToggleUntilActionEnds(_service, queue, Actor);
			_clock.RequestPause(PauseOwner);

			Assert.That(controls.IsAccelerating, Is.False);
			Assert.That(_clock.Speed, Is.EqualTo(GameSpeed.Normal));
			Assert.That(_clock.IsPausedBy(PauseOwner), Is.True);

			_clock.ReleasePause(PauseOwner);
			controls.ToggleUntilActionEnds(_service, queue, Actor);
			_characters.Get(Actor).Needs.SetPoints(NeedKind.Hunger, 0m);
			queue.Advance(1);

			Assert.That(controls.IsAccelerating, Is.False);
			Assert.That(_clock.Speed, Is.EqualTo(GameSpeed.Normal));

			controls.ToggleUntilActionEnds(_service, queue, Actor);
			_service.Cancel(Actor);

			Assert.That(controls.IsAccelerating, Is.False);
			Assert.That(_clock.Speed, Is.EqualTo(GameSpeed.Normal));
		}

		[Test]
		public void PauseStopsNeedsAndActionsAndResumeKeepsTheSpeed()
		{
			_clock.SetSpeed(GameSpeed.Fast);
			_service.NotifyArrived(_service.Submit(new ActionCommand(Actor, Bed, BedSlot, "sleep")).Execution.ExecutionId);
			_clock.RequestPause(PauseOwner);

			RunSeconds(30f);

			Assert.That(_clock.Tick, Is.EqualTo(0));
			Assert.That(_service.CurrentOf(Actor).PerformedTicks, Is.EqualTo(0));
			Assert.That(_runner.TimeScale, Is.EqualTo(0f));

			_clock.ReleasePause(PauseOwner);

			Assert.That(_clock.Speed, Is.EqualTo(GameSpeed.Fast));
			Assert.That(_runner.TimeScale, Is.EqualTo(3f));

			RunSeconds(10f);

			Assert.That(_clock.Tick, Is.EqualTo(30));
			Assert.That(_service.CurrentOf(Actor).PerformedTicks, Is.EqualTo(30));
		}

		[Test]
		public void ActionEffectsMatchAtNormalAndFastestSpeedAfterPausedTime()
		{
			NeedsState normalNeeds = _characters.Get(Actor).Needs;
			normalNeeds.SetPoints(NeedKind.Energy, 10m);
			ActionExecution normalAction = _service.Submit(new ActionCommand(Actor, Bed, BedSlot, "sleep")).Execution;
			_service.NotifyArrived(normalAction.ExecutionId);

			SimulationRunner fastRunner = CreateIndependentRunner(out CharacterRegistry fastCharacters, out ActionService fastService, out GameClock fastClock);
			NeedsState fastNeeds = fastCharacters.Get(Actor).Needs;
			fastNeeds.SetPoints(NeedKind.Energy, 10m);
			ActionExecution fastAction = fastService.Submit(new ActionCommand(Actor, Bed, BedSlot, "sleep")).Execution;
			fastService.NotifyArrived(fastAction.ExecutionId);
			fastClock.SetSpeed(GameSpeed.Fastest);
			fastClock.RequestPause(PauseOwner);
			fastRunner.Advance(10f);

			Assert.That(fastAction.PerformedTicks, Is.Zero);
			Assert.That(fastClock.Tick, Is.Zero);
			fastClock.ReleasePause(PauseOwner);

			RunSeconds(60f * OneGameMinuteSeconds);

			for (int frame = 0; frame < 24; frame++)
			{
				fastRunner.Advance(FrameSeconds);
			}

			Assert.That(_clock.Tick, Is.EqualTo(60));
			Assert.That(fastClock.Tick, Is.EqualTo(_clock.Tick));
			Assert.That(normalAction.PerformedTicks, Is.EqualTo(fastAction.PerformedTicks));
			Assert.That(normalNeeds.PointsOf(NeedKind.Energy), Is.EqualTo(fastNeeds.PointsOf(NeedKind.Energy)));
		}

		[Test]
		public void SleepFreezesNeedDrainButOtherActionsDoNot()
		{
			NeedsState needs = _characters.Get(Actor).Needs;
			needs.SetPoints(NeedKind.Energy, 10m);
			_service.NotifyArrived(_service.Submit(new ActionCommand(Actor, Bed, BedSlot, "sleep")).Execution.ExecutionId);

			RunSeconds(120f * OneGameMinuteSeconds);

			Assert.That(needs.PointsOf(NeedKind.Hunger), Is.EqualTo(75m));
			Assert.That(needs.PointsOf(NeedKind.Energy), Is.EqualTo(10m + 85m * 120m / 480m));

			_service.Cancel(Actor);
			_service.NotifyArrived(_service.Submit(new ActionCommand(Actor, "sofa_basic", "sofa_basic.slot0", "clean")).Execution.ExecutionId);
			decimal before = needs.PointsOf(NeedKind.Hunger);

			_service.Cancel(Actor);
			RunSeconds(60f * OneGameMinuteSeconds);

			Assert.That(needs.PointsOf(NeedKind.Hunger), Is.EqualTo(before - HungerPerHour));
		}

		[Test]
		public void FrameSplitDoesNotChangeTheOutcome()
		{
			SimulationRunner other = CreateIndependentRunner(out CharacterRegistry otherCharacters, out ActionService _, out GameClock otherClock);

			RunSeconds(100f);

			for (int index = 0; index < 20; index++)
			{
				other.Advance(5f);
			}

			Assert.That(otherClock.Tick, Is.EqualTo(_clock.Tick));
			Assert.That(otherCharacters.Get(Actor).Needs.PointsOf(NeedKind.Hunger), Is.EqualTo(_characters.Get(Actor).Needs.PointsOf(NeedKind.Hunger)));
		}

		[Test]
		public void EveryRegisteredCharacterAgesInTheSameStep()
		{
			CharacterRegistry characters = ActionTestWorld.Characters(Actor, "actor.b");
			ActionService service = new ActionService(CreateCatalog(), characters, ActionTestWorld.Objects((Bed, BedSlot), ("sofa_basic", "sofa_basic.slot0")), GameEdition.Full);
			ActionQueueService queue = new ActionQueueService(service, characters, _ => true, 0);
			GameClock clock = new GameClock(new GameClockSettings());
			SimulationRunner runner = new SimulationRunner(new GameClockDriver(clock), new SimulationStepper(characters, service, queue));

			for (int frame = 0; frame < 240; frame++)
			{
				runner.Advance(FrameSeconds);
			}

			Assert.That(characters.Get(Actor).Needs.PointsOf(NeedKind.Hunger), Is.EqualTo(75m - HungerPerHour));
			Assert.That(characters.Get("actor.b").Needs.PointsOf(NeedKind.Hunger), Is.EqualTo(75m - HungerPerHour));
		}

		private static SimulationRunner CreateIndependentRunner(out CharacterRegistry characters, out ActionService service, out GameClock clock)
		{
			clock = new GameClock(new GameClockSettings());
			characters = new CharacterRegistry(CreateRules());
			characters.Register(Actor, CharacterControl.Npc, "account." + Actor);
			service = new ActionService(CreateCatalog(), characters, ActionTestWorld.Objects((Bed, BedSlot), ("sofa_basic", "sofa_basic.slot0")), GameEdition.Full);
			ActionQueueService queue = new ActionQueueService(service, characters, _ => true, 0);

			return new SimulationRunner(new GameClockDriver(clock), new SimulationStepper(characters, service, queue));
		}

		private void RunSeconds(float seconds)
		{
			float remaining = seconds;

			while (remaining > 0f)
			{
				float step = System.Math.Min(FrameSeconds, remaining);
				_runner.Advance(step);
				remaining -= step;
			}
		}

		private static NeedsRules CreateRules()
		{
			return new NeedsRules(new[] { HungerPerHour, 4m, 2.5m, 2m, 2.5m }, 30m, 15m, 75m);
		}

		private static GameDataCatalog CreateCatalog()
		{
			ContentAction sleep = new ContentAction("sleep", 480, "energy:+85", "", "", "none", "bed", "", EditionAvailability.AllEditions, ContentStatus.Implemented);
			ContentAction clean = new ContentAction("clean", 10, "none", "", "", "none", "floor", "", EditionAvailability.AllEditions, ContentStatus.Implemented);

			return new GameDataCatalog(new ItemDefinition[0], new FoodDefinition[0], new RecipeDefinition[0], new[] { sleep, clean }, new ParameterDefinition[0]);
		}
	}
}
