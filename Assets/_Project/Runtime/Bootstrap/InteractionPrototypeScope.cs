using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Simulation;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Infrastructure.Content;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Navigation;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.SceneFlow;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.HUD;
using UnityEngine;
using UnityEngine.UIElements;
using LifeSim.Infrastructure.Settings;
using LifeSim.Presentation.UI.Settings;
using LifeSim.Application.Text;
using VContainer;
using VContainer.Unity;

namespace LifeSim.Bootstrap
{
	public sealed class InteractionPrototypeScope : LifetimeScope
	{
		private const int StartHour = 8;
		private const int AutonomyCooldownTicks = 60;
		private const string FridgeStorageId = "fridge_basic";
		private const GameEdition PrototypeEdition = GameEdition.Full;

		[SerializeField] private UIDocument _hudDocument;
		[SerializeField] private GameDataDefinitionsAsset _definitions;
		[SerializeField] private string _playerActorId = "actor.a";
		[SerializeField] private string _playerAccountId = "account.actor.a";
		[SerializeField] private string _menuSceneName = "MainMenu";

		private GameSession _session;

#if UNITY_EDITOR
		public GameSession DebugSession => _session;
#endif

		protected override void Configure(IContainerBuilder builder)
		{
			if (_definitions == null)
			{
				throw new System.InvalidOperationException("InteractionPrototypeScope requires a GameDataDefinitionsAsset.");
			}

			GameSessionSettings settings = new GameSessionSettings(_playerActorId, _playerAccountId, StartHour, PrototypeEdition, AutonomyCooldownTicks);
			NavMeshTravelRouteProvider travelRouteProvider = new NavMeshTravelRouteProvider();
			InteractionPointRegistry interactionPointRegistry = new InteractionPointRegistry();
			_session = GameSession.StartNewWithRouteProvider(settings, GameDataDefinitionLoader.Load(_definitions), travelRouteProvider);
			_session.Pantry.Register(FridgeStorageId);
			_session.Kitchen.AddStartingStock(FridgeStorageId, StartingStock.Standard);

			builder.RegisterInstance(TextServiceFactory.Create());
			builder.Register(resolver => new GameSettings(new SettingsKeyValueStore(GameSettings.LanguageId), resolver.Resolve<TextService>()), Lifetime.Singleton);
			UiToolkitPointerBlocker pointerBlocker = new UiToolkitPointerBlocker(_hudDocument);
			builder.RegisterInstance(pointerBlocker);
			builder.RegisterInstance<IPointerBlocker>(pointerBlocker);
			builder.RegisterInstance(_hudDocument);
			builder.Register<UiRouter>(Lifetime.Singleton);
			builder.Register<WorldInputContext>(Lifetime.Singleton);
			builder.Register<SceneNavigator>(Lifetime.Singleton);
			builder.RegisterEntryPoint<UiShellView>().WithParameter(_menuSceneName);
			builder.RegisterEntryPoint<HouseholdSwitcherView>();
			builder.RegisterInstance(_session);
			builder.RegisterInstance(travelRouteProvider);
			builder.RegisterInstance(interactionPointRegistry);
			builder.RegisterInstance(_session.Catalog);
			builder.RegisterInstance(_session.Clock);
			builder.Register<LiveTimeControls>(Lifetime.Singleton);
			builder.RegisterInstance(_session.Ledger);
			builder.RegisterInstance(_session.Characters);
			builder.RegisterInstance(_session.Actions);
			builder.RegisterInstance(_session.Queue);
			builder.RegisterInstance(new PlayerActionQueue(_session));
			builder.RegisterEntryPoint<ActionQueueView>();
			builder.RegisterInstance(_session.Runner);
			builder.Register<CharacterViewFactory>(Lifetime.Singleton);
			builder.RegisterEntryPoint<SimulationTicker>();
		}

		protected override void OnDestroy()
		{
			_session?.Dispose();
			_session = null;
			base.OnDestroy();
		}
	}
}
