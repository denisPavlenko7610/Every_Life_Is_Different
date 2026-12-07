using System;
using System.Collections.Generic;
using LifeSim.Interaction.Domain;

namespace LifeSim.Interaction.Application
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

	public sealed class ActionService
	{
		private readonly SlotReservations _reservations = new SlotReservations();
		private readonly Dictionary<string, ActionExecution> _active = new Dictionary<string, ActionExecution>();
		private readonly List<ActionExecution> _scratch = new List<ActionExecution>();

		public event Action<ActionExecution> ExecutionChanged;
		public event Action<ActionExecution> Performed;

		public int ActiveCount => _active.Count;

		public SlotReservations Reservations => _reservations;

		public ActionExecution CurrentOf(string actorId)
		{
			return _active.TryGetValue(actorId, out ActionExecution execution) ? execution : null;
		}

		public SubmitResult Submit(ActionCommand command, ActionDefinition definition)
		{
			if (!_reservations.IsAvailableFor(command.SlotId, command.ActorId))
			{
				return new SubmitResult(null, ActionFailure.SlotOccupied);
			}

			Cancel(command.ActorId);

			if (!ActionExecution.TryStart(command, definition, _reservations, out ActionExecution execution, out ActionFailure failure))
			{
				return new SubmitResult(null, failure);
			}

			_active[command.ActorId] = execution;
			ExecutionChanged?.Invoke(execution);

			return new SubmitResult(execution, ActionFailure.None);
		}

		public bool Cancel(string actorId)
		{
			if (!_active.TryGetValue(actorId, out ActionExecution execution))
			{
				return false;
			}

			_active.Remove(actorId);
			execution.Cancel();
			ExecutionChanged?.Invoke(execution);

			return true;
		}

		public void NotifyArrived(string actorId)
		{
			if (_active.TryGetValue(actorId, out ActionExecution execution) && execution.NotifyArrived())
			{
				ExecutionChanged?.Invoke(execution);
			}
		}

		public void NotifyUnreachable(string actorId)
		{
			if (!_active.TryGetValue(actorId, out ActionExecution execution))
			{
				return;
			}

			execution.NotifyUnreachable();
			PublishIfFinished(execution);
		}

		public void Advance(int ticks)
		{
			if (ticks <= 0 || _active.Count == 0)
			{
				return;
			}

			_scratch.Clear();
			_scratch.AddRange(_active.Values);

			foreach (ActionExecution execution in _scratch)
			{
				execution.Advance(ticks);

				if (execution.Stage == ActionStage.Perform || execution.Outcome == ActionOutcome.Completed)
				{
					Performed?.Invoke(execution);
				}

				PublishIfFinished(execution);
			}
		}

		private void PublishIfFinished(ActionExecution execution)
		{
			if (execution.Stage != ActionStage.Finished)
			{
				return;
			}

			if (_active.TryGetValue(execution.Command.ActorId, out ActionExecution current) && current == execution)
			{
				_active.Remove(execution.Command.ActorId);
				ExecutionChanged?.Invoke(execution);
			}
		}
	}
}
