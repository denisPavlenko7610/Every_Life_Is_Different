using System;

namespace LifeSim.Domain.Content
{
	public sealed class FoodDefinition
	{
		public FoodDefinition(string id, string nameEn, string nameRu, string kind, int priceMinorUnits, decimal hunger, decimal? shelfDays, EditionAvailability edition)
		{
			DefinitionValidation.RequireId(id, nameof(id));
			DefinitionValidation.RequireText(nameEn, nameof(nameEn));
			DefinitionValidation.RequireText(nameRu, nameof(nameRu));
			DefinitionValidation.RequireText(kind, nameof(kind));
			DefinitionValidation.RequireNonNegative(priceMinorUnits, nameof(priceMinorUnits));
			DefinitionValidation.RequireRange(hunger, 0m, 100m, nameof(hunger));
			DefinitionValidation.RequireEdition(edition, nameof(edition));

			if (shelfDays.HasValue)
			{
				DefinitionValidation.RequireNonNegative(shelfDays.Value, nameof(shelfDays));
			}

			Id = id;
			NameEn = nameEn;
			NameRu = nameRu;
			Kind = kind;
			PriceMinorUnits = priceMinorUnits;
			Hunger = hunger;
			ShelfDays = shelfDays;
			Edition = edition;
		}

		public string Id { get; }

		public string NameEn { get; }

		public string NameRu { get; }

		public string Kind { get; }

		public int PriceMinorUnits { get; }

		public decimal Hunger { get; }

		public decimal? ShelfDays { get; }

		public EditionAvailability Edition { get; }
	}
}
