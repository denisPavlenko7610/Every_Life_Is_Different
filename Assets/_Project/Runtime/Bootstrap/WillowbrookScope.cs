using System;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Simulation;
using LifeSim.Application.World;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation;
using LifeSim.Infrastructure.Content;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.Navigation;
using LifeSim.Presentation.SceneFlow;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.HUD;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.UI.Map;
using UnityEngine;
using UnityEngine.UIElements;
using LifeSim.Infrastructure.Settings;
using LifeSim.Presentation.UI.Settings;
using LifeSim.Application.Text;
using VContainer;
using VContainer.Unity;

namespace LifeSim.Bootstrap
{
	public sealed class WillowbrookScope : LifetimeScope
	{
		private const int StartHour = 8;
		private const int AutonomyCooldownTicks = 60;
		private const GameEdition SceneEdition = GameEdition.Full;

		[SerializeField] private UIDocument _hudDocument;
		[SerializeField] private InteractionHudView _interactionHud;
		[SerializeField] private LiveHudView _liveHud;
		[SerializeField] private VisualTreeAsset _mapLayout;
		[SerializeField] private GameDataDefinitionsAsset _definitions;
		[SerializeField] private CityLayoutAsset _city;
		[SerializeField] private Transform _locations;
		[SerializeField] private PrototypeCameraController _cameraRig;
		[SerializeField] private GameObject _playerPrefab;
		[SerializeField] private string _homeDwellingId = "town_willowbrook.h01.home";
		[SerializeField] private string _playerActorId = "actor.a";
		[SerializeField] private string _playerAccountId = "account.actor.a";
		[SerializeField] private string _menuSceneName = "MainMenu";

		private GameSession _session;

		public GameSession Session => _session;

		protected override void Configure(IContainerBuilder builder)
		{
			if (_definitions == null || _city == null || _hudDocument == null || _mapLayout == null || _locations == null
				|| _cameraRig == null || _playerPrefab == null)
			{
				throw new InvalidOperationException("WillowbrookScope is missing scene references; run LifeSim/World/Configure Willowbrook Session.");
			}

			CityLayoutData layout = _city.ReadLayout();
			GameSessionSettings settings = new GameSessionSettings(_playerActorId, _playerAccountId, StartHour, SceneEdition, AutonomyCooldownTicks);
			NavMeshTravelRouteProvider travelRouteProvider = new NavMeshTravelRouteProvider();
			GameDataCatalog catalog = GameDataDefinitionLoader.Load(_definitions, TownVisits.EntranceItem(), TownVisits.VisitAction());
			_session = GameSession.StartNewWithRouteProvider(settings, catalog, travelRouteProvider);
			TownVisits visits = new TownVisits(_session, layout.ToDefinition(), layout.ToEntrances(ArrivalAt), _homeDwellingId);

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
			builder.RegisterInstance(_session);
			builder.RegisterInstance(travelRouteProvider);
			builder.RegisterInstance(new InteractionPointRegistry());
			builder.RegisterInstance(_session.Catalog);
			builder.RegisterInstance(_session.Clock);
			builder.Register<LiveTimeControls>(Lifetime.Singleton);
			builder.RegisterInstance(_session.Actions);
			builder.RegisterInstance(_session.Queue);
			builder.RegisterInstance(new PlayerActionQueue(_session, visits));
			builder.RegisterEntryPoint<ActionQueueView>();
			builder.RegisterInstance(_session.Runner);
			builder.RegisterInstance(visits);
			builder.RegisterComponent(_cameraRig);
			builder.RegisterComponent(_interactionHud);
			builder.RegisterComponent(_liveHud);
			builder.Register<CharacterViewFactory>(Lifetime.Singleton);
			builder.RegisterEntryPoint<WillowbrookPlayerSpawner>().WithParameter(_playerPrefab);
			builder.RegisterEntryPoint<TownMapView>().WithParameter(_mapLayout).WithParameter(_locations);
			builder.RegisterEntryPoint<SimulationTicker>();
		}

		private WorldPosition ArrivalAt(string lotId, string entranceId)
		{
			Transform marker = _locations.Find(lotId + "/" + entranceId + "/Inside");

			if (marker == null)
			{
				throw new InvalidOperationException("Missing authored arrival for " + lotId + "." + entranceId);
			}

			Vector3 position = marker.position;

			return new WorldPosition(position.x, position.y, position.z);
		}

		protected override void OnDestroy()
		{
			base.OnDestroy();
			_session?.Dispose();
			_session = null;
		}
	}
}
