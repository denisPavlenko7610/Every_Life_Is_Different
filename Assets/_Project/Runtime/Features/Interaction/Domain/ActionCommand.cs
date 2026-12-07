using System;

namespace LifeSim.Interaction.Domain
{
	public readonly struct ActionCommand
	{
		public ActionCommand(string actorId, string targetId, string slotId, string actionId)
		{
			if (string.IsNullOrWhiteSpace(actorId))
			{
				throw new ArgumentException("Actor id must not be empty.", nameof(actorId));
			}

			if (string.IsNullOrWhiteSpace(targetId))
			{
				throw new ArgumentException("Target id must not be empty.", nameof(targetId));
			}

			if (string.IsNullOrWhiteSpace(slotId))
			{
				throw new ArgumentException("Slot id must not be empty.", nameof(slotId));
			}

			if (string.IsNullOrWhiteSpace(actionId))
			{
				throw new ArgumentException("Action id must not be empty.", nameof(actionId));
			}

			ActorId = actorId;
			TargetId = targetId;
			SlotId = slotId;
			ActionId = actionId;
		}

		public string ActorId { get; }

		public string TargetId { get; }

		public string SlotId { get; }

		public string ActionId { get; }
	}
}
