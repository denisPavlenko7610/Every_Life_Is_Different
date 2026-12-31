using System;
using System.Collections.Generic;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.Interaction;
using UnityEngine;
using RD.DependencyInjection;

namespace LifeSim.Presentation.Input
{
	[DisallowMultipleComponent]
	public sealed class WorldPointerInput : MonoBehaviour
	{
		private const float DragThreshold = 6f;
		private const int MaxHits = 32;

		[SerializeField] private Camera _camera;
		[SerializeField] private InteractionController _controller;
		[SerializeField] private InteractionHudView _hud;
		[SerializeField, Min(1f)] private float _maxRayDistance = 200f;

		private readonly Plane _ground = new Plane(Vector3.up, Vector3.zero);
		private readonly RaycastHit[] _hits = new RaycastHit[MaxHits];
		private IWorldCommands _commands;
		private Predicate<Vector3> _isSeeThrough;
		private IPointerBlocker _blocker;
		private WorldInputContext _input;
		private UiRouter _router;
		private Vector2 _pressPosition;
		private int _pressRevision;
		private bool _candidate;

		[Inject]
		public void Construct(IPointerBlocker blocker, WorldInputContext input, UiRouter router)
		{
			_blocker = blocker;
			_input = input;
			_router = router;
		}

		public void Bind(Camera viewCamera, IWorldCommands commands, InteractionHudView hud, Predicate<Vector3> isSeeThrough)
		{
			_camera = viewCamera;
			_commands = commands;
			_hud = hud;
			_isSeeThrough = isSeeThrough;
			_hud.BindCamera(_camera);
		}

		private void Start()
		{
			if (_commands != null || _controller == null)
			{

				return;
			}

			_commands = _controller;
			_hud.BindCamera(_camera);
		}

		private void OnDisable()
		{
			_candidate = false;

			if (_hud != null)
			{
				_hud.Hover(null);
			}
		}

		private void Update()
		{
			if (_input == null || _commands == null)
			{

				return;
			}

			_input.Sample();
			UpdateHover();

			if (_input.Cancel)
			{
				_candidate = false;
				_router.Back();

				return;
			}

			if (_input.LeftPressed)
			{
				_pressPosition = _input.Position;
				_pressRevision = _router.Revision;
				_candidate = _router.AllowsWorldClick && !OverUi(_pressPosition);
			}

			if (_candidate && (!_router.AllowsWorldClick || _pressRevision != _router.Revision
				|| (_input.Position - _pressPosition).sqrMagnitude > DragThreshold * DragThreshold))
			{
				_candidate = false;
			}

			if (_input.LeftReleased && _candidate && !OverUi(_input.Position))
			{
				HandleWorldClick(_input.Position);
			}

			if (!_input.LeftHeld || _input.LeftReleased)
			{
				_candidate = false;
			}
		}

		private bool OverUi(Vector2 position)
		{

			return _blocker.IsPointerOverUi(position.x, position.y);
		}

		private void UpdateHover()
		{
			bool canHover = _input.HasPointer && !_input.LeftHeld && _router.AllowsWorldClick && !OverUi(_input.Position);
			_hud.Hover(canHover ? PersonUnder(_camera.ScreenPointToRay(_input.Position)) : null);
		}

		private CharacterView PersonUnder(Ray ray)
		{
			int count = CastSorted(ray);

			for (int index = 0; index < count; index++)
			{
				Collider hit = _hits[index].collider;
				CharacterView person = hit.GetComponentInParent<CharacterView>();

				if (person != null)
				{
					return person;
				}

				if (hit.GetComponentInParent<InteractionPoint>() == null && !IsSeeThrough(_hits[index].point))
				{
					return null;
				}
			}

			return null;
		}

		private int CastSorted(Ray ray)
		{
			int count = Physics.RaycastNonAlloc(ray, _hits, _maxRayDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
			Array.Sort(_hits, 0, count, HitDistanceComparer.Instance);

			return count;
		}

		private bool IsSeeThrough(Vector3 point)
		{
			return _isSeeThrough != null && _isSeeThrough(point);
		}

		private void HandleWorldClick(Vector2 screenPosition)
		{
			_hud.HideMenu();
			Ray ray = _camera.ScreenPointToRay(screenPosition);

			CharacterView person = PersonUnder(ray);

			if (person != null && _commands.OpenPersonMenu(person, screenPosition))
			{
				return;
			}

			InteractionPoint point = PointUnder(ray);

			if (point != null)
			{
				_commands.OpenMenu(point, screenPosition);

				return;
			}

			if (_ground.Raycast(ray, out float distance))
			{
				_commands.RequestMove(ray.GetPoint(distance));
			}
		}

		private InteractionPoint PointUnder(Ray ray)
		{
			int count = CastSorted(ray);

			for (int index = 0; index < count; index++)
			{
				InteractionPoint point = _hits[index].collider.GetComponentInParent<InteractionPoint>();

				if (point != null)
				{

					return point;
				}

				bool isPerson = _hits[index].collider.GetComponentInParent<CharacterView>() != null;

				if (!isPerson && !IsSeeThrough(_hits[index].point))
				{

					return null;
				}
			}

			return null;
		}

		[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
		private sealed class HitDistanceComparer : IComparer<RaycastHit>
		{
			public static readonly HitDistanceComparer Instance = new HitDistanceComparer();

			public int Compare(RaycastHit left, RaycastHit right)
			{

				return left.distance.CompareTo(right.distance);
			}
		}
	}
}
