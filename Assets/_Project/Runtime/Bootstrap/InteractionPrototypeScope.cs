using LifeSim.Application.Session;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Infrastructure.Content;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Navigation;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Common;
using UnityEngine;
using UnityEngine.UIElements;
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

		private GameSession _session;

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
			builder.RegisterInstance<IPointerBlocker>(new UiToolkitPointerBlocker(_hudDocument));
			builder.RegisterInstance(_session);
			builder.RegisterInstance(travelRouteProvider);
			builder.RegisterInstance(interactionPointRegistry);
			builder.RegisterInstance(_session.Catalog);
			builder.RegisterInstance(_session.Clock);
			builder.RegisterInstance(_session.Ledger);
			builder.RegisterInstance(_session.Characters);
			builder.RegisterInstance(_session.Actions);
			builder.RegisterInstance(_session.Queue);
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
