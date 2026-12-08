using System;
using LifeSim.Application.Simulation;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Gameplay.World;

namespace LifeSim.Application.Session
{
	public sealed class GameSession : IDisposable
	{
		private GameSession(
			GameSessionSettings settings,
			GameDataCatalog catalog,
			GameClock clock,
			Ledger ledger,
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
			Characters = characters;
			Objects = objects;
			Actions = actions;
			Queue = queue;
			Runner = runner;
		}

		public GameSessionSettings Settings { get; }

		public string PlayerActorId => Settings.PlayerActorId;

		public GameDataCatalog Catalog { get; }

		public GameClock Clock { get; }

		public Ledger Ledger { get; }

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
			WorldObjectRegistry objects = new WorldObjectRegistry(catalog);
			ActionService actions = new ActionService(catalog, characters, objects, settings.Edition);
			ActionQueueService queue = new ActionQueueService(actions, characters, command => objects.Contains(command.TargetId), settings.AutonomyCooldownTicks);
			SimulationRunner runner = new SimulationRunner(new GameClockDriver(clock), new SimulationStepper(characters, actions, queue));

			return new GameSession(settings, catalog, clock, ledger, characters, objects, actions, queue, runner);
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
		}
	}
}
