using LifeSim.Presentation.Input;
using UnityEngine;
using LifeSim.Presentation.UI.Common;
using RD.DependencyInjection;

namespace LifeSim.Presentation.Cameras
{
	[DisallowMultipleComponent]
	public sealed class PrototypeCameraController : MonoBehaviour
	{
		[SerializeField] private Camera _camera;
		[SerializeField] private PrototypeCameraSettings _settings = new PrototypeCameraSettings();
		[SerializeField] private Transform _homeTarget;
		[SerializeField] private bool _smoothMotion = true;

		private const float TownPitch = 72f;
		private const float TownPadding = 1.08f;
		private const float LotMinimumSize = 12f;
		private const float CharacterFocusHeight = 0.9f;
		private CameraPose _preOverview;
		private float _lastAspect;
		private bool _overview;
		private bool _dragging;

		private UiToolkitPointerBlocker _blocker;
		private UiRouter _router;
		private WorldInputContext _input = new WorldInputContext();
		private CameraPose _target;
		private CameraPose _current;
		private bool _ready;
		private bool _orbiting;
		private Transform _followTarget;

		public event System.Action UserMoved;

		public Camera ViewCamera => _camera;

		public CameraPose Current => _current;

		public CameraPose Target => _target;

		public PrototypeCameraSettings Settings => _settings;

		public bool IsTownOverview => _overview;

		public bool IsFollowing => _followTarget != null;

		public bool SmoothMotion
		{
			get => _smoothMotion;
			set => _smoothMotion = value;
		}

		[Inject]
		public void Construct(UiToolkitPointerBlocker blocker, WorldInputContext input, UiRouter router)
		{
			_blocker = blocker;
			_input = input;
			_router = router;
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
			_input.Sample();

			if (_overview && _router != null && !_router.Contains(UiRoute.Map))
			{
				ExitTownOverview();
			}

			if (_settings.IsTownRig && !Mathf.Approximately(_lastAspect, _camera.aspect))
			{
				_lastAspect = _camera.aspect;

				if (_overview)
				{
					FitTown();
				}

				ConstrainTarget();
			}

			if (_input.Cancel && _overview && _router == null)
			{
				ExitTownOverview();
			}

			if ((_router == null || _router.AllowsCamera) && !_input.Cancel)
			{
				if (_blocker == null || !_blocker.IsTextInputFocused)
				{
					ReadKeyboard(deltaTime);
				}

				ReadPointer();
			}
			else
			{
				ResetDrag();
			}

			if (_followTarget != null && _router != null && (_router.Contains(UiRoute.Map) || _router.Contains(UiRoute.Build)))
			{
				StopFollowing();
			}

			if (_followTarget != null)
			{
				_target.Pivot = _followTarget.position + Vector3.up * CharacterFocusHeight;
				ConstrainTarget();
			}

			_current = PrototypeCameraRules.Smooth(_current, _target, _smoothMotion ? _settings.SmoothTime : 0f, deltaTime);
			ApplyCurrent();
		}

		public void ResetToHome(bool snap)
		{
			if (!Initialize())
			{

				return;
			}

			StopFollowing();
			EndOverview();
			_target = _settings.HomePose;

			if (_homeTarget != null)
			{
				_target.Pivot = _homeTarget.position;
			}

			ConstrainTarget();
			ResetDrag();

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

		public void Configure(Camera cameraComponent, PrototypeCameraSettings settings, Transform homeTarget)
		{
			_settings = settings;
			_homeTarget = homeTarget;
			Configure(cameraComponent);
		}

		public void BindHomeTarget(Transform target)
		{
			_homeTarget = target;
		}

		public void FocusOn(Vector3 position)
		{
			if (!Initialize())
			{

				return;
			}

			ResetToHome(false);
			_target.Pivot = position;
			ConstrainTarget();
		}

		public void MoveTo(CameraPose pose)
		{
			if (!Initialize())
			{

				return;
			}

			StopFollowing();
			EndOverview();
			_target = pose;
			ConstrainTarget();
			ResetDrag();
		}

		public void FocusCharacter(Vector3 feet)
		{
			FocusOn(feet + Vector3.up * CharacterFocusHeight);
		}

		public void FollowCharacter(Transform target)
		{
			if (target == null || !Initialize())
			{
				return;
			}

			FocusCharacter(target.position);
			_followTarget = target;
		}

		public void StopFollowing()
		{
			_followTarget = null;
		}

		public void FocusLot(Bounds lot)
		{
			if (!Initialize())
			{

				return;
			}

			StopFollowing();
			EndOverview();
			_target.Pitch = _settings.HomePitch;
			_target.Pivot = lot.center;
			_target.ViewSize = Mathf.Max(LotMinimumSize,
				PrototypeCameraRules.FitSize(lot, _target.Yaw, _target.Pitch, _settings.FieldOfView, _camera.aspect, TownPadding));
			ConstrainTarget();
		}

		public void ToggleTownOverview()
		{
			if (!Initialize() || !_settings.IsTownRig)
			{

				return;
			}

			StopFollowing();

			if (_overview)
			{
				ExitTownOverview();

				return;
			}

			if (_router != null && !_router.Open(UiRoute.Map))
			{

				return;
			}

			_preOverview = _target;
			_overview = true;
			_target.Pitch = TownPitch;
			FitTown();
			ResetDrag();
		}

		private void ExitTownOverview()
		{
			EndOverview();
			_target = _preOverview;
			ConstrainTarget();
			ResetDrag();
		}

		private void EndOverview()
		{
			if (_overview)
			{
				_overview = false;
				_router?.Close(UiRoute.Map);
			}
		}

		private void FitTown()
		{
			_target.Pivot = _settings.PanLimits.center;
			_target.ViewSize = PrototypeCameraRules.FitSize(_settings.PanLimits, _target.Yaw, _target.Pitch,
				_settings.FieldOfView, _camera.aspect, TownPadding);
		}

		public void ZoomByNotches(float notches)
		{
			if (!Initialize())
			{

				return;
			}

			ZoomAt(notches, Vector2.zero);
			UserMoved?.Invoke();
		}

		public void ZoomAt(float notches, Vector2 centeredViewport)
		{
			if (!Initialize() || _overview)
			{

				return;
			}

			StopFollowing();

			Vector3 before = _settings.IsTownRig ? PrototypeCameraRules.GroundOffset(_target, _settings.FieldOfView, _camera.aspect, centeredViewport) : Vector3.zero;
			_target.ViewSize = PrototypeCameraRules.ZoomBy(_target.ViewSize, notches,
				_settings.ZoomSensitivity, _settings.MinViewSize, MaxSize());

			if (_settings.IsTownRig)
			{
				_target.Pivot += before - PrototypeCameraRules.GroundOffset(_target, _settings.FieldOfView, _camera.aspect, centeredViewport);
				ConstrainTarget();
			}
		}

		public void PanBy(Vector2 input, float deltaTime)
		{
			if (!Initialize())
			{

				return;
			}

			StopFollowing();

			if (!_overview)
			{
				_target.Pivot += PrototypeCameraRules.PanDelta(_target.Yaw, input, _settings.PanSpeed, _target.ViewSize, deltaTime);
				ConstrainTarget();
			}
		}

		public void OrbitBy(Vector2 pointerDelta)
		{
			if (!Initialize())
			{

				return;
			}

			StopFollowing();

			_target = PrototypeCameraRules.Orbit(_target, pointerDelta, _settings.OrbitDegreesPerPixel, _settings.MinPitch, _settings.MaxPitch);

			if (_overview)
			{
				FitTown();
			}

			ConstrainTarget();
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

			_camera.orthographic = false;
			_camera.fieldOfView = _settings.FieldOfView;
			_target = _settings.HomePose;
			_lastAspect = _camera.aspect;
			ConstrainTarget();
			_current = _target;
			ResetDrag();
			_ready = true;
			ApplyCurrent();

			return true;
		}

		private void ReadKeyboard(float deltaTime)
		{
			if (_input.Home)
			{
				ResetToHome(false);
			}

			if (_input.Map)
			{
				ToggleTownOverview();
			}

			if (_input.Pan != Vector2.zero)
			{
				PanBy(_input.Pan, deltaTime);
				UserMoved?.Invoke();
			}
		}

		private void ReadPointer()
		{
			Vector2 position = _input.Position;
			bool overUi = _blocker != null && _blocker.IsPointerOverUi(position.x, position.y);

			if (!_input.RightHeld || overUi || _input.LeftHeld)
			{
				_orbiting = false;
			}
			else if (_input.RightPressed)
			{
				_orbiting = true;
			}

			if (_orbiting)
			{
				OrbitBy(_input.Delta);

				if (_input.Delta != Vector2.zero)
				{
					UserMoved?.Invoke();
				}
			}

			if (!_input.MiddleHeld || overUi || _input.LeftHeld || _input.RightHeld)
			{
				_dragging = false;
			}
			else if (_input.MiddlePressed)
			{
				_dragging = _settings.IsTownRig && !_overview;
			}

			if (_dragging)
			{
				Vector2 pixelSize = _camera.pixelRect.size;
				Vector2 delta = new Vector2(_input.Delta.x / pixelSize.x, _input.Delta.y / pixelSize.y) * 2f;

				if (_input.Delta != Vector2.zero)
				{
					StopFollowing();
				}

				_target.Pivot -= PrototypeCameraRules.GroundOffset(_target, _settings.FieldOfView, _camera.aspect, delta);
				ConstrainTarget();

				if (_input.Delta != Vector2.zero)
				{
					UserMoved?.Invoke();
				}
			}

			if (_input.Scroll != 0f && !overUi && !_input.LeftHeld && !_input.MiddleHeld)
			{
				Vector2 viewport = _camera.ScreenToViewportPoint(position);
				ZoomAt(PrototypeCameraRules.ScrollToNotches(_input.Scroll, _settings.RawScrollUnitsPerNotch), viewport * 2f - Vector2.one);
				UserMoved?.Invoke();
			}
		}

		private void OnApplicationFocus(bool focused)
		{
			if (!focused)
			{
				ResetDrag();
			}
		}

		private void OnDisable()
		{
			ResetDrag();
		}

		private void ResetDrag()
		{
			_orbiting = false;
			_dragging = false;
		}

		private float MaxSize()
		{
			return !_settings.IsTownRig ? _settings.MaxViewSize : Mathf.Max(_settings.MaxViewSize,
				PrototypeCameraRules.FitSize(_settings.PanLimits, _target.Yaw, _target.Pitch, _settings.FieldOfView, _camera.aspect, TownPadding));
		}

		private void ConstrainTarget()
		{
			_target.ViewSize = Mathf.Clamp(_target.ViewSize, _settings.MinViewSize, MaxSize());
			_target.Pivot = _settings.IsTownRig
				? PrototypeCameraRules.ClampTownPivot(_target, _settings.PanLimits, _camera.aspect)
				: PrototypeCameraRules.ClampPivot(_target.Pivot, _settings.PanLimits);
		}

		private void ApplyCurrent()
		{
			transform.SetPositionAndRotation(_current.Pivot, Quaternion.Euler(_current.Pitch, _current.Yaw, 0f));
			float distance = PrototypeCameraRules.Distance(_current.ViewSize, _settings.FieldOfView);
			_camera.transform.SetLocalPositionAndRotation(Vector3.back * distance, Quaternion.identity);
			_camera.nearClipPlane = PrototypeCameraRules.NearClip(distance, _settings.NearClipPlane);
			_camera.farClipPlane = distance + _settings.FarClipMargin;
		}
	}
}
