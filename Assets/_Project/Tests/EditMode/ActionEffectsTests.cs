using System;
using System.Collections.Generic;
using LifeSim.Editor.Content;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Needs;
using LifeSim.Infrastructure.Content;
using NUnit.Framework;
using UnityEngine;

using ContentAction = LifeSim.Gameplay.Content.ActionDefinition;

namespace LifeSim.Tests
{
	public sealed class ActionEffectsTests
	{
		private const int SleepTicks = 480;
		private const int ShowerTicks = 15;
		private const decimal SleepEnergy = 85m;
		private const decimal ShowerHygiene = 65m;
		private const decimal LowPoints = 10m;
		private const int ApproachTimeoutTicks = 50;
		private const string Actor = "actor.a";
		private const string Bed = "bed_basic";
		private const string BedSlot = "bed_basic.slot0";

		[Test]
		public void Parser_ReadsTypedEffectsAndRejectsEverythingElse()
		{
			IReadOnlyList<ActionEffect> relax = ActionEffectParser.Parse("fun:+15;energy:+5");
			IReadOnlyList<ActionEffect> eat = ActionEffectParser.Parse("hunger:food_value", 12m);
			IReadOnlyList<ActionEffect> sit = ActionEffectParser.Parse("comfort:+2");

			Assert.That(relax.Count, Is.EqualTo(2));
			Assert.That((relax[0].Need, relax[0].Amount), Is.EqualTo((NeedKind.Fun, 15m)));
			Assert.That((relax[1].Need, relax[1].Amount), Is.EqualTo((NeedKind.Energy, 5m)));
			Assert.That((eat[0].Need, eat[0].Amount), Is.EqualTo((NeedKind.Hunger, 12m)));
			Assert.That((sit[0].Kind, sit[0].Amount), Is.EqualTo((ActionEffectKind.Comfort, 2m)));
			Assert.That(ActionEffectParser.Parse("none"), Is.Empty);
			Assert.That(ActionEffectParser.Parse(null), Is.Empty);
			Assert.That(ActionEffectParser.Parse("energy:-8")[0].Amount, Is.EqualTo(-8m));

			Assert.Throws<FormatException>(() => ActionEffectParser.Parse("cleanliness:+10"));
			Assert.Throws<FormatException>(() => ActionEffectParser.Parse("recipe_progress"));
			Assert.Throws<FormatException>(() => ActionEffectParser.Parse("energy:lots"));
			Assert.Throws<FormatException>(() => ActionEffectParser.Parse("hunger:food_value"));
			Assert.Throws<FormatException>(() => ActionEffectParser.Parse("comfort:+1.5"));
		}

		[Test]
		public void Ledger_TracksCommittedRunIdsAndRejectsDuplicates()
		{
			ActionEffectLedger ledger = new ActionEffectLedger();

			Assert.That(ledger.IsCommitted("sleep#1"), Is.False);
			Assert.That(ledger.TryCommit("sleep#1"), Is.True);
			Assert.That(ledger.IsCommitted("sleep#1"), Is.True);
			Assert.That(ledger.TryCommit("sleep#1"), Is.False);
			Assert.That(ledger.IsCommitted("sleep#2"), Is.False);
			Assert.That(ledger.CommittedCount, Is.EqualTo(1));
		}

		[Test]
		public void Parser_TryParseReturnsEffectsOrReportsFailureWithoutEffects()
		{
			Assert.That(ActionEffectParser.TryParse("energy:+5;hunger:food_value", 12m, out IReadOnlyList<ActionEffect> effects), Is.True);
			Assert.That(effects.Count, Is.EqualTo(2));
			Assert.That((effects[0].Need, effects[0].Amount), Is.EqualTo((NeedKind.Energy, 5m)));
			Assert.That((effects[1].Need, effects[1].Amount), Is.EqualTo((NeedKind.Hunger, 12m)));

			Assert.That(ActionEffectParser.TryParse("none", null, out effects), Is.True);
			Assert.That(effects, Is.Empty);

			Assert.That(ActionEffectParser.TryParse("hunger:food_value", null, out effects), Is.False);
			Assert.That(effects, Is.Null);
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void Run_ConstructorRejectsEmptyRunIds(string runId)
		{
			Assert.Throws<ArgumentException>(() => CreateRun(runId, "energy:+1", 1, CreateNeeds(NeedKind.Energy, LowPoints), new ActionEffectLedger()));
		}

		[TestCase(0)]
		[TestCase(-1)]
		public void Run_ConstructorRejectsNonPositiveDurations(int durationTicks)
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => CreateRun("sleep#valid", "energy:+1", durationTicks, CreateNeeds(NeedKind.Energy, LowPoints), new ActionEffectLedger()));
		}

		[Test]
		public void Run_ConstructorRejectsNullDependencies()
		{
			IReadOnlyList<ActionEffect> effects = ActionEffectParser.Parse("energy:+1");
			NeedsState needs = CreateNeeds(NeedKind.Energy, LowPoints);
			ActionEffectLedger ledger = new ActionEffectLedger();

			Assert.Throws<ArgumentNullException>(() => new ActionEffectRun("sleep#null-effects", null, 1, needs, ledger));
			Assert.Throws<ArgumentNullException>(() => new ActionEffectRun("sleep#null-needs", effects, 1, null, ledger));
			Assert.Throws<ArgumentNullException>(() => new ActionEffectRun("sleep#null-ledger", effects, 1, needs, null));
		}

		[Test]
		public void Run_ConstructorRejectsCommittedRunId()
		{
			ActionEffectLedger ledger = new ActionEffectLedger();
			ledger.TryCommit("sleep#committed");

			Assert.Throws<InvalidOperationException>(() => CreateRun("sleep#committed", "energy:+1", 1, CreateNeeds(NeedKind.Energy, LowPoints), ledger));
		}

		[Test]
		public void Run_ConstructorCreatesPendingRun()
		{
			ActionEffectRun run = CreateRun("sleep#pending", "energy:+1", 2, CreateNeeds(NeedKind.Energy, LowPoints), new ActionEffectLedger());

			Assert.That(run.RunId, Is.EqualTo("sleep#pending"));
			Assert.That(run.DurationTicks, Is.EqualTo(2));
			Assert.That(run.State, Is.EqualTo(ActionEffectRunState.Pending));
			Assert.That(run.PerformedTicks, Is.Zero);
			Assert.That(run.IsFinished, Is.False);
		}

		[Test]
		public void Sleep_GivesEnergyInProportionAndCommitsOnce()
		{
			NeedsState needs = CreateNeeds(NeedKind.Energy, LowPoints);
			ActionEffectLedger ledger = new ActionEffectLedger();
			ActionEffectRun run = CreateRun("sleep#1", "energy:+85", SleepTicks, needs, ledger);

			run.Start();
			run.AdvanceTo(SleepTicks / 2);
			Assert.That(needs.PointsOf(NeedKind.Energy), Is.EqualTo(LowPoints + SleepEnergy / 2));

			Assert.That(run.Complete(), Is.True);
			Assert.That(needs.PointsOf(NeedKind.Energy), Is.EqualTo(LowPoints + SleepEnergy));
			Assert.That(run.State, Is.EqualTo(ActionEffectRunState.Committed));

			Assert.That(run.Complete(), Is.False);
			run.AdvanceTo(SleepTicks);
			run.Cancel();
			Assert.That(needs.PointsOf(NeedKind.Energy), Is.EqualTo(LowPoints + SleepEnergy));
			Assert.That(ledger.CommittedCount, Is.EqualTo(1));
			Assert.Throws<InvalidOperationException>(() => CreateRun("sleep#1", "energy:+85", SleepTicks, needs, ledger));
		}

		[Test]
		public void Cancel_KeepsWhatWasReceivedAndNeverCommits()
		{
			NeedsState needs = CreateNeeds(NeedKind.Energy, LowPoints);
			ActionEffectLedger ledger = new ActionEffectLedger();
			ActionEffectRun run = CreateRun("sleep#2", "energy:+85", SleepTicks, needs, ledger);

			run.Start();
			run.AdvanceTo(120);
			run.Cancel();
			run.AdvanceTo(SleepTicks);

			Assert.That(needs.PointsOf(NeedKind.Energy), Is.EqualTo(LowPoints + SleepEnergy * 120 / SleepTicks));
			Assert.That(run.State, Is.EqualTo(ActionEffectRunState.Cancelled));
			Assert.That(run.Complete(), Is.False);
			Assert.That(ledger.CommittedCount, Is.EqualTo(0));
		}

		[Test]
		public void CancelBeforeStart_ChangesNothing()
		{
			NeedsState needs = CreateNeeds(NeedKind.Energy, LowPoints);
			ActionEffectRun run = CreateRun("sleep#3", "energy:+85", SleepTicks, needs, new ActionEffectLedger());

			run.AdvanceTo(100);
			run.Cancel();

			Assert.That(needs.PointsOf(NeedKind.Energy), Is.EqualTo(LowPoints));
		}

		[Test]
		public void Shower_AndEat_UseTheirOwnAmounts()
		{
			NeedsState needs = CreateNeeds(NeedKind.Hygiene, LowPoints);
			needs.SetPoints(NeedKind.Hunger, LowPoints);
			ActionEffectRun shower = CreateRun("shower#1", "hygiene:+65", ShowerTicks, needs, new ActionEffectLedger());
			ActionEffectRun eat = new ActionEffectRun("eat#1", ActionEffectParser.Parse("hunger:food_value", 20m), 25, needs, new ActionEffectLedger());

			shower.Start();
			shower.Complete();
			eat.Start();
			eat.AdvanceTo(10);
			eat.Cancel();

			Assert.That(needs.PointsOf(NeedKind.Hygiene), Is.EqualTo(LowPoints + ShowerHygiene));
			Assert.That(needs.PointsOf(NeedKind.Hunger), Is.EqualTo(LowPoints + 20m * 10 / 25));
		}

		[Test]
		public void Relax_AppliesBothEffectsAndSitComfortIsContextOnly()
		{
			NeedsState needs = CreateNeeds(NeedKind.Fun, LowPoints);
			needs.SetPoints(NeedKind.Energy, LowPoints);
			ActionEffectRun relax = CreateRun("relax#1", "fun:+15;energy:+5", 45, needs, new ActionEffectLedger());
			ActionEffectRun sit = CreateRun("sit#1", "comfort:+2", 10, needs, new ActionEffectLedger());

			relax.Start();
			relax.Complete();
			sit.Start();
			Assert.That(needs.Comfort, Is.EqualTo(2));
			sit.AdvanceTo(5);
			sit.Complete();

			Assert.That(needs.PointsOf(NeedKind.Fun), Is.EqualTo(LowPoints + 15m));
			Assert.That(needs.PointsOf(NeedKind.Energy), Is.EqualTo(LowPoints + 5m));
			Assert.That(needs.Comfort, Is.EqualTo(0));
		}

		[Test]
		public void Comfort_IsReleasedOnCancelAndRespectsTheCap()
		{
			NeedsState needs = CreateNeeds(NeedKind.Fun, LowPoints);
			needs.SetComfort(NeedsRules.MaximumComfort - 1);
			ActionEffectRun sit = CreateRun("sit#2", "comfort:+2", 10, needs, new ActionEffectLedger());

			sit.Start();
			Assert.That(needs.Comfort, Is.EqualTo(NeedsRules.MaximumComfort));
			sit.Cancel();

			Assert.That(needs.Comfort, Is.EqualTo(NeedsRules.MaximumComfort - 1));
		}

		[Test]
		public void Delivery_IsExactForAnyStepSize()
		{
			NeedsState whole = CreateNeeds(NeedKind.Hygiene, 0m);
			NeedsState oneByOne = CreateNeeds(NeedKind.Hygiene, 0m);
			NeedsState irregular = CreateNeeds(NeedKind.Hygiene, 0m);
			ActionEffectRun runWhole = CreateRun("a", "hygiene:+65", 7, whole, new ActionEffectLedger());
			ActionEffectRun runSingle = CreateRun("b", "hygiene:+65", 7, oneByOne, new ActionEffectLedger());
			ActionEffectRun runIrregular = CreateRun("c", "hygiene:+65", 7, irregular, new ActionEffectLedger());

			runWhole.Start();
			runWhole.Complete();
			runSingle.Start();

			for (int tick = 1; tick <= 7; tick++)
			{
				runSingle.AdvanceTo(tick);
			}

			runSingle.Complete();
			runIrregular.Start();
			runIrregular.AdvanceTo(3);
			runIrregular.AdvanceTo(2);
			runIrregular.AdvanceTo(6);
			runIrregular.Complete();

			Assert.That(whole.PointsOf(NeedKind.Hygiene), Is.EqualTo(ShowerHygiene));
			Assert.That(oneByOne.PointsOf(NeedKind.Hygiene), Is.EqualTo(ShowerHygiene));
			Assert.That(irregular.PointsOf(NeedKind.Hygiene), Is.EqualTo(ShowerHygiene));
		}

		[Test]
		public void Delivery_ClampsAtTheEndOfTheScale()
		{
			NeedsState needs = CreateNeeds(NeedKind.Energy, 90m);
			ActionEffectRun run = CreateRun("sleep#4", "energy:+85", SleepTicks, needs, new ActionEffectLedger());

			run.Start();
			run.Complete();

			Assert.That(needs.PointsOf(NeedKind.Energy), Is.EqualTo(NeedsRules.MaximumPoints));
		}

		[Test]
		public void Service_AppliesEffectsAndHandlesEveryCancelStage()
		{
			CharacterRegistry characters = ActionTestWorld.Characters(Actor, "actor.b");
			ActionService service = new ActionService(CreateCatalog(), characters, ActionTestWorld.Objects((Bed, BedSlot)), GameEdition.Full, ApproachTimeoutTicks);
			NeedsState needs = characters.Get(Actor).Needs;
			needs.SetPoints(NeedKind.Energy, LowPoints);
			ActionCommand command = new ActionCommand(Actor, Bed, BedSlot, "sleep");

			ActionExecution cancelledInApproach = service.Submit(command).Execution;
			service.Advance(10);
			Assert.That(needs.PointsOf(NeedKind.Energy), Is.EqualTo(LowPoints));
			service.Cancel(Actor);
			Assert.That(cancelledInApproach.Outcome, Is.EqualTo(ActionOutcome.Cancelled));
			Assert.That(service.IsSlotFreeFor(BedSlot, "actor.b"), Is.True);

			service.NotifyUnreachable(service.Submit(command).Execution.ExecutionId);
			Assert.That(needs.PointsOf(NeedKind.Energy), Is.EqualTo(LowPoints));

			service.Submit(command);
			service.Advance(ApproachTimeoutTicks + 1);
			Assert.That(service.CurrentOf(Actor), Is.Null);
			Assert.That(needs.PointsOf(NeedKind.Energy), Is.EqualTo(LowPoints));

			service.NotifyArrived(service.Submit(command).Execution.ExecutionId);
			service.Advance(SleepTicks / 4);
			Assert.That(needs.PointsOf(NeedKind.Energy), Is.EqualTo(LowPoints + SleepEnergy / 4));
			service.Cancel(Actor);
			service.Advance(SleepTicks);
			Assert.That(needs.PointsOf(NeedKind.Energy), Is.EqualTo(LowPoints + SleepEnergy / 4));
			Assert.That(service.CommittedEffectCount, Is.EqualTo(0));
			Assert.That(service.IsSlotFreeFor(BedSlot, "actor.b"), Is.True);

			needs.SetPoints(NeedKind.Energy, LowPoints);
			service.NotifyArrived(service.Submit(command).Execution.ExecutionId);
			service.Advance(SleepTicks - 1);
			service.Advance(1000);
			service.Advance(1000);
			Assert.That(needs.PointsOf(NeedKind.Energy), Is.EqualTo(LowPoints + SleepEnergy));
			Assert.That(service.CommittedEffectCount, Is.EqualTo(1));
			Assert.That(service.ActiveCount, Is.EqualTo(0));
		}

		[Test]
		public void Service_RefusesUnknownOrUnsupportedActionsWithoutSideEffects()
		{
			CharacterRegistry characters = ActionTestWorld.Characters(Actor);
			ActionService service = new ActionService(CreateCatalog(), characters, ActionTestWorld.Objects((Bed, BedSlot)), GameEdition.Full, ApproachTimeoutTicks);

			Assert.That(service.Submit(new ActionCommand(Actor, Bed, BedSlot, "clean")).Failure, Is.EqualTo(ActionFailure.Unavailable));
			Assert.That(service.Submit(new ActionCommand(Actor, Bed, BedSlot, "ghost")).Failure, Is.EqualTo(ActionFailure.UnknownAction));
			Assert.That(service.ActiveCount, Is.EqualTo(0));
			Assert.That(service.SlotOwnerOf(BedSlot), Is.Null);
		}

		[Test]
		public void RealCatalog_FiveHouseholdActionsMatchActionsCsv()
		{
			GameDataDefinitionImportPlan plan = GameDataDefinitionImporter.CreateProjectPlan();
			GameDataDefinitionsAsset asset = ScriptableObject.CreateInstance<GameDataDefinitionsAsset>();

			try
			{
				asset.ReplaceImportedRows(plan.Rows);
				GameDataCatalog catalog = GameDataDefinitionLoader.Load(asset);
				NeedsRules rules = NeedsRules.FromCatalog(catalog);

				Assert.That(DeliveredBy(catalog, rules, "sleep", 480, NeedKind.Energy), Is.EqualTo(85m));
				Assert.That(DeliveredBy(catalog, rules, "shower", 15, NeedKind.Hygiene), Is.EqualTo(65m));
				Assert.That(DeliveredBy(catalog, rules, "relax", 45, NeedKind.Fun), Is.EqualTo(15m));
				Assert.That(DeliveredBy(catalog, rules, "relax", 45, NeedKind.Energy), Is.EqualTo(5m));
				Assert.That(DeliveredBy(catalog, rules, "sit", 10, NeedKind.Energy), Is.EqualTo(0m));
				Assert.That(DeliveredBy(catalog, rules, "eat", 25, NeedKind.Hunger, 10m), Is.EqualTo(10m));
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(asset);
			}
		}

		private static decimal DeliveredBy(GameDataCatalog catalog, NeedsRules rules, string actionId, int expectedMinutes, NeedKind need, decimal? foodValue = null)
		{
			Assert.That(catalog.TryGetAction(actionId, out ContentAction action), Is.True, actionId);
			Assert.That(action.Minutes, Is.EqualTo(expectedMinutes), actionId);

			NeedsState needs = new NeedsState(rules);
			needs.SetPoints(need, 0m);
			ActionEffectRun run = new ActionEffectRun(actionId + "#real", ActionEffectParser.Parse(action.EffectHint, foodValue), action.Minutes, needs, new ActionEffectLedger());
			run.Start();
			run.Complete();

			return needs.PointsOf(need);
		}

		private static ActionEffectRun CreateRun(string runId, string effects, int ticks, NeedsState needs, ActionEffectLedger ledger)
		{
			return new ActionEffectRun(runId, ActionEffectParser.Parse(effects), ticks, needs, ledger);
		}

		private static NeedsState CreateNeeds(NeedKind need, decimal points)
		{
			NeedsState needs = new NeedsState(CreateRules());
			needs.SetPoints(need, points);

			return needs;
		}

		private static NeedsRules CreateRules()
		{
			return new NeedsRules(new[] { 3m, 4m, 2.5m, 2m, 2.5m }, 30m, 15m, 75m);
		}

		private static GameDataCatalog CreateCatalog()
		{
			ContentAction sleep = new ContentAction("sleep", SleepTicks, "energy:+85", "", "", "none", "bed", "", EditionAvailability.AllEditions, ContentStatus.Implemented);
			ContentAction clean = new ContentAction("clean", 10, "cleanliness:+10", "", "", "none", "floor", "", EditionAvailability.AllEditions, ContentStatus.Implemented);

			return ActionTestWorld.Catalog(sleep, clean);
		}
	}
}
