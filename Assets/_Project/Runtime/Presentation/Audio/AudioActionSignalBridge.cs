using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Gameplay.Simulation;
using RD.Audio;
using UnityEngine;
using RD.DependencyInjection;

namespace LifeSim.Presentation.Audio
{
	public sealed class AudioActionSignalBridge : IStartable, IDisposable
	{
		private readonly GameSession _session;
		private readonly AudioService _audio;
		private readonly AudioCueCatalog _catalog;
		private readonly AudioLoopRegistry _loops;
		private readonly HashSet<string> _startedExecutions = new HashSet<string>(StringComparer.Ordinal);
		private readonly Dictionary<string, double> _nextAllowedAt = new Dictionary<string, double>(StringComparer.Ordinal);

		public AudioActionSignalBridge(
			GameSession session,
			AudioService audio,
			AudioCueCatalog catalog,
			AudioLoopRegistry loops)
		{
			_session = session ?? throw new ArgumentNullException(nameof(session));
			_audio = audio ?? throw new ArgumentNullException(nameof(audio));
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
			_loops = loops ?? throw new ArgumentNullException(nameof(loops));
		}

		public void Start()
		{
			_session.Actions.ExecutionChanged += OnExecutionChanged;
			RestoreActiveLoops();
		}

		public static float CooldownFor(float cooldownSeconds, GameSpeed speed)
		{
			if (float.IsNaN(cooldownSeconds) || float.IsInfinity(cooldownSeconds) || cooldownSeconds < 0f)
			{
				throw new ArgumentOutOfRangeException(nameof(cooldownSeconds));
			}

			if (!Enum.IsDefined(typeof(GameSpeed), speed))
			{
				throw new ArgumentOutOfRangeException(nameof(speed), speed, "Unknown game speed.");
			}

			return cooldownSeconds * (int)speed;
		}

		public void Dispose()
		{
			_session.Actions.ExecutionChanged -= OnExecutionChanged;

			foreach (string executionId in _startedExecutions)
			{
				_loops.Stop(executionId);
			}

			_startedExecutions.Clear();
			_nextAllowedAt.Clear();
		}

		private void OnExecutionChanged(ActionExecution execution)
		{
			if (execution == null)
			{

				return;
			}

			if (execution.Stage == ActionStage.Perform)
			{
				if (_startedExecutions.Add(execution.ExecutionId))
				{
					PlayStartSignal(execution, false);
				}

				return;
			}

			if (execution.Stage != ActionStage.Finished || !_startedExecutions.Remove(execution.ExecutionId))
			{

				return;
			}

			_loops.Stop(execution.ExecutionId);

			AudioCueSignal signal = execution.Outcome switch
			{
				ActionOutcome.Completed => AudioCueSignal.ActionCompleted,
				ActionOutcome.Cancelled => AudioCueSignal.ActionCancelled,
				ActionOutcome.Failed => AudioCueSignal.ActionFailed,
				_ => AudioCueSignal.None
			};

			if (signal != AudioCueSignal.None)
			{
				PlayTerminalSignal(execution, signal);
			}
		}

		private void RestoreActiveLoops()
		{
			foreach (Character character in _session.Characters.All)
			{
				ActionExecution execution = _session.Actions.CurrentOf(character.Id);

				if (execution == null || execution.Stage != ActionStage.Perform || !_startedExecutions.Add(execution.ExecutionId))
				{
					continue;
				}

				PlayStartSignal(execution, true);
			}
		}

		private void PlayStartSignal(ActionExecution execution, bool restoreLoopOnly)
		{
			if (!_catalog.TryGetActionCue(execution.Command.ActionId, AudioCueSignal.ActionStarted, out AudioClipDefinition definition)
				|| !TryGetActorPosition(execution, out Vector3 position))
			{

				return;
			}

			if (definition.Cue.Loop)
			{
				if (!restoreLoopOnly && !CanPlay(definition))
				{

					return;
				}

				_loops.TryStart(execution.ExecutionId, definition.Cue, position);

				return;
			}

			if (restoreLoopOnly || !CanPlay(definition))
			{

				return;
			}

			_audio.TryPlayAt(definition.Cue, position, out _);
		}

		private void PlayTerminalSignal(ActionExecution execution, AudioCueSignal signal)
		{
			if (!_catalog.TryGetActionCue(execution.Command.ActionId, signal, out AudioClipDefinition definition)
				|| !TryGetActorPosition(execution, out Vector3 position) || !CanPlay(definition))
			{

				return;
			}

			_audio.TryPlayAt(definition.Cue, position, out _);
		}

		private bool TryGetActorPosition(ActionExecution execution, out Vector3 position)
		{
			position = Vector3.zero;

			if (!_session.Characters.TryGet(execution.Command.ActorId, out Character actor))
			{

				return false;
			}

			WorldPosition worldPosition = actor.State.Position;
			position = new Vector3(worldPosition.X, worldPosition.Y, worldPosition.Z);

			return true;
		}

		private bool CanPlay(AudioClipDefinition definition)
		{
			float cooldown = CooldownFor(definition.Cue.CooldownSeconds, _session.Clock.Speed);

			if (cooldown <= 0f)
			{

				return true;
			}

			double now = Time.unscaledTimeAsDouble;

			if (_nextAllowedAt.TryGetValue(definition.Key, out double nextAllowed) && now < nextAllowed)
			{

				return false;
			}

			_nextAllowedAt[definition.Key] = now + cooldown;

			return true;
		}
	}
}