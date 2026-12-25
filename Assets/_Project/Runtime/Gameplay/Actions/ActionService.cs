using System;
using System.Collections.Generic;
using System.Globalization;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;

namespace LifeSim.Gameplay.Actions
{
	public readonly struct SubmitResult
	{
		public SubmitResult(ActionExecution execution, ActionFailure failure)
		{
			Execution = execution;
			Failure = failure;
		}

		public ActionExecution Execution { get; }

		public ActionFailure Failure { get; }

		public bool Started => Execution != null;
	}

#if UNITY_EDITOR
	public sealed class ActionServiceDebugRecord
	{
		private ActionServiceDebugRecord(
			ActionCommand command,
			string executionId,
			ActionOutcome outcome,
			ActionFailure failure,
			int elapsedTicks,
			int travelTicks,
			int durationTicks)
		{
			Command = command;
			ExecutionId = executionId;
			Outcome = outcome;
			Failure = failure;
			ElapsedTicks = elapsedTicks;
			TravelTicks = travelTicks;
			DurationTicks = durationTicks;
		}

		public ActionCommand Command { get; }

		public string ExecutionId { get; }

		public ActionOutcome Outcome { get; }

		public ActionFailure Failure { get; }

		public int ElapsedTicks { get; }

		public int TravelTicks { get; }

		public int DurationTicks { get; }

		internal static ActionServiceDebugRecord FromSubmissionFailure(ActionCommand command, ActionFailure failure)
		{
			return new ActionServiceDebugRecord(command, string.Empty, ActionOutcome.Failed, failure, 0, 0, 0);
		}

		internal static ActionServiceDebugRecord FromExecution(ActionExecution execution)
		{
			int routeTicks = execution.Route == null ? 0 : execution.Route.DurationTicks;
			int elapsedTicks = execution.PerformedTicks > 0 || execution.Outcome == ActionOutcome.Completed
				? routeTicks + execution.PerformedTicks
				: execution.StageTicks;

			return new ActionServiceDebugRecord(
				execution.Command,
					execution.ExecutionId,
				execution.Outcome,
				execution.Failure,
				elapsedTicks,
				routeTicks,
				execution.DurationTicks);
		}
	}
#endif

	public sealed class ActionService
	{
		public const string SleepActionId = "sleep";
		public const int DefaultApproachTimeoutTicks = 60;
		public const string ExecutionIdPrefix = "exec.";

		private readonly GameDataCatalog _catalog;
		private readonly CharacterRegistry _characters;
		private readonly WorldObjectRegistry _objects;
		private readonly GameEdition _edition;
		private readonly int _approachTimeoutTicks;
		private readonly Func<ActionCommand, decimal?> _foodValueOf;
		private readonly FoodActionHandler _foodActionHandler;
		private readonly HouseholdActionHandler _householdActionHandler;
		private readonly Ledger _ledger;
		private readonly ITravelRouteProvider _travelRouteProvider;
		private readonly SocialActionHandler _socialActionHandler;
		private readonly SlotReservations _reservations = new SlotReservations();
		private readonly ActionEffectLedger _effectLedger = new ActionEffectLedger();
		private readonly SortedDictionary<string, ActiveAction> _byActor = new SortedDictionary<string, ActiveAction>(StringComparer.Ordinal);
		private readonly Dictionary<string, ActiveAction> _byExecution = new Dictionary<string, ActiveAction>(StringComparer.Ordinal);
		private readonly HashSet<string> _visualExitReservationRequests = new HashSet<string>(StringComparer.Ordinal);
		private readonly Dictionary<string, ActionExecution> _retainedVisualExitReservations = new Dictionary<string, ActionExecution>(StringComparer.Ordinal);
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
			_edition = edition;
			_approachTimeoutTicks = approachTimeoutTicks;
			_foodValueOf = foodValueOf;
			_foodActionHandler = foodActionHandler;
			_householdActionHandler = new HouseholdActionHandler(_catalog, _objects);
			_ledger = ledger;
			_travelRouteProvider = travelRouteProvider;
			_socialActionHandler = socialActionHandler;
			_objects.Removed += OnObjectRemoved;
		}

		public event Action<ActionExecution> ExecutionChanged;

		public event Action<SocialActionResult> SocialActionResolved;

		public int ActiveCount => _byActor.Count;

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
			return actorId != null && _byActor.TryGetValue(actorId, out ActiveAction active) ? active.Execution : null;
		}

		public ActionExecution Find(string executionId)
		{
			return executionId != null && _byExecution.TryGetValue(executionId, out ActiveAction active) ? active.Execution : null;
		}

		public bool IsPerforming(string actorId, string actionId)
		{
			ActionExecution current = CurrentOf(actorId);

			return current != null && current.Stage == ActionStage.Perform && current.Command.ActionId == actionId;
		}

		public string SlotOwnerOf(string slotId)
		{
			return _reservations.OwnerOf(slotId);
		}

		public bool RequestVisualExitReservation(string executionId)
		{
			if (string.IsNullOrWhiteSpace(executionId)
				|| !_byExecution.TryGetValue(executionId, out ActiveAction active)
				|| active.Execution.Stage != ActionStage.Perform && active.Execution.Stage != ActionStage.Commit)
			{
				return false;
			}

			_visualExitReservationRequests.Add(executionId);

			return true;
		}

		public bool CompleteVisualExit(string executionId)
		{
			if (string.IsNullOrWhiteSpace(executionId))
			{
				return false;
			}

			if (_visualExitReservationRequests.Remove(executionId))
			{
				return true;
			}

			if (!_retainedVisualExitReservations.TryGetValue(executionId, out ActionExecution execution))
			{
				return false;
			}

			_retainedVisualExitReservations.Remove(executionId);

			return _reservations.Release(execution.Command.Reservations, executionId);
		}

		public void ReleaseAllPresentationReservations()
		{
			_visualExitReservationRequests.Clear();

			foreach (KeyValuePair<string, ActionExecution> retained in _retainedVisualExitReservations)
			{
				_reservations.Release(retained.Value.Command.Reservations, retained.Key);
			}

			_retainedVisualExitReservations.Clear();
		}

		public bool IsSlotFreeFor(string slotId, string actorId)
		{
			string owner = _reservations.OwnerOf(slotId);

			return owner == null || (_byExecution.TryGetValue(owner, out ActiveAction active) && active.Execution.Command.ActorId == actorId);
		}

		public bool IsContentAvailable(string actionId)
		{
			return _catalog.TryGetAction(actionId, out ActionDefinition definition) && IsPlayable(definition);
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

			if (!TryCreateTravelRoute(command, out TravelRoute route))
			{
				return false;
			}

			travelTicks = route.DurationTicks;

			return true;
		}

		public CookFailure CookFailureOf(ActionCommand command)
		{
			return _foodActionHandler == null ? CookFailure.UnknownRecipe : _foodActionHandler.CookFailureOf(command);
		}

		public ActionFailure Validate(ActionCommand command)
		{
			ActionFailure failure = Prepare(
				command,
				out ActionDefinition _,
				out IReadOnlyList<ActionEffect> _,
				out FoodActionPlan _,
				out SocialActionPlan _);

			if (failure != ActionFailure.None)
			{
				return failure;
			}

			return HasVisualExitReservationConflict(command) ? ActionFailure.SlotOccupied : ActionFailure.None;
		}

		public ActionServiceSnapshot CaptureSnapshot()
		{
			List<string> actorIds = new List<string>(_byActor.Keys);
			actorIds.Sort(StringComparer.Ordinal);
			List<ActiveActionSnapshot> activeActions = new List<ActiveActionSnapshot>();

			foreach (string actorId in actorIds)
			{
				ActiveAction active = _byActor[actorId];
				activeActions.Add(new ActiveActionSnapshot
				{
					Execution = active.Execution.CaptureSnapshot(),
					Run = active.Run.CaptureSnapshot(),
					FoodPlan = active.FoodPlan == null ? null : active.FoodPlan.CaptureSnapshot()
				});
			}

			return new ActionServiceSnapshot
			{
				Sequence = _sequence,
				EffectLedger = _effectLedger.CaptureSnapshot(),
				ActiveActions = activeActions.ToArray()
			};
		}

		public bool TryRestoreSnapshot(ActionServiceSnapshot snapshot)
		{
			if (snapshot == null || snapshot.EffectLedger == null || snapshot.ActiveActions == null
				|| snapshot.Sequence < 0 || _byActor.Count > 0 || _byExecution.Count > 0
				|| _visualExitReservationRequests.Count > 0 || _retainedVisualExitReservations.Count > 0
				|| _effectLedger.CommittedCount > 0)
			{
				return false;
			}

			ActionEffectLedger validationLedger = new ActionEffectLedger();

			if (!validationLedger.TryRestoreSnapshot(snapshot.EffectLedger))
			{
				return false;
			}

			SlotReservations validationReservations = new SlotReservations();
			HashSet<string> actorIds = new HashSet<string>(StringComparer.Ordinal);
			HashSet<string> executionIds = new HashSet<string>(StringComparer.Ordinal);
			List<ActionExecution> executions = new List<ActionExecution>();
			List<FoodActionPlan> foodPlans = new List<FoodActionPlan>();
			int highestSequence = 0;

			foreach (ActiveActionSnapshot saved in snapshot.ActiveActions)
			{
				if (saved == null || saved.Execution == null || saved.Run == null
					|| !_characters.Contains(saved.Execution.ActorId)
					|| !_catalog.TryGetAction(saved.Execution.ActionId, out ActionDefinition definition)
					|| !IsPlayable(definition)
					|| !actorIds.Add(saved.Execution.ActorId)
					|| !executionIds.Add(saved.Execution.ExecutionId)
					|| !TryGetSequence(saved.Execution.ExecutionId, out int sequence))
				{
					return false;
				}

				if (!ActionExecution.TryRestoreSnapshot(saved.Execution, definition, validationReservations, out ActionExecution execution)
					|| !HasRegisteredReservations(execution.Command)
					|| !HouseholdActionTargetIsValid(execution.Command, definition)
					|| saved.Run.RunId != execution.ExecutionId
					|| saved.Run.DurationTicks != execution.DurationTicks
					|| saved.Run.PerformedTicks != execution.PerformedTicks
					|| (execution.Stage == ActionStage.Approach && saved.Run.State != ActionEffectRunState.Pending)
					|| ((execution.Stage == ActionStage.Perform || execution.Stage == ActionStage.Commit) && saved.Run.State != ActionEffectRunState.Running)
					|| !ActionEffectRun.TryRestoreSnapshot(saved.Run, _characters.Get(execution.Command.ActorId).Needs, validationLedger, out ActionEffectRun _))
				{
					return false;
				}

				FoodActionPlan foodPlan = null;

				if (_foodActionHandler != null && FoodActionHandler.IsFoodActionId(execution.Command.ActionId))
				{
					if (!_foodActionHandler.TryRestorePlan(saved.FoodPlan, execution.Command, execution.ExecutionId, execution.PerformedTicks, out foodPlan)
						|| execution.DurationTicks != foodPlan.DurationTicks)
					{
						return false;
					}
				}
				else if ((saved.FoodPlan != null && saved.FoodPlan.Configured)
					|| (saved.Execution.DurationTicks > 0 && saved.Execution.DurationTicks != definition.Minutes))
				{
					return false;
				}

				executions.Add(execution);
				foodPlans.Add(foodPlan);
				highestSequence = Math.Max(highestSequence, sequence);
			}

			if (snapshot.Sequence < highestSequence || !_effectLedger.TryRestoreSnapshot(snapshot.EffectLedger))
			{
				return false;
			}

			for (int index = 0; index < snapshot.ActiveActions.Length; index++)
			{
				ActiveActionSnapshot saved = snapshot.ActiveActions[index];

				if (!ActionExecution.TryRestoreSnapshot(saved.Execution, executions[index].Definition, _reservations, out ActionExecution execution)
					|| !ActionEffectRun.TryRestoreSnapshot(saved.Run, _characters.Get(execution.Command.ActorId).Needs, _effectLedger, out ActionEffectRun run))
				{
					return false;
				}

				ActiveAction active = new ActiveAction(execution, run, foodPlans[index], null);
				_byActor.Add(execution.Command.ActorId, active);
				_byExecution.Add(execution.ExecutionId, active);
			}

			_sequence = snapshot.Sequence;

			return true;
		}

		public SubmitResult Submit(ActionCommand command)
		{
			ActionFailure failure = Prepare(
				command,
				out ActionDefinition definition,
				out IReadOnlyList<ActionEffect> effects,
				out FoodActionPlan foodPlan,
				out SocialActionPlan socialPlan);

			if (failure != ActionFailure.None)
			{
				return RejectSubmission(command, failure);
			}

			if (HasVisualExitReservationConflict(command))
			{
				return RejectSubmission(command, ActionFailure.SlotOccupied);
			}

			TravelRoute travelRoute = null;
			int approachTimeoutTicks = _approachTimeoutTicks;

			if (_travelRouteProvider != null)
			{
				if (!TryCreateTravelRoute(command, out travelRoute))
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
				_reservations,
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
			_byActor[command.ActorId] = active;
			_byExecution[executionId] = active;
			ExecutionChanged?.Invoke(execution);

			return new SubmitResult(execution, ActionFailure.None);
		}

		public bool Cancel(string actorId)
		{
			if (actorId == null || !_byActor.TryGetValue(actorId, out ActiveAction active))
			{
				return false;
			}

			bool retainReservations = _visualExitReservationRequests.Contains(active.Execution.ExecutionId);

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

			foreach (ActiveAction active in _byActor.Values)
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
			if (executionId == null || !_byExecution.TryGetValue(executionId, out ActiveAction active)
				|| IsExitingPose(active.Execution.Command.ActorId) || !active.Execution.NotifyArrived())
			{
				return false;
			}

			active.Run.Start();
			ExecutionChanged?.Invoke(active.Execution);

			return true;
		}

		public bool NotifyUnreachable(string executionId)
		{
			if (executionId == null || !_byExecution.TryGetValue(executionId, out ActiveAction active) || !active.Execution.NotifyUnreachable())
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

			if (ticks == 0 || _byActor.Count == 0)
			{
				return;
			}

			_scratch.Clear();
			_scratch.AddRange(_byActor.Values);

			for (int index = 0; index < _scratch.Count; index++)
			{
				ActiveAction active = _scratch[index];

				if (!_byExecution.ContainsKey(active.Execution.ExecutionId) || IsExitingPose(active.Execution.Command.ActorId))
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

						if (!_byExecution.ContainsKey(active.Execution.ExecutionId))
						{
						continue;
						}
					}
				}

				if (active.Execution.Stage == ActionStage.Commit && remainingTicks > 0)
				{
					ActionFailure failure = Prepare(
						active.Execution.Command,
						out ActionDefinition _,
						out IReadOnlyList<ActionEffect> _,
						out FoodActionPlan _,
						out SocialActionPlan socialPlan,
						active.Execution.ExecutionId,
						active.FoodPlan);

					if (failure != ActionFailure.None)
					{
						active.Execution.Fail(failure, _visualExitReservationRequests.Contains(active.Execution.ExecutionId));
					}
					else
					{
						active.SocialPlan = socialPlan;
						AdvanceRun(active);

						if (active.FoodPlan != null && !_foodActionHandler.Commit(active.FoodPlan, active.Execution.Command, active.Execution.ExecutionId, active.Execution.PerformedTicks))
						{
							active.Execution.Fail(ActionFailure.Unavailable, _visualExitReservationRequests.Contains(active.Execution.ExecutionId));
						}
						else
						{
							active.Execution.Complete(_visualExitReservationRequests.Contains(active.Execution.ExecutionId));
						}
					}
				}
				else if (active.Execution.Stage == ActionStage.Perform && remainingTicks > 0)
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

						ActionFailure failure = Prepare(
							active.Execution.Command,
							out ActionDefinition _,
							out IReadOnlyList<ActionEffect> _,
							out FoodActionPlan _,
							out SocialActionPlan socialPlan,
							active.Execution.ExecutionId,
							active.FoodPlan);

						if (failure != ActionFailure.None)
						{
							active.Execution.Fail(failure, _visualExitReservationRequests.Contains(active.Execution.ExecutionId));
						}
						else
						{
							active.SocialPlan = socialPlan;
							active.Execution.Advance(1);
							AdvanceRun(active);

							if (active.FoodPlan != null && !_foodActionHandler.Commit(active.FoodPlan, active.Execution.Command, active.Execution.ExecutionId, active.Execution.PerformedTicks))
							{
								active.Execution.Fail(ActionFailure.Unavailable, _visualExitReservationRequests.Contains(active.Execution.ExecutionId));
							}
							else
							{
								active.Execution.Complete(_visualExitReservationRequests.Contains(active.Execution.ExecutionId));
							}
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

		private ActionFailure Prepare(
			ActionCommand command,
			out ActionDefinition definition,
			out IReadOnlyList<ActionEffect> effects,
			out FoodActionPlan foodPlan,
			out SocialActionPlan socialPlan,
			string executionId = null,
			FoodActionPlan activeFoodPlan = null)
		{
			definition = null;
			effects = null;
			foodPlan = null;
			socialPlan = null;

			if (!_characters.Contains(command.ActorId))
			{
				return ActionFailure.UnknownActor;
			}

			if (!_catalog.TryGetAction(command.ActionId, out definition))
			{
				return ActionFailure.UnknownAction;
			}

			if (!IsPlayable(definition))
			{
				return ActionFailure.Unavailable;
			}

			Character actor = _characters.Get(command.ActorId);

			if (executionId == null && definition.IsHeavy && !actor.Needs.AllowsHeavyActions)
			{
				return actor.Needs.IsExhausted ? ActionFailure.TooTired : ActionFailure.TooHungry;
			}

			if (definition.RequiredFundsMinorUnits > 0
				&& (_ledger == null || !_ledger.HasAccount(actor.AccountId)
					|| _ledger.BalanceOf(actor.AccountId).MinorUnits < definition.RequiredFundsMinorUnits))
			{
				return ActionFailure.Unavailable;
			}

			bool isSocialAction = SocialActionHandler.IsSocialActionId(command.ActionId);

			if (_socialActionHandler != null
				&& !IsSlotFreeFor(SocialActionHandler.ConversationSlotId(command.ActorId), command.ActorId))
			{
				return ActionFailure.SlotOccupied;
			}

			if (isSocialAction)
			{
				int remainingDurationTicks = RemainingDurationTicks(executionId, definition.Minutes);

				if (_socialActionHandler == null
					|| !_socialActionHandler.TryPrepare(command, definition, out effects, out socialPlan, remainingDurationTicks))
				{
					return ActionFailure.Unavailable;
				}

				if (SocialActionHandler.IsConversationActionId(command.ActionId))
				{
					foreach (ActionReservation reservation in command.Reservations)
					{
						if (!_characters.Contains(reservation.TargetId))
						{
							return ActionFailure.UnknownTarget;
						}

						if (reservation.TargetId != command.ActorId && CurrentOf(reservation.TargetId) != null)
						{
							return ActionFailure.Unavailable;
						}

						if (!IsSlotFreeFor(reservation.SlotId, command.ActorId))
						{
							return ActionFailure.SlotOccupied;
						}
					}

					return ActionFailure.None;
				}
			}

			for (int index = 0; index < command.Reservations.Count; index++)
			{
				ActionReservation reservation = command.Reservations[index];

				if (!_objects.TryGet(reservation.TargetId, out WorldObject target))
				{
					return ActionFailure.UnknownTarget;
				}

				if (!target.IsAccessible)
				{
					return ActionFailure.Unavailable;
				}

				if (!target.HasSlot(reservation.SlotId))
				{
					return ActionFailure.UnknownSlot;
				}

				if (!IsSlotFreeFor(reservation.SlotId, command.ActorId))
				{
					return ActionFailure.SlotOccupied;
				}
			}

			if (isSocialAction)
			{
				return ActionFailure.None;
			}

			if (_householdActionHandler.Handles(command.ActionId))
			{
				return _householdActionHandler.TryCreateEffects(command, definition, out effects)
					? ActionFailure.None
					: ActionFailure.Unavailable;
			}

			if (_foodActionHandler != null && FoodActionHandler.IsFoodActionId(command.ActionId))
			{
				if (activeFoodPlan == null)
				{
					if (!_foodActionHandler.TryCreatePlan(command, out foodPlan))
					{
						return ActionFailure.Unavailable;
					}
				}
				else
				{
					ActionExecution current = CurrentOf(command.ActorId);

					if (executionId == null || current == null || current.ExecutionId != executionId
						|| !_foodActionHandler.ValidateActive(activeFoodPlan, command, executionId, current.PerformedTicks))
					{
						return ActionFailure.Unavailable;
					}

					foodPlan = activeFoodPlan;
				}

				effects = _foodActionHandler.EffectsFor(foodPlan);

				return ActionFailure.None;
			}

			if (!ActionEffectParser.TryParse(definition.EffectHint, _foodValueOf?.Invoke(command), out effects))
			{
				return ActionFailure.Unavailable;
			}

			return ActionFailure.None;
		}

		private int RemainingDurationTicks(string executionId, int defaultDurationTicks)
		{
			if (executionId == null || !_byExecution.TryGetValue(executionId, out ActiveAction active))
			{
				return defaultDurationTicks;
			}

			return Math.Max(1, active.Execution.DurationTicks - active.Execution.PerformedTicks);
		}

		private bool TryCreateTravelRoute(ActionCommand command, out TravelRoute travelRoute)
		{
			travelRoute = null;

			if (_travelRouteProvider == null)
			{
				return true;
			}

			if (!_characters.TryGet(command.ActorId, out Character actor) || !actor.State.HasPosition)
			{
				return false;
			}

			WorldPosition targetPosition;

			if (SocialActionHandler.IsConversationActionId(command.ActionId))
			{
				if (_socialActionHandler == null || !_socialActionHandler.TryGetConversationTargetPosition(command, out targetPosition))
				{
					return false;
				}
			}
			else if (!_objects.TryGet(command.TargetId, out WorldObject target) || !target.HasApproachPosition)
			{
				return false;
			}
			else
			{
				targetPosition = target.ApproachPosition;
			}

			return _travelRouteProvider.TryCreateRoute(command.ActorId, actor.State.Position, targetPosition, out travelRoute)
				&& travelRoute != null && travelRoute.DurationTicks != int.MaxValue;
		}

		private bool HouseholdActionTargetIsValid(ActionCommand command, ActionDefinition definition)
		{
			return !_householdActionHandler.Handles(command.ActionId)
				|| _householdActionHandler.TryCreateEffects(command, definition, out IReadOnlyList<ActionEffect> _);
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

		private bool IsPlayable(ActionDefinition definition)
		{
			if (!definition.IsPlayableIn(_edition))
			{
				return false;
			}

			if (_foodActionHandler != null && FoodActionHandler.IsFoodActionId(definition.Id))
			{
				return true;
			}

			if (SocialActionHandler.IsSocialActionId(definition.Id))
			{
				return _socialActionHandler != null && definition.Minutes > 0
					&& SocialActionHandler.SupportsDefinition(definition.Id, definition.EffectHint);
			}

			if (definition.Id == FoodActionHandler.StoreFoodActionId || definition.Id == FoodActionHandler.WashDishesActionId)
			{
				return false;
			}

			return definition.Minutes > 0 && ActionEffectParser.IsSupported(definition.EffectHint);
		}

		private void AdvanceRun(ActiveAction active)
		{
			active.Run.AdvanceTo(active.Execution.PerformedTicks);
			_foodActionHandler?.Advance(active.FoodPlan, active.Execution.ExecutionId, active.Execution.PerformedTicks);
		}

		private bool HasRegisteredReservations(ActionCommand command)
		{
			if (SocialActionHandler.IsSocialActionId(command.ActionId))
			{
				if (command.SocialRequest == null)
				{
					return false;
				}

				if (SocialActionHandler.IsConversationActionId(command.ActionId))
				{
					if (_socialActionHandler == null
						|| command.Reservations.Count != command.SocialRequest.TargetActorIds.Count + 1)
					{
						return false;
					}

					foreach (string targetActorId in command.SocialRequest.TargetActorIds)
					{
						if (!_characters.Contains(targetActorId)
							|| !HasRegisteredCharacterReservation(command, targetActorId))
						{
							return false;
						}
					}

					return HasRegisteredCharacterReservation(command, command.ActorId);
				}
			}

			if (command.Reservations.Count == 0)
			{
				return false;
			}

			foreach (ActionReservation reservation in command.Reservations)
			{
				if (!_objects.TryGet(reservation.TargetId, out WorldObject target) || !target.HasSlot(reservation.SlotId))
				{
					return false;
				}
			}

			return true;
		}

		private bool HasRegisteredCharacterReservation(ActionCommand command, string actorId)
		{
			string slotId = SocialActionHandler.ConversationSlotId(actorId);

			foreach (ActionReservation reservation in command.Reservations)
			{
				if (reservation.TargetId == actorId && reservation.SlotId == slotId)
				{
					return true;
				}
			}

			return false;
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

		private bool IsExitingPose(string actorId)
		{
			foreach (ActionExecution exiting in _retainedVisualExitReservations.Values)
			{
				if (exiting.Command.ActorId == actorId)
				{
					return true;
				}
			}

			return false;
		}

		private bool HasVisualExitReservationConflict(ActionCommand command)
		{
			if (!_byActor.TryGetValue(command.ActorId, out ActiveAction active)
				|| !_visualExitReservationRequests.Contains(active.Execution.ExecutionId))
			{
				return false;
			}

			for (int commandIndex = 0; commandIndex < command.Reservations.Count; commandIndex++)
			{
				string slotId = command.Reservations[commandIndex].SlotId;

				for (int activeIndex = 0; activeIndex < active.Execution.Command.Reservations.Count; activeIndex++)
				{
					if (active.Execution.Command.Reservations[activeIndex].SlotId == slotId)
					{
						return true;
					}
				}
			}

			return false;
		}

		private static bool TryGetSequence(string executionId, out int sequence)
		{
			sequence = 0;

			return executionId != null
				&& executionId.StartsWith(ExecutionIdPrefix, StringComparison.Ordinal)
				&& int.TryParse(executionId.Substring(ExecutionIdPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out sequence)
				&& sequence > 0;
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
				active.Run.AdvanceTo(execution.PerformedTicks);
				active.Run.Complete();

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

			if (_byActor.TryGetValue(execution.Command.ActorId, out ActiveAction current) && current == active)
			{
				_byActor.Remove(execution.Command.ActorId);
			}

			_byExecution.Remove(execution.ExecutionId);

			if (_visualExitReservationRequests.Remove(execution.ExecutionId))
			{
				_retainedVisualExitReservations.Add(execution.ExecutionId, execution);
			}
		}

		private sealed class ActiveAction
		{
			public ActiveAction(ActionExecution execution, ActionEffectRun run, FoodActionPlan foodPlan, SocialActionPlan socialPlan)
			{
				Execution = execution;
				Run = run;
				FoodPlan = foodPlan;
				SocialPlan = socialPlan;
			}

			public ActionExecution Execution { get; }

			public ActionEffectRun Run { get; }

			public FoodActionPlan FoodPlan { get; }

			public SocialActionPlan SocialPlan { get; set; }
		}
	}

	[Serializable]
	public sealed class ActionServiceSnapshot
	{
		public int Sequence;
		public ActionEffectLedgerSnapshot EffectLedger;
		public ActiveActionSnapshot[] ActiveActions;
	}

	[Serializable]
	public sealed class ActiveActionSnapshot
	{
		public ActionExecutionSnapshot Execution;
		public ActionEffectRunSnapshot Run;
		public FoodActionPlanSnapshot FoodPlan;
	}
}
