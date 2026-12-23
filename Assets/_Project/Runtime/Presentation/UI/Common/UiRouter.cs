using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Simulation.Clock;

namespace LifeSim.Presentation.UI.Common
{
	public enum UiRoute
	{
		Live,
		Context,
		Map,
		Build,
		Pause,
		Modal,
		Loading,
		LeaveConfirm,
		Settings
	}

	public sealed class UiRouter : IDisposable
	{
		private const string BuildPauseOwner = "ui.build";
		private const string MenuPauseOwner = "ui.pause-menu";
		private const string LoadingPauseOwner = "ui.loading";

		private readonly GameClock _clock;
		private readonly List<UiRoute> _routes = new List<UiRoute>();
		private bool _disposed;

		public UiRouter(GameClock clock)
		{
			_clock = clock ?? throw new ArgumentNullException(nameof(clock));
		}

		public event Action Changed;

		public Func<bool> BuildBackHandler { get; set; }

		public UiRoute Current => _routes.Count == 0 ? UiRoute.Live : _routes[_routes.Count - 1];

		public int Revision { get; private set; }

		public bool AllowsWorldClick => !_disposed && (Current == UiRoute.Live || Current == UiRoute.Context);

		public bool AllowsCamera => !_disposed && (Current == UiRoute.Live || Current == UiRoute.Context
			|| Current == UiRoute.Map || Current == UiRoute.Build);

		public bool Contains(UiRoute route)
		{
			return route == UiRoute.Live || _routes.Contains(route);
		}

		public bool Open(UiRoute route)
		{
			if (_disposed || route == UiRoute.Live || _routes.Contains(route) || Current == UiRoute.Loading
				|| (route == UiRoute.Context || route == UiRoute.Map || route == UiRoute.Build) && Current != UiRoute.Live
				|| route == UiRoute.Modal && Current != UiRoute.Context
				|| (route == UiRoute.LeaveConfirm || route == UiRoute.Settings) && Current != UiRoute.Pause
				|| (Current == UiRoute.Modal || Current == UiRoute.Pause || Current == UiRoute.LeaveConfirm || Current == UiRoute.Settings)
					&& route != UiRoute.Loading && route != UiRoute.LeaveConfirm && route != UiRoute.Settings)
			{
				return false;
			}

			_routes.Add(route);
			string owner = PauseOwnerOf(route);

			if (owner != null)
			{
				_clock.RequestPause(owner);
			}

			Publish();

			return true;
		}

		public bool Close(UiRoute route)
		{
			if (_disposed || !_routes.Remove(route))
			{
				return false;
			}

			if (route == UiRoute.Context && _routes.Contains(UiRoute.Modal))
			{
				_routes.Remove(UiRoute.Modal);
			}

			if (route == UiRoute.Pause)
			{
				_routes.Remove(UiRoute.LeaveConfirm);
				_routes.Remove(UiRoute.Settings);
			}

			ReleasePause(route);
			Publish();

			return true;
		}

		public bool Back()
		{
			if (Current == UiRoute.Build && BuildBackHandler != null && BuildBackHandler())
			{
				return true;
			}

			return Current switch
			{
				UiRoute.Loading => false,
				UiRoute.Live => Open(UiRoute.Pause),
				_ => Close(Current)
			};
		}

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;

			foreach (UiRoute route in _routes)
			{
				ReleasePause(route);
			}

			_routes.Clear();
			Changed = null;
			BuildBackHandler = null;
		}

		private void Publish()
		{
			Revision++;
			Changed?.Invoke();
		}

		private void ReleasePause(UiRoute route)
		{
			string owner = PauseOwnerOf(route);

			if (owner != null)
			{
				_clock.ReleasePause(owner);
			}
		}

		private static string PauseOwnerOf(UiRoute route)
		{
			return route switch
			{
				UiRoute.Build => BuildPauseOwner,
				UiRoute.Pause => MenuPauseOwner,
				UiRoute.Loading => LoadingPauseOwner,
				_ => null
			};
		}
	}
}
