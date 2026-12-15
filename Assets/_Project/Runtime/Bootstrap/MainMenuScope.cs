using LifeSim.Application.Text;
using LifeSim.Infrastructure.Settings;
using LifeSim.Presentation.UI.Settings;
using VContainer;
using VContainer.Unity;

namespace LifeSim.Bootstrap
{
	public sealed class MainMenuScope : LifetimeScope
	{
		protected override void Configure(IContainerBuilder builder)
		{
			builder.RegisterInstance(TextServiceFactory.Create());
			builder.Register(resolver => new GameSettings(new SettingsKeyValueStore(GameSettings.LanguageId), resolver.Resolve<TextService>()), Lifetime.Singleton);
		}
	}
}
