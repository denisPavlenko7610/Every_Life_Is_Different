using System;
using System.Collections.Generic;
using LifeSim.Domain.Content;
using LifeSim.Domain.Effects;
using LifeSim.Domain.Needs;
using LifeSim.Interaction.Domain;

namespace LifeSim.Interaction.Application
{
	public sealed class ActionEffectsBinder : IDisposable
	{
		private readonly ActionService _service;
		private readonly GameDataCatalog _catalog;
		private readonly NeedsRules _rules;
		private readonly Func<ActionCommand, decimal?> _foodValueOf;
		private readonly ActionEffectLedger _ledger = new ActionEffectLedger();
		private readonly Dictionary<string, NeedsState> _needs = new Dictionary<string, NeedsState>(StringComparer.Ordinal);
		private readonly Dictionary<ActionExecution, ActionEffectRun> _runs = new Dictionary<ActionExecution, ActionEffectRun>();

		private int _sequence;

		public ActionEffectsBinder(ActionService service, GameDataCatalog catalog, NeedsRules rules, Func<ActionCommand, decimal?> foodValueOf = null)
		{
			_service = service ?? throw new ArgumentNullException(nameof(service));
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_rules = rules ?? throw new ArgumentNullException(nameof(rules));
			_foodValueOf = foodValueOf;

			_service.ExecutionChanged += OnExecutionChanged;
			_service.Performed += OnPerformed;
		}

		public ActionEffectLedger Ledger => _ledger;

		public NeedsState NeedsOf(string actorId)
		{
			if (string.IsNullOrWhiteSpace(actorId))
			{
				throw new ArgumentException("Actor id must not be empty.", nameof(actorId));
			}

			if (!_needs.TryGetValue(actorId, out NeedsState state))
			{
				state = new NeedsState(_rules);
				_needs.Add(actorId, state);
			}

			return state;
		}

		public void Dispose()
		{
			_service.ExecutionChanged -= OnExecutionChanged;
			_service.Performed -= OnPerformed;
		}

		private void OnExecutionChanged(ActionExecution execution)
		{
			if (execution.Stage == ActionStage.Perform && !_runs.ContainsKey(execution))
			{
				BeginRun(execution);

				return;
			}

			if (execution.Stage != ActionStage.Finished || !_runs.TryGetValue(execution, out ActionEffectRun run))
			{
				return;
			}

			_runs.Remove(execution);

			if (execution.Outcome == ActionOutcome.Completed)
			{
				run.AdvanceTo(execution.PerformedTicks);
				run.Complete();
			}
			else
			{
				run.Cancel();
			}
		}

		private void OnPerformed(ActionExecution execution)
		{
			if (_runs.TryGetValue(execution, out ActionEffectRun run))
			{
				run.AdvanceTo(execution.PerformedTicks);
			}
		}

		private void BeginRun(ActionExecution execution)
		{
			ActionCommand command = execution.Command;

			if (!_catalog.TryGetAction(command.ActionId, out LifeSim.Domain.Content.ActionDefinition definition))
			{
				throw new KeyNotFoundException("Action '" + command.ActionId + "' is not in the catalog.");
			}

			IReadOnlyList<ActionEffect> effects = ActionEffectParser.Parse(definition.EffectHint, _foodValueOf?.Invoke(command));
			_sequence++;
			string runId = command.ActorId + "|" + command.ActionId + "|" + _sequence;
			ActionEffectRun run = new ActionEffectRun(runId, effects, execution.Definition.DurationTicks, NeedsOf(command.ActorId), _ledger);
			run.Start();
			_runs.Add(execution, run);
		}
	}
}
