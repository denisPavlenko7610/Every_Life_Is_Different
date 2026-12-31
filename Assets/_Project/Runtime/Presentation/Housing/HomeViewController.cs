using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Characters;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.UI.Common;
using RD.DependencyInjection;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public sealed class HomeViewController : IStartable, ITickable
	{
		private readonly IReadOnlyList<HomeBuilding> _homes;
		private readonly GameSession _session;
		private readonly PrototypeCameraController _rig;
		private readonly WorldInputContext _input;
		private readonly UiRouter _router;
		private readonly UiToolkitPointerBlocker _blocker;

		public HomeViewController(TownHomes homes, GameSession session, PrototypeCameraController rig, WorldInputContext input, UiRouter router,
			UiToolkitPointerBlocker blocker)
		{
			_homes = homes.All;
			_session = session;
			_rig = rig;
			_input = input;
			_router = router;
			_blocker = blocker;
		}

		public event Action Changed;

		public WallView View { get; private set; }

		public bool ShowsInterior
		{
			get
			{
				foreach (HomeBuilding home in _homes)
				{
					if (home.Cutaway.ShowsInterior)
					{
						return true;
					}
				}

				return false;
			}
		}

		public bool ShowsOwnInterior
		{
			get
			{
				string ownHomeId = _session.Characters.Get(_session.ControlledActorId).State.HomeId;

				foreach (HomeBuilding home in _homes)
				{
					if (home.HomeId == ownHomeId && home.Cutaway.ShowsInterior)
					{
						return true;
					}
				}

				return false;
			}
		}

		public void Start()
		{
			Refresh();
		}

		public void Tick()
		{
			_input.Sample();

			if (_input.Walls && (_router.Current == UiRoute.Live || _router.Current == UiRoute.Build) && !_blocker.IsTextInputFocused && ShowsInterior)
			{
				CycleView();
			}

			Refresh();
		}

		public void CycleView()
		{
			SetView(WallViewRules.Next(View));
		}

		public void SetView(WallView view)
		{
			View = view;
			Refresh();
			Changed?.Invoke();
		}

		public bool IsSeeThrough(Vector3 surfacePoint)
		{
			foreach (HomeBuilding home in _homes)
			{
				if (home.Cutaway.IsSeeThrough(surfacePoint))
				{
					return true;
				}
			}

			return false;
		}

		private void Refresh()
		{
			if (_session.IsDisposed)
			{
				return;
			}

			CameraPose pose = _rig.Current;
			CharacterState controlled = _session.Characters.Get(_session.ControlledActorId).State;

			foreach (HomeBuilding home in _homes)
			{
				HouseCutaway cutaway = home.Cutaway;
				Vector3 pivot = cutaway.transform.InverseTransformPoint(pose.Pivot);

				if ((home.HomeId == controlled.HomeId || IsInside(cutaway, controlled))
					&& (_router.Contains(UiRoute.Build) || WallViewRules.ShowsInterior(cutaway.Footprint, new Vector2(pivot.x, pivot.z), pose.ViewSize, _rig.IsTownOverview)))
				{
					cutaway.ShowInterior(View, Quaternion.Euler(0f, pose.Yaw, 0f) * Vector3.forward);
				}
				else if (cutaway.ShowsInterior)
				{
					cutaway.ShowWhole();
				}
			}
		}

		private static bool IsInside(HouseCutaway cutaway, CharacterState state)
		{
			if (!state.HasPosition)
			{
				return false;
			}

			Vector3 local = cutaway.transform.InverseTransformPoint(new Vector3(state.Position.X, state.Position.Y, state.Position.Z));

			return cutaway.Footprint.Contains(new Vector2(local.x, local.z));
		}
	}
}
