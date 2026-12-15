using System;
using LifeSim.Gameplay.Relationships;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class RelationshipServiceTests
	{
		private const string ActorA = "actor.a";
		private const string ActorB = "actor.b";

		[Test]
		public void EdgesAreDirectedAndAnExistingNeutralEdgeDiffersFromUnknown()
		{
			RelationshipService service = CreateService();

			Assert.IsFalse(service.TryGet(ActorA, ActorB, out RelationshipEdge _));
			RelationshipApplicationResult acquaintance = service.ApplyInteraction(ActorA, ActorB, "meet_new", 100, new RelationshipChange(0, 0, 0, 0, 0));

			Assert.IsTrue(service.TryGet(ActorA, ActorB, out RelationshipEdge neutral));
			Assert.AreSame(acquaintance.Edge, neutral);
			Assert.AreEqual(0, neutral.Liking);
			Assert.AreEqual(100, neutral.LastContactTick);
			Assert.IsFalse(service.TryGet(ActorB, ActorA, out RelationshipEdge _));

			service.ApplyInteraction(ActorB, ActorA, "meet_new", 100, new RelationshipChange(-20, 0, 0, 0, 0));

			Assert.IsTrue(service.TryGet(ActorA, ActorB, out RelationshipEdge forward));
			Assert.AreEqual(0, forward.Liking);
			Assert.IsTrue(service.TryGet(ActorB, ActorA, out RelationshipEdge reverse));
			Assert.AreEqual(-20, reverse.Liking);
		}

		[Test]
		public void RepeatedComplimentWithinOneHourHalvesItsEffectAndWaitBeyondWindowResetsIt()
		{
			RelationshipService service = CreateService();
			RelationshipChange compliment = new RelationshipChange(16, 8, 0, 0, 0);

			RelationshipApplicationResult first = service.ApplyInteraction(ActorA, ActorB, "compliment", 100, compliment);
			RelationshipApplicationResult second = service.ApplyInteraction(ActorA, ActorB, "compliment", 101, compliment);
			RelationshipApplicationResult third = service.ApplyInteraction(ActorA, ActorB, "compliment", 161, compliment);
			RelationshipApplicationResult afterWindow = service.ApplyInteraction(ActorA, ActorB, "compliment", 222, compliment);

			Assert.AreEqual(0, first.RepeatIndex);
			Assert.AreEqual(1, second.RepeatIndex);
			Assert.AreEqual(2, third.RepeatIndex);
			Assert.AreEqual(0, afterWindow.RepeatIndex);
			Assert.AreEqual(16, first.AppliedChange.Liking);
			Assert.AreEqual(8, second.AppliedChange.Liking);
			Assert.AreEqual(4, third.AppliedChange.Liking);
			Assert.AreEqual(16, afterWindow.AppliedChange.Liking);
			Assert.AreEqual(44, afterWindow.Edge.Liking);
			Assert.AreEqual(8, afterWindow.AppliedChange.Trust);
		}

		[Test]
		public void MetricsClampToTheirDefinedRangesAndTimeCannotMoveBackwards()
		{
			RelationshipService service = CreateService();
			RelationshipEdge edge = service.ApplyInteraction(
				ActorA,
				ActorB,
				"extreme_change",
				10,
				new RelationshipChange(int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue, int.MinValue)).Edge;

			Assert.AreEqual(100, edge.Liking);
			Assert.AreEqual(100, edge.Trust);
			Assert.AreEqual(100, edge.Respect);
			Assert.AreEqual(100, edge.RomanticInterest);
			Assert.AreEqual(0, edge.Tension);
			Assert.Throws<ArgumentOutOfRangeException>(() => service.ApplyInteraction(ActorA, ActorB, "late", 9, new RelationshipChange(1, 0, 0, 0, 0)));
			Assert.AreEqual(10, service.All[0].LastContactTick);
			Assert.Throws<ArgumentException>(() => service.ApplyInteraction(ActorA, ActorA, "self", 11, new RelationshipChange(0, 0, 0, 0, 0)));
		}

		[Test]
		public void SnapshotRestorePreservesRepeatStateAndRejectsFutureEdgesAtomically()
		{
			RelationshipService source = CreateService();
			source.ApplyInteraction(ActorA, ActorB, "compliment", 100, new RelationshipChange(16, 0, 0, 0, 0));
			source.ApplyInteraction(ActorA, ActorB, "compliment", 101, new RelationshipChange(16, 0, 0, 0, 0));
			RelationshipServiceSnapshot snapshot = source.CaptureSnapshot();
			RelationshipService restored = CreateService();

			Assert.IsTrue(restored.TryRestoreSnapshot(snapshot, 101));
			RelationshipApplicationResult repeated = restored.ApplyInteraction(ActorA, ActorB, "compliment", 102, new RelationshipChange(16, 0, 0, 0, 0));
			Assert.AreEqual(2, repeated.RepeatIndex);
			Assert.AreEqual(4, repeated.AppliedChange.Liking);

			RelationshipServiceSnapshot futureSnapshot = source.CaptureSnapshot();
			futureSnapshot.Edges[0].LastContactTick = 200;
			RelationshipService rejected = CreateService();

			Assert.IsFalse(rejected.TryRestoreSnapshot(futureSnapshot, 101));
			Assert.AreEqual(0, rejected.All.Count);
		}

		private static RelationshipService CreateService()
		{
			return new RelationshipService(ActionTestWorld.Characters(ActorA, ActorB));
		}
	}
}