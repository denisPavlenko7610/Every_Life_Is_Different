using System;
using LifeSim.Gameplay.AI;
using NUnit.Framework;

namespace LifeSim.EditModeTests
{
	public sealed class NpcRandomStreamTests
	{
		private const long Seed = 817263;
		private const string ActorId = "actor.npc";

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void Constructor_RejectsEmptyActorIds(string actorId)
		{
			Assert.Throws<ArgumentException>(() => new NpcRandomStream(Seed, actorId));
		}

		[TestCase(0)]
		[TestCase(-1)]
		public void NextIndex_RejectsNonPositiveMaximum(int exclusiveMaximum)
		{
			NpcRandomStream stream = new NpcRandomStream(Seed, ActorId);

			Assert.Throws<ArgumentOutOfRangeException>(() => stream.NextIndex(exclusiveMaximum));
		}

		[Test]
		public void NextIndex_ReturnsAValueWithinTheExclusiveMaximum()
		{
			NpcRandomStream stream = new NpcRandomStream(Seed, ActorId);
			int value = stream.NextIndex(8);

			Assert.That(value, Is.InRange(0, 7));
			Assert.That(stream.NextIndex(1), Is.Zero);
		}

		[Test]
		public void TryRestoreState_RejectsZeroAndRestoresANonZeroState()
		{
			NpcRandomStream stream = new NpcRandomStream(Seed, ActorId);
			long initialState = stream.State;

			Assert.That(stream.TryRestoreState(0), Is.False);
			Assert.That(stream.State, Is.EqualTo(initialState));
			Assert.That(stream.TryRestoreState(-17), Is.True);
			Assert.That(stream.State, Is.EqualTo(-17));
		}
	}
}