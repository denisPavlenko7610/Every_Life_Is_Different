using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Actions
{
	internal sealed class VisualExitReservations
	{
		private readonly SlotReservations _reservations;
		private readonly HashSet<string> _requests = new HashSet<string>(StringComparer.Ordinal);
		private readonly Dictionary<string, ActionExecution> _retained = new Dictionary<string, ActionExecution>(StringComparer.Ordinal);

		internal VisualExitReservations(SlotReservations reservations)
		{
			_reservations = reservations;
		}

		internal bool IsEmpty => _requests.Count == 0 && _retained.Count == 0;

		internal void Request(string executionId)
		{
			_requests.Add(executionId);
		}

		internal bool IsRequested(string executionId)
		{
			return _requests.Contains(executionId);
		}

		internal bool Complete(string executionId)
		{
			if (_requests.Remove(executionId))
			{
				return true;
			}

			if (!_retained.TryGetValue(executionId, out ActionExecution execution))
			{
				return false;
			}

			_retained.Remove(executionId);

			return _reservations.Release(execution.Command.Reservations, executionId);
		}

		internal void Retain(ActionExecution execution)
		{
			if (_requests.Remove(execution.ExecutionId))
			{
				_retained.Add(execution.ExecutionId, execution);
			}
		}

		internal void ReleaseAll()
		{
			_requests.Clear();

			foreach (KeyValuePair<string, ActionExecution> retained in _retained)
			{
				_reservations.Release(retained.Value.Command.Reservations, retained.Key);
			}

			_retained.Clear();
		}

		internal bool IsExitingPose(string actorId)
		{
			foreach (ActionExecution exiting in _retained.Values)
			{
				if (exiting.Command.ActorId == actorId)
				{
					return true;
				}
			}

			return false;
		}

		internal bool Conflicts(ActionCommand command, ActionExecution current)
		{
			if (current == null || !_requests.Contains(current.ExecutionId))
			{
				return false;
			}

			for (int commandIndex = 0; commandIndex < command.Reservations.Count; commandIndex++)
			{
				string slotId = command.Reservations[commandIndex].SlotId;

				for (int activeIndex = 0; activeIndex < current.Command.Reservations.Count; activeIndex++)
				{
					if (current.Command.Reservations[activeIndex].SlotId == slotId)
					{
						return true;
					}
				}
			}

			return false;
		}
	}
}
