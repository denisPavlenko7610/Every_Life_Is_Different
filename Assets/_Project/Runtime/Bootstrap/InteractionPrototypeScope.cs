using LifeSim.Application.Pointer;
using LifeSim.Application.Text;
using LifeSim.Application.Ticks;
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

		protected override void Configure(IContainerBuilder builder)
		{
			string language = UnityEngine.Application.systemLanguage == SystemLanguage.Russian ? LocalizedTextProvider.RussianCode : LocalizedTextProvider.EnglishCode;

			builder.RegisterInstance<ITextProvider>(new LocalizedTextProvider(_strings, language));
			builder.RegisterInstance(new FixedTickAccumulator());
			builder.Register<ActionService>(Lifetime.Singleton);
			builder.RegisterInstance<IPointerBlocker>(new UiToolkitPointerBlocker(_hudDocument));
		}
	}
}
