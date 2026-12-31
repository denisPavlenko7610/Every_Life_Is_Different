using System;
using System.Collections.Generic;
using LifeSim.Application.Simulation;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.AI;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Housing;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.Knowledge;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Relationships;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Gameplay.World;
using LifeSim.Gameplay.World.Weather;

namespace LifeSim.Application.Session
{
	public sealed class GameSession : IDisposable
	{
		public const int SaveSchemaVersion = 10;
		public const string LoadPauseOwnerId = "save.load";

		private string _controlledActorId;

		private GameSession(
			GameSessionSettings settings,
			GameDataCatalog catalog,
			GameClock clock,
			Ledger ledger,
			HomeBuildService homes,
			Pantry pantry,
			KitchenService kitchen,
			CharacterRegistry characters,
			RelationshipService relationships,
			WorldFactRegistry worldFacts,
			KnowledgeService knowledge,
			MemoryService memory,
			WorldObjectRegistry objects,
			ActionService actions,
			SocialActionHandler socialActions,
			ActionQueueService queue,
			NpcRandomStreams randomStreams,
			NpcUtilityPlanner utilityPlanner,
			SimulationRunner runner,
			ITravelRouteProvider travelRouteProvider)
		{
			Settings = settings;
			Catalog = catalog;
			Clock = clock;
			Ledger = ledger;
			Homes = homes;
			Pantry = pantry;
			Kitchen = kitchen;
			Characters = characters;
			Relationships = relationships;
			WorldFacts = worldFacts;
			Knowledge = knowledge;
			Memory = memory;
			Objects = objects;
			Actions = actions;
			SocialActions = socialActions;
			Queue = queue;
			RandomStreams = randomStreams;
			UtilityPlanner = utilityPlanner;
			Runner = runner;
			TravelRouteProvider = travelRouteProvider;
			Weather = new WeatherForecast(settings.Seed, clock.Settings.StartTick);
			_controlledActorId = settings.PlayerActorId;
			Actions.ExecutionChanged += OnExecutionChanged;
		}

		public event Action<string> ControlledActorChanged;

		public GameSessionSettings Settings { get; }

		public string PlayerActorId => Settings.PlayerActorId;

		public string ControlledActorId => _controlledActorId;

		public GameDataCatalog Catalog { get; }

		public GameClock Clock { get; }

		public WeatherForecast Weather { get; }

		public Ledger Ledger { get; }

		public HomeBuildService Homes { get; }

		public Pantry Pantry { get; }

		public KitchenService Kitchen { get; }

		public CharacterRegistry Characters { get; }

		public RelationshipService Relationships { get; }

		public WorldFactRegistry WorldFacts { get; }

		public KnowledgeService Knowledge { get; }

		public MemoryService Memory { get; }

		public WorldObjectRegistry Objects { get; }

		public ActionService Actions { get; }

		public SocialActionHandler SocialActions { get; }

		public ActionQueueService Queue { get; }

		public NpcRandomStreams RandomStreams { get; }

		public NpcUtilityPlanner UtilityPlanner { get; }

		public SimulationRunner Runner { get; }

		public ITravelRouteProvider TravelRouteProvider { get; }

		public bool IsDisposed { get; private set; }

		public static GameSession StartNew(GameSessionSettings settings, GameDataCatalog catalog)
		{

			return StartNewWithRouteProvider(settings, catalog, null);
		}

		public static GameSession StartNewWithRouteProvider(GameSessionSettings settings, GameDataCatalog catalog, ITravelRouteProvider travelRouteProvider)
		{
			if (settings == null)
			{
				throw new ArgumentNullException(nameof(settings));
			}

			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			CharacterDefinition definition = new CharacterDefinition(
				settings.PlayerActorId,
				settings.PlayerActorId,
				CharacterDefinition.UnassignedAppearanceId,
				new string[0],
				new string[0],
				new string[0]);

			return StartNew(settings, catalog, new[] { definition }, travelRouteProvider);
		}

		public static GameSession StartNew(
			GameSessionSettings settings,
			GameDataCatalog catalog,
			IReadOnlyList<CharacterDefinition> definitions,
			ITravelRouteProvider travelRouteProvider = null)
		{
			if (settings == null)
			{
				throw new ArgumentNullException(nameof(settings));
			}

			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			if (definitions == null || definitions.Count == 0)
			{
				throw new ArgumentException("At least one character definition is required.", nameof(definitions));
			}

			HashSet<string> characterIds = new HashSet<string>(StringComparer.Ordinal);
			HashSet<string> accountIds = new HashSet<string>(StringComparer.Ordinal);
			bool containsPlayerActor = false;

			for (int index = 0; index < definitions.Count; index++)
			{
				CharacterDefinition definition = definitions[index];

				if (definition == null || !characterIds.Add(definition.Id))
				{
					throw new ArgumentException("Character definitions must be non-null and have unique ids.", nameof(definitions));
				}

				bool isPlayer = definition.Id == settings.PlayerActorId;
				string accountId = isPlayer ? settings.PlayerAccountId : "account." + definition.Id;

				if (!accountIds.Add(accountId))
				{
					throw new ArgumentException("Character definitions must resolve to unique account ids.", nameof(definitions));
				}

				containsPlayerActor |= isPlayer;
			}

			if (!containsPlayerActor)
			{
				throw new ArgumentException("Definitions must include the configured player actor.", nameof(definitions));
			}

			foreach (string npcActorId in settings.NpcActorIds)
			{
				if (!characterIds.Contains(npcActorId))
				{
					throw new ArgumentException("Configured NPC '" + npcActorId + "' has no character definition.", nameof(definitions));
				}
			}

			NeedsRules needsRules = NeedsRules.FromCatalog(catalog);
			EconomyRules economyRules = EconomyRules.FromCatalog(catalog);
			GameClock clock = new GameClock(new GameClockSettings(settings.StartHour * GameCalendar.MinutesPerHour));
			Ledger ledger = new Ledger();
			CharacterRegistry characters = new CharacterRegistry(needsRules);

			foreach (CharacterDefinition definition in definitions)
			{
				bool isPlayer = definition.Id == settings.PlayerActorId;
				string accountId = isPlayer ? settings.PlayerAccountId : "account." + definition.Id;
				Money startingBalance = isPlayer || settings.IsNpcActor(definition.Id) ? economyRules.StartingBalance : Money.Zero;

				if (ledger.OpenAccount(accountId, definition.Id, startingBalance, clock.Tick) != OpenAccountStatus.Opened)
				{
					throw new InvalidOperationException("A character account could not be opened.");
				}

				CharacterControl control = settings.IsNpcActor(definition.Id) ? CharacterControl.Npc : CharacterControl.Player;
				characters.Register(definition, control, accountId);
			}

			RelationshipService relationships = new RelationshipService(characters);
			WorldFactRegistry worldFacts = new WorldFactRegistry(characters);
			KnowledgeService knowledge = new KnowledgeService(characters, worldFacts);
			MemoryService memory = new MemoryService(characters, worldFacts, knowledge);
			Pantry pantry = new Pantry();
			KitchenService kitchen = new KitchenService(catalog, ledger, pantry);
			WorldObjectRegistry objects = new WorldObjectRegistry(catalog);
			NpcRandomStreams randomStreams = new NpcRandomStreams(settings.Seed, settings.NpcActorIds);
			SocialActionHandler socialActions = new SocialActionHandler(catalog, characters, objects, relationships, worldFacts, knowledge, settings.Edition, () => clock.Tick);
			FoodActionHandler foodActionHandler = new FoodActionHandler(catalog, kitchen, characters, objects, settings.Edition, () => clock.Tick);
			Func<ActionCommand, decimal?> foodValueOf = foodActionHandler.EffectValueOf;
			ActionService actions = new ActionService(
				catalog,
				characters,
				objects,
				settings.Edition,
				ActionService.DefaultApproachTimeoutTicks,
				foodValueOf,
				foodActionHandler,
				ledger,
				travelRouteProvider,
				socialActions);
			NpcUtilityPlanner utilityPlanner = null;
			AutonomousActionChooser chooser = null;

			if (settings.NpcActorIds.Count > 0)
			{
				utilityPlanner = CreateUtilityPlanner(catalog, characters, objects, actions, ledger, randomStreams, settings, kitchen, foodActionHandler, travelRouteProvider);
				chooser = (string actorId, long queueTick, out ActionCommand command, out long gameTick) =>
				{
					gameTick = clock.Tick;
					UtilityDecision decision = utilityPlanner.Choose(actorId, gameTick);
					command = decision.Command;

					return decision.HasAction;
				};
			}
			ActionQueueService queue = new ActionQueueService(
				actions,
				characters,
				command => SocialActionHandler.IsConversationActionId(command.ActionId)
					? characters.Contains(command.TargetId)
					: objects.Contains(command.TargetId),
				settings.AutonomyCooldownTicks,
				autonomousChooser: chooser);

			foreach (string npcActorId in settings.NpcActorIds)
			{
				queue.SetMode(npcActorId, AutonomyMode.BasicNeeds);
			}

			DailyIncome dailyIncome = new DailyIncome(ledger, characters, economyRules);
			SimulationRunner runner = new SimulationRunner(new GameClockDriver(clock), new SimulationStepper(characters, actions, queue, dailyIncome));
			HomeBuildService homes = new HomeBuildService(ledger, () => clock.Tick);

			return new GameSession(settings, catalog, clock, ledger, homes, pantry, kitchen, characters, relationships, worldFacts, knowledge, memory, objects, actions, socialActions, queue, randomStreams, utilityPlanner, runner, travelRouteProvider);
		}

		public GameSessionSnapshot CaptureSnapshot(SaveMetadata metadata)
		{
			if (IsDisposed)
			{
				throw new ObjectDisposedException(nameof(GameSession));
			}

			if (metadata == null)
			{
				throw new ArgumentNullException(nameof(metadata));
			}

			if (metadata.Seed != Settings.Seed)
			{
				throw new ArgumentException("Save metadata seed must match the session seed.", nameof(metadata));
			}

			SaveHeader header = new SaveHeader
			{
				schemaVersion = SaveSchemaVersion,
				generatorVersion = metadata.GeneratorVersion,
				contentVersion = metadata.ContentVersion,
				buildVersion = metadata.BuildVersion,
				seed = metadata.Seed,
				saveId = metadata.SaveId,
				gameTick = Clock.Tick,
				displayName = metadata.DisplayName,
				playerActorId = PlayerActorId,
				playerAccountId = Settings.PlayerAccountId,
				controlledActorId = ControlledActorId,
				edition = Settings.Edition,
				autonomyCooldownTicks = Settings.AutonomyCooldownTicks
			};

			return new GameSessionSnapshot
			{
				Header = header,
				ControlledActorId = ControlledActorId,
				Clock = Clock.CaptureSnapshot(),
				Characters = Characters.CaptureSnapshot(),
				Relationships = Relationships.CaptureSnapshot(),
				WorldFacts = WorldFacts.CaptureSnapshot(),
				Knowledge = Knowledge.CaptureSnapshot(),
				Memory = Memory.CaptureSnapshot(),
				Ledger = Ledger.CaptureSnapshot(),
				Homes = Homes.CaptureSnapshot(),
				Objects = Objects.CaptureSnapshot(),
				Pantry = Pantry.CaptureSnapshot(),
				Kitchen = Kitchen.CaptureSnapshot(),
				Actions = Actions.CaptureSnapshot(),
				Queue = Queue.CaptureSnapshot(),
				NpcRandomStreams = RandomStreams.CaptureSnapshot(),
				UtilityDecisions = UtilityPlanner == null ? null : UtilityPlanner.CaptureSnapshot(),
				UtilityWeights = CaptureUtilityWeights(Settings.UtilityWeights)
			};
		}

		public static bool TryCreateFromSnapshot(
			GameDataCatalog catalog,
			GameSessionSnapshot snapshot,
			out GameSession session,
			ITravelRouteProvider travelRouteProvider = null)
		{
			session = null;

			if (catalog == null || snapshot == null || !IsValidHeader(snapshot.Header)
				|| snapshot.Clock == null || snapshot.Characters == null || snapshot.Characters.Characters == null
				|| snapshot.Relationships == null || snapshot.WorldFacts == null || snapshot.Knowledge == null || snapshot.Memory == null
				|| snapshot.Ledger == null || snapshot.Homes == null || snapshot.Objects == null
				|| snapshot.Pantry == null || snapshot.Pantry.Storages == null
				|| snapshot.Kitchen == null || snapshot.Kitchen.Carried == null || snapshot.Actions == null || snapshot.Queue == null
				|| snapshot.Header.gameTick != snapshot.Clock.Tick || snapshot.Header.controlledActorId != snapshot.ControlledActorId)
			{

				return false;
			}

			try
			{
				SaveHeader header = snapshot.Header;
				int startHour = (int)(snapshot.Clock.Tick / GameCalendar.MinutesPerHour % GameCalendar.HoursPerDay);
				List<string> npcActorIds = GetNpcActorIds(snapshot.Characters);
				NpcUtilityWeights utilityWeights = RestoreUtilityWeights(snapshot.UtilityWeights);
				GameSessionSettings settings = new GameSessionSettings(
					header.playerActorId,
					header.playerAccountId,
					startHour,
					header.edition,
					header.autonomyCooldownTicks,
					header.seed,
					npcActorIds,
					utilityWeights);
				NeedsRules needsRules = NeedsRules.FromCatalog(catalog);
				GameClockSettings clockSettings = new GameClockSettings(
					snapshot.Clock.StartTick,
					snapshot.Clock.EpochDayOfWeek,
					snapshot.Clock.LimitTick,
					snapshot.Clock.FixedStepsPerSecond,
					snapshot.Clock.MaxPendingTicks);
				GameClock clock = new GameClock(clockSettings);
				clock.RestoreSnapshot(snapshot.Clock, LoadPauseOwnerId);

				CharacterRegistry characters = new CharacterRegistry(needsRules);

				if (!characters.TryRestoreSnapshot(snapshot.Characters)
					|| !characters.TryGet(header.playerActorId, out Character player)
					|| player.Control != CharacterControl.Player
					|| player.AccountId != header.playerAccountId
					|| !characters.TryGet(snapshot.ControlledActorId, out Character controlled)
					|| controlled.Control != CharacterControl.Player)
				{

					return false;
				}

				WorldFactRegistry worldFacts = new WorldFactRegistry(characters);

				if (!worldFacts.TryRestoreSnapshot(snapshot.WorldFacts, clock.Tick))
				{

					return false;
				}

				KnowledgeService knowledge = new KnowledgeService(characters, worldFacts);

				if (!knowledge.TryRestoreSnapshot(snapshot.Knowledge, clock.Tick))
				{

					return false;
				}

				MemoryService memory = new MemoryService(characters, worldFacts, knowledge);

				if (!memory.TryRestoreSnapshot(snapshot.Memory, clock.Tick))
				{

					return false;
				}

				RelationshipService relationships = new RelationshipService(characters);

				if (!relationships.TryRestoreSnapshot(snapshot.Relationships, clock.Tick))
				{

					return false;
				}

				Ledger ledger = new Ledger();

				if (!ledger.TryRestoreSnapshot(snapshot.Ledger))
				{

					return false;
				}

				foreach (Character character in characters.All)
				{
					if (!ledger.HasAccount(character.AccountId))
					{

						return false;
					}
				}

				foreach (Transaction transaction in ledger.Entries)
				{
					if (transaction.Time > header.gameTick)
					{

						return false;
					}
				}

				HomeBuildService homes = new HomeBuildService(ledger, () => clock.Tick);

				if (!homes.TryRestoreSnapshot(snapshot.Homes))
				{

					return false;
				}

				foreach (PantryStorageSnapshot storage in snapshot.Pantry.Storages)
				{
					if (storage == null || storage.Stock == null || storage.Stock.Items == null)
					{

						return false;
					}

					foreach (FoodQuantitySnapshot item in storage.Stock.Items)
					{
						if (item == null || !catalog.TryGetFood(item.FoodId, out FoodDefinition _))
						{

							return false;
						}
					}
				}

				foreach (CarriedFoodSnapshot item in snapshot.Kitchen.Carried)
				{
					if (item == null || !characters.Contains(item.ActorId))
					{

						return false;
					}
				}

				WorldObjectRegistry objects = new WorldObjectRegistry(catalog);
				Pantry pantry = new Pantry();

				if (!objects.TryRestoreSnapshot(snapshot.Objects) || !pantry.TryRestoreSnapshot(snapshot.Pantry))
				{

					return false;
				}

				if (!HaveKnownHomes(objects, snapshot.Kitchen.DirtyHomes, homes))
				{

					return false;
				}

				KitchenService kitchen = new KitchenService(catalog, ledger, pantry);

				if (!kitchen.TryRestoreSnapshot(snapshot.Kitchen, header.edition))
				{

					return false;
				}

				NpcRandomStreams randomStreams = new NpcRandomStreams(header.seed, settings.NpcActorIds);

				if (snapshot.NpcRandomStreams != null && snapshot.NpcRandomStreams.Configured
					&& !randomStreams.TryRestoreSnapshot(snapshot.NpcRandomStreams))
				{

					return false;
				}

				if ((snapshot.NpcRandomStreams == null || !snapshot.NpcRandomStreams.Configured) && settings.NpcActorIds.Count > 0)
				{

					return false;
				}

				SocialActionHandler socialActions = new SocialActionHandler(catalog, characters, objects, relationships, worldFacts, knowledge, header.edition, () => clock.Tick);
				FoodActionHandler foodActionHandler = new FoodActionHandler(catalog, kitchen, characters, objects, header.edition, () => clock.Tick);
				Func<ActionCommand, decimal?> foodValueOf = foodActionHandler.EffectValueOf;
				ActionService actions = new ActionService(
					catalog,
					characters,
					objects,
					header.edition,
					ActionService.DefaultApproachTimeoutTicks,
					foodValueOf,
					foodActionHandler,
					ledger,
					travelRouteProvider,
					socialActions);

				if (!actions.TryRestoreSnapshot(snapshot.Actions))
				{

					return false;
				}

				NpcUtilityPlanner utilityPlanner = null;
				AutonomousActionChooser chooser = null;

				if (settings.NpcActorIds.Count > 0)
				{
					utilityPlanner = CreateUtilityPlanner(catalog, characters, objects, actions, ledger, randomStreams, settings, kitchen, foodActionHandler, travelRouteProvider);
					chooser = (string actorId, long queueTick, out ActionCommand command, out long gameTick) =>
					{
						gameTick = clock.Tick;
						UtilityDecision decision = utilityPlanner.Choose(actorId, gameTick);
						command = decision.Command;

						return decision.HasAction;
					};
				}
				ActionQueueService queue = new ActionQueueService(
					actions,
					characters,
					command => SocialActionHandler.IsConversationActionId(command.ActionId)
						? characters.Contains(command.TargetId)
						: objects.Contains(command.TargetId),
					header.autonomyCooldownTicks,
					autonomousChooser: chooser);

				if (!queue.TryRestoreSnapshot(snapshot.Queue))
				{

					return false;
				}

				if (snapshot.UtilityDecisions != null && snapshot.UtilityDecisions.Configured
					&& (utilityPlanner == null || !utilityPlanner.TryRestoreSnapshot(snapshot.UtilityDecisions)))
				{

					return false;
				}

				if (snapshot.UtilityDecisions != null && !snapshot.UtilityDecisions.Configured
					&& snapshot.UtilityDecisions.Decisions != null && snapshot.UtilityDecisions.Decisions.Length > 0)
				{

					return false;
				}

				DailyIncome dailyIncome = new DailyIncome(ledger, characters, EconomyRules.FromCatalog(catalog));
				SimulationRunner runner = new SimulationRunner(new GameClockDriver(clock), new SimulationStepper(characters, actions, queue, dailyIncome));
				session = new GameSession(settings, catalog, clock, ledger, homes, pantry, kitchen, characters, relationships, worldFacts, knowledge, memory, objects, actions, socialActions, queue, randomStreams, utilityPlanner, runner, travelRouteProvider)
				{
					_controlledActorId = snapshot.ControlledActorId
				};

				return true;
			}
			catch (ArgumentException)
			{

				return false;
			}
			catch (InvalidOperationException)
			{

				return false;
			}
			catch (OverflowException)
			{

				return false;
			}
		}

		private static bool HaveKnownHomes(WorldObjectRegistry objects, string[] dirtyHomes, HomeBuildService homes)
		{
			if (dirtyHomes == null)
			{

				return false;
			}

			foreach (string homeId in dirtyHomes)
			{
				if (homeId != WorldObject.NoHome && !homes.Contains(homeId))
				{

					return false;
				}
			}

			foreach (WorldObject worldObject in objects.All)
			{
				if (worldObject.HomeId != WorldObject.NoHome && !homes.Contains(worldObject.HomeId))
				{

					return false;
				}
			}

			return true;
		}

		private static List<string> GetNpcActorIds(CharacterRegistrySnapshot snapshot)
		{
			List<string> actorIds = new List<string>();

			foreach (CharacterSnapshot character in snapshot.Characters)
			{
				if (character.Control == CharacterControl.Npc)
				{
					actorIds.Add(character.Id);
				}
			}

			return actorIds;
		}

		private static NpcUtilityWeightsSnapshot CaptureUtilityWeights(NpcUtilityWeights weights)
		{
			if (weights == null)
			{

				return null;
			}

			return new NpcUtilityWeightsSnapshot
			{
				Configured = true,
				Need = NpcUtilitySnapshotValue.Encode(weights.Need),
				Goal = NpcUtilitySnapshotValue.Encode(weights.Goal),
				Schedule = NpcUtilitySnapshotValue.Encode(weights.Schedule),
				Trait = NpcUtilitySnapshotValue.Encode(weights.Trait),
				Social = NpcUtilitySnapshotValue.Encode(weights.Social),
				Emotion = NpcUtilitySnapshotValue.Encode(weights.Emotion),
				Time = NpcUtilitySnapshotValue.Encode(weights.Time),
				Repetition = NpcUtilitySnapshotValue.Encode(weights.Repetition),
				Risk = NpcUtilitySnapshotValue.Encode(weights.Risk)
			};
		}

		private static NpcUtilityWeights RestoreUtilityWeights(NpcUtilityWeightsSnapshot snapshot)
		{

			return snapshot == null || !snapshot.Configured
				? null
				: new NpcUtilityWeights(
					NpcUtilitySnapshotValue.Decode(snapshot.Need),
					NpcUtilitySnapshotValue.Decode(snapshot.Goal),
					NpcUtilitySnapshotValue.Decode(snapshot.Schedule),
					NpcUtilitySnapshotValue.Decode(snapshot.Trait),
					NpcUtilitySnapshotValue.Decode(snapshot.Social),
					NpcUtilitySnapshotValue.Decode(snapshot.Emotion),
					NpcUtilitySnapshotValue.Decode(snapshot.Time),
					NpcUtilitySnapshotValue.Decode(snapshot.Repetition),
					NpcUtilitySnapshotValue.Decode(snapshot.Risk));
		}

		private static NpcUtilityPlanner CreateUtilityPlanner(
			GameDataCatalog catalog,
			CharacterRegistry characters,
			WorldObjectRegistry objects,
			ActionService actions,
			Ledger ledger,
			NpcRandomStreams randomStreams,
			GameSessionSettings settings,
			KitchenService kitchen,
			FoodActionHandler foodActionHandler,
			ITravelRouteProvider travelRouteProvider)
		{

			return new NpcUtilityPlanner(
				catalog,
				characters,
				objects,
				actions,
				ledger,
				randomStreams,
				settings.Edition,
				settings.UtilityWeights,
				settings.AutonomyCooldownTicks,
				foodActionHandler.EffectValueOf,
				foodActionHandler.UtilityEffectsOf,
				foodActionHandler.DurationOf,
				travelRouteProvider,
				new FoodShopping(catalog, kitchen, characters, objects, actions, ledger, settings.Edition));
		}

		private static bool IsValidHeader(SaveHeader header)
		{

			return header != null
				&& header.schemaVersion == SaveSchemaVersion
				&& !string.IsNullOrWhiteSpace(header.generatorVersion)
				&& !string.IsNullOrWhiteSpace(header.contentVersion)
				&& !string.IsNullOrWhiteSpace(header.buildVersion)
				&& !string.IsNullOrWhiteSpace(header.saveId)
				&& !string.IsNullOrWhiteSpace(header.displayName)
				&& !string.IsNullOrWhiteSpace(header.playerActorId)
				&& !string.IsNullOrWhiteSpace(header.playerAccountId)
				&& !string.IsNullOrWhiteSpace(header.controlledActorId)
				&& header.gameTick >= 0
				&& header.autonomyCooldownTicks >= 0
				&& Enum.IsDefined(typeof(GameEdition), header.edition);
		}

		public bool TryControl(string actorId)
		{
			if (IsDisposed || !Characters.TryGet(actorId, out Character character) || character.Control != CharacterControl.Player)
			{

				return false;
			}

			if (_controlledActorId == actorId)
			{

				return true;
			}

			_controlledActorId = actorId;
			ControlledActorChanged?.Invoke(actorId);

			return true;
		}

		public bool TryGetLight(string targetId, out HomeLightMode light)
		{
			light = HomeLightMode.Auto;

			if (!TryFindFurnishing(targetId, out string homeId, out string itemId)
				|| !Homes.PlanOf(homeId).TryGetItem(itemId, out HomeFurnishing item))
			{
				return false;
			}

			light = item.Light;

			return true;
		}

		private bool TryFindFurnishing(string targetId, out string homeId, out string itemId)
		{
			homeId = null;
			itemId = null;

			if (!Objects.TryGet(targetId, out WorldObject target) || !Homes.Contains(target.HomeId))
			{
				return false;
			}

			string prefix = target.HomeId.Substring(0, target.HomeId.LastIndexOf('.') + 1);

			if (!targetId.StartsWith(prefix, StringComparison.Ordinal))
			{
				return false;
			}

			homeId = target.HomeId;
			itemId = targetId.Substring(prefix.Length);

			return true;
		}

		private void OnExecutionChanged(ActionExecution execution)
		{
			if (execution.Command.ActionId == ActionCommand.ToggleLightActionId && execution.Outcome == ActionOutcome.Completed
				&& TryFindFurnishing(execution.Command.TargetId, out string homeId, out string itemId))
			{
				Homes.SetLight(homeId, itemId, execution.Command.Light);
			}
		}

		public void Dispose()
		{
			if (IsDisposed)
			{

				return;
			}

			IsDisposed = true;
			Actions.ExecutionChanged -= OnExecutionChanged;
			Actions.ReleaseAllPresentationReservations();
			Runner.Close();

			foreach (Character character in Characters.All)
			{
				Actions.Cancel(character.Id);
			}

			Kitchen.CancelAllActiveRuns();
		}
	}
}
