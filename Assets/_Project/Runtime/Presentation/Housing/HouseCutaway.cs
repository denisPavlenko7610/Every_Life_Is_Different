using System;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	[DisallowMultipleComponent]
	public sealed class HouseCutaway : MonoBehaviour
	{
		private const float SurfaceTolerance = 0.35f;

		[SerializeField] private Renderer[] _roof;
		[SerializeField] private WallPart[] _walls;
		[SerializeField] private Rect _footprint;

		private bool _showsInterior;
		private WallView _view;
		private Vector3 _viewForward = Vector3.forward;

		public bool ShowsInterior => _showsInterior;

		public Rect Footprint => _footprint;

		public WallPart[] Walls => _walls;

		public Renderer[] Roof => _roof;

		public void Configure(Renderer[] roof, WallPart[] walls, Rect footprint)
		{
			_roof = roof;
			_walls = walls;
			_footprint = footprint;

			if (_showsInterior)
			{
				ShowInterior(_view, _viewForward);
			}
			else
			{
				ShowWhole();
			}
		}

		public void ShowWhole()
		{
			_showsInterior = false;
			SetEnabled(_roof, true);

			foreach (WallPart wall in _walls)
			{
				wall.SetLowered(false);
			}
		}

		public void ShowInterior(WallView view, Vector3 viewForward)
		{
			_showsInterior = true;
			_view = view;
			_viewForward = viewForward;
			SetEnabled(_roof, false);
			Vector3 localForward = transform.InverseTransformDirection(viewForward);

			foreach (WallPart wall in _walls)
			{
				wall.SetLowered(WallViewRules.IsLowered(view, wall.Outward, localForward, wall.IsLowered)
					&& (wall.SecondOutward == Vector3.zero
						|| WallViewRules.IsLowered(view, wall.SecondOutward, localForward, wall.IsLowered)));
			}
		}

		public bool IsSeeThrough(Vector3 surfacePoint)
		{
			if (!_showsInterior)
			{
				return false;
			}

			Vector3 local = transform.InverseTransformPoint(surfacePoint);
			Vector2 point = new Vector2(local.x, local.z);
			WallPart nearest = null;
			float nearestDistance = SurfaceTolerance;
			bool interiorLowered = false;

			foreach (WallPart wall in _walls)
			{
				interiorLowered |= wall.Outward == Vector3.zero && wall.IsLowered;

				if (wall.SecondOutward == Vector3.zero && DistanceTo(wall.Area, point) < nearestDistance)
				{
					nearest = wall;
					nearestDistance = DistanceTo(wall.Area, point);
				}
			}

			return nearest != null ? nearest.IsLowered : interiorLowered && _footprint.Contains(point);
		}

		private static float DistanceTo(Rect area, Vector2 point)
		{
			Vector2 closest = new Vector2(Mathf.Clamp(point.x, area.xMin, area.xMax), Mathf.Clamp(point.y, area.yMin, area.yMax));

			return Vector2.Distance(closest, point);
		}

		private static void SetEnabled(Renderer[] renderers, bool visible)
		{
			foreach (Renderer part in renderers)
			{
				part.enabled = visible;
			}
		}

		[Serializable]
		public sealed class WallPart
		{
			[SerializeField] private Vector3 _outward;
			[SerializeField] private Vector3 _secondOutward;
			[SerializeField] private Rect _area;
			[SerializeField] private Renderer[] _full;
			[SerializeField] private Renderer _stub;

			public WallPart(Vector3 outward, Vector3 secondOutward, Rect area, Renderer[] full, Renderer stub)
			{
				_outward = outward;
				_secondOutward = secondOutward;
				_area = area;
				_full = full;
				_stub = stub;
			}

			public Vector3 Outward => _outward;

			public Vector3 SecondOutward => _secondOutward;

			public Rect Area => _area;

			public Renderer[] Full => _full;

			public Renderer Stub => _stub;

			public bool IsLowered => _stub.enabled;

			public void SetLowered(bool lowered)
			{
				SetEnabled(_full, !lowered);
				_stub.enabled = lowered;
			}
		}
	}
}
