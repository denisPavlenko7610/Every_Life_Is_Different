using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LifeSim.Domain.Content
{
	public sealed class RecipeIngredient
	{
		public RecipeIngredient(string foodId, int quantity)
		{
			DefinitionValidation.RequireId(foodId, nameof(foodId));
			DefinitionValidation.RequirePositive(quantity, nameof(quantity));

			FoodId = foodId;
			Quantity = quantity;
		}

		public string FoodId { get; }

		public int Quantity { get; }
	}

	public sealed class RecipeDefinition
	{
		public RecipeDefinition(
			string id,
			string nameEn,
			string nameRu,
			IEnumerable<RecipeIngredient> ingredients,
			IEnumerable<RecipeIngredient> outputs,
			int minimumSkillLevel,
			decimal minutes,
			IEnumerable<string> equipmentIds,
			EditionAvailability edition)
		{
			DefinitionValidation.RequireId(id, nameof(id));
			DefinitionValidation.RequireText(nameEn, nameof(nameEn));
			DefinitionValidation.RequireText(nameRu, nameof(nameRu));
			DefinitionValidation.RequireNonNegative(minimumSkillLevel, nameof(minimumSkillLevel));
			DefinitionValidation.RequireNonNegative(minutes, nameof(minutes));
			DefinitionValidation.RequireEdition(edition, nameof(edition));

			Id = id;
			NameEn = nameEn;
			NameRu = nameRu;
			Ingredients = new ReadOnlyCollection<RecipeIngredient>(DefinitionValidation.CopyValues(ingredients, nameof(ingredients)));
			Outputs = new ReadOnlyCollection<RecipeIngredient>(DefinitionValidation.CopyValues(outputs, nameof(outputs)));

			if (Outputs.Count == 0)
			{
				throw new ArgumentException("A recipe must produce at least one food definition.", nameof(outputs));
			}

			MinimumSkillLevel = minimumSkillLevel;
			Minutes = minutes;
			EquipmentIds = new ReadOnlyCollection<string>(DefinitionValidation.CopyIds(equipmentIds, nameof(equipmentIds)));
			Edition = edition;
		}

		public string Id { get; }

		public string NameEn { get; }

		public string NameRu { get; }

		public IReadOnlyList<RecipeIngredient> Ingredients { get; }

		public IReadOnlyList<RecipeIngredient> Outputs { get; }

		public int MinimumSkillLevel { get; }

		public decimal Minutes { get; }

		public IReadOnlyList<string> EquipmentIds { get; }

		public EditionAvailability Edition { get; }
	}
}
