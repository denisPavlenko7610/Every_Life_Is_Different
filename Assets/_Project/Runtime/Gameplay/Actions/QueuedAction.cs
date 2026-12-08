using System;

namespace LifeSim.Gameplay.Actions
{
	public sealed class QueuedAction
	{
		public QueuedAction(int id, ActionCommand command, QueueSource source)
		{
			if (id <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(id), "Queue item id must be positive.");
			}

			Id = id;
			Command = command;
			Source = source;
		}

		public int Id { get; }

		public ActionCommand Command { get; }

		public QueueSource Source { get; }
	}
}
