using System;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Knowledge;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class MemoryEntryTests
	{
		private const string ActorId = "actor.a";
		private const string FactId = "fact.memory.test";
		private const long CreatedAtTick = 100;

		[Test]
		public void ImportanceAtRejectsTicksBeforeCreationAndDecaysFromCreationTick()
		{
			CharacterRegistry characters = ActionTestWorld.Characters(ActorId);
			WorldFactRegistry facts = new WorldFactRegistry(characters);
			WorldFact fact = new WorldFact(
				FactId,
				"memory.test",
				"memory.payload",
				CreatedAtTick,
				new[] { ActorId },
				WorldFactVisibility.Public,
				KnowledgeShareability.None);
			facts.Register(fact);
			KnowledgeService knowledge = new KnowledgeService(characters, facts);
			Assert.That(knowledge.LearnFromParticipation(ActorId, FactId, CreatedAtTick), Is.True);
			MemoryService memory = new MemoryService(characters, facts, knowledge);
			Assert.That(memory.Remember(ActorId, FactId, CreatedAtTick, 10, 2), Is.True);
			Assert.That(memory.TryGet(ActorId, FactId, out MemoryEntry entry), Is.True);

			Assert.Throws<ArgumentOutOfRangeException>(() => entry.ImportanceAt(CreatedAtTick - 1));
			Assert.That(entry.ImportanceAt(CreatedAtTick), Is.EqualTo(10));
			Assert.That(entry.ImportanceAt(CreatedAtTick + 1), Is.EqualTo(8));
			Assert.That(entry.ImportanceAt(CreatedAtTick + 5), Is.Zero);
		}
	}
}