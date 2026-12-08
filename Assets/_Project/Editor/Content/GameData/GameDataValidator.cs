using System;

namespace LifeSim.Editor.Content
{
	public sealed class GameDataValidationOptions
	{
		public Func<string, bool> GuidExists { get; set; }
	}

	public static class GameDataValidator
	{
		public static ValidationReport Validate(GameDataSet set, GameDataValidationOptions options)
		{
			ValidationReport report = new ValidationReport();
			CatalogIndex index = new CatalogIndex(set);

			StructureChecks.Run(set, report);
			ValueChecks.Run(set, report);
			StatusChecks.Run(set, report);
			ReferenceChecks.Run(set, index, report);
			TextChecks.Run(set, report);
			AssetBindingChecks.Run(set, index, options ?? new GameDataValidationOptions(), report);

			return report;
		}
	}
}
