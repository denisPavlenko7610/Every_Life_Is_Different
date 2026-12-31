using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Presentation.Characters;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class ConversationRulesTests
	{
		private const string Speaker = "actor.a";
		private const string Partner = "actor.b";

		[TestCase(0, Speaker)]
		[TestCase(ConversationRules.TurnTicks - 1, Speaker)]
		[TestCase(ConversationRules.TurnTicks, Partner)]
		[TestCase(ConversationRules.TurnTicks * 2, Speaker)]
		public void SpeakersTakeTurns(int stageTicks, string expected)
		{
			ActionExecution conversation = Conversation(SocialActionHandler.ChatActionId, stageTicks);
			string listener = expected == Speaker ? Partner : Speaker;

			Assert.That(ConversationRules.SpeakerOf(conversation), Is.EqualTo(expected));
			Assert.That(ConversationRules.GestureOf(conversation, expected), Is.EqualTo(ConversationRules.TalkKey));
			Assert.That(ConversationRules.GestureOf(conversation, listener), Is.EqualTo(ConversationRules.ListenKey));
		}

		[Test]
		public void BothWaveInAGreeting()
		{
			ActionExecution greeting = Conversation(SocialActionHandler.GreetActionId, 1);

			Assert.That(ConversationRules.GestureOf(greeting, Speaker), Is.EqualTo(ConversationRules.WaveKey));
			Assert.That(ConversationRules.GestureOf(greeting, Partner), Is.EqualTo(ConversationRules.WaveKey));
		}

		private static ActionExecution Conversation(string actionId, int stageTicks)
		{
			ActionDefinition definition = new ActionDefinition(
				actionId,
				20,
				string.Empty,
				"communication",
				string.Empty,
				string.Empty,
				"character",
				string.Empty,
				EditionAvailability.AllEditions,
				ContentStatus.Implemented);
			ActionCommand command = SocialActionHandler.CreateConversationCommand(Speaker, actionId, new SocialActionRequest(new[] { Partner }));
			Assert.IsTrue(ActionExecution.TryStart("execution.1", command, definition, 10, new SlotReservations(), out ActionExecution execution, out ActionFailure _));
			execution.NotifyArrived();
			execution.Advance(stageTicks);

			return execution;
		}
	}
}
