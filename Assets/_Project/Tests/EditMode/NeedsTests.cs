using System;
using System.Collections.Generic;
using LifeSim.Application.Simulation;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation.Clock;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class NeedsTests
	{
		private const decimal HungerDecay = 3m;
		private const decimal EnergyDecay = 4m;
		private const decimal HygieneDecay = 2.5m;
		private const decimal SocialDecay = 2m;
		private const decimal FunDecay = 2.5m;
		private const decimal Warning = 30m;
		private const decimal Critical = 15m;
		private const decimal Initial = 75m;
		private const int MinutesPerHour = GameCalendar.MinutesPerHour;

		[Test]
		public void Rules_AreBuiltOnlyFromTheParameterSet()
		{
			NeedsRules rules = NeedsRules.FromCatalog(CreateCatalog());

			Assert.That(rules.WarningThreshold, Is.EqualTo(Warning));
			Assert.That(rules.CriticalThreshold, Is.EqualTo(Critical));
			Assert.That(rules.InitialPoints, Is.EqualTo(Initial));
			Assert.That(rules.DecayUnitsPerTick(NeedKind.Hygiene) * MinutesPerHour, Is.EqualTo((long)(HygieneDecay * NeedsRules.UnitsPerPoint)));
		}

		[Test]
		public void NeedsState_ConstructorRejectsNullRules()
		{
			Assert.Throws<ArgumentNullException>(() => new NeedsState(null));
		}

		[Test]
		public void NeedsState_RestoreSnapshotCopiesValidStateAndRejectsInvalidSnapshots()
		{
			NeedsState source = CreateState();
			source.SetPoints(NeedKind.Hunger, 21.5m);
			source.SetComfort(15);
			NeedsStateSnapshot snapshot = source.CaptureSnapshot();
			NeedsState restored = CreateState();

			Assert.That(restored.RestoreSnapshot(snapshot), Is.True);
			Assert.That(restored.PointsOf(NeedKind.Hunger), Is.EqualTo(21.5m));
			Assert.That(restored.Comfort, Is.EqualTo(15));
			snapshot.Units[(int)NeedKind.Hunger] = 0;
			Assert.That(restored.PointsOf(NeedKind.Hunger), Is.EqualTo(21.5m));

			Assert.That(restored.RestoreSnapshot(null), Is.False);
			Assert.That(restored.RestoreSnapshot(new NeedsStateSnapshot { Units = null, Comfort = 0 }), Is.False);
			Assert.That(restored.RestoreSnapshot(new NeedsStateSnapshot { Units = new long[NeedKinds.Count - 1], Comfort = 0 }), Is.False);
			Assert.That(restored.RestoreSnapshot(new NeedsStateSnapshot { Units = new long[NeedKinds.Count], Comfort = NeedsRules.MaximumComfort + 1 }), Is.False);

			long[] negativeUnits = new long[NeedKinds.Count];
			negativeUnits[0] = -1;
			Assert.That(restored.RestoreSnapshot(new NeedsStateSnapshot { Units = negativeUnits, Comfort = 0 }), Is.False);

			long[] excessiveUnits = new long[NeedKinds.Count];
			excessiveUnits[0] = (long)(NeedsRules.MaximumPoints * NeedsRules.UnitsPerPoint) + 1;
			Assert.That(restored.RestoreSnapshot(new NeedsStateSnapshot { Units = excessiveUnits, Comfort = 0 }), Is.False);
			Assert.That(restored.PointsOf(NeedKind.Hunger), Is.EqualTo(21.5m));
			Assert.That(restored.Comfort, Is.EqualTo(15));
		}

		[Test]
		public void NeedsState_ChangeUnitsClampsAtMinimumAndMaximum()
		{
			NeedsState state = CreateState();
			state.SetPoints(NeedKind.Hunger, 50m);
			state.ChangeUnits(NeedKind.Hunger, 600);
			Assert.That(state.PointsOf(NeedKind.Hunger), Is.EqualTo(50.1m));

			state.ChangeUnits(NeedKind.Hunger, -1000000);
			Assert.That(state.PointsOf(NeedKind.Hunger), Is.Zero);
			state.ChangeUnits(NeedKind.Hunger, 1000000L);
			Assert.That(state.PointsOf(NeedKind.Hunger), Is.EqualTo(NeedsRules.MaximumPoints));
		}

		[Test]
		public void NeedsState_ChangeComfortReturnsAppliedClampedDelta()
		{
			NeedsState state = CreateState();
			state.SetComfort(10);

			Assert.That(state.ChangeComfort(5), Is.EqualTo(5));
			Assert.That(state.Comfort, Is.EqualTo(15));
			Assert.That(state.ChangeComfort(20), Is.EqualTo(5));
			Assert.That(state.Comfort, Is.EqualTo(NeedsRules.MaximumComfort));
			Assert.That(state.ChangeComfort(-30), Is.EqualTo(-NeedsRules.MaximumComfort));
			Assert.That(state.Comfort, Is.Zero);
		}

		[Test]
		public void Rules_ReportMissingAndInvalidParameters()
		{
			ArgumentException missing = Assert.Throws<ArgumentException>(() => NeedsRules.FromCatalog(CreateCatalog(skipKey: "fun_decay")));
			Assert.That(missing.Message, Does.Contain("needs/fun_decay"));

			Assert.Throws<ArgumentException>(() => NeedsRules.FromCatalog(CreateCatalog(warning: 10m, critical: 20m)));
			Assert.Throws<ArgumentException>(() => NeedsRules.FromCatalog(CreateCatalog(hungerDecay: 3.123m)));
			Assert.Throws<ArgumentOutOfRangeException>(() => NeedsRules.FromCatalog(CreateCatalog(initial: 101m)));
			Assert.Throws<ArgumentNullException>(() => NeedsRules.FromCatalog(null));
		}

		[Test]
		public void NeedsRules_ConstructorRejectsInvalidDecayArraysAndThresholds()
		{
			Assert.Throws<ArgumentException>(() => new NeedsRules(null, Warning, Critical, Initial));
			Assert.Throws<ArgumentException>(() => new NeedsRules(new decimal[NeedKinds.Count - 1], Warning, Critical, Initial));
			Assert.Throws<ArgumentOutOfRangeException>(() => new NeedsRules(new decimal[NeedKinds.Count], -1m, Critical, Initial));
			Assert.Throws<ArgumentOutOfRangeException>(() => new NeedsRules(new decimal[NeedKinds.Count], Warning, 101m, Initial));
			Assert.Throws<ArgumentOutOfRangeException>(() => new NeedsRules(new decimal[NeedKinds.Count], Warning, Critical, -1m));
			Assert.Throws<ArgumentException>(() => new NeedsRules(new decimal[NeedKinds.Count], 10m, 20m, Initial));
		}

		[Test]
		public void NeedsRules_ConstructorRejectsInvalidDecayRates()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new NeedsRules(new[] { -1m, 4m, 2.5m, 2m, 2.5m }, Warning, Critical, Initial));
			Assert.Throws<ArgumentOutOfRangeException>(() => new NeedsRules(new[] { 101m, 4m, 2.5m, 2m, 2.5m }, Warning, Critical, Initial));
			Assert.Throws<ArgumentException>(() => new NeedsRules(new[] { 3.123m, 4m, 2.5m, 2m, 2.5m }, Warning, Critical, Initial));
		}

		[Test]
		public void NeedsRules_ConstructorAcceptsBoundaryPointsAndCopiesDecayRates()
		{
			decimal[] decayRates = { 3m, 4m, 2.5m, 2m, 2.5m };
			NeedsRules rules = new NeedsRules(decayRates, 100m, 0m, 0m);
			decayRates[0] = 50m;

			Assert.That(rules.WarningThreshold, Is.EqualTo(100m));
			Assert.That(rules.CriticalThreshold, Is.Zero);
			Assert.That(rules.InitialPoints, Is.Zero);
			Assert.That(rules.DecayUnitsPerTick(NeedKind.Hunger), Is.EqualTo(300));
		}

		[Test]
		public void NewState_StartsAtTheInitialValue()
		{
			NeedsState state = CreateState();

			foreach (NeedKind need in AllNeeds())
			{
				Assert.That(state.PointsOf(need), Is.EqualTo(Initial));
				Assert.That(state.LevelOf(need), Is.EqualTo(NeedLevel.Normal));
			}

			Assert.That(state.Comfort, Is.EqualTo(0));
		}

		[Test]
		public void Advance_SpendsPointsPerAwakeHourFromParameters()
		{
			NeedsState state = CreateState();

			state.Advance(MinutesPerHour, isAsleep: false);

			Assert.That(state.PointsOf(NeedKind.Hunger), Is.EqualTo(Initial - HungerDecay));
			Assert.That(state.PointsOf(NeedKind.Energy), Is.EqualTo(Initial - EnergyDecay));
			Assert.That(state.PointsOf(NeedKind.Hygiene), Is.EqualTo(Initial - HygieneDecay));
			Assert.That(state.PointsOf(NeedKind.Social), Is.EqualTo(Initial - SocialDecay));
			Assert.That(state.PointsOf(NeedKind.Fun), Is.EqualTo(Initial - FunDecay));
		}

		[Test]
		public void Advance_IsExactForSingleTicksAndForOneBatch()
		{
			NeedsState stepped = CreateState();
			NeedsState batched = CreateState();

			for (int tick = 0; tick < 7 * MinutesPerHour + 13; tick++)
			{
				stepped.Advance(1, isAsleep: false);
			}

			batched.Advance(7 * MinutesPerHour + 13, isAsleep: false);

			foreach (NeedKind need in AllNeeds())
			{
				Assert.That(stepped.PointsOf(need), Is.EqualTo(batched.PointsOf(need)));
			}
		}

		[Test]
		public void Advance_NeverGoesBelowZeroAndNeverKills()
		{
			NeedsState state = CreateState();

			state.Advance(1000 * MinutesPerHour, isAsleep: false);

			foreach (NeedKind need in AllNeeds())
			{
				Assert.That(state.PointsOf(need), Is.EqualTo(0m));
				Assert.That(state.LevelOf(need), Is.EqualTo(NeedLevel.Critical));
			}
		}

		[Test]
		public void Sleep_FreezesAllDecay()
		{
			NeedsState state = CreateState();

			state.Advance(8 * MinutesPerHour, isAsleep: true);

			foreach (NeedKind need in AllNeeds())
			{
				Assert.That(state.PointsOf(need), Is.EqualTo(Initial));
			}

			state.Advance(MinutesPerHour, isAsleep: false);
			Assert.That(state.PointsOf(NeedKind.Energy), Is.EqualTo(Initial - EnergyDecay));
		}

		[Test]
		public void Change_ClampsToZeroAndOneHundred()
		{
			NeedsState state = CreateState();

			state.Change(NeedKind.Energy, 85m);
			Assert.That(state.PointsOf(NeedKind.Energy), Is.EqualTo(NeedsRules.MaximumPoints));

			state.Change(NeedKind.Energy, -500m);
			Assert.That(state.PointsOf(NeedKind.Energy), Is.EqualTo(NeedsRules.MinimumPoints));

			state.SetPoints(NeedKind.Fun, 42.5m);
			Assert.That(state.PointsOf(NeedKind.Fun), Is.EqualTo(42.5m));
			Assert.Throws<ArgumentOutOfRangeException>(() => state.SetPoints(NeedKind.Fun, 100.5m));
			Assert.Throws<ArgumentOutOfRangeException>(() => state.SetPoints(NeedKind.Fun, -1m));
			Assert.Throws<ArgumentOutOfRangeException>(() => state.Advance(-1, isAsleep: false));
			Assert.Throws<ArgumentOutOfRangeException>(() => state.PointsOf((NeedKind)99));
		}

		[Test]
		public void Levels_ChangeExactlyAtTheThresholds()
		{
			NeedsState state = CreateState();

			state.SetPoints(NeedKind.Social, Warning + 0.01m);
			Assert.That(state.LevelOf(NeedKind.Social), Is.EqualTo(NeedLevel.Normal));

			state.SetPoints(NeedKind.Social, Warning);
			Assert.That(state.LevelOf(NeedKind.Social), Is.EqualTo(NeedLevel.Warning));

			state.SetPoints(NeedKind.Social, Critical + 0.01m);
			Assert.That(state.LevelOf(NeedKind.Social), Is.EqualTo(NeedLevel.Warning));

			state.SetPoints(NeedKind.Social, Critical);
			Assert.That(state.LevelOf(NeedKind.Social), Is.EqualTo(NeedLevel.Critical));
		}

		[Test]
		public void CriticalEnergyOrHunger_BlocksHeavyActionsAndSuggestsSleepAndCheapFood()
		{
			NeedsState state = CreateState();

			Assert.That(state.AllowsHeavyActions, Is.True);
			Assert.That(state.Suggestions(), Is.Empty);

			state.SetPoints(NeedKind.Energy, Critical);
			Assert.That(state.AllowsHeavyActions, Is.False);
			Assert.That(state.Suggestions(), Is.EqualTo(new[] { NeedSuggestion.Sleep }));

			state.SetPoints(NeedKind.Hunger, 0m);
			Assert.That(state.Suggestions(), Is.EqualTo(new[] { NeedSuggestion.Sleep, NeedSuggestion.CheapFood }));

			state.SetPoints(NeedKind.Energy, 80m);
			state.SetPoints(NeedKind.Hunger, 80m);
			state.SetPoints(NeedKind.Social, 0m);
			state.SetPoints(NeedKind.Hygiene, 0m);
			state.SetPoints(NeedKind.Fun, 0m);
			Assert.That(state.AllowsHeavyActions, Is.True);
			Assert.That(state.Suggestions(), Is.Empty);
		}

		[Test]
		public void Comfort_IsAModifierCappedAtTwenty()
		{
			NeedsState state = CreateState();

			state.SetComfort(35);
			Assert.That(state.Comfort, Is.EqualTo(NeedsRules.MaximumComfort));

			state.SetComfort(-4);
			Assert.That(state.Comfort, Is.EqualTo(0));
			Assert.That(state.PointsOf(NeedKind.Energy), Is.EqualTo(Initial));
		}

		[Test]
		public void Result_IsTheSameAtEverySpeedForTheSameGameTime()
		{
			const int TargetTick = 5 * MinutesPerHour;
			NeedsState normal = RunClock(GameSpeed.Normal, TargetTick);
			NeedsState fast = RunClock(GameSpeed.Fast, TargetTick);
			NeedsState fastest = RunClock(GameSpeed.Fastest, TargetTick);

			foreach (NeedKind need in AllNeeds())
			{
				Assert.That(normal.PointsOf(need), Is.EqualTo(Initial - 5 * DecayOf(need)));
				Assert.That(fast.PointsOf(need), Is.EqualTo(normal.PointsOf(need)));
				Assert.That(fastest.PointsOf(need), Is.EqualTo(normal.PointsOf(need)));
			}
		}

		private static decimal DecayOf(NeedKind need)
		{
			switch (need)
			{
				case NeedKind.Hunger:
					return HungerDecay;
				case NeedKind.Energy:
					return EnergyDecay;
				case NeedKind.Hygiene:
					return HygieneDecay;
				case NeedKind.Social:
					return SocialDecay;
				default:
					return FunDecay;
			}
		}

		private static NeedsState RunClock(GameSpeed speed, int targetTick)
		{
			GameClock clock = new GameClock(new GameClockSettings(limitTick: targetTick + 1));
			clock.SetSpeed(speed);
			GameClockDriver driver = new GameClockDriver(clock, maxStepsPerFrame: 9);
			NeedsState state = CreateState();

			while (clock.Tick < targetTick)
			{
				driver.Advance(0.125f, step => state.Advance(1, isAsleep: false));
			}

			return state;
		}

		private static IEnumerable<NeedKind> AllNeeds()
		{
			for (int index = 0; index < NeedKinds.Count; index++)
			{
				yield return (NeedKind)index;
			}
		}

		private static NeedsState CreateState()
		{
			return new NeedsState(NeedsRules.FromCatalog(CreateCatalog()));
		}

		private static GameDataCatalog CreateCatalog(
			string skipKey = null,
			decimal hungerDecay = HungerDecay,
			decimal warning = Warning,
			decimal critical = Critical,
			decimal initial = Initial)
		{
			List<ParameterDefinition> parameters = new List<ParameterDefinition>();
			AddParameter(parameters, skipKey, "hunger_decay", hungerDecay);
			AddParameter(parameters, skipKey, "energy_decay", EnergyDecay);
			AddParameter(parameters, skipKey, "hygiene_decay", HygieneDecay);
			AddParameter(parameters, skipKey, "social_decay", SocialDecay);
			AddParameter(parameters, skipKey, "fun_decay", FunDecay);
			AddParameter(parameters, skipKey, "warning_threshold", warning);
			AddParameter(parameters, skipKey, "critical_threshold", critical);
			AddParameter(parameters, skipKey, "initial_value", initial);

			return new GameDataCatalog(
				new ItemDefinition[0],
				new FoodDefinition[0],
				new RecipeDefinition[0],
				new ActionDefinition[0],
				parameters);
		}

		private static void AddParameter(List<ParameterDefinition> parameters, string skipKey, string key, decimal value)
		{
			if (key == skipKey)
			{
				return;
			}

			parameters.Add(new ParameterDefinition("needs", key, value, "points", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "legacy_contract"));
		}
	}
}
