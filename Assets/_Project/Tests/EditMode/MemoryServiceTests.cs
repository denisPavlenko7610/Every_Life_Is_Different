using System;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Knowledge;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class MemoryServiceTests
	{
		private const string ActorId = "actor.a";
		private const string FactId = "fact.memory.service";
		private const long FactTick = 0;
		private const long LearnedAtTick = 10;

		private static void CreateKnowledge(
			out CharacterRegistry characters,
			out WorldFactRegistry facts,
			out KnowledgeService knowledge)
		{
			characters = ActionTestWorld.Characters(ActorId);
			facts = new WorldFactRegistry(characters);
			WorldFact fact = new WorldFact(
				FactId,
				"memory.service.test",
				"memory.service.payload",
				FactTick,
				new[] { ActorId },
				WorldFactVisibility.Public,
				KnowledgeShareability.None);
			facts.Register(fact);
			knowledge = new KnowledgeService(characters, facts);
			knowledge.LearnFromParticipation(ActorId, FactId, LearnedAtTick);
		}

		[Test]
		public void ConstructorRejectsNullDependencies()
		{
			CreateKnowledge(out CharacterRegistry characters, out WorldFactRegistry facts, out KnowledgeService knowledge);

			Assert.Throws<ArgumentNullException>(() => new MemoryService(null, facts, knowledge));
			Assert.Throws<ArgumentNullException>(() => new MemoryService(characters, null, knowledge));
			Assert.Throws<ArgumentNullException>(() => new MemoryService(characters, facts, null));
		}

		[Test]
		public void RememberStoresEntryAndRejectsBackwardReplacement()
		{
			CreateKnowledge(out CharacterRegistry characters, out WorldFactRegistry facts, out KnowledgeService knowledge);
			MemoryService memory = new MemoryService(characters, facts, knowledge);

			Assert.That(memory.Remember(ActorId, FactId, 20, 10, 2), Is.True);
			Assert.That(memory.TryGet(ActorId, FactId, out MemoryEntry entry), Is.True);
			Assert.That(memory.All.Count, Is.EqualTo(1));
			Assert.That(memory.TryGet(ActorId, "fact.missing", out MemoryEntry missing), Is.False);
			Assert.That(missing, Is.Null);
			Assert.Throws<ArgumentOutOfRangeException>(() => memory.Remember(ActorId, FactId, 19, 10, 2));
			Assert.That(memory.TryGet(ActorId, FactId, out MemoryEntry unchanged), Is.True);
			Assert.That(unchanged, Is.SameAs(entry));
			Assert.That(unchanged.CreatedAtTick, Is.EqualTo(20));
		}
	}
}