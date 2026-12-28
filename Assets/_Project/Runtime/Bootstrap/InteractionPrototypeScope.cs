using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Simulation;
using LifeSim.Gameplay.Actions;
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

namespace LifeSim.Bootstrap
{
	public sealed class InteractionPrototypeScope : LifetimeScope
	{
		private const int StartHour = 8;
		private const int AutonomyCooldownTicks = 60;
		private const string FridgeStorageId = "fridge_basic";
		private const GameEdition PrototypeEdition = GameEdition.Full;

		[SerializeField] private UIDocument _hudDocument;
		[SerializeField] private AudioMixer _audioMixer;
		[SerializeField] private AudioClipDefinition[] _audioDefinitions;
		[SerializeField] private ActionVfxAsset _actionEffects;
		[SerializeField] private GameDataDefinitionsAsset _definitions;
		[SerializeField] private string _playerActorId = "actor.a";
		[SerializeField] private string _playerAccountId = "account.actor.a";
		[SerializeField] private string _menuSceneName = "MainMenu";

		private GameSession _session;

#if UNITY_EDITOR
		public GameSession DebugSession => _session;
#endif

		protected override void Configure(ContainerBuilder builder)
		{
			if (_definitions == null || _audioMixer == null || _actionEffects == null)
			{
				throw new System.InvalidOperationException("InteractionPrototypeScope requires GameDataDefinitionsAsset, AudioMixer and ActionVfxAsset references.");
			}

			GameSessionSettings settings = new GameSessionSettings(_playerActorId, _playerAccountId, StartHour, PrototypeEdition, AutonomyCooldownTicks);
			NavMeshTravelRouteProvider travelRouteProvider = new NavMeshTravelRouteProvider();
			InteractionPointRegistry interactionPointRegistry = new InteractionPointRegistry();
			GameDataCatalog catalog = GameDataDefinitionLoader.Load(
				_definitions,
				sceneAction: FoodActionHandler.CreateBuyFoodActionDefinition());
			_session = GameSession.StartNewWithRouteProvider(settings, catalog, travelRouteProvider);
			_session.Pantry.Register(FridgeStorageId);
			_session.Kitchen.AddStartingStock(FridgeStorageId, StartingStock.Standard);
			AudioCueCatalog audioCatalog = new AudioCueCatalog(_audioDefinitions);
			GameObject vfxRoot = new GameObject("ActionVfxPresentation");
			vfxRoot.transform.SetParent(transform, false);
			ActionVfxPresenter vfx = vfxRoot.AddComponent<ActionVfxPresenter>();

			builder.RegisterInstance(TextServiceFactory.Create());
			builder.RegisterFactory<GameSettings>(resolver => new GameSettings(new SettingsKeyValueStore(GameSettings.LanguageId), resolver.Resolve<TextService>(), _audioMixer), Lifetime.Singleton);
			builder.RegisterInstance(audioCatalog);
			builder.RegisterFactory<AudioService>(_ => new AudioService(transform), Lifetime.Singleton);
			builder.RegisterFactory<AudioLoopRegistry>(resolver => new AudioLoopRegistry(resolver.Resolve<AudioService>()), Lifetime.Singleton);
			builder.RegisterFactory<MusicController>(resolver => new MusicController(resolver.Resolve<AudioService>(), resolver.Resolve<AudioCueCatalog>()), Lifetime.Singleton);
			builder.RegisterEntryPoint<AudioSettingsInitializer>();
			builder.RegisterEntryPoint<AudioActionSignalBridge>();
			builder.RegisterEntryPoint<AudioStateDriver>();
			builder.RegisterInstance(_actionEffects);
			builder.RegisterComponent(vfx);
			UiToolkitPointerBlocker pointerBlocker = new UiToolkitPointerBlocker(_hudDocument);
			builder.RegisterInstance(pointerBlocker);
			builder.RegisterInstance<IPointerBlocker>(pointerBlocker);
			builder.RegisterInstance(_hudDocument);
			builder.RegisterInstance(_menuSceneName).Keyed("menuScene");
			builder.Register<UiRouter>(Lifetime.Singleton);
			builder.Register<WorldInputContext>(Lifetime.Singleton);
			builder.Register<SceneNavigator>(Lifetime.Singleton);
			builder.RegisterEntryPoint<UiShellView>().AsSelf();
			builder.RegisterEntryPoint<TooltipView>();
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
			builder.RegisterFactory<CharacterViewFactory>(resolver => new CharacterViewFactory(
				() => Container,
				resolver.Resolve<GameSession>(),
				resolver.Resolve<NavMeshTravelRouteProvider>(),
				resolver.Resolve<InteractionPointRegistry>(),
				transform
			), Lifetime.Singleton);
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

		protected override void OnDestroy()
		{
			_session?.Dispose();
			_session = null;
			base.OnDestroy();
		}
	}
}
