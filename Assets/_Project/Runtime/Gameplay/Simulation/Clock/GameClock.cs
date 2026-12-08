using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Simulation.Clock
{
	public sealed class GameClock
	{
		private readonly HashSet<string> _pauseOwners = new HashSet<string>(StringComparer.Ordinal);

		private long _tick;
		private long _limitTick;
		private GameSpeed _speed = GameSpeed.Normal;
		private int _progressUnits;
		private int _pendingTicks;

		public GameClock(GameClockSettings settings)
		{
			Settings = settings ?? throw new ArgumentNullException(nameof(settings));
			_tick = settings.StartTick;
			_limitTick = settings.LimitTick;
		}

		public GameClockSettings Settings { get; }

		public long Tick => _tick;

		public GameDateTime Now => GameCalendar.At(_tick, Settings.EpochDayOfWeek);

		public GameSpeed Speed => _speed;

		public bool IsPaused => _pauseOwners.Count > 0;

		public long LimitTick => _limitTick;

		public bool IsAtLimit => _tick >= _limitTick;

		public int PendingTicks => _pendingTicks;

		public long DiscardedTicks { get; private set; }

		public IReadOnlyList<string> PauseOwners
		{
			get
			{
				List<string> owners = new List<string>(_pauseOwners);
				owners.Sort(StringComparer.Ordinal);

				return owners.AsReadOnly();
			}
		}

		public void SetSpeed(GameSpeed speed)
		{
			if (!Enum.IsDefined(typeof(GameSpeed), speed))
			{
				throw new ArgumentOutOfRangeException(nameof(speed), "Unknown game speed.");
			}

			_speed = speed;
		}

		public bool RequestPause(string ownerId)
		{
			RequireOwner(ownerId);

			return _pauseOwners.Add(ownerId);
		}

		public bool ReleasePause(string ownerId)
		{
			RequireOwner(ownerId);

			return _pauseOwners.Remove(ownerId);
		}

		public bool IsPausedBy(string ownerId)
		{
			RequireOwner(ownerId);

			return _pauseOwners.Contains(ownerId);
		}

		public void SetLimit(long limitTick)
		{
			if (limitTick <= _tick)
			{
				throw new ArgumentOutOfRangeException(nameof(limitTick), "Limit tick must be after the current tick.");
			}

			_limitTick = limitTick;
		}

		public void AccrueFixedSteps(int steps)
		{
			if (steps < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(steps), "Fixed steps must not be negative.");
			}

			if (steps == 0 || IsPaused || IsAtLimit)
			{
				return;
			}

			long units = _progressUnits + (long)steps * (int)_speed;
			long earnedTicks = units / Settings.FixedStepsPerGameMinute;
			_progressUnits = (int)(units % Settings.FixedStepsPerGameMinute);

			long room = Settings.MaxPendingTicks - _pendingTicks;
			long accepted = Math.Min(earnedTicks, room);
			_pendingTicks += (int)accepted;
			DiscardedTicks += earnedTicks - accepted;
		}

		public bool TryStep(out ClockStep step)
		{
			step = default;

			if (IsPaused || _pendingTicks == 0)
			{
				return false;
			}

			if (IsAtLimit)
			{
				_pendingTicks = 0;

				return false;
			}

			_pendingTicks--;
			_tick++;
			step = new ClockStep(Now, GameCalendar.IsHourBoundary(_tick), GameCalendar.IsDayBoundary(_tick));

			return true;
		}

		private static void RequireOwner(string ownerId)
		{
			if (string.IsNullOrWhiteSpace(ownerId))
			{
				throw new ArgumentException("Pause owner must not be empty.", nameof(ownerId));
			}
		}
	}
}
