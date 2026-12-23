using LifeSim.Gameplay.Actions;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class QueuedActionTests
	{
		private static ActionCommand CreateCommand()
		{
			return new ActionCommand("actor.a", "bed.1", "bed.slot", "nap");
		}

		[TestCase(0)]
		[TestCase(-1)]
		public void ConstructorRejectsNonPositiveIds(int id)
		{
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new QueuedAction(id, CreateCommand(), QueueSource.Player));
		}

		[TestCase(-1L)]
		public void ConstructorRejectsNegativeSlotWaitTick(long slotWaitStartedAtTick)
		{
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new QueuedAction(1, CreateCommand(), QueueSource.Player, slotWaitStartedAtTick));
		}

		[Test]
		public void ConstructorKeepsCommandSourceAndSlotWaitTick()
		{
			ActionCommand command = CreateCommand();
			QueuedAction queuedAction = new QueuedAction(3, command, QueueSource.Autonomy, 42);

			Assert.That(queuedAction.Id, Is.EqualTo(3));
			Assert.That(queuedAction.Command, Is.EqualTo(command));
			Assert.That(queuedAction.Source, Is.EqualTo(QueueSource.Autonomy));
			Assert.That(queuedAction.SlotWaitStartedAtTick, Is.EqualTo(42));
		}
	}
}