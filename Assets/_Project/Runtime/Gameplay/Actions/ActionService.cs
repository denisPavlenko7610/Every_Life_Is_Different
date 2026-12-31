using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;

namespace LifeSim.Gameplay.Actions
{
	public sealed class ActionService
	{
		public const string SleepActionId = "sleep";
		public const int DefaultApproachTimeoutTicks = 60;
		public const string ExecutionIdPrefix = "exec.";
		public const int RefusalTicks = 3;

		private readonly GameDataCatalog _catalog;
		private readonly CharacterRegistry _characters;
		private readonly WorldObjectRegistry _objects;
		private readonly int _approachTimeoutTicks;
		private readonly FoodActionHandler _foodActionHandler;
		private readonly ITravelRouteProvider _travelRouteProvider;
		private readonly SocialActionHandler _socialActionHandler;
		private readonly ActiveActionSet _active = new ActiveActionSet();
		private readonly VisualExitReservations _visualExits;
		private readonly ActionChecks _checks;
		private readonly ActionSnapshots _snapshots;
		private readonly ActionEffectLedger _effectLedger = new ActionEffectLedger();
		private readonly List<ActiveAction> _scratch = new List<ActiveAction>();
#if UNITY_EDITOR
		private readonly Dictionary<string, ActionServiceDebugRecord> _lastSuccessfulExecutions = new Dictionary<string, ActionServiceDebugRecord>(StringComparer.Ordinal);
		private readonly Dictionary<string, ActionServiceDebugRecord> _lastFailures = new Dictionary<string, ActionServiceDebugRecord>(StringComparer.Ordinal);
#endif

		private int _sequence;

		public ActionService(
			GameDataCatalog catalog,
			CharacterRegistry characters,
			WorldObjectRegistry objects,
			GameEdition edition,
			int approachTimeoutTicks = DefaultApproachTimeoutTicks,
			Func<ActionCommand, decimal?> foodValueOf = null,
			FoodActionHandler foodActionHandler = null,
			Ledger ledger = null,
			ITravelRouteProvider travelRouteProvider = null,
			SocialActionHandler socialActionHandler = null)
		{
			DefinitionValidation.RequireGameEdition(edition, nameof(edition));

			if (approachTimeoutTicks <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(approachTimeoutTicks), "Approach timeout must be positive.");
			}

			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_characters = characters ?? throw new ArgumentNullException(nameof(characters));
			_objects = objects ?? throw new ArgumentNullException(nameof(objects));
			_approachTimeoutTicks = approachTimeoutTicks;
			_foodActionHandler = foodActionHandler;
			_travelRouteProvider = travelRouteProvider;
			_socialActionHandler = socialActionHandler;
			_visualExits = new VisualExitReservations(_active.Reservations);
			_checks = new ActionChecks(catalog, characters, objects, edition, foodValueOf, foodActionHandler, ledger, travelRouteProvider, socialActionHandler, _active);
			_snapshots = new ActionSnapshots(catalog, characters, foodActionHandler, _checks, _active, _visualExits, _effectLedger);
			_objects.Removed += OnObjectRemoved;
		}

		public event Action<ActionExecution> ExecutionChanged;

		public event Action<SocialActionResult> SocialActionResolved;

		public int ActiveCount => _active.Count;

		public int ApproachTimeoutTicks => _approachTimeoutTicks;

		public int CommittedEffectCount => _effectLedger.CommittedCount;

#if UNITY_EDITOR
		public bool TryGetLastSuccessful(string actorId, out ActionServiceDebugRecord record)
		{
			record = null;

			return actorId != null && _lastSuccessfulExecutions.TryGetValue(actorId, out record);
		}

		public bool TryGetLastFailure(string actorId, out ActionServiceDebugRecord record)
		{
			record = null;

			return actorId != null && _lastFailures.TryGetValue(actorId, out record);
		}
#endif

		public ActionExecution CurrentOf(string actorId)
		{
			return _active.CurrentOf(actorId);
		}

		public ActionExecution Find(string executionId)
		{
			return _active.TryGetByExecution(executionId, out ActiveAction active) ? active.Execution : null;
		}

		public bool IsPerforming(string actorId, string actionId)
		{
			ActionExecution current = CurrentOf(actorId);

			return current != null && current.Stage == ActionStage.Perform && current.Command.ActionId == actionId;
		}

		public string SlotOwnerOf(string slotId)
		{
			return _active.Reservations.OwnerOf(slotId);
		}

		public bool RequestVisualExitReservation(string executionId)
		{
			if (string.IsNullOrWhiteSpace(executionId)
				|| !_active.TryGetByExecution(executionId, out ActiveAction active)
				|| active.Execution.Stage != ActionStage.Perform && active.Execution.Stage != ActionStage.Commit)
			{
				return false;
			}

			_visualExits.Request(executionId);

			return true;
		}

		public bool CompleteVisualExit(string executionId)
		{
			return !string.IsNullOrWhiteSpace(executionId) && _visualExits.Complete(executionId);
		}

		public void ReleaseAllPresentationReservations()
		{
			_visualExits.ReleaseAll();
		}

		public bool IsSlotFreeFor(string slotId, string actorId)
		{
			return _active.IsSlotFreeFor(slotId, actorId);
		}

		public bool IsContentAvailable(string actionId)
		{
			return _catalog.TryGetAction(actionId, out ActionDefinition definition) && _checks.IsPlayable(definition);
		}

		public IReadOnlyList<ActionCommand> GetAutonomousSocialCandidates(string actorId)
		{
			return _socialActionHandler == null
				? Array.Empty<ActionCommand>()
				: _socialActionHandler.CreateAutonomousCandidates(actorId);
		}

		public decimal SocialFitOf(ActionCommand command)
		{
			return _socialActionHandler == null ? 0m : _socialActionHandler.SocialFitOf(command);
		}

		public bool TryGetSocialEffects(ActionCommand command, out IReadOnlyList<ActionEffect> effects)
		{
			effects = null;

			return _socialActionHandler != null
				&& _catalog.TryGetAction(command.ActionId, out ActionDefinition definition)
				&& _socialActionHandler.TryCreateEffects(definition, out effects);
		}

		public bool TryGetTravelTicks(ActionCommand command, out int travelTicks)
		{
			travelTicks = 0;

			if (_travelRouteProvider == null)
			{
				return true;
			}

			if (!_checks.TryCreateTravelRoute(command, out TravelRoute route))
			{
				return false;
			}

			travelTicks = route.DurationTicks;

			return true;
		}

		public ActionExecution ConversationOf(string actorId)
		{
			foreach (ActiveAction active in _active.All)
			{
				ActionExecution execution = active.Execution;

				if (execution.Stage == ActionStage.Perform && SocialActionHandler.IsConversationActionId(execution.Command.ActionId)
					&& HasReservationTarget(execution.Command, actorId))
				{
					return execution;
				}
			}

			return null;
		}

		public CookFailure CookFailureOf(ActionCommand command)
		{
			return _foodActionHandler == null ? CookFailure.UnknownRecipe : _foodActionHandler.CookFailureOf(command);
		}

		public ActionFailure Validate(ActionCommand command)
		{
			ActionFailure failure = _checks.Prepare(
				command,
				out ActionDefinition _,
				out IReadOnlyList<ActionEffect> _,
				out FoodActionPlan _,
				out SocialActionPlan _);

			if (failure != ActionFailure.None)
			{
				return failure;
			}

			return _visualExits.Conflicts(command, CurrentOf(command.ActorId)) ? ActionFailure.SlotOccupied : ActionFailure.None;
		}

		public ActionServiceSnapshot CaptureSnapshot()
		{
			return _snapshots.Capture(_sequence);
		}

		public bool TryRestoreSnapshot(ActionServiceSnapshot snapshot)
		{
			if (!_snapshots.TryRestore(snapshot))
			{
				return false;
			}

			_sequence = snapshot.Sequence;

			return true;
		}

		public SubmitResult Submit(ActionCommand command)
		{
			ActionFailure failure = _checks.Prepare(
				command,
				out ActionDefinition definition,
				out IReadOnlyList<ActionEffect> effects,
				out FoodActionPlan foodPlan,
				out SocialActionPlan socialPlan);

			if (failure != ActionFailure.None)
			{
				return RejectSubmission(command, failure);
			}

			if (_visualExits.Conflicts(command, CurrentOf(command.ActorId)))
			{
				return RejectSubmission(command, ActionFailure.SlotOccupied);
			}

			TravelRoute travelRoute = null;
			int approachTimeoutTicks = _approachTimeoutTicks;

			if (_travelRouteProvider != null)
			{
				if (!_checks.TryCreateTravelRoute(command, out travelRoute))
				{
					return RejectSubmission(command, ActionFailure.Unreachable);
				}

				approachTimeoutTicks = Math.Max(_approachTimeoutTicks, travelRoute.DurationTicks + 1);
			}

			Cancel(command.ActorId);

			string executionId = ExecutionIdPrefix + (++_sequence);
			int durationTicks = foodPlan == null ? definition.Minutes : foodPlan.DurationTicks;

			if (!ActionExecution.TryStart(
				executionId,
				command,
				definition,
				durationTicks,
				approachTimeoutTicks,
				_active.Reservations,
				travelRoute,
				out ActionExecution execution,
				out ActionFailure startFailure))
			{
				return RejectSubmission(command, startFailure);
			}

			if (foodPlan != null && !_foodActionHandler.Begin(executionId, command, foodPlan))
			{
				execution.Fail(ActionFailure.Unavailable);
#if UNITY_EDITOR
				RecordTerminalOutcome(execution);
#endif

				return new SubmitResult(null, ActionFailure.Unavailable);
			}

			Character actor = _characters.Get(command.ActorId);
			ActionEffectRun run = new ActionEffectRun(executionId, effects, durationTicks, actor.Needs, _effectLedger);

			if (travelRoute != null && travelRoute.DurationTicks == 0)
			{
				execution.NotifyArrived();
				run.Start();
			}

			ActiveAction active = new ActiveAction(execution, run, foodPlan, socialPlan);
			_active.Add(active);
			ExecutionChanged?.Invoke(execution);

			return new SubmitResult(execution, ActionFailure.None);
		}

		public bool Cancel(string actorId)
		{
			if (!_active.TryGetByActor(actorId, out ActiveAction active))
			{
				return false;
			}

			bool retainReservations = _visualExits.IsRequested(active.Execution.ExecutionId);

			if (!active.Execution.Cancel(retainReservations))
			{
				return false;
			}

			Retire(active);
			ExecutionChanged?.Invoke(active.Execution);

			return true;
		}

		public int CancelTargeting(string targetId)
		{
			_scratch.Clear();

			foreach (ActiveAction active in _active.All)
			{
				if (HasReservationTarget(active.Execution.Command, targetId))
				{
					_scratch.Add(active);
				}
			}

			int cancelled = 0;

			foreach (ActiveAction active in _scratch)
			{
				if (Cancel(active.Execution.Command.ActorId))
				{
					cancelled++;
				}
			}

			_scratch.Clear();

			return cancelled;
		}

		public bool NotifyArrived(string executionId)
		{
			if (!_active.TryGetByExecution(executionId, out ActiveAction active)
				|| _visualExits.IsExitingPose(active.Execution.Command.ActorId) || !active.Execution.NotifyArrived())
			{
				return false;
			}

			active.Run.Start();
			ExecutionChanged?.Invoke(active.Execution);

			return true;
		}

		public bool NotifyUnreachable(string executionId)
		{
			if (!_active.TryGetByExecution(executionId, out ActiveAction active) || !active.Execution.NotifyUnreachable())
			{
				return false;
			}

			Retire(active);
			ExecutionChanged?.Invoke(active.Execution);

			return true;
		}

		public void Advance(int ticks)
		{
			if (ticks < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(ticks), "Ticks must not be negative.");
			}

			if (ticks == 0 || _active.Count == 0)
			{
				return;
			}

			_scratch.Clear();
			_scratch.AddRange(_active.All);

			for (int index = 0; index < _scratch.Count; index++)
			{
				ActiveAction active = _scratch[index];

				if (!_active.Contains(active.Execution.ExecutionId) || _visualExits.IsExitingPose(active.Execution.Command.ActorId))
				{
					continue;
				}

				int remainingTicks = ticks;

				if (active.Execution.Stage == ActionStage.Approach && active.Execution.Route != null)
				{
					TravelRoute route = active.Execution.Route;
					int ticksUntilArrival = route.DurationTicks - active.Execution.StageTicks;
					int approachTicks = Math.Min(remainingTicks, ticksUntilArrival);

					if (approachTicks > 0)
					{
						active.Execution.Advance(approachTicks);
						_characters.Get(active.Execution.Command.ActorId).State.SetPosition(route.PositionAtTick(active.Execution.StageTicks));
						remainingTicks -= approachTicks;
					}

					if (active.Execution.StageTicks >= route.DurationTicks)
					{
						NotifyArrived(active.Execution.ExecutionId);

						if (!_active.Contains(active.Execution.ExecutionId))
						{
							continue;
						}
					}
				}

				if (active.Execution.Stage == ActionStage.Commit && remainingTicks > 0)
				{
					if (TryRevalidate(active))
					{
						FinishCommit(active);
					}
				}
				else if (active.Execution.Stage == ActionStage.Perform && remainingTicks > 0 && !TryRefuse(active, ref remainingTicks) && remainingTicks > 0)
				{
					int ticksUntilCommit = active.Execution.DurationTicks - active.Execution.PerformedTicks;

					if (remainingTicks < ticksUntilCommit)
					{
						active.Execution.Advance(remainingTicks);
						AdvanceRun(active);
					}
					else
					{
						int ticksBeforeCommit = ticksUntilCommit - 1;

						if (ticksBeforeCommit > 0)
						{
							active.Execution.Advance(ticksBeforeCommit);
							AdvanceRun(active);
						}

						if (TryRevalidate(active))
						{
							active.Execution.Advance(1);
							FinishCommit(active);
						}
					}
				}
				else if (active.Execution.Stage == ActionStage.Approach && active.Execution.Route == null && remainingTicks > 0)
				{
					active.Execution.Advance(remainingTicks);
				}

				if (active.Execution.Stage == ActionStage.Finished)
				{
					Retire(active);
					ExecutionChanged?.Invoke(active.Execution);
				}
			}

			_scratch.Clear();
		}

		private bool TryRefuse(ActiveAction active, ref int remainingTicks)
		{
			if (active.SocialPlan == null || active.SocialPlan.Accepted)
			{
				return false;
			}

			int refusalTick = Math.Min(RefusalTicks, active.Execution.DurationTicks - 1);
			int ticksUntilRefusal = Math.Max(0, refusalTick - active.Execution.PerformedTicks);
			int advancedTicks = Math.Min(remainingTicks, ticksUntilRefusal);
			active.Execution.Advance(advancedTicks);
			remainingTicks -= advancedTicks;

			if (advancedTicks < ticksUntilRefusal || !TryRevalidate(active))
			{
				return true;
			}

			return !active.SocialPlan.Accepted && active.Execution.CompleteEarly(_visualExits.IsRequested(active.Execution.ExecutionId));
		}

		private bool TryRevalidate(ActiveAction active)
		{
			ActionFailure failure = _checks.Prepare(
				active.Execution.Command,
				out ActionDefinition _,
				out IReadOnlyList<ActionEffect> _,
				out FoodActionPlan _,
				out SocialActionPlan socialPlan,
				active.Execution.ExecutionId,
				active.FoodPlan);

			if (failure != ActionFailure.None)
			{
				active.Execution.Fail(failure, _visualExits.IsRequested(active.Execution.ExecutionId));

				return false;
			}

			bool isAgreedChat = active.SocialPlan != null && active.SocialPlan.Accepted
				&& active.Execution.Command.ActionId == SocialActionHandler.ChatActionId;

			if (!isAgreedChat)
			{
				active.SocialPlan = socialPlan;
			}

			return true;
		}

		private void FinishCommit(ActiveAction active)
		{
			AdvanceRun(active);

			if (active.FoodPlan != null && !_foodActionHandler.Commit(active.FoodPlan, active.Execution.Command, active.Execution.ExecutionId, active.Execution.PerformedTicks))
			{
				active.Execution.Fail(ActionFailure.Unavailable, _visualExits.IsRequested(active.Execution.ExecutionId));
			}
			else
			{
				active.Execution.Complete(_visualExits.IsRequested(active.Execution.ExecutionId));
			}
		}

		private SubmitResult RejectSubmission(ActionCommand command, ActionFailure failure)
		{
#if UNITY_EDITOR
			if (!string.IsNullOrWhiteSpace(command.ActorId))
			{
				_lastFailures[command.ActorId] = ActionServiceDebugRecord.FromSubmissionFailure(command, failure);
			}
#endif

			return new SubmitResult(null, failure);
		}

#if UNITY_EDITOR
		private void RecordTerminalOutcome(ActionExecution execution)
		{
			if (execution.Outcome == ActionOutcome.Completed)
			{
				_lastSuccessfulExecutions[execution.Command.ActorId] = ActionServiceDebugRecord.FromExecution(execution);
			}
			else if (execution.Outcome == ActionOutcome.Failed)
			{
				_lastFailures[execution.Command.ActorId] = ActionServiceDebugRecord.FromExecution(execution);
			}
		}
#endif

		private void AdvanceRun(ActiveAction active)
		{
			active.Run.AdvanceTo(active.Execution.PerformedTicks);
			_foodActionHandler?.Advance(active.FoodPlan, active.Execution.ExecutionId, active.Execution.PerformedTicks);
		}

		private static bool HasReservationTarget(ActionCommand command, string targetId)
		{
			for (int index = 0; index < command.Reservations.Count; index++)
			{
				if (command.Reservations[index].TargetId == targetId)
				{
					return true;
				}
			}

			return false;
		}

		private void OnObjectRemoved(WorldObject worldObject)
		{
			CancelTargeting(worldObject.InstanceId);
		}

		private void Retire(ActiveAction active)
		{
			ActionExecution execution = active.Execution;
#if UNITY_EDITOR
			RecordTerminalOutcome(execution);
#endif

			if (execution.Outcome == ActionOutcome.Completed)
			{
				if (active.SocialPlan == null || active.SocialPlan.Accepted)
				{
					active.Run.AdvanceTo(execution.PerformedTicks);
					active.Run.Complete();
				}
				else
				{
					active.Run.Cancel();
				}

				if (active.SocialPlan != null)
				{
					SocialActionResult result = _socialActionHandler.Commit(active.SocialPlan, execution.ExecutionId);

					if (result != null)
					{
						SocialActionResolved?.Invoke(result);
					}
				}
			}
			else
			{
				active.Run.Cancel();
				_foodActionHandler?.Cancel(active.FoodPlan, execution.ExecutionId);
			}

			_active.Remove(active);
			_visualExits.Retain(execution);
		}
	}
}
