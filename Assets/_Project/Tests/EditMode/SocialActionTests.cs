using System;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.AI;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Knowledge;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Relationships;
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