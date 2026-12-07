using System;

namespace LifeSim.Interaction.Domain
{
	public sealed class QueuedAction
	{
		public QueuedAction(int id, ActionCommand command, ActionDefinition definition, QueueSource source)
		{
			if (id <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(id), "Queue item id must be positive.");
			}

			Id = id;
			Command = command;
			Definition = definition ?? throw new ArgumentNullException(nameof(definition));
			Source = source;

			if (definition.Id != command.ActionId)
			{
				throw new ArgumentException("Command action id does not match the definition.", nameof(definition));
			}
		}

		public int Id { get; }

		public ActionCommand Command { get; }

		public ActionDefinition Definition { get; }

		public QueueSource Source { get; }
	}
}
