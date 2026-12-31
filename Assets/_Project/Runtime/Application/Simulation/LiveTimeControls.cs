using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Simulation.Clock;

namespace LifeSim.Application.Simulation
{
	public sealed class LiveTimeControls
	{
		public const string PauseOwnerId = "hud.pause";

		private readonly GameClock _clock;
		private ActionService _actions;
		private ActionQueueService _queue;
		private ActionExecution _target;
		private GameSpeed _previousSpeed;

		public LiveTimeControls(GameClock clock)
		{
			_clock = clock;
		}

		public event System.Action Changed;

		public bool IsAccelerating => _target != null;

		public bool CanAccelerate(ActionExecution execution)
		{
			return !_clock.IsAtLimit && execution != null && execution.Stage == ActionStage.Perform
				&& execution.DurationTicks - execution.PerformedTicks > 1;
		}

		public void ToggleUntilActionEnds(ActionService actions, ActionQueueService queue, string actorId)
		{
			if (IsAccelerating)
			{
				StopAcceleration();

				return;
			}

			ActionExecution execution = actions.CurrentOf(actorId);

			if (!CanAccelerate(execution))
			{
				return;
			}

			_previousSpeed = _clock.Speed;
			_target = execution;
			_actions = actions;
			_queue = queue;
			_actions.ExecutionChanged += OnExecutionChanged;
			_queue.Changed += OnQueueChanged;
			_clock.PauseRequested += StopAcceleration;
			_clock.SetSpeed(GameSpeed.Fastest);
			_clock.ReleasePause(PauseOwnerId);
			Changed?.Invoke();
		}

		public void StopAcceleration()
		{
			if (_target == null)
			{
				return;
			}

			_actions.ExecutionChanged -= OnExecutionChanged;
			_queue.Changed -= OnQueueChanged;
			_clock.PauseRequested -= StopAcceleration;
			_target = null;
			_actions = null;
			_queue = null;
			_clock.EndTemporarySpeed(_previousSpeed);
			Changed?.Invoke();
		}

		private void OnExecutionChanged(ActionExecution execution)
		{
			if (execution == _target && execution.Stage == ActionStage.Finished)
			{
				StopAcceleration();
			}
		}

		private void OnQueueChanged(QueueChange change)
		{
			if (change.Kind == QueueChangeKind.CriticalNeed && change.ActorId == _target?.Command.ActorId)
			{
				StopAcceleration();
			}
		}

		public void TogglePause()
		{
			if (_clock.IsPausedBy(PauseOwnerId))
			{
				_clock.ReleasePause(PauseOwnerId);
			}
			else
			{
				_clock.RequestPause(PauseOwnerId);
			}

			Changed?.Invoke();
		}

		public void SelectSpeed(GameSpeed speed)
		{
			StopAcceleration();
			_clock.SetSpeed(speed);
			_clock.ReleasePause(PauseOwnerId);
			Changed?.Invoke();
		}
	}
}
