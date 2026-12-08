using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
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
		private readonly SlotReservations _reservations = new SlotReservations();
		private readonly ActionEffectLedger _effectLedger = new ActionEffectLedger();
		private readonly SortedDictionary<string, ActiveAction> _byActor = new SortedDictionary<string, ActiveAction>(StringComparer.Ordinal);
		private readonly Dictionary<string, ActiveAction> _byExecution = new Dictionary<string, ActiveAction>(StringComparer.Ordinal);
		private readonly List<ActiveAction> _scratch = new List<ActiveAction>();

		private int _sequence;

		public ActionService(GameDataCatalog catalog, CharacterRegistry characters, WorldObjectRegistry objects, GameEdition edition, int approachTimeoutTicks = DefaultApproachTimeoutTicks, Func<ActionCommand, decimal?> foodValueOf = null)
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
			_objects.Removed += OnObjectRemoved;
		}

		public event Action<ActionExecution> ExecutionChanged;

		public int ActiveCount => _byActor.Count;

		public int CommittedEffectCount => _effectLedger.CommittedCount;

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

		public bool IsSlotFreeFor(string slotId, string actorId)
		{
			string owner = _reservations.OwnerOf(slotId);

			return owner == null || (_byExecution.TryGetValue(owner, out ActiveAction active) && active.Execution.Command.ActorId == actorId);
		}

		public bool IsContentAvailable(string actionId)
		{
			return _catalog.TryGetAction(actionId, out ActionDefinition definition) && IsPlayable(definition);
		}

		public ActionFailure Validate(ActionCommand command)
		{
			return Prepare(command, out ActionDefinition _, out IReadOnlyList<ActionEffect> _);
		}

		public SubmitResult Submit(ActionCommand command)
		{
			ActionFailure failure = Prepare(command, out ActionDefinition definition, out IReadOnlyList<ActionEffect> effects);

			if (failure != ActionFailure.None)
			{
				return new SubmitResult(null, failure);
			}

			Cancel(command.ActorId);

			string executionId = ExecutionIdPrefix + (++_sequence);

			if (!ActionExecution.TryStart(executionId, command, definition, _approachTimeoutTicks, _reservations, out ActionExecution execution, out ActionFailure startFailure))
			{
				return new SubmitResult(null, startFailure);
			}

			Character actor = _characters.Get(command.ActorId);
			ActionEffectRun run = new ActionEffectRun(executionId, effects, definition.Minutes, actor.Needs, _effectLedger);
			ActiveAction active = new ActiveAction(execution, run);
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

			if (!active.Execution.Cancel())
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
				if (active.Execution.Command.TargetId == targetId)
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
			if (executionId == null || !_byExecution.TryGetValue(executionId, out ActiveAction active) || !active.Execution.NotifyArrived())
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

				if (!_byExecution.ContainsKey(active.Execution.ExecutionId))
				{
					continue;
				}

				active.Execution.Advance(ticks);

				if (active.Execution.Stage == ActionStage.Perform)
				{
					active.Run.AdvanceTo(active.Execution.PerformedTicks);
				}

				if (active.Execution.Stage == ActionStage.Finished)
				{
					Retire(active);
					ExecutionChanged?.Invoke(active.Execution);
				}
			}

			_scratch.Clear();
		}

		private ActionFailure Prepare(ActionCommand command, out ActionDefinition definition, out IReadOnlyList<ActionEffect> effects)
		{
			definition = null;
			effects = null;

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

			if (!_objects.TryGet(command.TargetId, out WorldObject target))
			{
				return ActionFailure.UnknownTarget;
			}

			if (!target.HasSlot(command.SlotId))
			{
				return ActionFailure.UnknownSlot;
			}

			if (!IsSlotFreeFor(command.SlotId, command.ActorId))
			{
				return ActionFailure.SlotOccupied;
			}

			if (!ActionEffectParser.TryParse(definition.EffectHint, _foodValueOf?.Invoke(command), out effects))
			{
				return ActionFailure.Unavailable;
			}

			return ActionFailure.None;
		}

		private bool IsPlayable(ActionDefinition definition)
		{
			return definition.IsPlayableIn(_edition) && definition.Minutes > 0 && ActionEffectParser.IsSupported(definition.EffectHint);
		}

		private void OnObjectRemoved(WorldObject worldObject)
		{
			CancelTargeting(worldObject.InstanceId);
		}

		private void Retire(ActiveAction active)
		{
			ActionExecution execution = active.Execution;

			if (execution.Outcome == ActionOutcome.Completed)
			{
				active.Run.AdvanceTo(execution.PerformedTicks);
				active.Run.Complete();
			}
			else
			{
				active.Run.Cancel();
			}

			if (_byActor.TryGetValue(execution.Command.ActorId, out ActiveAction current) && current == active)
			{
				_byActor.Remove(execution.Command.ActorId);
			}

			_byExecution.Remove(execution.ExecutionId);
		}

		private sealed class ActiveAction
		{
			public ActiveAction(ActionExecution execution, ActionEffectRun run)
			{
				Execution = execution;
				Run = run;
			}

			public ActionExecution Execution { get; }

			public ActionEffectRun Run { get; }
		}
	}
}
