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

		[SerializeField] private Camera _camera;
		[SerializeField] private InteractionController _controller;
		[SerializeField] private InteractionHudView _hud;
		[SerializeField, Min(1f)] private float _maxRayDistance = 200f;

		private readonly Plane _ground = new Plane(Vector3.up, Vector3.zero);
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

		private void Start()
		{
			_hud.BindCamera(_camera);
		}

		private void OnDisable()
		{
			_candidate = false;
		}

		private void Update()
		{
			if (_input == null)
			{
				return;
			}

			_input.Sample();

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

		private void HandleWorldClick(Vector2 screenPosition)
		{
			_hud.HideMenu();
			Ray ray = _camera.ScreenPointToRay(screenPosition);

			if (Physics.Raycast(ray, out RaycastHit hit, _maxRayDistance))
			{
				InteractionPoint point = hit.collider.GetComponentInParent<InteractionPoint>();

				if (point != null)
				{
					_controller.OpenMenu(point, screenPosition);

					return;
				}
			}

			if (_ground.Raycast(ray, out float distance))
			{
				_controller.RequestMove(ray.GetPoint(distance));
			}
		}
	}
}
