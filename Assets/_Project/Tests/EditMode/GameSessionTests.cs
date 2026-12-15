using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Needs;
using NUnit.Framework;

using ContentAction = LifeSim.Gameplay.Content.ActionDefinition;

namespace LifeSim.Tests
{
	public sealed class GameSessionTests
	{
		private const string Player = "actor.a";
		private const string PlayerAccount = "account.actor.a";
		private const string Bed = "bed_basic";
		private const string BedSlot = "bed_basic.slot0";
		private const string Shop = "external.shop";
		private const int StartHour = 8;
		private const int MinutesPerHour = 60;
		private const int AutonomyCooldown = 60;
		private const float FrameSeconds = 0.25f;
		private const int FramesPerGameHour = 240;
		private const decimal StartCash = 500m;

		private static GameSessionSettings Settings()
		{
			return new GameSessionSettings(Player, PlayerAccount, StartHour, GameEdition.Full, AutonomyCooldown);
		}

		private static GameSession Start()
		{
			GameSession session = GameSession.StartNew(Settings(), CreateCatalog());
			session.Objects.Register(Bed, Bed, new[] { BedSlot });

			return session;
		}

		private static void RunFrames(GameSession session, int frames)
		{
			for (int frame = 0; frame < frames; frame++)
			{
				session.Runner.Advance(FrameSeconds);
			}
		}

		[Test]
		public void RunnerUsesOneClockWithOneOrTwentyFourNpcs()
		{
			using GameSession oneNpc = Start();
			using GameSession manyNpcs = Start();

			oneNpc.Characters.Register("npc.0", CharacterControl.Npc, "account.npc.0");

			for (int index = 0; index < 24; index++)
			{
				manyNpcs.Characters.Register("npc." + index, CharacterControl.Npc, "account.npc." + index);
			}

			long startTick = oneNpc.Clock.Tick;
			RunFrames(oneNpc, FramesPerGameHour);
			RunFrames(manyNpcs, FramesPerGameHour);

			Assert.That(oneNpc.Clock.Tick, Is.GreaterThan(startTick));
			Assert.That(manyNpcs.Clock.Tick, Is.EqualTo(oneNpc.Clock.Tick));
		}

		[Test]
		public void StartNew_OpensThePlayerAccountRegistersThePlayerAndStartsAtTheStartHour()
		{
			using (GameSession session = Start())
			{
				Assert.That(session.PlayerActorId, Is.EqualTo(Player));
				Assert.That(session.Clock.Tick, Is.EqualTo(StartHour * MinutesPerHour));
				Assert.That(session.Ledger.BalanceOf(PlayerAccount), Is.EqualTo(Money.FromUnits(StartCash)));
				Assert.That(session.Ledger.OwnerOf(PlayerAccount), Is.EqualTo(Player));
				Assert.That(session.Characters.Get(Player).Control, Is.EqualTo(CharacterControl.Player));
				Assert.That(session.Characters.Get(Player).AccountId, Is.EqualTo(PlayerAccount));
				Assert.That(session.Characters.All.Count, Is.EqualTo(1));
				Assert.That(session.Actions.CurrentOf(Player), Is.Null);
				Assert.That(session.IsDisposed, Is.False);
				Assert.That(session.Runner.IsClosed, Is.False);
			}
		}

		[Test]
		public void CharacterDefinition_CopiesIdentityListsAndRejectsDuplicateIds()
		{
			List<string> traits = new List<string> { "creative" };
			CharacterDefinition definition = new CharacterDefinition("actor.a", "Alex", "appearance.men.casual", traits, new[] { "freedom" }, new[] { "books" });

			traits[0] = "frugal";

			Assert.That(definition.Traits, Is.EqualTo(new[] { "creative" }));
			Assert.That(definition.Values, Is.EqualTo(new[] { "freedom" }));
			Assert.That(definition.Interests, Is.EqualTo(new[] { "books" }));
			Assert.Throws<NotSupportedException>(() => ((IList<string>)definition.Traits).Add("sociable"));
			Assert.Throws<ArgumentException>(() => new CharacterDefinition("actor.b", "Sam", "appearance.women.casual", new[] { "creative", "creative" }, new string[0], new string[0]));
		}

		[Test]
		public void StartNew_RegistersThreeDefinitionsWithStableIdsAndOneInitialPlayerActorId()
		{
			CharacterDefinition[] definitions =
			{
				new CharacterDefinition("actor.a", "Alex", "appearance.men.casual", new[] { "creative" }, new[] { "freedom" }, new[] { "books" }),
				new CharacterDefinition("actor.b", "Sam", "appearance.women.casual", new[] { "sociable" }, new[] { "connection" }, new[] { "cooking" }),
				new CharacterDefinition("actor.c", "Taylor", "appearance.men.casual2", new[] { "reliable" }, new[] { "security" }, new[] { "games" })
			};

			using (GameSession session = GameSession.StartNew(Settings(), CreateCatalog(), definitions))
			{
				Assert.That(session.Characters.All.Count, Is.EqualTo(3));
				Assert.That(session.Characters.All[0].Id, Is.EqualTo("actor.a"));
				Assert.That(session.Characters.All[1].Id, Is.EqualTo("actor.b"));
				Assert.That(session.Characters.All[2].Id, Is.EqualTo("actor.c"));
				Assert.That(session.PlayerActorId, Is.EqualTo(Player));
				Assert.That(session.ControlledActorId, Is.EqualTo(Player));
				Assert.That(session.Characters.Get(Player).AccountId, Is.EqualTo(PlayerAccount));
				Assert.That(session.Ledger.BalanceOf("account.actor.b"), Is.EqualTo(Money.Zero));
				Assert.That(session.TryControl("actor.b"), Is.True);
				Assert.That(session.ControlledActorId, Is.EqualTo("actor.b"));
				Assert.That(session.PlayerActorId, Is.EqualTo(Player));
			}
		}

		[Test]
		public void CharacterState_StoresNeedsSkillsHomeAndPlansWithoutChangingDefinition()
		{
			using (GameSession session = Start())
			{
				Character character = session.Characters.Get(Player);
				character.State.SetSkillLevel("cooking", 42);
				character.State.SetHome("unit.home.01");
				character.State.SetPlans(new[] { "goal.learn.cooking", "goal.meet.neighbor" });
				character.Needs.Change(NeedKind.Hunger, -5m);

				Assert.That(character.State.SkillLevels["cooking"], Is.EqualTo(42));
				Assert.That(character.State.HomeId, Is.EqualTo("unit.home.01"));
				Assert.That(character.State.Plans, Is.EqualTo(new[] { "goal.learn.cooking", "goal.meet.neighbor" }));
				Assert.That(character.Definition.Name, Is.EqualTo(Player));
				Assert.Throws<ArgumentOutOfRangeException>(() => character.State.SetSkillLevel("cooking", 101));
				Assert.Throws<ArgumentException>(() => character.State.SetPlans(new[] { "goal.one", "goal.one" }));
			}
		}

		[Test]
		public void StartNew_RejectsMissingArguments()
		{
			Assert.Throws<ArgumentNullException>(() => GameSession.StartNew(null, CreateCatalog()));
			Assert.Throws<ArgumentNullException>(() => GameSession.StartNew(Settings(), null));
		}

		[Test]
		public void Settings_RejectInvalidValues()
		{
			Assert.Throws<ArgumentException>(() => new GameSessionSettings(" ", PlayerAccount, StartHour, GameEdition.Full, AutonomyCooldown));
			Assert.Throws<ArgumentException>(() => new GameSessionSettings(Player, string.Empty, StartHour, GameEdition.Full, AutonomyCooldown));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameSessionSettings(Player, PlayerAccount, -1, GameEdition.Full, AutonomyCooldown));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameSessionSettings(Player, PlayerAccount, 24, GameEdition.Full, AutonomyCooldown));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameSessionSettings(Player, PlayerAccount, StartHour, GameEdition.Full, -1));
			Assert.Throws<ArgumentOutOfRangeException>(() => new GameSessionSettings(Player, PlayerAccount, StartHour, (GameEdition)99, AutonomyCooldown));
		}

		[Test]
		public void TwoSessionsShareNoClockLedgerCharactersOrActionRuns()
		{
			using (GameSession first = Start())
			using (GameSession second = Start())
			{
				first.Actions.NotifyArrived(first.Actions.Submit(new ActionCommand(Player, Bed, BedSlot, "sleep")).Execution.ExecutionId);
				first.Characters.Register("actor.extra", CharacterControl.Npc, "account.actor.extra");
				first.Ledger.Post(new Transaction("tx.first", Party.ForAccount(PlayerAccount), Party.ForExternal(Shop), Money.FromUnits(10m), "test", first.Clock.Tick, "unit test"));
				RunFrames(first, FramesPerGameHour);

				Assert.That(first.Clock.Tick, Is.EqualTo(StartHour * MinutesPerHour + MinutesPerHour));
				Assert.That(first.Actions.CurrentOf(Player), Is.Not.Null);
				Assert.That(first.Ledger.BalanceOf(PlayerAccount), Is.EqualTo(Money.FromUnits(StartCash - 10m)));

				Assert.That(second.Clock.Tick, Is.EqualTo(StartHour * MinutesPerHour));
				Assert.That(second.Actions.CurrentOf(Player), Is.Null);
				Assert.That(second.Actions.SlotOwnerOf(BedSlot), Is.Null);
				Assert.That(second.Ledger.BalanceOf(PlayerAccount), Is.EqualTo(Money.FromUnits(StartCash)));
				Assert.That(second.Ledger.FindTransaction("tx.first"), Is.Null);
				Assert.That(second.Characters.Contains("actor.extra"), Is.False);
			}
		}

		[Test]
		public void Dispose_CancelsRunsReleasesSlotsAndClosesTheRunner()
		{
			GameSession session = Start();
			session.Actions.NotifyArrived(session.Actions.Submit(new ActionCommand(Player, Bed, BedSlot, "sleep")).Execution.ExecutionId);
			List<ActionExecution> changes = new List<ActionExecution>();
			session.Actions.ExecutionChanged += changes.Add;

			session.Dispose();
			long tickAtDispose = session.Clock.Tick;

			Assert.That(session.IsDisposed, Is.True);
			Assert.That(session.Runner.IsClosed, Is.True);
			Assert.That(session.Actions.CurrentOf(Player), Is.Null);
			Assert.That(session.Actions.SlotOwnerOf(BedSlot), Is.Null);
			Assert.That(changes.Count, Is.GreaterThan(0));
			Assert.That(session.Runner.Advance(FrameSeconds * FramesPerGameHour), Is.EqualTo(0));
			Assert.That(session.Runner.TimeScale, Is.EqualTo(0f));
			Assert.That(session.Clock.Tick, Is.EqualTo(tickAtDispose));
		}

		[Test]
		public void Dispose_IsIdempotent()
		{
			GameSession session = Start();

			session.Dispose();

			Assert.DoesNotThrow(() => session.Dispose());
			Assert.That(session.IsDisposed, Is.True);
		}

		[Test]
		public void NewSessionAfterDisposeStartsFromScratch()
		{
			GameSession old = Start();
			old.Actions.NotifyArrived(old.Actions.Submit(new ActionCommand(Player, Bed, BedSlot, "sleep")).Execution.ExecutionId);
			RunFrames(old, FramesPerGameHour);
			old.Ledger.Post(new Transaction("tx.old", Party.ForAccount(PlayerAccount), Party.ForExternal(Shop), Money.FromUnits(10m), "test", old.Clock.Tick, "unit test"));
			old.Dispose();

			using (GameSession fresh = Start())
			{
				Assert.That(fresh, Is.Not.SameAs(old));
				Assert.That(fresh.Clock.Tick, Is.EqualTo(StartHour * MinutesPerHour));
				Assert.That(fresh.Ledger.BalanceOf(PlayerAccount), Is.EqualTo(Money.FromUnits(StartCash)));
				Assert.That(fresh.Ledger.Entries.Count, Is.EqualTo(1));
				Assert.That(fresh.Actions.CurrentOf(Player), Is.Null);
				Assert.That(fresh.Runner.IsClosed, Is.False);
				Assert.That(fresh.Runner.Advance(FrameSeconds * FramesPerGameHour), Is.GreaterThan(0));
			}
		}

		[Test]
		public void Control_StartsOnThePlayerAndOnlyPlayerCharactersCanBeControlled()
		{
			using (GameSession session = Start())
			{
				AddCharacter(session, "actor.b", CharacterControl.Player);
				AddCharacter(session, "npc.1", CharacterControl.Npc);

				Assert.That(session.ControlledActorId, Is.EqualTo(Player));
				Assert.That(session.TryControl("npc.1"), Is.False);
				Assert.That(session.TryControl("ghost"), Is.False);
				Assert.That(session.TryControl(null), Is.False);
				Assert.That(session.ControlledActorId, Is.EqualTo(Player));
				Assert.That(session.TryControl("actor.b"), Is.True);
				Assert.That(session.ControlledActorId, Is.EqualTo("actor.b"));
				Assert.That(session.PlayerActorId, Is.EqualTo(Player));
			}
		}

		[Test]
		public void Control_SwitchingIsPublishedOnceAndRepeatsAreSilent()
		{
			using (GameSession session = Start())
			{
				AddCharacter(session, "actor.b", CharacterControl.Player);
				List<string> changes = new List<string>();
				session.ControlledActorChanged += changes.Add;

				Assert.That(session.TryControl(Player), Is.True);
				Assert.That(session.TryControl("actor.b"), Is.True);
				Assert.That(session.TryControl("actor.b"), Is.True);
				Assert.That(session.TryControl("npc.missing"), Is.False);
				Assert.That(session.TryControl(Player), Is.True);

				Assert.That(changes, Is.EqualTo(new[] { "actor.b", Player }));
			}
		}

		[Test]
		public void Control_AClosedSessionRefusesToSwitch()
		{
			GameSession session = Start();
			AddCharacter(session, "actor.b", CharacterControl.Player);
			session.Dispose();

			Assert.That(session.TryControl("actor.b"), Is.False);
			Assert.That(session.ControlledActorId, Is.EqualTo(Player));
		}

		[Test]
		public void World_NpcActivityNeitherMovesTheControlNorWaitsForAnyView()
		{
			using (GameSession session = Start())
			{
				AddCharacter(session, "npc.1", CharacterControl.Npc);
				AddCharacter(session, "npc.2", CharacterControl.Npc);
				session.Objects.Register("bed.second", Bed, new[] { "bed.second.slot0" });
				List<string> changes = new List<string>();
				session.ControlledActorChanged += changes.Add;
				SubmitResult sleep = session.Actions.Submit(new ActionCommand("npc.1", "bed.second", "bed.second.slot0", "sleep"));
				session.Actions.NotifyArrived(sleep.Execution.ExecutionId);
				long before = session.Clock.Tick;
				decimal energyBefore = session.Characters.Get("npc.1").Needs.PointsOf(NeedKind.Energy);
				decimal playerHunger = session.Characters.Get(Player).Needs.PointsOf(NeedKind.Hunger);

				RunFrames(session, FramesPerGameHour);

				Assert.That(session.Clock.Tick, Is.GreaterThan(before));
				Assert.That(session.Characters.Get("npc.1").Needs.PointsOf(NeedKind.Energy), Is.Not.EqualTo(energyBefore));
				Assert.That(session.Characters.Get(Player).Needs.PointsOf(NeedKind.Hunger), Is.LessThan(playerHunger));
				Assert.That(session.ControlledActorId, Is.EqualTo(Player));
				Assert.That(changes, Is.Empty);
			}
		}

		private static void AddCharacter(GameSession session, string actorId, CharacterControl control)
		{
			string accountId = "account." + actorId;
			session.Ledger.OpenAccount(accountId, actorId, Money.Zero, session.Clock.Tick);
			session.Characters.Register(actorId, control, accountId);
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
			parameters.Add(new ParameterDefinition("economy", "start_cash", StartCash, "units", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "legacy_contract"));

			ContentAction sleep = new ContentAction("sleep", 480, "energy:+85", "", "", "none", "bed", "", EditionAvailability.AllEditions, ContentStatus.Implemented);

			ItemDefinition bed = new ItemDefinition(Bed, "furniture", 0, 1, 0, 1m, 2m, "floor", new[] { "sleep" }, EditionAvailability.AllEditions);

			return new GameDataCatalog(new[] { bed }, new FoodDefinition[0], new RecipeDefinition[0], new[] { sleep }, parameters);
		}

		private static void AddNeed(List<ParameterDefinition> parameters, string key, decimal value)
		{
			parameters.Add(new ParameterDefinition("needs", key, value, "points", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "legacy_contract"));
		}
	}
}
