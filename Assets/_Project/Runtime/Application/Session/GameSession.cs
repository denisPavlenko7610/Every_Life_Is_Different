using System;
using LifeSim.Application.Simulation;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Gameplay.World;

namespace LifeSim.Application.Session
{
	public sealed class GameSession : IDisposable
	{
		public const int SaveSchemaVersion = 1;
		public const string LoadPauseOwnerId = "save.load";

		private string _controlledActorId;

		private GameSession(
			GameSessionSettings settings,
			GameDataCatalog catalog,
			GameClock clock,
			Ledger ledger,
			Pantry pantry,
			KitchenService kitchen,
			CharacterRegistry characters,
			WorldObjectRegistry objects,
			ActionService actions,
			ActionQueueService queue,
			SimulationRunner runner)
		{
			Settings = settings;
			Catalog = catalog;
			Clock = clock;
			Ledger = ledger;
			Pantry = pantry;
			Kitchen = kitchen;
			Characters = characters;
			Objects = objects;
			Actions = actions;
			Queue = queue;
			Runner = runner;
			_controlledActorId = settings.PlayerActorId;
		}

		public event Action<string> ControlledActorChanged;

		public GameSessionSettings Settings { get; }

		public string PlayerActorId => Settings.PlayerActorId;

		public string ControlledActorId => _controlledActorId;

		public GameDataCatalog Catalog { get; }

		public GameClock Clock { get; }

		public Ledger Ledger { get; }

		public Pantry Pantry { get; }

		public KitchenService Kitchen { get; }

		public CharacterRegistry Characters { get; }

		public WorldObjectRegistry Objects { get; }

		public ActionService Actions { get; }

		public ActionQueueService Queue { get; }

		public SimulationRunner Runner { get; }

		public bool IsDisposed { get; private set; }

		public static GameSession StartNew(GameSessionSettings settings, GameDataCatalog catalog)
		{
			if (settings == null)
			{
				throw new ArgumentNullException(nameof(settings));
			}

			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			NeedsRules needsRules = NeedsRules.FromCatalog(catalog);
			EconomyRules economyRules = EconomyRules.FromCatalog(catalog);
			GameClock clock = new GameClock(new GameClockSettings(settings.StartHour * GameCalendar.MinutesPerHour));
			Ledger ledger = new Ledger();

			if (ledger.OpenAccount(settings.PlayerAccountId, settings.PlayerActorId, economyRules.StartingBalance, clock.Tick) != OpenAccountStatus.Opened)
			{
				throw new InvalidOperationException("The starting account could not be opened.");
			}

			CharacterRegistry characters = new CharacterRegistry(needsRules);
			characters.Register(settings.PlayerActorId, CharacterControl.Player, settings.PlayerAccountId);
			Pantry pantry = new Pantry();
			KitchenService kitchen = new KitchenService(catalog, ledger, pantry);
			WorldObjectRegistry objects = new WorldObjectRegistry(catalog);
			ActionService actions = new ActionService(catalog, characters, objects, settings.Edition);
			ActionQueueService queue = new ActionQueueService(actions, characters, command => objects.Contains(command.TargetId), settings.AutonomyCooldownTicks);
			SimulationRunner runner = new SimulationRunner(new GameClockDriver(clock), new SimulationStepper(characters, actions, queue));

			return new GameSession(settings, catalog, clock, ledger, pantry, kitchen, characters, objects, actions, queue, runner);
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
				Ledger = Ledger.CaptureSnapshot(),
				Objects = Objects.CaptureSnapshot(),
				Pantry = Pantry.CaptureSnapshot(),
				Kitchen = Kitchen.CaptureSnapshot(),
				Actions = Actions.CaptureSnapshot(),
				Queue = Queue.CaptureSnapshot()
			};
		}

		public static bool TryCreateFromSnapshot(GameDataCatalog catalog, GameSessionSnapshot snapshot, out GameSession session)
		{
			session = null;

			if (catalog == null || snapshot == null || !IsValidHeader(snapshot.Header)
				|| snapshot.Clock == null || snapshot.Characters == null || snapshot.Ledger == null || snapshot.Objects == null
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
				GameSessionSettings settings = new GameSessionSettings(header.playerActorId, header.playerAccountId, startHour, header.edition, header.autonomyCooldownTicks);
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

				KitchenService kitchen = new KitchenService(catalog, ledger, pantry);

				if (!kitchen.TryRestoreSnapshot(snapshot.Kitchen, header.edition))
				{
					return false;
				}

				ActionService actions = new ActionService(catalog, characters, objects, header.edition);

				if (!actions.TryRestoreSnapshot(snapshot.Actions))
				{
					return false;
				}

				ActionQueueService queue = new ActionQueueService(actions, characters, command => objects.Contains(command.TargetId), header.autonomyCooldownTicks);

				if (!queue.TryRestoreSnapshot(snapshot.Queue))
				{
					return false;
				}

				SimulationRunner runner = new SimulationRunner(new GameClockDriver(clock), new SimulationStepper(characters, actions, queue));
				session = new GameSession(settings, catalog, clock, ledger, pantry, kitchen, characters, objects, actions, queue, runner)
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

		public void Dispose()
		{
			if (IsDisposed)
			{
				return;
			}

			IsDisposed = true;
			Runner.Close();

			foreach (Character character in Characters.All)
			{
				Actions.Cancel(character.Id);
			}

			Kitchen.CancelAllActiveRuns();
		}
	}
}
