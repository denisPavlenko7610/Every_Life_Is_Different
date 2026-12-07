using LifeSim.Domain.Needs;
using LifeSim.Interaction.Domain;

namespace LifeSim.Interaction.Application
{
	public enum QueueChangeKind
	{
		Added,
		Removed,
		Replaced,
		Moved,
		Started,
		Skipped,
		CurrentInterrupted,
		CriticalNeed
	}

	public enum QueueSkipReason
	{
		None,
		TargetUnavailable,
		SlotOccupied,
		Rejected
	}

	public enum QueueInterruptReason
	{
		None,
		PlayerPriority,
		CriticalNeed,
		ExplicitReplace
	}

	public readonly struct QueueChange
	{
		public QueueChange(QueueChangeKind kind, string actorId, int itemId, QueueSource source, QueueSkipReason skipReason, QueueInterruptReason interruptReason, NeedSuggestion suggestion)
		{
			Kind = kind;
			ActorId = actorId;
			ItemId = itemId;
			Source = source;
			SkipReason = skipReason;
			InterruptReason = interruptReason;
			Suggestion = suggestion;
		}

		public QueueChangeKind Kind { get; }

		public string ActorId { get; }

		public int ItemId { get; }

		public QueueSource Source { get; }

		public QueueSkipReason SkipReason { get; }

		public QueueInterruptReason InterruptReason { get; }

		public NeedSuggestion Suggestion { get; }
	}
}
