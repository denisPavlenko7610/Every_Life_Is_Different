using System;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.HUD;
using LifeSim.Presentation.UI.Notifications;
using LifeSim.Presentation.UI.Settings;
using UnityEngine;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.Presentation.UI.Interaction
{
	[RequireComponent(typeof(UIDocument))]
	[DisallowMultipleComponent]
	public sealed class InteractionHudView : MonoBehaviour
	{
		[SerializeField] private UIDocument _document;
		[SerializeField, Min(0.5f)] private float _toastSeconds = 3f;
		[SerializeField, Min(0f)] private float _noticeCooldownSeconds = 2f;
		[SerializeField, Min(0)] private long _confirmFromMinorUnits = 5000;

		private readonly WorldPanelProjector _projector = new WorldPanelProjector();
		private readonly NoticePresenter _notices = new NoticePresenter();
		private ContextMenuPresenter _menu;
		private ActionStatusPresenter _status;
		private ActorOverlayPresenter _actorOverlay;
		private TextService _text;
		private ActionService _service;
		private GameSession _session;

		public event Action<InteractionPoint, ActionDefinitionAsset> ActionChosen
		{
			add => Menu.ActionChosen += value;
			remove => Menu.ActionChosen -= value;
		}

		public event Action<ActionCommand> CommandChosen
		{
			add => Menu.CommandChosen += value;
			remove => Menu.CommandChosen -= value;
		}

		public event Action MenuClosed
		{
			add => Menu.Closed += value;
			remove => Menu.Closed -= value;
		}

		public bool IsMenuOpen => Menu.IsOpen;

		public bool IsStatusVisible => Status.IsVisible;

		public string StatusTextValue => Status.Text;

		public string ToastTextValue => _notices.NewestText;

		public NoticeQueue Notices => _notices.Queue;

		public ActorCrystal ActorCrystal => ActorOverlay.Crystal;

		public Transform ControlledActorView => ActorOverlay.ControlledActorView;

		public string HoverTextValue => ActorOverlay.HoverText;

		private ContextMenuPresenter Menu => _menu ??= new ContextMenuPresenter(_projector);

		private ActionStatusPresenter Status => _status ??= new ActionStatusPresenter(_notices);

		private ActorOverlayPresenter ActorOverlay => _actorOverlay ??= new ActorOverlayPresenter(_projector);

		[Inject]
		public void Construct(TextService text, ActionService service, GameDataCatalog catalog, GameSession session, UiRouter router, PlayerActionQueue playerActions, GameSettings settings)
		{
			Menu.Bind(text, service, catalog, session, router, _confirmFromMinorUnits);
			Unsubscribe();
			_text = text;
			_service = service;
			_session = session;
			_text.LanguageChanged += OnLanguageChanged;
			_service.ExecutionChanged += OnExecutionChanged;
			_service.SocialActionResolved += OnSocialActionResolved;
			_session.ControlledActorChanged += OnControlledActorChanged;
			Status.Bind(text, service, session, playerActions);
			ActorOverlay.Bind(text, session, settings);
			Status.ApplyTexts();
			_notices.Bind(text, settings);
			EnsureNoticeView();
		}

		private void OnEnable()
		{
			if (_document == null)
			{
				_document = GetComponent<UIDocument>();
			}

			VisualElement root = _document.rootVisualElement;
			_projector.Root = root;
			Menu.Attach(root);
			Status.Attach(root);
			_notices.Attach(root.Q<VisualElement>("notice-stack"));
			EnsureNoticeView();
			ActorOverlay.Attach(root.Q<VisualElement>("actor-crystal-style"), root.Q<VisualElement>("overlay-layer"));
			Status.ApplyTexts();

			if (_session != null)
			{
				OnControlledActorChanged(_session.ControlledActorId);
			}
		}

		private void OnDisable()
		{
			Status.Detach();
			_notices.DisposeView();
			ActorOverlay.Detach();
			HideMenu();
		}

		private void OnDestroy()
		{
			Menu.Unbind();
			Unsubscribe();
		}

		private void Update()
		{
			Status.Tick();
			_notices.Tick();
		}

		private void LateUpdate()
		{
			ActorOverlay.Refresh();
			Menu.FollowTarget();
		}

		public void BindCamera(Camera worldCamera)
		{
			_projector.Camera = worldCamera;
		}

		public void BindActor(string actorId, Transform actor)
		{
			ActorOverlay.BindActor(actorId, actor);
		}

		public void UnbindActor(Transform actor)
		{
			ActorOverlay.UnbindActor(actor);
		}

		public void Hover(CharacterView view)
		{
			ActorOverlay.Hover(view);
		}

		public void ShowMenu(InteractionPoint point, Vector2 screenPosition, Func<InteractionPoint, ActionDefinitionAsset, ActionAvailability> availability)
		{
			Menu.Show(point, screenPosition, availability);
		}

		public void ShowPersonMenu(CharacterView person, Vector2 screenPosition)
		{
			Menu.ShowPerson(person, screenPosition);
		}

		public void ShowCharacterMenu(string characterName, Vector2 screenPosition)
		{
			Menu.ShowCharacter(characterName, screenPosition);
		}

		public void HideMenu()
		{
			Menu.Hide();
		}

		public void ShowFailure(ActionFailure failure, string factId = null)
		{
			_notices.PostFailure(failure, factId);
		}

		public void Notify(Notice notice)
		{
			_notices.Post(notice);
		}

		private void EnsureNoticeView()
		{
			_notices.EnsureView(_toastSeconds, _noticeCooldownSeconds, isActiveAndEnabled);
		}

		private void Unsubscribe()
		{
			if (_text != null)
			{
				_text.LanguageChanged -= OnLanguageChanged;
			}

			if (_service != null)
			{
				_service.ExecutionChanged -= OnExecutionChanged;
				_service.SocialActionResolved -= OnSocialActionResolved;
			}

			if (_session != null)
			{
				_session.ControlledActorChanged -= OnControlledActorChanged;
			}
		}

		private void OnLanguageChanged(string language)
		{
			Status.ApplyTexts();
			Status.Refresh();
			Menu.RefreshTexts();
		}

		private void OnControlledActorChanged(string actorId)
		{
			if (!Status.IsAttached)
			{
				return;
			}

			HideMenu();
			_notices.Clear();
			Status.Reset(actorId);
		}

		private void OnSocialActionResolved(SocialActionResult result)
		{
			Status.OnSocialActionResolved(result);
		}

		private void OnExecutionChanged(ActionExecution execution)
		{
			Menu.RefreshAvailability();
			Status.OnExecutionChanged(execution);
		}
	}
}
