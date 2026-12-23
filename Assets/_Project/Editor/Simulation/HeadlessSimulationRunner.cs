using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.AI;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Gameplay.World;
using UnityEngine;

namespace LifeSim.Editor.Simulation
{
	public static class HeadlessSimulationRunner
	{
		private const string DefaultPlayerAppearanceId = CharacterDefinition.UnassignedAppearanceId;
		private const string FingerprintSaveId = "headless-run";
		private const string FingerprintDisplayName = "Headless run";
		private const string HeadlessRouteModelName = "straight-line";

		public static HeadlessSimulationRunReport Run(
			HeadlessSimulationScenario scenario,
			GameDataCatalog catalog,
			HeadlessSimulationVersionInfo versions)
		{
			ValidateInputs(scenario, catalog, versions);

			List<CharacterDefinition> definitions = CreateCharacterDefinitions(scenario);
			List<string> npcActorIds = GetNpcActorIds(scenario);
			NpcUtilityWeights utilityWeights = npcActorIds.Count == 0 ? null : scenario.NpcUtilityWeights.ToDomain();
			GameSessionSettings settings = new GameSessionSettings(
				scenario.PlayerActorId,
				scenario.PlayerAccountId,
				scenario.StartHour,
				scenario.Edition,
				scenario.AutonomyCooldownTicks,
				scenario.Seed,
				npcActorIds,
				utilityWeights);
			HeadlessTravelRouteProvider routeProvider = new HeadlessTravelRouteProvider(scenario.TravelSpeedUnitsPerTick);
			long startTick = (long)scenario.StartHour * GameCalendar.MinutesPerHour;
			long durationTicks = (long)scenario.DurationDays * GameCalendar.MinutesPerDay;
			long targetTick = startTick + durationTicks;

			using (GameSession session = GameSession.StartNew(settings, catalog, definitions, routeProvider))
			{
				RegisterScenarioState(session, scenario);
				session.Clock.SetSpeed(scenario.Speed);
				SaveMetadata metadata = CreateMetadata(scenario, versions);
				string initialStateFingerprint = ComputeStateFingerprint(session.CaptureSnapshot(metadata));

				List<HeadlessSimulationFailure> failures = new List<HeadlessSimulationFailure>();
				List<HeadlessTraceCommandResult> commandResults = new List<HeadlessTraceCommandResult>();
				Dictionary<string, HeadlessTraceCommandResult> executionTraces = new Dictionary<string, HeadlessTraceCommandResult>(StringComparer.Ordinal);
				HashSet<string> terminalExecutionIds = new HashSet<string>(StringComparer.Ordinal);
				int completedActionCount = 0;
				int failedActionCount = 0;
				int cancelledActionCount = 0;
				Action<ActionExecution> onExecutionChanged = execution =>
				{
					if (execution.Outcome == ActionOutcome.None || !terminalExecutionIds.Add(execution.ExecutionId))
					{

						return;
					}

					if (execution.Outcome == ActionOutcome.Completed)
					{
						completedActionCount++;
						UpdateExecutionTrace(executionTraces, execution, "PASS", "Completed", string.Empty);
					}
					else if (execution.Outcome == ActionOutcome.Failed)
					{
						failedActionCount++;
						string failureCode = execution.Failure.ToString();
						UpdateExecutionTrace(executionTraces, execution, "FAIL", "Failed", failureCode);
						failures.Add(new HeadlessSimulationFailure
						{
							Tick = session.Clock.Tick,
							Code = failureCode,
							Details = "Action " + execution.Command.ActionId + " failed for actor " + execution.Command.ActorId + "."
						});
					}
					else if (execution.Outcome == ActionOutcome.Cancelled)
					{
						cancelledActionCount++;
						UpdateExecutionTrace(executionTraces, execution, "PASS", "Cancelled", string.Empty);
					}
				};
				session.Actions.ExecutionChanged += onExecutionChanged;

				Stopwatch stopwatch = Stopwatch.StartNew();
				int commandIndex = 0;
				long fixedStepFrames = 0;
				long maxFixedStepFrames = durationTicks * session.Clock.Settings.FixedStepsPerGameMinute / (int)scenario.Speed
					+ session.Clock.Settings.FixedStepsPerGameMinute;
				float fixedStepSeconds = 1f / session.Clock.Settings.FixedStepsPerSecond;

				try
				{
					while (session.Clock.Tick < targetTick && fixedStepFrames < maxFixedStepFrames)
					{
						ProcessTraceCommands(session, scenario, startTick, commandResults, executionTraces, failures, ref commandIndex);
						session.Runner.Advance(fixedStepSeconds);
						fixedStepFrames++;
					}

					ProcessTraceCommands(session, scenario, startTick, commandResults, executionTraces, failures, ref commandIndex);

					if (session.Clock.Tick != targetTick)
					{
						failures.Add(new HeadlessSimulationFailure
						{
							Tick = session.Clock.Tick,
							Code = "simulation.target_tick_not_reached",
							Details = "The simulation stopped before the configured target tick."
						});
					}

					if (session.Clock.DiscardedTicks != 0)
					{
						failures.Add(new HeadlessSimulationFailure
						{
							Tick = session.Clock.Tick,
							Code = "clock.ticks_discarded",
							Details = session.Clock.DiscardedTicks.ToString()
						});
					}
				}
				catch (Exception exception)
				{
					failures.Add(new HeadlessSimulationFailure
					{
						Tick = session.Clock.Tick,
						Code = "simulation.exception",
						Details = exception.GetType().Name + ": " + exception.Message
					});
				}
				finally
				{
					session.Actions.ExecutionChanged -= onExecutionChanged;
					stopwatch.Stop();
				}

				AddUnprocessedCommands(scenario, commandResults, commandIndex, session.Clock.Tick);

				GameSessionSnapshot snapshot = session.CaptureSnapshot(metadata);
				string fingerprint = ComputeStateFingerprint(snapshot);
				long elapsedTicks = Math.Max(0L, session.Clock.Tick - startTick);
				double elapsedSeconds = stopwatch.Elapsed.TotalSeconds;
				double elapsedDays = elapsedTicks / (double)GameCalendar.MinutesPerDay;

				return new HeadlessSimulationRunReport
				{
					Status = failures.Count == 0 ? "PASS" : "FAIL",
					BuildVersion = versions.BuildVersion,
					UnityVersion = versions.UnityVersion,
					GeneratorVersion = scenario.GeneratorVersion,
					ContentFingerprint = versions.ContentFingerprint,
					SaveSchemaVersion = GameSession.SaveSchemaVersion,
					RandomAlgorithmVersion = NpcRandomStreams.AlgorithmVersion,
					FingerprintVersion = HeadlessSimulationRunReport.CurrentFingerprintVersion,
					Configuration = scenario,
					StartTick = startTick,
					TargetTick = targetTick,
					EndTick = session.Clock.Tick,
					SimulatedDays = (int)(elapsedTicks / GameCalendar.MinutesPerDay),
					InitialStateFingerprint = initialStateFingerprint,
					StateFingerprint = fingerprint,
					ElapsedSeconds = elapsedSeconds,
					TicksPerSecond = elapsedSeconds > 0d ? elapsedTicks / elapsedSeconds : 0d,
					GameDaysPerSecond = elapsedSeconds > 0d ? elapsedDays / elapsedSeconds : 0d,
					RouteModel = HeadlessRouteModelName,
					VisualVerificationStatus = "NOT RUN",
					Metrics = new HeadlessSimulationMetrics
					{
						CharacterCount = session.Characters.All.Count,
						CompletedActionCount = completedActionCount,
						FailedActionCount = failedActionCount,
						CancelledActionCount = cancelledActionCount,
						CommittedEffectCount = session.Actions.CommittedEffectCount,
						ActiveActionCount = session.Actions.ActiveCount,
						DiscardedTicks = session.Clock.DiscardedTicks,
						CommandCount = commandResults.Count
					},
					CommandTrace = commandResults.ToArray(),
					Failures = failures.ToArray()
				};
			}
		}

		private static void ValidateInputs(
			HeadlessSimulationScenario scenario,
			GameDataCatalog catalog,
			HeadlessSimulationVersionInfo versions)
		{
			if (scenario == null)
			{
				throw new ArgumentNullException(nameof(scenario));
			}

			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			if (versions == null)
			{
				throw new ArgumentNullException(nameof(versions));
			}

			if (scenario.SchemaVersion != HeadlessSimulationScenario.CurrentSchemaVersion)
			{
				throw new ArgumentException("Unsupported headless scenario schema version.", nameof(scenario));
			}

			if (string.IsNullOrWhiteSpace(scenario.GeneratorVersion)
				|| string.IsNullOrWhiteSpace(versions.BuildVersion)
				|| string.IsNullOrWhiteSpace(versions.UnityVersion)
				|| string.IsNullOrWhiteSpace(versions.ContentFingerprint))
			{
				throw new ArgumentException("Generator, build, Unity, and content versions must be provided.", nameof(scenario));
			}

			if (scenario.DurationDays <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(scenario.DurationDays), "Duration must be positive.");
			}

			if (!Enum.IsDefined(typeof(GameSpeed), scenario.Speed))
			{
				throw new ArgumentOutOfRangeException(nameof(scenario.Speed), "Unknown game speed.");
			}

			if (!Enum.IsDefined(typeof(GameEdition), scenario.Edition))
			{
				throw new ArgumentOutOfRangeException(nameof(scenario.Edition), "Unknown game edition.");
			}

			if (scenario.Actors == null || scenario.WorldObjects == null || scenario.Commands == null)
			{
				throw new ArgumentException("Actors, world objects, and commands must be arrays.", nameof(scenario));
			}

			if (scenario.TravelSpeedUnitsPerTick <= 0f || float.IsNaN(scenario.TravelSpeedUnitsPerTick) || float.IsInfinity(scenario.TravelSpeedUnitsPerTick))
			{
				throw new ArgumentOutOfRangeException(nameof(scenario.TravelSpeedUnitsPerTick), "Travel speed must be positive and finite.");
			}

			List<HeadlessActorSetup> actors = scenario.Actors.Length == 0
				? new List<HeadlessActorSetup>
				{
					new HeadlessActorSetup
					{
						Id = scenario.PlayerActorId,
						DisplayName = scenario.PlayerActorId,
						AppearanceId = DefaultPlayerAppearanceId
					}
				}
				: new List<HeadlessActorSetup>(scenario.Actors);
			HashSet<string> actorIds = new HashSet<string>(StringComparer.Ordinal);
			bool containsPlayer = false;
			int npcCount = 0;

			foreach (HeadlessActorSetup actor in actors)
			{
				if (actor == null || string.IsNullOrWhiteSpace(actor.Id) || !actorIds.Add(actor.Id))
				{
					throw new ArgumentException("Actor setup entries must be non-null and have unique ids.", nameof(scenario));
				}

				containsPlayer |= actor.Id == scenario.PlayerActorId && !actor.IsNpc;
				npcCount += actor.IsNpc ? 1 : 0;
			}

			if (string.IsNullOrWhiteSpace(scenario.PlayerActorId) || string.IsNullOrWhiteSpace(scenario.PlayerAccountId) || !containsPlayer)
			{
				throw new ArgumentException("Scenario must define its player actor and account.", nameof(scenario));
			}

			if (npcCount > 0 && scenario.NpcUtilityWeights == null)
			{
				throw new ArgumentException("NPC scenarios require an explicit utility weight profile.", nameof(scenario));
			}

			long durationTicks = (long)scenario.DurationDays * GameCalendar.MinutesPerDay;
			long previousTickOffset = -1;

			foreach (HeadlessTraceCommand command in scenario.Commands)
			{
				if (command == null || command.TickOffset < 0 || command.TickOffset >= durationTicks || command.TickOffset < previousTickOffset)
				{
					throw new ArgumentException("Trace commands must have ordered tick offsets inside the scenario duration.", nameof(scenario));
				}

				if (!Enum.IsDefined(typeof(HeadlessTraceCommandKind), command.Kind) || string.IsNullOrWhiteSpace(command.ActorId))
				{
					throw new ArgumentException("Trace commands must have a supported kind and actor id.", nameof(scenario));
				}

				if (command.Kind == HeadlessTraceCommandKind.SubmitAction
					&& (string.IsNullOrWhiteSpace(command.TargetId) || string.IsNullOrWhiteSpace(command.SlotId) || string.IsNullOrWhiteSpace(command.ActionId)))
				{
					throw new ArgumentException("Submit-action trace commands require target, slot, and action ids.", nameof(scenario));
				}

				previousTickOffset = command.TickOffset;
			}
		}

		private static List<CharacterDefinition> CreateCharacterDefinitions(HeadlessSimulationScenario scenario)
		{
			List<CharacterDefinition> definitions = new List<CharacterDefinition>();

			if (scenario.Actors.Length == 0)
			{
				definitions.Add(new CharacterDefinition(
					scenario.PlayerActorId,
					scenario.PlayerActorId,
					DefaultPlayerAppearanceId,
					new string[0],
					new string[0],
					new string[0]));

				return definitions;
			}

			foreach (HeadlessActorSetup actor in scenario.Actors)
			{
				string displayName = string.IsNullOrWhiteSpace(actor.DisplayName) ? actor.Id : actor.DisplayName;
				string appearanceId = string.IsNullOrWhiteSpace(actor.AppearanceId) ? DefaultPlayerAppearanceId : actor.AppearanceId;

				definitions.Add(new CharacterDefinition(
					actor.Id,
					displayName,
					appearanceId,
					actor.Traits ?? new string[0],
					actor.Values ?? new string[0],
					actor.Interests ?? new string[0]));
			}

			return definitions;
		}

		private static List<string> GetNpcActorIds(HeadlessSimulationScenario scenario)
		{
			List<string> actorIds = new List<string>();

			foreach (HeadlessActorSetup actor in scenario.Actors)
			{
				if (actor.IsNpc)
				{
					actorIds.Add(actor.Id);
				}
			}

			return actorIds;
		}

		private static void RegisterScenarioState(GameSession session, HeadlessSimulationScenario scenario)
		{
			if (scenario.Actors.Length == 0)
			{
				session.Characters.Get(scenario.PlayerActorId).State.SetInitialPosition(new WorldPosition(0f, 0f, 0f));
			}
			else
			{
				foreach (HeadlessActorSetup actor in scenario.Actors)
				{
					session.Characters.Get(actor.Id).State.SetInitialPosition(new WorldPosition(actor.PositionX, actor.PositionY, actor.PositionZ));
				}
			}

			foreach (HeadlessWorldObjectSetup worldObject in scenario.WorldObjects)
			{
				session.Objects.Register(
					worldObject.InstanceId,
					worldObject.DefinitionId,
					worldObject.SlotIds ?? new string[0],
					WorldObjectAccess.Accessible,
					new WorldPosition(worldObject.ApproachX, worldObject.ApproachY, worldObject.ApproachZ));
			}
		}

		private static void ProcessTraceCommands(
			GameSession session,
			HeadlessSimulationScenario scenario,
			long startTick,
			List<HeadlessTraceCommandResult> commandResults,
			Dictionary<string, HeadlessTraceCommandResult> executionTraces,
			List<HeadlessSimulationFailure> failures,
			ref int commandIndex)
		{
			long currentOffset = session.Clock.Tick - startTick;

			while (commandIndex < scenario.Commands.Length && scenario.Commands[commandIndex].TickOffset <= currentOffset)
			{
				HeadlessTraceCommand command = scenario.Commands[commandIndex];
				HeadlessTraceCommandResult result = new HeadlessTraceCommandResult
				{
					Tick = session.Clock.Tick,
					Kind = command.Kind,
					ActorId = command.ActorId
				};

				if (command.TickOffset < currentOffset)
				{
					result.Status = "NOT RUN";
					result.FailureCode = "trace.command_tick_missed";
					failures.Add(new HeadlessSimulationFailure
					{
						Tick = session.Clock.Tick,
						Code = result.FailureCode,
						Details = "Command scheduled for offset " + command.TickOffset + " was not applied at its exact tick."
					});
				}
				else if (command.Kind == HeadlessTraceCommandKind.SubmitAction)
				{
					SubmitResult submit = session.Actions.Submit(new ActionCommand(command.ActorId, command.TargetId, command.SlotId, command.ActionId));

					if (submit.Execution == null)
					{
						result.Status = "FAIL";
						result.FailureCode = submit.Failure.ToString();
						failures.Add(new HeadlessSimulationFailure
						{
							Tick = session.Clock.Tick,
							Code = result.FailureCode,
							Details = "Action command was rejected."
						});
					}
					else
					{
						result.Status = "PASS";
						result.Outcome = submit.Execution.Stage.ToString();
						result.ExecutionId = submit.Execution.ExecutionId;
						executionTraces[submit.Execution.ExecutionId] = result;
					}
				}
				else
				{
					bool cancelled = session.Actions.Cancel(command.ActorId);
					result.Status = cancelled ? "PASS" : "FAIL";
					result.Outcome = cancelled ? "Cancelled" : string.Empty;

					if (!cancelled)
					{
						result.FailureCode = "action.cancel.no_active_action";
						failures.Add(new HeadlessSimulationFailure
						{
							Tick = session.Clock.Tick,
							Code = result.FailureCode,
							Details = "Cancel command had no active action for the actor."
						});
					}
				}

				commandResults.Add(result);
				commandIndex++;
				currentOffset = session.Clock.Tick - startTick;
			}
		}

		private static void AddUnprocessedCommands(
			HeadlessSimulationScenario scenario,
			List<HeadlessTraceCommandResult> commandResults,
			int commandIndex,
			long endTick)
		{
			for (int index = commandIndex; index < scenario.Commands.Length; index++)
			{
				HeadlessTraceCommand command = scenario.Commands[index];
				commandResults.Add(new HeadlessTraceCommandResult
				{
					Tick = endTick,
					Kind = command.Kind,
					ActorId = command.ActorId,
					Status = "NOT RUN",
					FailureCode = "trace.simulation_interrupted"
				});
			}
		}

		private static void UpdateExecutionTrace(
			Dictionary<string, HeadlessTraceCommandResult> executionTraces,
			ActionExecution execution,
			string status,
			string outcome,
			string failureCode)
		{
			if (!executionTraces.TryGetValue(execution.ExecutionId, out HeadlessTraceCommandResult result))
			{

				return;
			}

			result.Status = status;
			result.Outcome = outcome;
			result.FailureCode = failureCode;
		}

		private static string ComputeStateFingerprint(GameSessionSnapshot snapshot)
		{
			snapshot.Clock.Speed = GameSpeed.Normal;
			string canonicalSnapshot = JsonUtility.ToJson(snapshot);

			using (SHA256 sha256 = SHA256.Create())
			{
				byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(canonicalSnapshot));

				return BitConverter.ToString(hash).Replace("-", string.Empty);
			}
		}

		private static SaveMetadata CreateMetadata(HeadlessSimulationScenario scenario, HeadlessSimulationVersionInfo versions)
		{

			return new SaveMetadata(
				scenario.Seed,
				scenario.GeneratorVersion,
				versions.ContentFingerprint,
				versions.BuildVersion,
				FingerprintSaveId,
				FingerprintDisplayName);
		}

		private sealed class HeadlessTravelRouteProvider : ITravelRouteProvider
		{
			private readonly float _speedUnitsPerTick;

			public HeadlessTravelRouteProvider(float speedUnitsPerTick)
			{
				_speedUnitsPerTick = speedUnitsPerTick;
			}

			public bool TryCreateRoute(string actorId, WorldPosition origin, WorldPosition destination, out TravelRoute route)
			{
				route = new TravelRoute(new[] { origin, destination }, _speedUnitsPerTick);

				return true;
			}
		}
	}
}