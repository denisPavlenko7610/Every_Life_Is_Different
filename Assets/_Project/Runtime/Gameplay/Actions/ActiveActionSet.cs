using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Actions
{
	internal sealed class ActiveActionSet
	{
		private readonly SortedDictionary<string, ActiveAction> _byActor = new SortedDictionary<string, ActiveAction>(StringComparer.Ordinal);
		private readonly Dictionary<string, ActiveAction> _byExecution = new Dictionary<string, ActiveAction>(StringComparer.Ordinal);

		internal SlotReservations Reservations { get; } = new SlotReservations();

		internal int Count => _byActor.Count;

		internal bool IsEmpty => _byActor.Count == 0 && _byExecution.Count == 0;

		internal IEnumerable<ActiveAction> All => _byActor.Values;

		internal ActionExecution CurrentOf(string actorId)
		{
			return actorId != null && _byActor.TryGetValue(actorId, out ActiveAction active) ? active.Execution : null;
		}

		internal bool TryGetByActor(string actorId, out ActiveAction active)
		{
			active = null;

			return actorId != null && _byActor.TryGetValue(actorId, out active);
		}

		internal bool TryGetByExecution(string executionId, out ActiveAction active)
		{
			active = null;

			return executionId != null && _byExecution.TryGetValue(executionId, out active);
		}

		internal bool Contains(string executionId)
		{
			return _byExecution.ContainsKey(executionId);
		}

		internal bool IsSlotFreeFor(string slotId, string actorId)
		{
			string owner = Reservations.OwnerOf(slotId);

			return owner == null || (_byExecution.TryGetValue(owner, out ActiveAction active) && active.Execution.Command.ActorId == actorId);
		}

		internal void Add(ActiveAction active)
		{
			_byActor[active.Execution.Command.ActorId] = active;
			_byExecution[active.Execution.ExecutionId] = active;
		}

		internal void Remove(ActiveAction active)
		{
			ActionExecution execution = active.Execution;

			if (_byActor.TryGetValue(execution.Command.ActorId, out ActiveAction current) && current == active)
			{
				_byActor.Remove(execution.Command.ActorId);
			}

			_byExecution.Remove(execution.ExecutionId);
		}
	}
}
