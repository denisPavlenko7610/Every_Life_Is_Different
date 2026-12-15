using LifeSim.Application.Text;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Common
{
	public static class UiLocaleStyle
	{
		private static readonly string[] CjkLanguages =
		{
			LocaleCodes.Japanese, LocaleCodes.Korean, LocaleCodes.ChineseSimplified, LocaleCodes.ChineseTraditional
		};

		public static void Apply(VisualElement root, string locale)
		{
			foreach (string code in CjkLanguages)
			{
				root.EnableInClassList("lang-" + code, code == locale);
			}
		}
	}
}
