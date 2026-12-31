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

		public event Action PauseRequested;

		public long Tick => _tick;

		public GameDateTime Now => GameCalendar.At(_tick, Settings.EpochDayOfWeek);

		public GameSpeed Speed => _speed;

		public bool IsPaused => _pauseOwners.Count > 0;

		public long LimitTick => _limitTick;

		public bool IsAtLimit => _tick >= _limitTick;

		public int PendingTicks => _pendingTicks;

		public long DiscardedTicks { get; private set; }

		public GameClockSnapshot CaptureSnapshot()
		{
			return new GameClockSnapshot
			{
				StartTick = Settings.StartTick,
				EpochDayOfWeek = Settings.EpochDayOfWeek,
				LimitTick = _limitTick,
				FixedStepsPerSecond = Settings.FixedStepsPerSecond,
				MaxPendingTicks = Settings.MaxPendingTicks,
				Tick = _tick,
				Speed = _speed,
				ProgressUnits = _progressUnits,
				PendingTicks = _pendingTicks,
				DiscardedTicks = DiscardedTicks
			};
		}

		public void RestoreSnapshot(GameClockSnapshot snapshot, string pauseOwnerId)
		{
			if (snapshot == null)
			{
				throw new ArgumentNullException(nameof(snapshot));
			}

			if (string.IsNullOrWhiteSpace(pauseOwnerId))
			{
				throw new ArgumentException("Pause owner must not be empty.", nameof(pauseOwnerId));
			}

			if (snapshot.StartTick != Settings.StartTick
				|| snapshot.EpochDayOfWeek != Settings.EpochDayOfWeek
				|| snapshot.FixedStepsPerSecond != Settings.FixedStepsPerSecond
				|| snapshot.MaxPendingTicks != Settings.MaxPendingTicks
				|| snapshot.LimitTick < snapshot.Tick
				|| snapshot.Tick < snapshot.StartTick
				|| snapshot.PendingTicks < 0
				|| snapshot.PendingTicks > Settings.MaxPendingTicks
				|| snapshot.ProgressUnits < 0
				|| snapshot.ProgressUnits >= Settings.FixedStepsPerGameMinute
				|| snapshot.DiscardedTicks < 0
				|| !Enum.IsDefined(typeof(GameSpeed), snapshot.Speed))
			{
				throw new ArgumentException("Clock snapshot is invalid or incompatible with the current settings.", nameof(snapshot));
			}

			_tick = snapshot.Tick;
			_limitTick = snapshot.LimitTick;
			_speed = snapshot.Speed;
			_progressUnits = snapshot.ProgressUnits;
			_pendingTicks = snapshot.PendingTicks;
			DiscardedTicks = snapshot.DiscardedTicks;
			_pauseOwners.Clear();
			_pauseOwners.Add(pauseOwnerId);
		}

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

		public void EndTemporarySpeed(GameSpeed previousSpeed)
		{
			SetSpeed(previousSpeed);
			_progressUnits = 0;
			_pendingTicks = 0;
		}

		public bool RequestPause(string ownerId)
		{
			RequireOwner(ownerId);

			if (!_pauseOwners.Add(ownerId))
			{
				return false;
			}

			PauseRequested?.Invoke();

			return true;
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

	[Serializable]
	public sealed class GameClockSnapshot
	{
		public long StartTick;
		public GameDayOfWeek EpochDayOfWeek;
		public long LimitTick;
		public int FixedStepsPerSecond;
		public int MaxPendingTicks;
		public long Tick;
		public GameSpeed Speed;
		public int ProgressUnits;
		public int PendingTicks;
		public long DiscardedTicks;
	}
}
