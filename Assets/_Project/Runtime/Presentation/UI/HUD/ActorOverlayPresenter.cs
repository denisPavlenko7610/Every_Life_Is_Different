using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.HUD
{
	public sealed class ActorOverlayPresenter
	{
		private const float HoverLiftMeters = 0.35f;

		private readonly WorldPanelProjector _projector;
		private TextService _text;
		private GameSession _session;
		private GameSettings _settings;
		private Transform _markerHead;
		private ActorHoverView _hover;
		private CharacterView _hovered;
		private Transform _hoveredHead;
		private Transform _actor;
		private string _actorId;

		public ActorOverlayPresenter(WorldPanelProjector projector)
		{
			_projector = projector;
		}

		public ActorCrystal Crystal { get; private set; }

		public Transform ControlledActorView => _actor != null && _session != null && _session.ControlledActorId == _actorId ? _actor : null;

		public string HoverText => _hover?.Text;

		public void Bind(TextService text, GameSession session, GameSettings settings)
		{
			_text = text;
			_session = session;
			_settings = settings;
		}

		public void Attach(VisualElement crystalStyle, VisualElement overlayLayer)
		{
			Crystal = new ActorCrystal(crystalStyle);
			_hover = new ActorHoverView(overlayLayer);
		}

		public void Detach()
		{
			Crystal?.Dispose();
			Crystal = null;
			_hover?.Dispose();
			_hover = null;
			_hovered = null;
		}

		public void BindActor(string actorId, Transform actor)
		{
			_actorId = actorId;
			_actor = actor;
			_markerHead = actor != null ? CharacterBones.FindHead(actor) : null;
		}

		public void UnbindActor(Transform actor)
		{
			if (_actor != actor)
			{
				return;
			}

			_actor = null;
			_actorId = null;
			_markerHead = null;
			Crystal?.Hide();
		}

		public void Hover(CharacterView view)
		{
			if (_hovered == view)
			{
				return;
			}

			_hovered = view;
			_hoveredHead = view != null ? CharacterBones.FindHead(view.transform) : null;
		}

		public void Refresh()
		{
			UpdateCrystal();
			UpdateHover();
		}

		private void UpdateHover()
		{
			if (_hover == null)
			{
				return;
			}

			if (_hovered == null || !_hovered.isActiveAndEnabled || _hoveredHead == null || _session == null
				|| _hovered.ActorId == _session.ControlledActorId
				|| !_projector.TryProject(_hoveredHead.position + Vector3.up * HoverLiftMeters, out Vector2 anchor))
			{
				_hover.Hide();

				return;
			}

			_hover.Show(_text, _session, _hovered.Character, anchor);
		}

		private void UpdateCrystal()
		{
			if (Crystal == null)
			{
				return;
			}

			Camera camera = _projector.Camera;

			if (camera == null || _markerHead == null || ControlledActorView == null)
			{
				Crystal.Hide();

				return;
			}

			Vector3 head = _markerHead.position;
			float panelHeight = _projector.Root.layout.height;

			if (float.IsNaN(panelHeight) || panelHeight <= 0f)
			{
				return;
			}

			float depth = Mathf.Max(camera.nearClipPlane, Vector3.Dot(head - camera.transform.position, camera.transform.forward));
			float visibleHeight = camera.orthographic
				? camera.orthographicSize * 2f
				: 2f * depth * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
			float radius = ActorMarkerRules.WorldRadius(visibleHeight / panelHeight);
			float pitch = Mathf.Abs(Mathf.DeltaAngle(0f, camera.transform.eulerAngles.x));
			Vector3 position = head + Vector3.up * ActorMarkerRules.Lift(radius, pitch);
			bool isAsleep = _session.Actions.IsPerforming(_actorId, ActionService.SleepActionId);
			ActorMarkerState state = ActorMarkerRules.StateOf(_session.Characters.Get(_actorId).Needs, isAsleep);
			Crystal.Show(state, position, camera.transform.rotation, radius, Time.unscaledTime, Time.unscaledDeltaTime, _settings != null && _settings.ReducedMotion);
		}
	}
}
