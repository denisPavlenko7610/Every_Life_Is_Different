using LifeSim.Application.Pointer;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;

namespace LifeSim.Presentation.Cameras
{
	[DisallowMultipleComponent]
	public sealed class PrototypeCameraController : MonoBehaviour
	{
		[SerializeField] private Camera _camera;
		[SerializeField] private PrototypeCameraSettings _settings = new PrototypeCameraSettings();

		private IPointerBlocker _blocker;
		private CameraPose _target;
		private CameraPose _current;
		private bool _ready;
		private bool _orbiting;

		public CameraPose Current => _current;

		public CameraPose Target => _target;

		public PrototypeCameraSettings Settings => _settings;

		public bool IsOrbiting => _orbiting;

		[Inject]
		public void Construct(IPointerBlocker blocker)
		{
			_blocker = blocker;
		}

		private void Awake()
		{
			Initialize();
		}

		private void Update()
		{
			if (!Initialize())
			{
				return;
			}

			float deltaTime = Time.unscaledDeltaTime;
			Keyboard keyboard = Keyboard.current;
			Mouse mouse = Mouse.current;

			if (keyboard != null)
			{
				ReadKeyboard(keyboard, deltaTime);
			}

			if (mouse != null)
			{
				ReadMouse(mouse);
			}

			_current = PrototypeCameraRules.Smooth(_current, _target, _settings.SmoothTime, deltaTime);
			ApplyCurrent();
		}

		public void ResetToHome(bool snap)
		{
			if (!Initialize())
			{
				return;
			}

			_target = _settings.HomePose;
			_orbiting = false;

			if (snap)
			{
				_current = _target;
				ApplyCurrent();
			}
		}

		public void Configure(Camera cameraComponent)
		{
			_camera = cameraComponent;
			_ready = false;
		}

		public void ZoomByNotches(float notches)
		{
			if (!Initialize())
			{
				return;
			}

			_target.OrthographicSize = PrototypeCameraRules.ZoomBy(_target.OrthographicSize, notches, _settings.ZoomSensitivity, _settings.MinOrthographicSize, _settings.MaxOrthographicSize);
		}

		public void PanBy(Vector2 input, float deltaTime)
		{
			if (!Initialize())
			{
				return;
			}

			Vector3 pivot = _target.Pivot + PrototypeCameraRules.PanDelta(_target.Yaw, input, _settings.PanSpeed, _target.OrthographicSize, deltaTime);
			_target.Pivot = PrototypeCameraRules.ClampPivot(pivot, _settings.PanLimits);
		}

		public void OrbitBy(Vector2 pointerDelta)
		{
			if (!Initialize())
			{
				return;
			}

			_target = PrototypeCameraRules.Orbit(_target, pointerDelta, _settings.OrbitDegreesPerPixel, _settings.MinPitch, _settings.MaxPitch);
		}

		private bool Initialize()
		{
			if (_ready)
			{
				return true;
			}

			if (_camera == null)
			{
				_camera = GetComponentInChildren<Camera>();
			}

			if (_camera == null)
			{
				Debug.LogError("PrototypeCameraController needs a child Camera.", this);

				return false;
			}

			if (!_settings.TryValidate(out string error))
			{
				Debug.LogError("PrototypeCameraController settings are invalid: " + error, this);

				return false;
			}

			_camera.orthographic = true;
			_camera.nearClipPlane = _settings.NearClipPlane;
			_camera.farClipPlane = _settings.FarClipPlane;
			_target = _settings.HomePose;
			_current = _target;
			_orbiting = false;
			_ready = true;
			ApplyCurrent();

			return true;
		}

		private void ReadKeyboard(Keyboard keyboard, float deltaTime)
		{
			if (keyboard.homeKey.wasPressedThisFrame)
			{
				ResetToHome(false);
			}

			Vector2 input = Vector2.zero;
			input.x += keyboard.dKey.isPressed ? 1f : 0f;
			input.x -= keyboard.aKey.isPressed ? 1f : 0f;
			input.y += keyboard.wKey.isPressed ? 1f : 0f;
			input.y -= keyboard.sKey.isPressed ? 1f : 0f;

			if (input != Vector2.zero)
			{
				PanBy(input, deltaTime);
			}
		}

		private void ReadMouse(Mouse mouse)
		{
			Vector2 pointer = mouse.position.ReadValue();
			bool overUi = _blocker != null && _blocker.IsPointerOverUi(pointer.x, pointer.y);

			if (mouse.rightButton.wasPressedThisFrame && !overUi)
			{
				_orbiting = true;
			}

			if (!mouse.rightButton.isPressed)
			{
				_orbiting = false;
			}

			if (_orbiting)
			{
				OrbitBy(mouse.delta.ReadValue());
			}

			float scroll = mouse.scroll.ReadValue().y;

			if (scroll != 0f && !overUi)
			{
				ZoomByNotches(PrototypeCameraRules.ScrollToNotches(scroll, _settings.RawScrollUnitsPerNotch));
			}
		}

		private void ApplyCurrent()
		{
			transform.SetPositionAndRotation(_current.Pivot, Quaternion.Euler(_current.Pitch, _current.Yaw, 0f));
			_camera.transform.SetLocalPositionAndRotation(new Vector3(0f, 0f, -_settings.CameraDistance), Quaternion.identity);
			_camera.orthographicSize = _current.OrthographicSize;
		}
	}
}
