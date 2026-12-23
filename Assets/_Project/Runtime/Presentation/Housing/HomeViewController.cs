using System;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.UI.Common;
using RD.DependencyInjection;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public sealed class HomeViewController : IStartable, ITickable
	{
		private readonly HouseCutaway _home;
		private readonly PrototypeCameraController _rig;
		private readonly WorldInputContext _input;
		private readonly UiRouter _router;
		private readonly UiToolkitPointerBlocker _blocker;

		public HomeViewController(HouseCutaway home, PrototypeCameraController rig, WorldInputContext input, UiRouter router,
			UiToolkitPointerBlocker blocker)
		{
			_home = home;
			_rig = rig;
			_input = input;
			_router = router;
			_blocker = blocker;
		}

		public event Action Changed;

		public WallView View { get; private set; }

		public bool ShowsInterior => _home.ShowsInterior;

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
			return _home.IsSeeThrough(surfacePoint);
		}

		private void Refresh()
		{
			CameraPose pose = _rig.Current;
			Vector3 pivot = _home.transform.InverseTransformPoint(pose.Pivot);

			if (_router.Contains(UiRoute.Build) || WallViewRules.ShowsInterior(_home.Footprint, new Vector2(pivot.x, pivot.z), pose.ViewSize, _rig.IsTownOverview))
			{
				_home.ShowInterior(View, Quaternion.Euler(0f, pose.Yaw, 0f) * Vector3.forward);
			}
			else if (_home.ShowsInterior)
			{
				_home.ShowWhole();
			}
		}
	}
}
