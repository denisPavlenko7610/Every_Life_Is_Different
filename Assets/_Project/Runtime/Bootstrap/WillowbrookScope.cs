using System;
using System.Collections.Generic;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Simulation;
using LifeSim.Application.World;
using LifeSim.Gameplay.AI;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Housing;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.Simulation;
using LifeSim.Infrastructure.Content;
using LifeSim.Infrastructure.Persistence;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Housing;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.Navigation;
using LifeSim.Presentation.SceneFlow;
using LifeSim.Presentation.UI.Build;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.HUD;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.UI.Map;
using LifeSim.Presentation.UI.Onboarding;
using LifeSim.Presentation.UI.Saves;
using LifeSim.Presentation.Audio;
using LifeSim.Presentation.Vfx;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Audio;
using LifeSim.Infrastructure.Settings;
using LifeSim.Presentation.UI.Settings;
using LifeSim.Application.Text;
using RD.DependencyInjection;
using RD.Audio;
using RD.Foundation;
using Unity.AI.Navigation;

namespace LifeSim.Bootstrap
{
	public sealed class WillowbrookScope : LifetimeScope
	{
		private const int StartHour = 8;
		private const int AutonomyCooldownTicks = 60;
		private const string NeighbourAccountPrefix = "account.";
		private const string NeighbourHomeId = "town_willowbrook.h02.home";
		private const string NeighbourStoragePrefix = "town_willowbrook.h02.";
		private const string EmmaId = "actor.willowbrook.emma";
		private const string DanielId = "actor.willowbrook.daniel";
		private const string EmmaPreset = "character_female_adult_09";
		private const string DanielPreset = "character_male_adult_08";
		private const string OnboardingPrefix = "lifesim.onboarding.";
		private const GameEdition SceneEdition = GameEdition.Full;

		[SerializeField] private UIDocument _hudDocument;
		[SerializeField] private InteractionHudView _interactionHud;
		[SerializeField] private LiveHudView _liveHud;
		[SerializeField] private VisualTreeAsset _mapLayout;
		[SerializeField] private VisualTreeAsset _buildLayout;
		[SerializeField] private GameDataDefinitionsAsset _definitions;
		[SerializeField] private HomeGoodsAsset _homeGoods;
		[SerializeField] private AudioMixer _audioMixer;
		[SerializeField] private AudioClipDefinition[] _audioDefinitions;
		[SerializeField] private ActionVfxAsset _actionEffects;
		[SerializeField] private CityLayoutAsset _city;
		[SerializeField] private Transform _locations;
		[SerializeField] private PrototypeCameraController _cameraRig;
		[SerializeField] private GameObject _playerPrefab;
		[SerializeField] private CharacterCatalog _characterCatalog;
		[SerializeField] private string _homeDwellingId = "town_willowbrook.h01.home";
		[SerializeField] private string _playerActorId = "actor.a";
		[SerializeField] private string _playerAccountId = "account.actor.a";
		[SerializeField] private string _menuSceneName = "MainMenu";

		private GameSession _session;

		public GameSession Session => _session;

		protected override void Configure(ContainerBuilder builder)
		{
			if (_definitions == null || _homeGoods == null || _audioMixer == null || _actionEffects == null || _city == null || _hudDocument == null || _mapLayout == null || _buildLayout == null || _locations == null
				|| _cameraRig == null || _playerPrefab == null ||
				_characterCatalog == null)
			{
				throw new InvalidOperationException("WillowbrookScope is missing scene references; run LifeSim/World/Configure Willowbrook Session.");
			}

			CityLayoutData layout = _city.ReadLayout();
			NavMeshTravelRouteProvider travelRouteProvider = new NavMeshTravelRouteProvider();
			GameDataCatalog catalog = SavedGames.LoadCatalog(_definitions);
			SessionOrigin origin = OpenSession(catalog, travelRouteProvider, out bool isLoaded);
			AssignPlayerHomes();
			SaveSlotStore saveStore = SavedGames.CreateStore(catalog);
			TownVisits visits = new TownVisits(_session, layout.ToDefinition(), layout.ToEntrances(ArrivalAt), _homeDwellingId);
			AudioCueCatalog audioCatalog = new AudioCueCatalog(_audioDefinitions);
			HomeBuilding[] homes = transform.parent.GetComponentsInChildren<HomeBuilding>();
			HomeBuilding home = Array.Find(homes, candidate => candidate.HomeId == _homeDwellingId);

			if (home == null)
			{
				throw new InvalidOperationException("Willowbrook has no furnished player home; run LifeSim/World/Dress Willowbrook.");
			}

			InteractionPointRegistry interactionPoints = new InteractionPointRegistry();
			HomeFurnishings furnishings = new HomeFurnishings(home, _homeGoods, _session, interactionPoints, _homeDwellingId);
			_session.Homes.UseGoods(furnishings.Goods);

			if (!_session.Homes.Contains(_homeDwellingId))
			{
				_session.Homes.Register(_homeDwellingId, _playerAccountId, home.CreateInitialPlan());
			}

			furnishings.Show(_session.Homes.PlanOf(_homeDwellingId));
			List<HomeFurnishings> newNeighbours = OpenNeighbourHomes(homes, home, interactionPoints);
			bool hasNeighbourHousehold = _session.Characters.Contains(EmmaId) && _session.Characters.Contains(DanielId);

			if (hasNeighbourHousehold && !_session.Homes.Contains(NeighbourHomeId))
			{
				throw new InvalidOperationException("Willowbrook has no furnished home for its neighbours.");
			}

			InteractionPoint groceryPoint = GroceryPointInTown();

			if (groceryPoint != null)
			{
				InteractionRequests.Register(new[] { groceryPoint }, interactionPoints, _session.Objects);
			}

			foreach (string storageId in _session.Pantry.StorageIds)
			{
				if (!isLoaded || IsStoredIn(storageId, newNeighbours))
				{
					_session.Kitchen.AddStartingStock(storageId, StartingStock.Standard);

					if (!isLoaded &&
						hasNeighbourHousehold &&
						storageId.StartsWith(NeighbourStoragePrefix, StringComparison.Ordinal))
					{
						_session.Kitchen.AddStartingStock(storageId, StartingStock.Standard);
					}
				}
			}

			ActionVfxPresenter vfx = CreateChild<ActionVfxPresenter>("Action Vfx");
			WorldPointerInput pointer = CreateChild<WorldPointerInput>("World Pointer");

			builder.RegisterInstance(TextServiceFactory.Create());
			builder.RegisterFactory<GameSettings>(resolver => new GameSettings(new SettingsKeyValueStore(GameSettings.LanguageId), resolver.Resolve<TextService>(), _audioMixer), Lifetime.Singleton);
			builder.RegisterInstance(audioCatalog);
			builder.RegisterFactory<AudioService>(_ => new AudioService(transform), Lifetime.Singleton);
			builder.RegisterFactory<AudioLoopRegistry>(resolver => new AudioLoopRegistry(resolver.Resolve<AudioService>()), Lifetime.Singleton);
			builder.RegisterFactory<MusicController>(resolver => new MusicController(resolver.Resolve<AudioService>(), resolver.Resolve<AudioCueCatalog>()), Lifetime.Singleton);
			builder.RegisterEntryPoint<AudioSettingsInitializer>();
			builder.RegisterEntryPoint<AudioActionSignalBridge>();
			builder.RegisterEntryPoint<AudioStateDriver>();
			builder.RegisterEntryPoint<UiAudioSignalBridge>();
			UiToolkitPointerBlocker pointerBlocker = new UiToolkitPointerBlocker(_hudDocument);
			builder.RegisterInstance(pointerBlocker);
			builder.RegisterInstance<IPointerBlocker>(pointerBlocker);
			builder.RegisterInstance(_hudDocument);
			builder.RegisterInstance(_menuSceneName).Keyed("menuScene");
			builder.RegisterInstance(_mapLayout).Keyed("townMapLayout");
			builder.RegisterInstance(_locations).Keyed("townLocations");
			builder.Register<UiRouter>(Lifetime.Singleton);
			builder.Register<WorldInputContext>(Lifetime.Singleton);
			builder.Register<SceneNavigator>(Lifetime.Singleton);
			builder.RegisterEntryPoint<UiShellView>().AsSelf();
			builder.RegisterInstance(origin);
			builder.RegisterInstance<ISessionSaver>(new SessionSaver(_session, saveStore, origin));
			builder.RegisterInstance<ISavedGames>(new SavedGames(saveStore, origin.LifeId));
			builder.RegisterEntryPoint<SaveMenuView>();
			builder.RegisterEntryPoint<TooltipView>();
			builder.RegisterEntryPoint<HouseholdSwitcherView>();
			builder.RegisterInstance(_session);
			builder.RegisterInstance(travelRouteProvider);
			builder.RegisterInstance(interactionPoints);
			builder.RegisterInstance(new TownHomes(homes));
			builder.RegisterInstance(home);
			builder.RegisterInstance(furnishings);
			builder.RegisterInstance(new HomeSite(home, _locations.Find(ArrivalPath(_homeDwellingId))));
			builder.RegisterInstance(transform.parent.GetComponent<NavMeshSurface>());
			builder.RegisterInstance(_homeDwellingId).Keyed("homeId");
			builder.RegisterInstance(_buildLayout).Keyed("buildLayout");
			builder.RegisterInstance(_actionEffects);
			builder.RegisterComponent(vfx);
			builder.RegisterComponent(pointer);
			builder.RegisterInstance(_session.Catalog);
			builder.RegisterInstance(_session.Clock);
			builder.Register<LiveTimeControls>(Lifetime.Singleton);
			builder.RegisterInstance(_session.Actions);
			builder.RegisterInstance(_session.Queue);
			builder.RegisterInstance(new PlayerActionQueue(_session, visits));
			builder.RegisterEntryPoint<ActionQueueView>();
			builder.RegisterInstance(_session.Runner);
			builder.RegisterInstance(visits);
			builder.RegisterInstance(_playerPrefab).Keyed("playerPrefab");
			builder.RegisterInstance(_characterCatalog);
			builder.RegisterComponent(_cameraRig);
			builder.RegisterComponent(_interactionHud);
			builder.RegisterComponent(_liveHud);
			builder.RegisterFactory<CharacterViewFactory>(resolver => new CharacterViewFactory(
				() => Container,
				resolver.Resolve<GameSession>(),
				resolver.Resolve<NavMeshTravelRouteProvider>(),
				resolver.Resolve<InteractionPointRegistry>(),
				transform
			), Lifetime.Singleton);
			builder.RegisterEntryPoint<HomeViewController>().AsSelf();
			builder.RegisterEntryPoint<WallViewButton>();
			builder.RegisterEntryPoint<HomeNavigation>().AsSelf();
			builder.RegisterEntryPoint<HomeConstruction>().AsSelf();
			builder.RegisterEntryPoint<BuildModeController>().AsSelf();
			builder.RegisterEntryPoint<BuildModeView>();
			builder.RegisterEntryPoint<TownInteractionController>().AsSelf();
			builder.RegisterEntryPoint<WillowbrookHouseholdSpawner>();
			builder.RegisterEntryPoint<ConversationBubblesView>();
			builder.RegisterEntryPoint<TownMapView>();
			builder.RegisterInstance(new FirstRunHints(new PlayerPrefsKeyValueStore(OnboardingPrefix)));
			builder.RegisterEntryPoint<FirstRunHintsView>();
			builder.RegisterEntryPoint<SimulationTicker>();
		}

		protected override void Awake()
		{
			Build();
			base.Awake();

			foreach (GameObject root in gameObject.scene.GetRootGameObjects())
			{
				foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
				{
					if (component == null || component == this || component is LifetimeScope)
					{
						continue;
					}

					LifetimeScope owner = component.GetComponentInParent<LifetimeScope>();
					if (owner == null || owner == this)
					{
						Container.Inject(component);
					}
				}
			}
		}

		private SessionOrigin OpenSession(GameDataCatalog catalog, NavMeshTravelRouteProvider travelRouteProvider, out bool isLoaded)
		{
			isLoaded = PendingLoad.TryTake(out GameSessionSnapshot snapshot, out bool isFromOlderSave);

			if (!isLoaded)
			{
				NpcUtilityWeights weights = new NpcUtilityWeights(1m, 0m, 1m, 0.15m, 0m, 0m, 0.05m, 0.15m, 0m);
				GameSessionSettings settings = new GameSessionSettings(_playerActorId, _playerAccountId, StartHour, SceneEdition, AutonomyCooldownTicks,
					Guid.NewGuid().GetHashCode(),
					new[] { EmmaId, DanielId },
					weights
				);
				CharacterDefinition[] people =
				{
					new CharacterDefinition(
						_playerActorId,
						_playerActorId,
						CharacterDefinition.UnassignedAppearanceId,
						Array.Empty<string>(),
						Array.Empty<string>(),
						Array.Empty<string>()
					),
					Neighbour(EmmaId, "Emma", EmmaPreset, "reliable"),
					Neighbour(DanielId, "Daniel", DanielPreset, "reserved")
				};
				_session = GameSession.StartNew(settings, catalog, people, travelRouteProvider);
				_session.Characters.Get(EmmaId).State.SetHome(NeighbourHomeId);
				_session.Characters.Get(DanielId).State.SetHome(NeighbourHomeId);

				return new SessionOrigin(LifeSlots.NewLifeId(), false);
			}

			if (!GameSession.TryCreateFromSnapshot(catalog, snapshot, out _session, travelRouteProvider))
			{
				throw new InvalidOperationException("The checked save could not be restored.");
			}

			_session.Clock.RequestPause(LiveTimeControls.PauseOwnerId);
			_session.Clock.ReleasePause(GameSession.LoadPauseOwnerId);

			return new SessionOrigin(snapshot.Header.saveId, isFromOlderSave);
		}

		private List<HomeFurnishings> OpenNeighbourHomes(HomeBuilding[] homes, HomeBuilding playerHome, InteractionPointRegistry interactionPoints)
		{
			List<HomeFurnishings> added = new List<HomeFurnishings>();

			foreach (HomeBuilding neighbour in homes)
			{
				if (neighbour == playerHome)
				{
					continue;
				}

				HomeFurnishings furnishings = new HomeFurnishings(neighbour, _homeGoods, _session, interactionPoints, neighbour.HomeId);
				bool isNew = !_session.Homes.Contains(neighbour.HomeId);

				if (isNew)
				{
					bool occupied = neighbour.HomeId == NeighbourHomeId && _session.Characters.Contains(EmmaId);
					string accountId = occupied
						? _session.Characters.Get(EmmaId).AccountId
						: NeighbourAccountPrefix + neighbour.HomeId;

					if (!_session.Ledger.HasAccount(accountId))
					{
						_session.Ledger.OpenAccount(accountId, neighbour.HomeId, Money.Zero, _session.Clock.Tick);
					}

					HomePlan initial = neighbour.CreateInitialPlan();

					if (occupied)
					{
						initial.RemoveItem("chair_office");
						initial.RemoveItem("computer_basic");
						initial.SetItem(new HomeFurnishing("bed_second", "bed_basic", 1250, 1036, 3));
						initial.SetItem(new HomeFurnishing("yard_seat", "chair_padded", 1600, 290, 0));
					}

					_session.Homes.Register(neighbour.HomeId, accountId, initial);
					added.Add(furnishings);
				}

				HomePlan plan = _session.Homes.PlanOf(neighbour.HomeId);
				neighbour.Show(plan);
				furnishings.Show(plan);
			}

			return added;
		}

		private static bool IsStoredIn(string storageId, List<HomeFurnishings> homes)
		{
			return homes.Exists(home => home.Owns(storageId));
		}

		private CharacterDefinition Neighbour(string id, string name, string preset, string trait)
		{
			if (_characterCatalog.Get(preset).AgeGroup != CharacterCatalog.Age.Adult)
			{
				throw new InvalidOperationException("Willowbrook neighbour preset must be an adult: " + preset);
			}

			return new CharacterDefinition(
				id,
				name,
				preset,
				new[] { trait },
				Array.Empty<string>(),
				Array.Empty<string>(),
				CharacterAgeGroup.Adult
			);
		}

		private void AssignPlayerHomes()
		{
			foreach (Character character in _session.Characters.All)
			{
				if (character.Control == CharacterControl.Player && string.IsNullOrEmpty(character.State.HomeId))
				{
					character.State.SetHome(_homeDwellingId);
				}
			}
		}

		private InteractionPoint GroceryPointInTown()
		{
			InteractionPoint groceryPoint = null;

			foreach (InteractionPoint point in transform.parent.GetComponentsInChildren<InteractionPoint>(true))
			{
				if (point.TargetId != KitchenMenu.GroceryCounterTargetId)
				{
					continue;
				}

				if (groceryPoint != null)
				{
					throw new InvalidOperationException("Willowbrook has more than one grocery counter interaction point.");
				}

				groceryPoint = point;
			}

			if (groceryPoint == null)
			{
				return null;
			}

			return groceryPoint;
		}

		private T CreateChild<T>(string childName) where T : Component
		{
			GameObject child = new GameObject(childName);
			child.transform.SetParent(transform, false);

			return child.AddComponent<T>();
		}

		internal static string ArrivalPath(string dwellingId)
		{
			int separator = dwellingId.LastIndexOf('.');

			return dwellingId.Substring(0, separator) + "/entrance_" + dwellingId.Substring(separator + 1) + "/Inside";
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
