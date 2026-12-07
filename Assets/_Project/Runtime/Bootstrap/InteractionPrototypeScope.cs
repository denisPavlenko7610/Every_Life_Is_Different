using LifeSim.Application.Pointer;
using LifeSim.Application.Text;
using LifeSim.Application.Ticks;
using LifeSim.Domain.Content;
using LifeSim.Domain.Needs;
using LifeSim.Infrastructure.Content;
using LifeSim.Infrastructure.Localization;
using LifeSim.Interaction.Application;
using LifeSim.Presentation.Ui;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;

namespace LifeSim.Bootstrap
{
	public sealed class InteractionPrototypeScope : LifetimeScope
	{
		[SerializeField] private StringTable _strings;
		[SerializeField] private UIDocument _hudDocument;
		[SerializeField] private GameDataDefinitionsAsset _definitions;

		protected override void Configure(IContainerBuilder builder)
		{
			string language = UnityEngine.Application.systemLanguage == SystemLanguage.Russian ? LocalizedTextProvider.RussianCode : LocalizedTextProvider.EnglishCode;

			builder.RegisterInstance<ITextProvider>(new LocalizedTextProvider(_strings, language));
			builder.RegisterInstance(new FixedTickAccumulator());
			builder.Register<ActionService>(Lifetime.Singleton);
			builder.RegisterInstance<IPointerBlocker>(new UiToolkitPointerBlocker(_hudDocument));
			RegisterNeeds(builder);
		}

		private void RegisterNeeds(IContainerBuilder builder)
		{
			if (_definitions == null)
			{
				Debug.LogWarning("InteractionPrototypeScope has no GameDataDefinitionsAsset; actions will not change needs.", this);

				return;
			}

			GameDataCatalog catalog = GameDataDefinitionLoader.Load(_definitions);
			NeedsRules rules = NeedsRules.FromCatalog(catalog);
			builder.Register(container => new ActionEffectsBinder(container.Resolve<ActionService>(), catalog, rules), Lifetime.Singleton);
			builder.RegisterBuildCallback(container => container.Resolve<ActionEffectsBinder>());
		}
	}
}
