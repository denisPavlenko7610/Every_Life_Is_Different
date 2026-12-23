using System;
using System.Reflection;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Needs;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class CharacterStateTests
	{
		private static CharacterState CreateState()
		{
			CharacterRegistry characters = new CharacterRegistry(ActionTestWorld.Rules());

			return characters.Register("actor.a", CharacterControl.Npc, "account.a").State;
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void ConstructorRejectsEmptyAccountIds(string accountId)
		{
			CharacterRegistry characters = new CharacterRegistry(ActionTestWorld.Rules());

			Assert.Throws<ArgumentException>(() => characters.Register("actor.a", CharacterControl.Npc, accountId));
		}

		[Test]
		public void ConstructorRejectsNullNeeds()
		{
			ConstructorInfo constructor = typeof(CharacterState).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new[] { typeof(string), typeof(NeedsState) },
				null);

			Assert.That(constructor, Is.Not.Null);
			TargetInvocationException exception = Assert.Throws<TargetInvocationException>(() => constructor.Invoke(new object[] { "account.a", null }));
			Assert.That(exception.InnerException, Is.InstanceOf<ArgumentNullException>());
		}

		[Test]
		public void SetHomeAcceptsNullAndRejectsWhitespace()
		{
			CharacterState state = CreateState();
			state.SetHome("home.a");
			Assert.That(state.HomeId, Is.EqualTo("home.a"));
			state.SetHome(null);
			Assert.That(state.HomeId, Is.Null);
			Assert.Throws<ArgumentException>(() => state.SetHome(" "));
		}

		[Test]
		public void SetNextObligationRejectsNegativeTickAndAcceptsZero()
		{
			CharacterState state = CreateState();

			Assert.Throws<ArgumentOutOfRangeException>(() => state.SetNextObligation(-1));
			state.SetNextObligation(0);

			Assert.That(state.HasNextObligation, Is.True);
			Assert.That(state.NextObligationTick, Is.Zero);
		}

		[TestCase(null, "target.a", "slot.a")]
		[TestCase(" ", "target.a", "slot.a")]
		[TestCase("action.a", null, "slot.a")]
		[TestCase("action.a", " ", "slot.a")]
		[TestCase("action.a", "target.a", null)]
		[TestCase("action.a", "target.a", " ")]
		public void RecordAutonomyActionRejectsEmptyIds(string actionId, string targetId, string slotId)
		{
			CharacterState state = CreateState();

			Assert.Throws<ArgumentException>(() => state.RecordAutonomyAction(actionId, targetId, slotId, 0));
		}

		[Test]
		public void RecordAutonomyActionRejectsNegativeTick()
		{
			CharacterState state = CreateState();

			Assert.Throws<ArgumentOutOfRangeException>(() => state.RecordAutonomyAction("action.a", "target.a", "slot.a", -1));
		}

		[Test]
		public void RecordAutonomyActionStoresValidData()
		{
			CharacterState state = CreateState();
			state.RecordAutonomyAction("action.a", "target.a", "slot.a", 42);

			Assert.That(state.HasAutonomyAction, Is.True);
			Assert.That(state.LastAutonomyActionId, Is.EqualTo("action.a"));
			Assert.That(state.LastAutonomyTargetId, Is.EqualTo("target.a"));
			Assert.That(state.LastAutonomySlotId, Is.EqualTo("slot.a"));
			Assert.That(state.LastAutonomyActionTick, Is.EqualTo(42));
		}

		[Test]
		public void RecordAutonomyEvaluationRejectsNegativeTick()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => CreateState().RecordAutonomyEvaluation(-1));
		}

		[Test]
		public void RecordAutonomyEvaluationStoresValidTick()
		{
			CharacterState state = CreateState();
			state.RecordAutonomyEvaluation(42);

			Assert.That(state.HasAutonomyEvaluation, Is.True);
			Assert.That(state.LastAutonomyEvaluationTick, Is.EqualTo(42));
		}

		[Test]
		public void ResetAutonomyEvaluationClearsRecordedTickAndIsIdempotent()
		{
			CharacterState state = CreateState();
			state.RecordAutonomyEvaluation(42);

			state.ResetAutonomyEvaluation();

			Assert.That(state.HasAutonomyEvaluation, Is.False);
			Assert.That(state.LastAutonomyEvaluationTick, Is.Zero);
			state.ResetAutonomyEvaluation();
			Assert.That(state.HasAutonomyEvaluation, Is.False);
			Assert.That(state.LastAutonomyEvaluationTick, Is.Zero);
		}
	}
}