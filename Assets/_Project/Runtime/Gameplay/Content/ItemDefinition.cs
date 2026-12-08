using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LifeSim.Gameplay.Content
{
	public sealed class ItemDefinition
	{
		public ItemDefinition(
			string id,
			string category,
			int priceMinorUnits,
			int quality,
			int comfort,
			decimal footprintWidthMeters,
			decimal footprintDepthMeters,
			string placement,
			IEnumerable<string> actionIds,
			EditionAvailability edition)
		{
			DefinitionValidation.RequireId(id, nameof(id));
			DefinitionValidation.RequireText(category, nameof(category));
			DefinitionValidation.RequireNonNegative(priceMinorUnits, nameof(priceMinorUnits));
			DefinitionValidation.RequireRange(quality, 1, 3, nameof(quality));
			DefinitionValidation.RequireRange(comfort, 0, 20, nameof(comfort));
			DefinitionValidation.RequireNonNegative(footprintWidthMeters, nameof(footprintWidthMeters));
			DefinitionValidation.RequireNonNegative(footprintDepthMeters, nameof(footprintDepthMeters));
			DefinitionValidation.RequireText(placement, nameof(placement));
			DefinitionValidation.RequireEdition(edition, nameof(edition));

			Id = id;
			Category = category;
			PriceMinorUnits = priceMinorUnits;
			Quality = quality;
			Comfort = comfort;
			FootprintWidthMeters = footprintWidthMeters;
			FootprintDepthMeters = footprintDepthMeters;
			Placement = placement;
			ActionIds = new ReadOnlyCollection<string>(DefinitionValidation.CopyIds(actionIds, nameof(actionIds)));
			Edition = edition;
		}

		public string Id { get; }

		public string NameKey => ContentTextKeys.Name("item", Id);

		public string Category { get; }

		public int PriceMinorUnits { get; }

		public int Quality { get; }

		public int Comfort { get; }

		public decimal FootprintWidthMeters { get; }

		public decimal FootprintDepthMeters { get; }

		public string Placement { get; }

		public IReadOnlyList<string> ActionIds { get; }

		public EditionAvailability Edition { get; }
	}
}
