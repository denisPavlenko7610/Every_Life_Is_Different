using VContainer;
using VContainer.Unity;

namespace LifeSim.Bootstrap
{
	public sealed class MainMenuScope : LifetimeScope
	{
		protected override void Configure(IContainerBuilder builder)
		{
			builder.RegisterInstance(TextServiceFactory.Create());
		}
	}
}
