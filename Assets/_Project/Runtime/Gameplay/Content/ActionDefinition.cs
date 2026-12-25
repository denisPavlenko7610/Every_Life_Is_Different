using System;

namespace LifeSim.Gameplay.Content
{
	public sealed class ActionDefinition
	{
		public ActionDefinition(
			string id,
			int minutes,
			string effectHint,
			string requirementHint,
			string conditionHint,
			string skillId,
			string target,
			string animationHint,
			EditionAvailability edition,
			ContentStatus status,
			long requiredFundsMinorUnits = 0,
			string preferredTraitId = "",
			bool isHeavy = false)
		{
			DefinitionValidation.RequireId(id, nameof(id));
			DefinitionValidation.RequireNonNegative(minutes, nameof(minutes));

			if (requiredFundsMinorUnits < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(requiredFundsMinorUnits), "Required funds must not be negative.");
			}

			DefinitionValidation.RequireEdition(edition, nameof(edition));
			DefinitionValidation.RequireStatus(status, nameof(status));

			Id = id;
			Minutes = minutes;
			EffectHint = effectHint ?? string.Empty;
			RequirementHint = requirementHint ?? string.Empty;
			ConditionHint = conditionHint ?? string.Empty;
			SkillId = skillId ?? string.Empty;
			Target = target ?? string.Empty;
			AnimationHint = animationHint ?? string.Empty;
			Edition = edition;
			Status = status;
			RequiredFundsMinorUnits = requiredFundsMinorUnits;
			PreferredTraitId = preferredTraitId ?? string.Empty;
			IsHeavy = isHeavy;
		}

		public string Id { get; }

		public string NameKey => ContentTextKeys.Name("action", Id);

		public int Minutes { get; }

		public string EffectHint { get; }

		public string RequirementHint { get; }

		public string ConditionHint { get; }

		public string SkillId { get; }

		public string Target { get; }

		public string AnimationHint { get; }

		public EditionAvailability Edition { get; }

		public ContentStatus Status { get; }

		public long RequiredFundsMinorUnits { get; }

		public string PreferredTraitId { get; }

		public bool IsHeavy { get; }

		public bool IsPlayableIn(GameEdition edition)
		{
			DefinitionValidation.RequireGameEdition(edition, nameof(edition));

			return Status == ContentStatus.Implemented && (Edition == EditionAvailability.AllEditions || edition == GameEdition.Full);
		}
	}
}
