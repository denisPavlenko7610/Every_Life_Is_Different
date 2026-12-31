using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using LifeSim.Gameplay.Actions;

namespace LifeSim.Gameplay.AI
{
	public enum UtilityIdleReason
	{
		None,
		NotNpc,
		NoKnownObjects,
		NoAvailableActions,
		NoEligibleActions,
		NoPositiveUtility
	}

	public enum UtilityCandidateRejection
	{
		None,
		Inaccessible,
		SlotUnavailable,
		InsufficientFunds,
		ActionUnavailable
	}

	public sealed class UtilityCandidateEvaluation
	{
		internal UtilityCandidateEvaluation(
			ActionCommand command,
			bool isEligible,
			UtilityCandidateRejection rejection,
			decimal needFit,
			decimal goalProgress,
			decimal schedulePressure,
			decimal traitBias,
			decimal socialFit,
			decimal emotion,
			decimal timeCost,
			decimal repetitionPenalty,
			decimal risk,
			decimal tieBreakNoise,
			decimal score)
		{
			Command = command;
			IsEligible = isEligible;
			Rejection = rejection;
			NeedFit = needFit;
			GoalProgress = goalProgress;
			SchedulePressure = schedulePressure;
			TraitBias = traitBias;
			SocialFit = socialFit;
			Emotion = emotion;
			TimeCost = timeCost;
			RepetitionPenalty = repetitionPenalty;
			Risk = risk;
			TieBreakNoise = tieBreakNoise;
			Score = score;
		}

		public ActionCommand Command { get; }

		public bool IsEligible { get; }

		public UtilityCandidateRejection Rejection { get; }

		public decimal NeedFit { get; }

		public decimal GoalProgress { get; }

		public decimal SchedulePressure { get; }

		public decimal TraitBias { get; }

		public decimal SocialFit { get; }

		public decimal Emotion { get; }

		public decimal TimeCost { get; }

		public decimal RepetitionPenalty { get; }

		public decimal Risk { get; }

		public decimal TieBreakNoise { get; }

		public decimal Score { get; }
	}

	public sealed class UtilityDecision
	{
		internal UtilityDecision(
			UtilityCandidateEvaluation selected,
			UtilityIdleReason idleReason,
			IList<UtilityCandidateEvaluation> candidates,
			long gameTick)
		{
			Selected = selected;
			IdleReason = idleReason;
			Candidates = new ReadOnlyCollection<UtilityCandidateEvaluation>(new List<UtilityCandidateEvaluation>(candidates));
			GameTick = gameTick;
		}

		public UtilityCandidateEvaluation Selected { get; }

		public bool HasAction => Selected != null;

		public ActionCommand Command => Selected == null ? default : Selected.Command;

		public UtilityIdleReason IdleReason { get; }

		public IReadOnlyList<UtilityCandidateEvaluation> Candidates { get; }

		public long GameTick { get; }
	}

	[Serializable]
	public sealed class NpcUtilityPlannerSnapshot
	{
		public bool Configured;
		public UtilityDecisionSnapshot[] Decisions;
	}

	[Serializable]
	public sealed class UtilityDecisionSnapshot
	{
		public string ActorId;
		public UtilityIdleReason IdleReason;
		public long GameTick;
		public int SelectedCandidateIndex;
		public UtilityCandidateSnapshot[] Candidates;
	}

	[Serializable]
	public sealed class UtilityCandidateSnapshot
	{
		public string ActorId;
		public string TargetId;
		public string SlotId;
		public string ActionId;
		public SocialActionRequestSnapshot SocialRequest;
		public FoodPurchaseRequestSnapshot PurchaseRequest;
		public bool IsEligible;
		public UtilityCandidateRejection Rejection;
		public long NeedFit;
		public long GoalProgress;
		public long SchedulePressure;
		public long TraitBias;
		public long SocialFit;
		public long Emotion;
		public long TimeCost;
		public long RepetitionPenalty;
		public long Risk;
		public long TieBreakNoise;
		public long Score;
	}
}