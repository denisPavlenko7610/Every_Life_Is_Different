using System;
using System.Collections.Generic;
using System.Globalization;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;

namespace LifeSim.Gameplay.Actions
{
	internal sealed class ActionSnapshots
	{
		private readonly GameDataCatalog _catalog;
		private readonly CharacterRegistry _characters;
		private readonly FoodActionHandler _foodActionHandler;
		private readonly ActionChecks _checks;
		private readonly ActiveActionSet _active;
		private readonly VisualExitReservations _visualExits;
		private readonly ActionEffectLedger _effectLedger;

		internal ActionSnapshots(
			GameDataCatalog catalog,
			CharacterRegistry characters,
			FoodActionHandler foodActionHandler,
			ActionChecks checks,
			ActiveActionSet active,
			VisualExitReservations visualExits,
			ActionEffectLedger effectLedger)
		{
			_catalog = catalog;
			_characters = characters;
			_foodActionHandler = foodActionHandler;
			_checks = checks;
			_active = active;
			_visualExits = visualExits;
			_effectLedger = effectLedger;
		}

		internal ActionServiceSnapshot Capture(int sequence)
		{
			List<ActiveActionSnapshot> activeActions = new List<ActiveActionSnapshot>();

			foreach (ActiveAction active in _active.All)
			{
				activeActions.Add(new ActiveActionSnapshot
				{
					Execution = active.Execution.CaptureSnapshot(),
					Run = active.Run.CaptureSnapshot(),
					FoodPlan = active.FoodPlan == null ? null : active.FoodPlan.CaptureSnapshot()
				});
			}

			return new ActionServiceSnapshot
			{
				Sequence = sequence,
				EffectLedger = _effectLedger.CaptureSnapshot(),
				ActiveActions = activeActions.ToArray()
			};
		}

		internal bool TryRestore(ActionServiceSnapshot snapshot)
		{
			if (snapshot == null || snapshot.EffectLedger == null || snapshot.ActiveActions == null
				|| snapshot.Sequence < 0 || !_active.IsEmpty || !_visualExits.IsEmpty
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
					|| !_checks.IsPlayable(definition)
					|| !actorIds.Add(saved.Execution.ActorId)
					|| !executionIds.Add(saved.Execution.ExecutionId)
					|| !TryGetSequence(saved.Execution.ExecutionId, out int sequence))
				{
					return false;
				}

				if (!ActionExecution.TryRestoreSnapshot(saved.Execution, definition, validationReservations, out ActionExecution execution)
					|| !_checks.HasRegisteredReservations(execution.Command)
					|| !_checks.HouseholdActionTargetIsValid(execution.Command, definition)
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

				if (!ActionExecution.TryRestoreSnapshot(saved.Execution, executions[index].Definition, _active.Reservations, out ActionExecution execution)
					|| !ActionEffectRun.TryRestoreSnapshot(saved.Run, _characters.Get(execution.Command.ActorId).Needs, _effectLedger, out ActionEffectRun run))
				{
					return false;
				}

				ActiveAction active = new ActiveAction(execution, run, foodPlans[index], null);
				_active.Add(active);
			}

			return true;
		}

		private static bool TryGetSequence(string executionId, out int sequence)
		{
			sequence = 0;

			return executionId != null
				&& executionId.StartsWith(ActionService.ExecutionIdPrefix, StringComparison.Ordinal)
				&& int.TryParse(executionId.Substring(ActionService.ExecutionIdPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out sequence)
				&& sequence > 0;
		}
	}
}
