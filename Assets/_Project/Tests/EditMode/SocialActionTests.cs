using System;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.AI;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Knowledge;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Relationships;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
using NUnit.Framework;

namespace LifeSim.Tests
{
	[TestFixture]
	public sealed class SocialActionTests
	{
		private const string ActorA = "actor.a";
		private const string ActorB = "actor.b";
		private const string ActorC = "actor.c";
		private const string ActorD = "actor.d";
		private const string PhoneInstance = "phone.instance";
		private const string PhoneSlot = "phone.slot";

		[Test]
		public void SocialActionHandler_ConstructorRejectsNullDependenciesAndUnknownEdition()
		{
			SocialTestWorld world = CreateWorld();

			Assert.Throws<ArgumentNullException>(() => new SocialActionHandler(null, world.Characters, world.Objects, world.Relationships, world.Facts, world.Knowledge, GameEdition.Demo, () => world.Tick));
			Assert.Throws<ArgumentNullException>(() => new SocialActionHandler(world.Catalog, null, world.Objects, world.Relationships, world.Facts, world.Knowledge, GameEdition.Demo, () => world.Tick));
			Assert.Throws<ArgumentNullException>(() => new SocialActionHandler(world.Catalog, world.Characters, null, world.Relationships, world.Facts, world.Knowledge, GameEdition.Demo, () => world.Tick));
			Assert.Throws<ArgumentNullException>(() => new SocialActionHandler(world.Catalog, world.Characters, world.Objects, null, world.Facts, world.Knowledge, GameEdition.Demo, () => world.Tick));
			Assert.Throws<ArgumentNullException>(() => new SocialActionHandler(world.Catalog, world.Characters, world.Objects, world.Relationships, null, world.Knowledge, GameEdition.Demo, () => world.Tick));
			Assert.Throws<ArgumentNullException>(() => new SocialActionHandler(world.Catalog, world.Characters, world.Objects, world.Relationships, world.Facts, null, GameEdition.Demo, () => world.Tick));
			Assert.Throws<ArgumentOutOfRangeException>(() => new SocialActionHandler(world.Catalog, world.Characters, world.Objects, world.Relationships, world.Facts, world.Knowledge, (GameEdition)int.MaxValue, () => world.Tick));
			Assert.Throws<ArgumentNullException>(() => new SocialActionHandler(world.Catalog, world.Characters, world.Objects, world.Relationships, world.Facts, world.Knowledge, GameEdition.Demo, null));
		}

		[Test]
		public void RelationshipService_ConstructorRejectsNullCharacters()
		{
			Assert.Throws<ArgumentNullException>(() => new RelationshipService(null));
			Assert.That(new RelationshipService(ActionTestWorld.Characters(ActorA)), Is.Not.Null);
		}

		[Test]
		public void SocialActionHandler_CommandHelpersValidateAndBuildCommands()
		{
			Assert.That(SocialActionHandler.ConversationSlotId(ActorA), Is.EqualTo("social.conversation/" + ActorA));
			Assert.Throws<ArgumentException>(() => SocialActionHandler.ConversationSlotId(null));
			Assert.Throws<ArgumentException>(() => SocialActionHandler.ConversationSlotId(string.Empty));
			Assert.Throws<ArgumentException>(() => SocialActionHandler.ConversationSlotId(" "));

			SocialActionRequest conversationRequest = new SocialActionRequest(new[] { ActorB });
			ActionCommand conversation = SocialActionHandler.CreateConversationCommand(ActorA, SocialActionHandler.GreetActionId, conversationRequest);
			Assert.That(conversation.ActorId, Is.EqualTo(ActorA));
			Assert.That(conversation.TargetId, Is.EqualTo(ActorB));
			Assert.That(conversation.ActionId, Is.EqualTo(SocialActionHandler.GreetActionId));
			Assert.That(conversation.Reservations.Count, Is.EqualTo(2));
			Assert.Throws<ArgumentNullException>(() => SocialActionHandler.CreateConversationCommand(ActorA, SocialActionHandler.GreetActionId, null));
			Assert.Throws<ArgumentException>(() => SocialActionHandler.CreateConversationCommand(ActorA, SocialActionHandler.SendMessageActionId, conversationRequest));

			SocialActionRequest messageRequest = new SocialActionRequest(new[] { ActorB }, phoneInstanceId: PhoneInstance);
			ActionCommand message = SocialActionHandler.CreateMessageCommand(ActorA, PhoneSlot, messageRequest);
			Assert.That(message.ActorId, Is.EqualTo(ActorA));
			Assert.That(message.TargetId, Is.EqualTo(PhoneInstance));
			Assert.That(message.ActionId, Is.EqualTo(SocialActionHandler.SendMessageActionId));
			Assert.That(message.Reservations[0].SlotId, Is.EqualTo(PhoneSlot));
			Assert.Throws<ArgumentNullException>(() => SocialActionHandler.CreateMessageCommand(ActorA, PhoneSlot, null));
			Assert.Throws<ArgumentException>(() => SocialActionHandler.CreateMessageCommand(ActorA, PhoneSlot, conversationRequest));
		}

		[Test]
		public void SocialActionHandler_CommitRejectsNegativeGameTickThroughActionService()
		{
			SocialTestWorld world = CreateWorld();
			ActionCommand command = CreateConversation(ActorA, SocialActionHandler.GreetActionId, new[] { ActorB });
			SubmitResult submitted = world.Actions.Submit(command);

			Assert.That(submitted.Started, Is.True);
			Assert.That(world.Actions.NotifyArrived(submitted.Execution.ExecutionId), Is.True);
			world.Tick = -1;

			Assert.Throws<ArgumentException>(() => world.Actions.Advance(submitted.Execution.DurationTicks));
		}

		[Test]
		public void SocialActionHandler_RecognizesActionKindsAndSupportedDefinitions()
		{
			Assert.That(SocialActionHandler.IsSocialActionId(SocialActionHandler.GreetActionId), Is.True);
			Assert.That(SocialActionHandler.IsSocialActionId(SocialActionHandler.ChatActionId), Is.True);
			Assert.That(SocialActionHandler.IsSocialActionId(SocialActionHandler.IntroduceActionId), Is.True);
			Assert.That(SocialActionHandler.IsSocialActionId(SocialActionHandler.InviteActionId), Is.True);
			Assert.That(SocialActionHandler.IsSocialActionId(SocialActionHandler.HelpActionId), Is.True);
			Assert.That(SocialActionHandler.IsSocialActionId(SocialActionHandler.ApologizeActionId), Is.True);
			Assert.That(SocialActionHandler.IsSocialActionId(SocialActionHandler.FlirtActionId), Is.True);
			Assert.That(SocialActionHandler.IsSocialActionId(SocialActionHandler.SendMessageActionId), Is.True);
			Assert.That(SocialActionHandler.IsSocialActionId(null), Is.False);
			Assert.That(SocialActionHandler.IsSocialActionId("missing_action"), Is.False);

			Assert.That(SocialActionHandler.IsConversationActionId(SocialActionHandler.GreetActionId), Is.True);
			Assert.That(SocialActionHandler.IsConversationActionId(SocialActionHandler.FlirtActionId), Is.True);
			Assert.That(SocialActionHandler.IsConversationActionId(SocialActionHandler.SendMessageActionId), Is.False);
			Assert.That(SocialActionHandler.IsConversationActionId(null), Is.False);

			Assert.That(SocialActionHandler.SupportsDefinition(SocialActionHandler.GreetActionId, "social:+2"), Is.True);
			Assert.That(SocialActionHandler.SupportsDefinition(SocialActionHandler.ChatActionId, "social:+15"), Is.True);
			Assert.That(SocialActionHandler.SupportsDefinition(SocialActionHandler.IntroduceActionId, "new_contact_if_accepted"), Is.True);
			Assert.That(SocialActionHandler.SupportsDefinition(SocialActionHandler.InviteActionId, "invitation_command"), Is.True);
			Assert.That(SocialActionHandler.SupportsDefinition(SocialActionHandler.HelpActionId, "agreement_command"), Is.True);
			Assert.That(SocialActionHandler.SupportsDefinition(SocialActionHandler.ApologizeActionId, "social_command"), Is.True);
			Assert.That(SocialActionHandler.SupportsDefinition(SocialActionHandler.FlirtActionId, "consent_gated_social"), Is.True);
			Assert.That(SocialActionHandler.SupportsDefinition(SocialActionHandler.SendMessageActionId, "message_command"), Is.True);
			Assert.That(SocialActionHandler.SupportsDefinition(SocialActionHandler.GreetActionId, "unsupported"), Is.False);
			Assert.That(SocialActionHandler.SupportsDefinition("missing_action", "message_command"), Is.False);
		}

		[Test]
		public void SocialActionHandler_TryCreateEffectsReturnsParsedAndSupportedEmptyEffects()
		{
			SocialTestWorld world = CreateWorld();
			ActionDefinition greet = CreateActionDefinitions()[0];
			ActionDefinition introduction = CreateActionDefinitions()[2];
			ActionDefinition unsupported = new ActionDefinition(
				"unsupported_action",
				3,
				"unsupported_effect",
				string.Empty,
				string.Empty,
				string.Empty,
				"character",
				string.Empty,
				EditionAvailability.AllEditions,
				ContentStatus.Implemented);

			Assert.That(world.SocialActions.TryCreateEffects(greet, out IReadOnlyList<ActionEffect> effects), Is.True);
			Assert.That(effects.Count, Is.EqualTo(1));
			Assert.That((effects[0].Need, effects[0].Amount), Is.EqualTo((NeedKind.Social, 2m)));
			Assert.That(world.SocialActions.TryCreateEffects(introduction, out effects), Is.True);
			Assert.That(effects, Is.Empty);
			Assert.That(world.SocialActions.TryCreateEffects(unsupported, out effects), Is.False);
			Assert.That(effects, Is.Null);
		}

		[Test]
		public void SocialActionHandler_TryGetTargetPositionAndSocialFitHandleBoundaries()
		{
			SocialTestWorld world = CreateWorld();
			ActionCommand command = CreateConversation(ActorA, SocialActionHandler.GreetActionId, new[] { ActorB });
			WorldPosition expectedPosition = new WorldPosition(2f, 3f, 4f);
			world.Characters.Get(ActorB).State.SetPosition(expectedPosition);

			Assert.That(world.SocialActions.TryGetConversationTargetPosition(command, out WorldPosition position), Is.True);
			Assert.That(position, Is.EqualTo(expectedPosition));
			Assert.That(world.Actions.SocialFitOf(command), Is.Not.EqualTo(0m));
			Assert.That(world.Actions.SocialFitOf(new ActionCommand("actor.missing", ActorB, "slot", SocialActionHandler.GreetActionId)), Is.EqualTo(0m));
			Assert.That(world.SocialActions.TryGetConversationTargetPosition(
				SocialActionHandler.CreateMessageCommand(ActorA, PhoneSlot, new SocialActionRequest(new[] { ActorB }, phoneInstanceId: PhoneInstance)),
				out position), Is.False);
			Assert.That(position, Is.EqualTo(default(WorldPosition)));

			SocialTestWorld worldWithoutPosition = CreateWorld();
			Assert.That(worldWithoutPosition.SocialActions.TryGetConversationTargetPosition(command, out position), Is.False);
		}

		[Test]
		public void SocialActionHandler_TryPrepareAcceptsValidCommandsAndRejectsMissingTargets()
		{
			SocialTestWorld validWorld = CreateWorld();
			SubmitResult validResult = validWorld.Actions.Submit(CreateConversation(ActorA, SocialActionHandler.GreetActionId, new[] { ActorB }));
			Assert.That(validResult.Started, Is.True);

			SocialTestWorld missingTargetWorld = CreateWorld();
			SubmitResult missingTargetResult = missingTargetWorld.Actions.Submit(CreateConversation(ActorA, SocialActionHandler.GreetActionId, new[] { "actor.missing" }));
			Assert.That(missingTargetResult.Started, Is.False);
			Assert.That(missingTargetResult.Failure, Is.EqualTo(ActionFailure.Unavailable));
		}

		[Test]
		public void SocialActionHandler_CreatesAutonomousCandidatesOnlyForNpcActorsAndTargets()
		{
			SocialTestWorld npcWorld = CreateWorld(includeThird: true);
			IReadOnlyList<ActionCommand> candidates = npcWorld.SocialActions.CreateAutonomousCandidates(ActorA);

			Assert.That(candidates, Is.Not.Empty);
			Assert.That(
				candidates.Where(command => command.ActionId == SocialActionHandler.GreetActionId).Select(command => command.SocialRequest.TargetActorIds[0]),
				Is.EquivalentTo(new[] { ActorB, ActorC }));

			foreach (ActionCommand candidate in candidates)
			{
				Assert.That(candidate.ActorId, Is.EqualTo(ActorA));
			}

			SocialTestWorld playerWorld = CreateWorld(targetControl: CharacterControl.Player);
			Assert.That(playerWorld.SocialActions.CreateAutonomousCandidates(ActorA), Is.Empty);
			Assert.That(playerWorld.SocialActions.CreateAutonomousCandidates(ActorB), Is.Empty);
			Assert.That(playerWorld.SocialActions.CreateAutonomousCandidates("actor.missing"), Is.Empty);
		}

		[Test]
		public void SocialRequest_ConstructorRejectsNullEmptyAndDuplicateTargets()
		{
			Assert.Throws<ArgumentNullException>(() => new SocialActionRequest(null));
			Assert.Throws<ArgumentException>(() => new SocialActionRequest(new string[0]));
			Assert.Throws<ArgumentException>(() => new SocialActionRequest(new string[] { null }));
			Assert.Throws<ArgumentException>(() => new SocialActionRequest(new[] { " " }));
			Assert.Throws<ArgumentException>(() => new SocialActionRequest(new[] { ActorB, ActorB }));
		}

		[Test]
		public void SocialRequest_ConstructorRejectsUnknownResponseAndHelpNeed()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new SocialActionRequest(new[] { ActorB }, response: (SocialActionResponse)int.MaxValue));
			Assert.Throws<ArgumentOutOfRangeException>(() => new SocialActionRequest(new[] { ActorB }, helpNeed: (NeedKind)int.MaxValue));
		}

		[Test]
		public void SocialRequest_ConstructorRejectsNegativeInvitationTick()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new SocialActionRequest(new[] { ActorB }, invitationLocationId: "home.b", invitationTick: -1L));
		}

		[Test]
		public void SocialRequest_ConstructorRequiresInvitationLocationAndTickTogether()
		{
			Assert.Throws<ArgumentException>(() => new SocialActionRequest(new[] { ActorB }, invitationLocationId: "home.b"));
			Assert.Throws<ArgumentException>(() => new SocialActionRequest(new[] { ActorB }, invitationTick: 0L));
		}

		[Test]
		public void SocialRequest_ConstructorStoresOptionalFieldsAndTargetOrder()
		{
			SocialActionRequest request = new SocialActionRequest(
				new[] { ActorB, ActorC },
				"fact.news",
				"fact.consent",
				PhoneInstance,
				SocialActionResponse.Accepted,
				NeedKind.Energy,
				"time",
				"home.b",
				42L);

			Assert.That(request.TargetActorIds, Is.EqualTo(new[] { ActorB, ActorC }));
			Assert.That(request.FactId, Is.EqualTo("fact.news"));
			Assert.That(request.ConsentFactId, Is.EqualTo("fact.consent"));
			Assert.That(request.PhoneInstanceId, Is.EqualTo(PhoneInstance));
			Assert.That(request.Response, Is.EqualTo(SocialActionResponse.Accepted));
			Assert.That(request.HelpNeed, Is.EqualTo(NeedKind.Energy));
			Assert.That(request.HelpResourceId, Is.EqualTo("time"));
			Assert.That(request.InvitationLocationId, Is.EqualTo("home.b"));
			Assert.That(request.InvitationTick, Is.EqualTo(42L));
		}

		[Test]
		public void SocialRequestSnapshot_RoundTripsNullFieldsAndAcceptsAnEmptyNestedDto()
		{
			SocialActionRequest original = new SocialActionRequest(new[] { ActorB });
			SocialActionRequestSnapshot serialized = UnityEngine.JsonUtility.FromJson<SocialActionRequestSnapshot>(
				UnityEngine.JsonUtility.ToJson(original.CaptureSnapshot()));

			Assert.That(SocialActionRequest.TryRestoreSnapshot(serialized, out SocialActionRequest restored), Is.True);
			Assert.That(restored.TargetActorIds, Is.EqualTo(new[] { ActorB }));
			Assert.That(restored.FactId, Is.Null);

			SocialActionRequestSnapshot empty = UnityEngine.JsonUtility.FromJson<SocialActionRequestSnapshot>(
				UnityEngine.JsonUtility.ToJson(new SocialActionRequestSnapshot()));
			Assert.That(SocialActionRequest.TryRestoreSnapshot(empty, out SocialActionRequest absent), Is.True);
			Assert.That(absent, Is.Null);
		}

		[Test]
		public void Greeting_ReservesParticipantsAndAppliesOutcomeOnlyAfterCompletion()
		{
			SocialTestWorld world = CreateWorld();
			ActionCommand command = CreateConversation(ActorA, SocialActionHandler.GreetActionId, new[] { ActorB });
			SubmitResult submitted = world.Actions.Submit(command);

			Assert.That(submitted.Started, Is.True);
			Assert.That(world.Relationships.TryGet(ActorA, ActorB, out RelationshipEdge _), Is.False);
			Assert.That(world.Facts.All, Is.Empty);

			ActionCommand competingConversation = CreateConversation(ActorB, SocialActionHandler.GreetActionId, new[] { ActorA });
			Assert.That(world.Actions.Validate(competingConversation), Is.Not.EqualTo(ActionFailure.None));
			Assert.That(world.Actions.NotifyArrived(submitted.Execution.ExecutionId), Is.True);
			world.Actions.Advance(1);

			Assert.That(world.Actions.Cancel(ActorA), Is.True);
			Assert.That(world.Relationships.TryGet(ActorA, ActorB, out RelationshipEdge _), Is.False);
			Assert.That(world.Facts.All, Is.Empty);

			ActionExecution completed = CompleteAction(world, command);

			Assert.That(completed.Outcome, Is.EqualTo(ActionOutcome.Completed));
			Assert.That(world.Relationships.TryGet(ActorA, ActorB, out RelationshipEdge _), Is.True);
			Assert.That(world.Facts.All.Count, Is.EqualTo(1));
		}

		[Test]
		public void Chat_RequiresAnAvailableContactAndDampensImmediateRepeatReward()
		{
			SocialTestWorld world = CreateWorld();
			world.Relationships.ApplyInteraction(ActorA, ActorB, SocialActionHandler.GreetActionId, world.Tick, new RelationshipChange(0, 0, 0, 0, 0));
			world.Characters.Get(ActorB).State.SetNextObligation(20);
			ActionCommand command = CreateConversation(ActorA, SocialActionHandler.ChatActionId, new[] { ActorB });

			Assert.That(world.Actions.Validate(command), Is.EqualTo(ActionFailure.Unavailable));

			world.Characters.Get(ActorB).State.ClearNextObligation();
			CompleteAction(world, command);
			world.Relationships.TryGet(ActorA, ActorB, out RelationshipEdge afterFirstChat);
			Assert.That(afterFirstChat.Liking, Is.EqualTo(1));

			CompleteAction(world, command);
			world.Relationships.TryGet(ActorA, ActorB, out RelationshipEdge afterRepeat);
			Assert.That(afterRepeat.Liking, Is.EqualTo(afterFirstChat.Liking));
		}

		[Test]
		public void Help_OnlyAddsTrustAfterOneSuccessfulHelpResult()
		{
			SocialTestWorld world = CreateWorld();
			world.Relationships.ApplyInteraction(ActorA, ActorB, SocialActionHandler.GreetActionId, world.Tick, new RelationshipChange(0, 0, 0, 0, 0));
			SocialActionRequest request = new SocialActionRequest(
				new[] { ActorB },
				helpNeed: NeedKind.Energy,
				helpResourceId: SocialActionHandler.TimeResourceId);
			ActionCommand command = SocialActionHandler.CreateConversationCommand(ActorA, SocialActionHandler.HelpActionId, request);

			SocialActionResult result = null;
			world.Actions.SocialActionResolved += resolved => result = resolved;
			CompleteAction(world, command);

			Assert.That(result, Is.Not.Null);
			Assert.That(result.Response, Is.EqualTo(SocialActionResponse.Accepted));
			Assert.That(world.Relationships.TryGet(ActorA, ActorB, out RelationshipEdge beforeResult), Is.True);
			Assert.That(beforeResult.Trust, Is.Zero);
			Assert.That(world.Facts.TryGet(result.FactId, out WorldFact offer), Is.True);
			Assert.That(offer.Type, Is.EqualTo("social.help.pending"));

			Assert.That(world.SocialActions.CompleteHelp(ActorA, result.FactId, true, world.Tick + 1), Is.True);
			Assert.That(world.Relationships.TryGet(ActorA, ActorB, out RelationshipEdge afterResult), Is.True);
			Assert.That(afterResult.Trust, Is.EqualTo(1));
			Assert.That(world.SocialActions.CompleteHelp(ActorA, result.FactId, true, world.Tick + 1), Is.False);
			Assert.That(world.Relationships.TryGet(ActorA, ActorB, out RelationshipEdge afterDuplicate), Is.True);
			Assert.That(afterDuplicate.Trust, Is.EqualTo(1));
		}

		[Test]
		public void Flirt_RequiresKnownAdultAgeAndExplicitWelcome()
		{
			SocialTestWorld unknownAgeWorld = CreateWorld(CharacterAgeGroup.Unknown, CharacterAgeGroup.Adult);
			unknownAgeWorld.Relationships.ApplyInteraction(ActorA, ActorB, SocialActionHandler.GreetActionId, 0, new RelationshipChange(0, 0, 0, 0, 0));
			ActionCommand unknownAgeCommand = CreateConversation(ActorA, SocialActionHandler.FlirtActionId, new[] { ActorB });
			Assert.That(unknownAgeWorld.Actions.Validate(unknownAgeCommand), Is.EqualTo(ActionFailure.Unavailable));

			SocialTestWorld minorWorld = CreateWorld(CharacterAgeGroup.Adult, CharacterAgeGroup.Minor);
			minorWorld.Relationships.ApplyInteraction(ActorA, ActorB, SocialActionHandler.GreetActionId, 0, new RelationshipChange(0, 0, 0, 0, 0));
			ActionCommand minorCommand = CreateConversation(ActorA, SocialActionHandler.FlirtActionId, new[] { ActorB });
			Assert.That(minorWorld.Actions.Validate(minorCommand), Is.EqualTo(ActionFailure.Unavailable));

			SocialTestWorld adultWorld = CreateWorld(CharacterAgeGroup.Adult, CharacterAgeGroup.Adult);
			adultWorld.Relationships.ApplyInteraction(ActorA, ActorB, SocialActionHandler.GreetActionId, 0, new RelationshipChange(0, 0, 0, 0, 0));
			SocialActionResult declinedResult = null;
			adultWorld.Actions.SocialActionResolved += resolved => declinedResult = resolved;
			CompleteAction(adultWorld, CreateConversation(ActorA, SocialActionHandler.FlirtActionId, new[] { ActorB }));

			Assert.That(declinedResult.Response, Is.EqualTo(SocialActionResponse.Declined));
			adultWorld.Relationships.TryGet(ActorA, ActorB, out RelationshipEdge afterDecline);
			Assert.That(afterDecline.RomanticInterest, Is.Zero);

			Assert.That(adultWorld.SocialActions.TryRecordFlirtWelcome(ActorB, ActorA, adultWorld.Tick, out string consentFactId), Is.True);
			SocialActionRequest consentedRequest = new SocialActionRequest(new[] { ActorB }, consentFactId: consentFactId);
			CompleteAction(adultWorld, SocialActionHandler.CreateConversationCommand(ActorA, SocialActionHandler.FlirtActionId, consentedRequest));
			adultWorld.Relationships.TryGet(ActorA, ActorB, out RelationshipEdge afterWelcome);
			Assert.That(afterWelcome.RomanticInterest, Is.EqualTo(1));
		}

		[Test]
		public void PlayerChoices_OfferChatAndIntroductionOnlyAfterTheFirstGreeting()
		{
			SocialTestWorld world = CreateWorld(includeThird: true);
			world.Characters.Get(ActorB).State.SetPosition(new WorldPosition(0f, 0f, 0f));
			world.Characters.Get(ActorC).State.SetPosition(new WorldPosition(2f, 0f, 0f));

			Assert.That(ChoiceIds(world), Is.EqualTo(new[] { SocialActionHandler.GreetActionId }));

			CompleteAction(world, CreateConversation(ActorA, SocialActionHandler.GreetActionId, new[] { ActorB }));

			Assert.That(ChoiceIds(world), Is.EqualTo(new[]
			{
				SocialActionHandler.GreetActionId,
				SocialActionHandler.ChatActionId,
				SocialActionHandler.IntroduceActionId
			}));
			Assert.That(world.SocialActions.CreatePlayerChoices(ActorA, ActorA), Is.Empty);
		}

		[Test]
		public void DeclinedConversation_EndsEarlyWithoutChangingNeeds()
		{
			SocialTestWorld world = CreateWorld();
			world.Relationships.ApplyInteraction(ActorA, ActorB, SocialActionHandler.GreetActionId, 0, new RelationshipChange(0, 0, 0, 0, 0));
			world.Characters.Get(ActorB).Needs.SetPoints(NeedKind.Energy, 1m);
			decimal before = world.Characters.Get(ActorA).Needs.PointsOf(NeedKind.Social);
			SocialActionResult result = null;
			world.Actions.SocialActionResolved += resolved => result = resolved;
			ActionExecution execution = world.Actions.Submit(
				CreateConversation(ActorA, SocialActionHandler.ChatActionId, new[] { ActorB })).Execution;
			world.Actions.NotifyArrived(execution.ExecutionId);

			world.Actions.Advance(ActionService.RefusalTicks - 1);
			Assert.That(execution.Stage, Is.EqualTo(ActionStage.Perform));

			world.Actions.Advance(1);
			Assert.That(execution.Stage, Is.EqualTo(ActionStage.Finished));
			Assert.That(result.Response, Is.EqualTo(SocialActionResponse.Declined));
			Assert.That(world.Characters.Get(ActorA).Needs.PointsOf(NeedKind.Social), Is.EqualTo(before));
		}

		private static string[] ChoiceIds(SocialTestWorld world)
		{
			return world.SocialActions.CreatePlayerChoices(ActorA, ActorB).Select(choice => choice.ActionId).ToArray();
		}

		[Test]
		public void Invite_RequiresKnownLocationAvailableTimeAndPersistsTheOffer()
		{
			SocialTestWorld world = CreateWorld();
			world.Relationships.ApplyInteraction(ActorA, ActorB, SocialActionHandler.GreetActionId, world.Tick, new RelationshipChange(0, 0, 0, 0, 0));
			world.Characters.Get(ActorA).State.SetHome("home.a");
			world.Characters.Get(ActorB).State.SetHome("home.b");

			SocialActionRequest unknownLocation = new SocialActionRequest(
				new[] { ActorB },
				invitationLocationId: "home.other",
				invitationTick: 10);
			Assert.That(world.Actions.Validate(SocialActionHandler.CreateConversationCommand(ActorA, SocialActionHandler.InviteActionId, unknownLocation)), Is.EqualTo(ActionFailure.Unavailable));

			world.Characters.Get(ActorB).State.SetNextObligation(10);
			SocialActionRequest busyAtInvitation = new SocialActionRequest(
				new[] { ActorB },
				invitationLocationId: "home.b",
				invitationTick: 10);
			Assert.That(world.Actions.Validate(SocialActionHandler.CreateConversationCommand(ActorA, SocialActionHandler.InviteActionId, busyAtInvitation)), Is.EqualTo(ActionFailure.Unavailable));
			world.Characters.Get(ActorB).State.ClearNextObligation();

			SocialActionRequest validInvitation = new SocialActionRequest(
				new[] { ActorB },
				invitationLocationId: "home.b",
				invitationTick: 10);
			ActionExecution execution = world.Actions.Submit(
				SocialActionHandler.CreateConversationCommand(ActorA, SocialActionHandler.InviteActionId, validInvitation)).Execution;

			Assert.That(execution, Is.Not.Null);
			Assert.That(world.Actions.NotifyArrived(execution.ExecutionId), Is.True);
			world.Actions.Advance(execution.DurationTicks - 1);
			world.Tick = 9;
			world.Actions.Advance(1);

			Assert.That(execution.Outcome, Is.EqualTo(ActionOutcome.Completed));
			Assert.That(world.Facts.TryGet(execution.ExecutionId + ".social", out WorldFact invitation), Is.True);
			Assert.That(invitation.Type, Is.EqualTo("social.invitation.pending"));
			Assert.That(invitation.Payload, Is.EqualTo("home.b|10"));
		}

		[Test]
		public void Message_DeliversKnownShareableFactOnlyAfterSuccessfulCompletion()
		{
			SocialTestWorld world = CreateWorld(includePhone: true);
			world.Relationships.ApplyInteraction(ActorA, ActorB, SocialActionHandler.GreetActionId, world.Tick, new RelationshipChange(0, 0, 0, 0, 0));
			WorldFact sourceFact = new WorldFact(
				"fact.news",
				"news",
				"news.payload",
				world.Tick,
				new[] { ActorA },
				WorldFactVisibility.Public,
				KnowledgeShareability.DirectMessage);
			world.Facts.Register(sourceFact);
			world.Knowledge.LearnFromParticipation(ActorA, sourceFact.Id, world.Tick);

			SocialActionRequest request = new SocialActionRequest(new[] { ActorB }, factId: sourceFact.Id, phoneInstanceId: PhoneInstance);
			ActionCommand command = SocialActionHandler.CreateMessageCommand(ActorA, PhoneSlot, request);
			ActionExecution cancelled = world.Actions.Submit(command).Execution;
			Assert.That(cancelled, Is.Not.Null);
			Assert.That(world.Actions.NotifyArrived(cancelled.ExecutionId), Is.True);
			Assert.That(world.Actions.Cancel(ActorA), Is.True);
			Assert.That(world.Knowledge.Knows(ActorB, sourceFact.Id), Is.False);

			ActionExecution completed = CompleteAction(world, command);

			Assert.That(completed.Outcome, Is.EqualTo(ActionOutcome.Completed));
			Assert.That(world.Knowledge.Knows(ActorB, sourceFact.Id), Is.True);
			Assert.That(world.Facts.TryGet(completed.ExecutionId + ".social", out WorldFact message), Is.True);
			Assert.That(message.Type, Is.EqualTo("social.message.sent"));
		}

		[Test]
		public void Introduction_RequiresPlayerConsentAndReservesEveryParticipant()
		{
			SocialTestWorld world = CreateWorld(targetControl: CharacterControl.Player, includeThird: true, includeFourth: true);
			SocialActionRequest request = new SocialActionRequest(new[] { ActorB, ActorC }, response: SocialActionResponse.Accepted);
			ActionCommand introduction = SocialActionHandler.CreateConversationCommand(ActorA, SocialActionHandler.IntroduceActionId, request);

			Assert.That(world.Actions.Validate(introduction), Is.EqualTo(ActionFailure.None));
			SubmitResult submitted = world.Actions.Submit(introduction);
			Assert.That(submitted.Started, Is.True);

			ActionCommand competingGreeting = CreateConversation(ActorD, SocialActionHandler.GreetActionId, new[] { ActorB }, SocialActionResponse.Accepted);
			Assert.That(world.Actions.Validate(competingGreeting), Is.EqualTo(ActionFailure.SlotOccupied));

			Assert.That(world.Actions.NotifyArrived(submitted.Execution.ExecutionId), Is.True);
			world.Actions.Advance(submitted.Execution.DurationTicks);

			Assert.That(submitted.Execution.Outcome, Is.EqualTo(ActionOutcome.Completed));
			Assert.That(world.Relationships.TryGet(ActorB, ActorC, out RelationshipEdge _), Is.True);
			Assert.That(world.Relationships.TryGet(ActorC, ActorB, out RelationshipEdge _), Is.True);
		}

		[Test]
		public void ActiveConversationSnapshot_RestoresGroupTargetsAndCompletes()
		{
			SocialTestWorld world = CreateWorld(includeThird: true);
			ActionCommand command = SocialActionHandler.CreateConversationCommand(
				ActorA,
				SocialActionHandler.IntroduceActionId,
				new SocialActionRequest(new[] { ActorB, ActorC }));
			ActionExecution execution = world.Actions.Submit(command).Execution;
			ActionService restored = world.CreateActionService();

			Assert.That(restored.TryRestoreSnapshot(world.Actions.CaptureSnapshot()), Is.True);
			Assert.That(restored.CurrentOf(ActorA).Command.SocialRequest.TargetActorIds, Is.EqualTo(new[] { ActorB, ActorC }));
			Assert.That(restored.NotifyArrived(execution.ExecutionId), Is.True);
			restored.Advance(execution.DurationTicks);

			Assert.That(restored.CurrentOf(ActorA), Is.Null);
			Assert.That(world.Relationships.TryGet(ActorB, ActorC, out RelationshipEdge _), Is.True);
		}

		[Test]
		public void NpcPlanner_CreatesSocialCommandAndSnapshotRetainsItsRequest()
		{
			SocialTestWorld world = CreateWorld();
			NpcRandomStreams streams = new NpcRandomStreams(17, new[] { ActorA });
			NpcUtilityWeights weights = new NpcUtilityWeights(1m, 0m, 0m, 0m, 1m, 0m, 0m, 0m, 0m);
			NpcUtilityPlanner planner = world.CreatePlanner(streams, weights);
			UtilityDecision decision = planner.Choose(ActorA, world.Tick);

			Assert.That(decision.HasAction, Is.True);
			Assert.That(decision.Command.ActionId, Is.EqualTo(SocialActionHandler.GreetActionId));
			Assert.That(decision.Command.SocialRequest.TargetActorIds, Is.EqualTo(new[] { ActorB }));
			Assert.That(decision.Selected.SocialFit, Is.GreaterThan(0m));

			NpcUtilityPlannerSnapshot snapshot = planner.CaptureSnapshot();
			NpcUtilityPlanner restored = world.CreatePlanner(new NpcRandomStreams(17, new[] { ActorA }), weights);

			Assert.That(restored.TryRestoreSnapshot(snapshot), Is.True);
			Assert.That(restored.TryGetLastDecision(ActorA, out UtilityDecision restoredDecision), Is.True);
			Assert.That(restoredDecision.Command.SocialRequest.TargetActorIds, Is.EqualTo(new[] { ActorB }));
		}

		private static ActionCommand CreateConversation(
			string actorId,
			string actionId,
			string[] targetActorIds,
			SocialActionResponse response = SocialActionResponse.Unspecified)
		{
			SocialActionRequest request = new SocialActionRequest(targetActorIds, response: response);

			return SocialActionHandler.CreateConversationCommand(actorId, actionId, request);
		}

		private static ActionExecution CompleteAction(SocialTestWorld world, ActionCommand command)
		{
			SubmitResult submitted = world.Actions.Submit(command);
			Assert.That(submitted.Started, Is.True, "Social action should be accepted.");
			Assert.That(world.Actions.NotifyArrived(submitted.Execution.ExecutionId), Is.True);
			world.Actions.Advance(submitted.Execution.DurationTicks);
			Assert.That(submitted.Execution.Outcome, Is.EqualTo(ActionOutcome.Completed));

			return submitted.Execution;
		}

		private static SocialTestWorld CreateWorld(
			CharacterAgeGroup actorAge = CharacterAgeGroup.Adult,
			CharacterAgeGroup targetAge = CharacterAgeGroup.Adult,
			CharacterControl targetControl = CharacterControl.Npc,
			bool includePhone = false,
			bool includeThird = false,
			bool includeFourth = false)
		{
			ActionDefinition[] actions = CreateActionDefinitions();
			ItemDefinition[] items = includePhone
				? new[] { new ItemDefinition(SocialActionHandler.PhoneDefinitionId, "phone", 0, 1, 0, 1m, 1m, "floor", new[] { SocialActionHandler.SendMessageActionId }, EditionAvailability.AllEditions) }
				: new ItemDefinition[0];
			GameDataCatalog catalog = new GameDataCatalog(
				items,
				new FoodDefinition[0],
				new RecipeDefinition[0],
				actions,
				new ParameterDefinition[0]);
			CharacterRegistry characters = new CharacterRegistry(ActionTestWorld.Rules());
			RegisterCharacter(characters, ActorA, CharacterControl.Npc, actorAge);
			RegisterCharacter(characters, ActorB, targetControl, targetAge);

			if (includeThird)
			{
				RegisterCharacter(characters, ActorC, CharacterControl.Npc, CharacterAgeGroup.Adult);
			}

			if (includeFourth)
			{
				RegisterCharacter(characters, ActorD, CharacterControl.Npc, CharacterAgeGroup.Adult);
			}

			RelationshipService relationships = new RelationshipService(characters);
			WorldFactRegistry facts = new WorldFactRegistry(characters);
			KnowledgeService knowledge = new KnowledgeService(characters, facts);
			WorldObjectRegistry objects = new WorldObjectRegistry(catalog);

			if (includePhone)
			{
				objects.Register(PhoneInstance, SocialActionHandler.PhoneDefinitionId, new[] { PhoneSlot });
			}

			return new SocialTestWorld(catalog, characters, relationships, facts, knowledge, objects);
		}

		private static void RegisterCharacter(CharacterRegistry characters, string actorId, CharacterControl control, CharacterAgeGroup ageGroup)
		{
			CharacterDefinition definition = new CharacterDefinition(
				actorId,
				actorId,
				CharacterDefinition.UnassignedAppearanceId,
				new string[0],
				new string[0],
				new string[0],
				ageGroup);
			characters.Register(definition, control, "account." + actorId);
		}

		private static ActionDefinition[] CreateActionDefinitions()
		{
			return new[]
			{
				new ActionDefinition(SocialActionHandler.GreetActionId, 3, "social:+2", "communication", string.Empty, string.Empty, "character", "wave", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(SocialActionHandler.ChatActionId, 20, "social:+15", "communication", string.Empty, string.Empty, "character", "talk", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(SocialActionHandler.IntroduceActionId, 10, "new_contact_if_accepted", "communication", string.Empty, string.Empty, "two_characters", "talk", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(SocialActionHandler.InviteActionId, 5, "invitation_command", "communication", string.Empty, string.Empty, "character", "talk", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(SocialActionHandler.HelpActionId, 5, "agreement_command", "communication", string.Empty, string.Empty, "character", "help", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(SocialActionHandler.ApologizeActionId, 5, "social_command", "communication", string.Empty, string.Empty, "character", "talk", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(SocialActionHandler.FlirtActionId, 10, "consent_gated_social", "communication", string.Empty, string.Empty, "character", "talk", EditionAvailability.AllEditions, ContentStatus.Implemented),
				new ActionDefinition(SocialActionHandler.SendMessageActionId, 5, "message_command", "communication", string.Empty, string.Empty, "phone", "phone", EditionAvailability.AllEditions, ContentStatus.Implemented)
			};
		}

		private sealed class SocialTestWorld
		{
			public SocialTestWorld(
				GameDataCatalog catalog,
				CharacterRegistry characters,
				RelationshipService relationships,
				WorldFactRegistry facts,
				KnowledgeService knowledge,
				WorldObjectRegistry objects)
			{
				Catalog = catalog;
				Characters = characters;
				Relationships = relationships;
				Facts = facts;
				Knowledge = knowledge;
				Objects = objects;
				SocialActions = new SocialActionHandler(Catalog, Characters, Objects, Relationships, Facts, Knowledge, GameEdition.Demo, () => Tick);
				Actions = CreateActionService();
			}

			public GameDataCatalog Catalog { get; }

			public CharacterRegistry Characters { get; }

			public RelationshipService Relationships { get; }

			public WorldFactRegistry Facts { get; }

			public KnowledgeService Knowledge { get; }

			public WorldObjectRegistry Objects { get; }

			public SocialActionHandler SocialActions { get; }

			public ActionService Actions { get; }

			public long Tick { get; set; }

			public ActionService CreateActionService()
			{
				return new ActionService(
					Catalog,
					Characters,
					Objects,
					GameEdition.Demo,
					ActionService.DefaultApproachTimeoutTicks,
					socialActionHandler: SocialActions);
			}

			public NpcUtilityPlanner CreatePlanner(NpcRandomStreams randomStreams, NpcUtilityWeights weights)
			{
				return new NpcUtilityPlanner(
					Catalog,
					Characters,
					Objects,
					Actions,
					new Ledger(),
					randomStreams,
					GameEdition.Demo,
					weights,
					0);
			}
		}
	}
}