using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Knowledge;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class KnowledgeServiceTests
	{
		private const string ActorA = "actor.a";
		private const string ActorB = "actor.b";
		private const string ActorC = "actor.c";
		private const string ActorD = "actor.d";
		private const string ActorE = "actor.e";
		private const long FactTick = 100;

		[Test]
		public void KnowledgeService_ConstructorRejectsNullRegistries()
		{
			CharacterRegistry characters = ActionTestWorld.Characters(ActorA, ActorB);
			WorldFactRegistry facts = CreateFactRegistry();

			Assert.Throws<System.ArgumentNullException>(() => new KnowledgeService(null, facts));
			Assert.Throws<System.ArgumentNullException>(() => new KnowledgeService(characters, null));
			Assert.That(new KnowledgeService(characters, facts), Is.Not.Null);
		}

		[Test]
		public void WorldFact_ValidatesShareabilityFlags()
		{
			KnowledgeShareability[] validValues =
			{
				KnowledgeShareability.None,
				KnowledgeShareability.DirectMessage,
				KnowledgeShareability.Conversation,
				KnowledgeShareability.PublicNews,
				KnowledgeShareability.DirectMessage | KnowledgeShareability.Conversation,
				KnowledgeShareability.DirectMessage | KnowledgeShareability.Conversation | KnowledgeShareability.PublicNews
			};

			foreach (KnowledgeShareability shareability in validValues)
			{
				WorldFact fact = new WorldFact(
					"fact.shareability.valid",
					"test",
					"payload",
					FactTick,
					new[] { ActorA },
					WorldFactVisibility.Public,
					shareability);

				Assert.That(fact.Shareability, Is.EqualTo(shareability));
			}

			Assert.Throws<System.ArgumentOutOfRangeException>(() => new WorldFact(
				"fact.shareability.invalid",
				"test",
				"payload",
				FactTick,
				new[] { ActorA },
				WorldFactVisibility.Public,
				(KnowledgeShareability)8));
		}

		[Test]
		public void WorldFactRegistry_ConstructorRejectsNullCharacters()
		{
			Assert.Throws<System.ArgumentNullException>(() => new WorldFactRegistry(null));
			Assert.That(new WorldFactRegistry(ActionTestWorld.Characters(ActorA)), Is.Not.Null);
		}

		[Test]
		public void PrivateConversationIsKnownOnlyByParticipantsAndCannotBeShared()
		{
			WorldFactRegistry facts = CreateFactRegistry();
			WorldFact conversation = new WorldFact(
				"fact.conversation.private",
				"conversation.closed",
				"conversation.payload.private",
				FactTick,
				new[] { ActorA, ActorB },
				WorldFactVisibility.Private,
				KnowledgeShareability.None);
			facts.Register(conversation);
			KnowledgeService knowledge = new KnowledgeService(ActionTestWorld.Characters(ActorA, ActorB, ActorC), facts);

			Assert.IsTrue(knowledge.LearnFromParticipation(ActorA, conversation.Id, FactTick));
			Assert.IsTrue(knowledge.LearnFromParticipation(ActorB, conversation.Id, FactTick));
			Assert.IsFalse(knowledge.LearnFromParticipation(ActorC, conversation.Id, FactTick));
			Assert.IsFalse(knowledge.LearnFromObservation(ActorC, conversation.Id, FactTick, 100));
			Assert.IsFalse(knowledge.LearnFromPublicNews(ActorC, conversation.Id, FactTick, 100));
			Assert.IsFalse(knowledge.TryDeliverByDirectMessage(ActorB, ActorC, conversation.Id, FactTick));
			Assert.IsFalse(knowledge.TryDeliverByConversation(ActorB, ActorC, conversation.Id, FactTick));
			Assert.IsTrue(knowledge.TryGet(ActorA, conversation.Id, out KnowledgeEntry _));
			Assert.IsTrue(knowledge.TryGet(ActorB, conversation.Id, out KnowledgeEntry _));
			Assert.IsFalse(knowledge.TryGet(ActorC, conversation.Id, out KnowledgeEntry _));
		}

		[Test]
		public void ObservationDirectMessageConversationAndPublicNewsUseTheirAllowedChannels()
		{
			string[] participants = { ActorA };
			WorldFact fact = new WorldFact(
				"fact.vacancy.opened",
				"vacancy.opened",
				"vacancy.position.engineer",
				FactTick,
				participants,
				WorldFactVisibility.Public,
				KnowledgeShareability.DirectMessage | KnowledgeShareability.Conversation | KnowledgeShareability.PublicNews);
			participants[0] = ActorC;

			Assert.AreEqual(ActorA, fact.ParticipantActorIds[0]);

			WorldFactRegistry facts = CreateFactRegistry();
			facts.Register(fact);
			KnowledgeService knowledge = new KnowledgeService(ActionTestWorld.Characters(ActorA, ActorB, ActorC, ActorD, ActorE), facts);

			Assert.IsTrue(knowledge.LearnFromParticipation(ActorA, fact.Id, FactTick));
			Assert.IsTrue(knowledge.TryDeliverByDirectMessage(ActorA, ActorB, fact.Id, FactTick + 1));
			Assert.IsTrue(knowledge.TryDeliverByConversation(ActorB, ActorC, fact.Id, FactTick + 2));
			Assert.IsTrue(knowledge.LearnFromPublicNews(ActorD, fact.Id, FactTick + 3, 75));
			Assert.IsTrue(knowledge.LearnFromObservation(ActorE, fact.Id, FactTick + 4, 50));

			Assert.IsTrue(knowledge.TryGet(ActorB, fact.Id, out KnowledgeEntry directMessage));
			Assert.AreEqual(KnowledgeSource.DirectMessage, directMessage.Source);
			Assert.AreEqual(ActorA, directMessage.SourceActorId);
			Assert.AreEqual(100, directMessage.Reliability);
			Assert.IsTrue(knowledge.TryGet(ActorC, fact.Id, out KnowledgeEntry conversation));
			Assert.AreEqual(KnowledgeSource.Conversation, conversation.Source);
			Assert.AreEqual(ActorB, conversation.SourceActorId);
			Assert.IsTrue(knowledge.TryGet(ActorD, fact.Id, out KnowledgeEntry publicNews));
			Assert.AreEqual(KnowledgeSource.PublicNews, publicNews.Source);
			Assert.IsTrue(knowledge.TryGet(ActorE, fact.Id, out KnowledgeEntry observation));
			Assert.AreEqual(KnowledgeSource.Observation, observation.Source);

			WorldFactRegistry restoredFacts = CreateFactRegistry();
			Assert.IsTrue(restoredFacts.TryRestoreSnapshot(facts.CaptureSnapshot(), FactTick + 4));
			KnowledgeService restoredKnowledge = new KnowledgeService(ActionTestWorld.Characters(ActorA, ActorB, ActorC, ActorD, ActorE), restoredFacts);

			Assert.IsTrue(restoredKnowledge.TryRestoreSnapshot(knowledge.CaptureSnapshot(), FactTick + 4));
			Assert.IsTrue(restoredKnowledge.Knows(ActorC, fact.Id));
		}

		[Test]
		public void MemoryImportanceDecaysByGameTicksAndCannotBeCreatedForUnknownFacts()
		{
			WorldFactRegistry facts = CreateFactRegistry();
			WorldFact fact = new WorldFact(
				"fact.help.completed",
				"help.completed",
				"help.payload",
				FactTick,
				new[] { ActorA, ActorB },
				WorldFactVisibility.Private,
				KnowledgeShareability.None);
			facts.Register(fact);
			LifeSim.Gameplay.Characters.CharacterRegistry characters = ActionTestWorld.Characters(ActorA, ActorB);
			KnowledgeService knowledge = new KnowledgeService(characters, facts);
			knowledge.LearnFromParticipation(ActorA, fact.Id, FactTick);
			MemoryService memory = new MemoryService(characters, facts, knowledge);

			Assert.IsFalse(memory.Remember(ActorB, fact.Id, FactTick, 20, 3));
			Assert.IsTrue(memory.Remember(ActorA, fact.Id, FactTick, 20, 3));
			Assert.IsTrue(memory.TryGet(ActorA, fact.Id, out MemoryEntry entry));
			Assert.AreEqual(20, entry.ImportanceAt(FactTick));
			Assert.AreEqual(5, entry.ImportanceAt(FactTick + 5));
			Assert.AreEqual(0, entry.ImportanceAt(FactTick + 7));

			MemoryService restored = new MemoryService(characters, facts, knowledge);
			Assert.IsTrue(restored.TryRestoreSnapshot(memory.CaptureSnapshot(), FactTick + 10));
			Assert.IsTrue(restored.TryGet(ActorA, fact.Id, out MemoryEntry restoredEntry));
			Assert.AreEqual(0, restoredEntry.ImportanceAt(FactTick + 7));
		}

		private static WorldFactRegistry CreateFactRegistry()
		{
			return new WorldFactRegistry(ActionTestWorld.Characters(ActorA, ActorB, ActorC, ActorD, ActorE));
		}
	}
}