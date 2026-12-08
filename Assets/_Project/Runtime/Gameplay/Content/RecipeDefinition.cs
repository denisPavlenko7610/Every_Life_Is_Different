using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LifeSim.Gameplay.Content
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
			IEnumerable<RecipeIngredient> ingredients,
			IEnumerable<RecipeIngredient> outputs,
			int minimumSkillLevel,
			decimal minutes,
			IEnumerable<string> equipmentIds,
			EditionAvailability edition,
			ContentStatus status)
		{
			DefinitionValidation.RequireId(id, nameof(id));
			DefinitionValidation.RequireNonNegative(minimumSkillLevel, nameof(minimumSkillLevel));
			DefinitionValidation.RequireNonNegative(minutes, nameof(minutes));
			DefinitionValidation.RequireEdition(edition, nameof(edition));
			DefinitionValidation.RequireStatus(status, nameof(status));

			Id = id;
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
			Status = status;
		}

		public string Id { get; }

		public string NameKey => ContentTextKeys.Name("recipe", Id);

		public IReadOnlyList<RecipeIngredient> Ingredients { get; }

		public IReadOnlyList<RecipeIngredient> Outputs { get; }

		public int MinimumSkillLevel { get; }

		public decimal Minutes { get; }

		public IReadOnlyList<string> EquipmentIds { get; }

		public EditionAvailability Edition { get; }

		public ContentStatus Status { get; }

		public bool IsPlayableIn(GameEdition edition)
		{
			DefinitionValidation.RequireGameEdition(edition, nameof(edition));

			return Status == ContentStatus.Implemented && (Edition == EditionAvailability.AllEditions || edition == GameEdition.Full);
		}
	}
}
