using System;

namespace LifeSim.Gameplay.Actions
{
	public sealed class QueuedAction
	{
		public QueuedAction(int id, ActionCommand command, QueueSource source, long slotWaitStartedAtTick = 0)
		{
			if (id <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(id), "Queue item id must be positive.");
			}

			if (slotWaitStartedAtTick < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(slotWaitStartedAtTick), "Slot wait tick must not be negative.");
			}

			Id = id;
			Command = command;
			Source = source;
			SlotWaitStartedAtTick = slotWaitStartedAtTick;
		}

		public int Id { get; }

		public ActionCommand Command { get; }

		public QueueSource Source { get; }

		public long SlotWaitStartedAtTick { get; }
	}
}
