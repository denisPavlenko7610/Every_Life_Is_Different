using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Infrastructure.Content;
using LifeSim.Infrastructure.Settings;
using LifeSim.Presentation.UI.Settings;
using LifeSim.Presentation.Audio;
using RD.Audio;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.Bootstrap
{
	public sealed class MainMenuScope : LifetimeScope
	{
		[SerializeField] private AudioMixer _audioMixer;
		[SerializeField] private AudioClipDefinition[] _audioDefinitions;
		[SerializeField] private UIDocument _document;
		[SerializeField] private GameDataDefinitionsAsset _definitions;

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

		protected override void Configure(ContainerBuilder builder)
		{
			if (_audioMixer == null || _document == null || _definitions == null)
			{
				throw new System.InvalidOperationException("MainMenuScope requires AudioMixer, UIDocument and GameDataDefinitionsAsset references.");
			}

			AudioCueCatalog catalog = new AudioCueCatalog(_audioDefinitions);
			builder.RegisterInstance(TextServiceFactory.Create());
			builder.RegisterInstance(catalog);
			builder.RegisterInstance(_document);
			builder.RegisterInstance<ISavedGames>(new SavedGames(SavedGames.CreateStore(SavedGames.LoadCatalog(_definitions))));
			builder.RegisterFactory<AudioService>(_ => new AudioService(transform), Lifetime.Singleton);
			builder.RegisterFactory<MusicController>(resolver => new MusicController(resolver.Resolve<AudioService>(), resolver.Resolve<AudioCueCatalog>()), Lifetime.Singleton);
			builder.RegisterFactory<GameSettings>(resolver => new GameSettings(new SettingsKeyValueStore(GameSettings.LanguageId), resolver.Resolve<TextService>(), _audioMixer), Lifetime.Singleton);
			builder.RegisterEntryPoint<AudioSettingsInitializer>();
			builder.RegisterEntryPoint<MainMenuAudioInitializer>();
			builder.RegisterEntryPoint<UiAudioSignalBridge>();
		}
	}
}
