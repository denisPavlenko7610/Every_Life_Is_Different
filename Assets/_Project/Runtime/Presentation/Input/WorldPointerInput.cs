using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

namespace LifeSim.Presentation.Input
{
	[DisallowMultipleComponent]
	public sealed class WorldPointerInput : MonoBehaviour
	{
		[SerializeField] private Camera _camera;
		[SerializeField] private InteractionController _controller;
		[SerializeField] private InteractionHudView _hud;
		[SerializeField, Min(1f)] private float _maxRayDistance = 200f;

		private IPointerBlocker _blocker;
		private readonly Plane _ground = new Plane(Vector3.up, Vector3.zero);

		[Inject]
		public void Construct(IPointerBlocker blocker)
		{
			_blocker = blocker;
		}

		private void Update()
		{
			Keyboard keyboard = Keyboard.current;

			if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && _hud.IsMenuOpen)
			{
				_hud.HideMenu();
			}

			Mouse mouse = Mouse.current;

			if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
			{
				return;
			}

			Vector2 position = mouse.position.ReadValue();

			if (_blocker != null && _blocker.IsPointerOverUi(position.x, position.y))
			{
				return;
			}

			HandleWorldClick(position);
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
