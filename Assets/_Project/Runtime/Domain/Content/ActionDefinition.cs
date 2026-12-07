using System;

namespace LifeSim.Domain.Content
{
	public sealed class ActionDefinition
	{
		public ActionDefinition(
			string id,
			string nameEn,
			string nameRu,
			int minutes,
			string effectHint,
			string requirementHint,
			string conditionHint,
			string skillId,
			string target,
			string animationHint,
			EditionAvailability edition)
		{
			DefinitionValidation.RequireId(id, nameof(id));
			DefinitionValidation.RequireText(nameEn, nameof(nameEn));
			DefinitionValidation.RequireText(nameRu, nameof(nameRu));
			DefinitionValidation.RequireNonNegative(minutes, nameof(minutes));
			DefinitionValidation.RequireEdition(edition, nameof(edition));

			Id = id;
			NameEn = nameEn;
			NameRu = nameRu;
			Minutes = minutes;
			EffectHint = effectHint ?? string.Empty;
			RequirementHint = requirementHint ?? string.Empty;
			ConditionHint = conditionHint ?? string.Empty;
			SkillId = skillId ?? string.Empty;
			Target = target ?? string.Empty;
			AnimationHint = animationHint ?? string.Empty;
			Edition = edition;
		}

		public string Id { get; }

		public string NameEn { get; }

		public string NameRu { get; }

		public int Minutes { get; }

		public string EffectHint { get; }

		public string RequirementHint { get; }

		public string ConditionHint { get; }

		public string SkillId { get; }

		public string Target { get; }

		public string AnimationHint { get; }

		public EditionAvailability Edition { get; }

		public bool IsAvailableIn(GameEdition edition)
		{
			DefinitionValidation.RequireGameEdition(edition, nameof(edition));

			return Edition == EditionAvailability.AllEditions || edition == GameEdition.Full;
		}
	}
}
