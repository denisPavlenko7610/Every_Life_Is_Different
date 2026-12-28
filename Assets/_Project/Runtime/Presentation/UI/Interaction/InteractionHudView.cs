using System;
using System.Collections.Generic;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Kitchen;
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
		private const string HiddenClass = "hidden";
		private const string MenuLeftClass = "menu--left";
		private const string ConfirmEntryClass = "menu__entry--confirm";
		private const float MenuMarginPixels = 12f;
		private const float MenuGapPixels = 88f;
		private const float MinimumMenuWidth = 220f;
		private const float MinimumMenuHeight = 80f;
		private const string StatusApproachKey = "status.approach";
		private const string ActionDoneKey = "notice.action_done";
		private const string ActionArgumentName = "action";
		private const string CancelKey = "common.cancel";
		private const string ConfirmKey = "common.confirm";
		private const string NoneKey = "common.none";
		private const string DurationKey = "menu.duration";
		private const string CostKey = "menu.cost";
		private const string MinutesKey = "time.duration.minutes";
		private const string HoursKey = "time.duration.hours";
		private const string HoursMinutesKey = "time.duration.hours_minutes";
		private const string DurationArgument = "duration";
		private const string AmountArgument = "amount";
		private const string MinutesArgument = "minutes";
		private const string HoursArgument = "hours";
		private const string InStockKey = "kitchen.in_stock";
		private const string CountArgument = "number";
		private const string FoodTextPrefix = "food";
		private const string RecipeTextPrefix = "recipe";
		private const string PickerClass = "menu__picker";
		private const string MetaClass = "menu__meta";
		private const string MetaSeparator = "  ";
		private const string IngredientSeparator = ", ";
		private const long RefreshMilliseconds = 250;
		private const float TargetMarkerRadiusMeters = 0.9f;
		private const float HoverLiftMeters = 0.35f;

		[SerializeField] private UIDocument _document;
		[SerializeField, Min(0.5f)] private float _toastSeconds = 3f;
		[SerializeField, Min(0f)] private float _noticeCooldownSeconds = 2f;
		[SerializeField, Min(0)] private long _confirmFromMinorUnits = 5000;

		private TextService _text;
		private ActionService _service;
		private GameSession _session;
		private PlayerActionQueue _playerActions;
		private GameDataCatalog _catalog;
		private VisualElement _menu;
		private Label _menuTitle;
		private VisualElement _menuActions;
		private VisualElement _status;
		private VisualElement _statusIcon;
		private Label _statusText;
		private Label _statusTarget;
		private Label _statusStage;
		private VisualElement _statusFill;
		private Button _statusCancel;
		private Action _cancelExecution;
		private NoticeQueue _notices;
		private GameSettings _settings;
		private NoticeStackView _noticeView;
		private VisualElement _noticeStack;
		private ActionExecution _tracked;
		private Vector2 _menuPanelPosition;
		private InteractionPoint _menuPoint;
		private Func<InteractionPoint, ActionDefinitionAsset, ActionAvailability> _menuAvailability;
		private Vector2 _menuSize;
		private UiRouter _router;
		private ActionDefinitionAsset _confirmation;
		private Camera _camera;
		private Vector2 _menuAnchorOffset;
		private ActionDefinitionAsset _choiceAction;
		private KitchenMenu _kitchenMenu;
		private bool _menuHasTarget;
		private IVisualElementScheduledItem _menuRefresh;
		private VisualElement _targetMarker;
		private ActorCrystal _actorCrystal;
		private Transform _markerHead;
		private ActorHoverView _actorHover;
		private CharacterView _hovered;
		private Transform _hoveredHead;
		private Transform _ringActor;
		private string _ringActorId;

		public event Action<InteractionPoint, ActionDefinitionAsset> ActionChosen;

		public event Action<ActionCommand> CommandChosen;

		public event Action MenuClosed;

		public bool IsMenuOpen => _menu != null && !_menu.ClassListContains(HiddenClass);

		public bool IsStatusVisible => _status != null && !_status.ClassListContains(HiddenClass);

		public string StatusTextValue => _statusText?.text;

		public string ToastTextValue => _noticeView?.NewestText;

		public NoticeQueue Notices => _notices;

		public ActorCrystal ActorCrystal => _actorCrystal;

		public Transform ControlledActorView => _ringActor != null && _session != null && _session.ControlledActorId == _ringActorId ? _ringActor : null;

		public string HoverTextValue => _actorHover?.Text;

		private static double Now => Time.unscaledTimeAsDouble;

		[Inject]
		public void Construct(TextService text, ActionService service, GameDataCatalog catalog, GameSession session, UiRouter router, PlayerActionQueue playerActions, GameSettings settings)
		{
			_settings = settings;
			if (_router != null)
			{
				_router.Changed -= OnRouteChanged;
			}

			_router = router;
			_router.Changed += OnRouteChanged;
			_catalog = catalog;
			_playerActions = playerActions;
			if (_text != null)
			{
				_text.LanguageChanged -= OnLanguageChanged;
			}

			_text = text;
			_text.LanguageChanged += OnLanguageChanged;

			if (_service != null)
			{
				_service.ExecutionChanged -= OnExecutionChanged;
			}

			_service = service;
			_service.ExecutionChanged += OnExecutionChanged;

			if (_session != null)
			{
				_session.ControlledActorChanged -= OnControlledActorChanged;
			}

			_session = session;
			_session.ControlledActorChanged += OnControlledActorChanged;
			_kitchenMenu = new KitchenMenu(session);
			ApplyStaticTexts();
			_noticeView?.Dispose();
			_noticeView = null;
			EnsureNoticeView();
		}

		private void OnEnable()
		{
			if (_document == null)
			{
				_document = GetComponent<UIDocument>();
			}

			VisualElement root = _document.rootVisualElement;
			_menu = root.Q<VisualElement>("menu");
			_menuTitle = root.Q<Label>("menu-title");
			_menuActions = root.Q<VisualElement>("menu-actions");
			_status = root.Q<VisualElement>("status");
			_statusText = root.Q<Label>("status-text");
			VisualElement statusIconHost = root.Q<VisualElement>("status-icon");
			statusIconHost.Clear();
			_statusIcon = ActionIcon.Create();
			statusIconHost.Add(_statusIcon);
			_statusTarget = root.Q<Label>("status-target");
			_statusStage = root.Q<Label>("status-stage");
			_statusFill = root.Q<VisualElement>("status-fill");
			_statusCancel = root.Q<Button>("status-cancel");
			_noticeStack = root.Q<VisualElement>("notice-stack");
			EnsureNoticeView();
			_targetMarker = root.Q<VisualElement>("target-marker");
			_actorCrystal = new ActorCrystal(root.Q<VisualElement>("actor-crystal-style"));
			_actorHover = new ActorHoverView(root.Q<VisualElement>("overlay-layer"));
			ApplyStaticTexts();

			if (_session != null)
			{
				OnControlledActorChanged(_session.ControlledActorId);
			}
		}

		private void OnDisable()
		{
			UnbindCancel();

			_noticeView?.Dispose();
			_noticeView = null;
			_actorCrystal?.Dispose();
			_actorCrystal = null;
			_actorHover?.Dispose();
			_actorHover = null;
			_hovered = null;
			HideMenu();
		}

		private void OnDestroy()
		{
			if (_router != null)
			{
				_router.Changed -= OnRouteChanged;
			}

			if (_text != null)
			{
				_text.LanguageChanged -= OnLanguageChanged;
			}

			if (_service != null)
			{
				_service.ExecutionChanged -= OnExecutionChanged;
			}

			if (_session != null)
			{
				_session.ControlledActorChanged -= OnControlledActorChanged;
			}
		}

		private void Update()
		{
			if (_tracked != null && IsStatusVisible)
			{
				_statusFill.style.width = Length.Percent(_tracked.PerformProgress * 100f);
			}

			_notices?.Tick(Now);
		}

		private void LateUpdate()
		{
			UpdateActorCrystal();
			UpdateActorHover();

			if (!IsMenuOpen || !_menuHasTarget)
			{
				return;
			}

			if (_menuPoint == null || !_menuPoint.isActiveAndEnabled)
			{
				HideMenu();

				return;
			}

			if (_camera == null)
			{
				return;
			}

			Vector3 anchor = _menuPoint.transform.position;

			if (!TryProject(anchor, out Vector2 panelAnchor))
			{
				HideMenu();

				return;
			}

			Vector2 position = panelAnchor + _menuAnchorOffset;

			if (position != _menuPanelPosition)
			{
				_menuPanelPosition = position;
				PositionMenu();
			}

			PlaceMarker(_targetMarker, anchor, TargetMarkerRadiusMeters);
		}

		public void BindCamera(Camera worldCamera)
		{
			_camera = worldCamera;
		}

		public void BindActor(string actorId, Transform actor)
		{
			_ringActorId = actorId;
			_ringActor = actor;
			_markerHead = actor != null ? CharacterBones.FindHead(actor) : null;
		}

		public void UnbindActor(Transform actor)
		{
			if (_ringActor != actor)
			{
				return;
			}

			_ringActor = null;
			_ringActorId = null;
			_markerHead = null;
			_actorCrystal?.Hide();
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

		private void UpdateActorHover()
		{
			if (_actorHover == null)
			{
				return;
			}

			if (_hovered == null || !_hovered.isActiveAndEnabled || _hoveredHead == null || _session == null
				|| _hovered.ActorId == _session.ControlledActorId
				|| !TryProject(_hoveredHead.position + Vector3.up * HoverLiftMeters, out Vector2 anchor))
			{
				_actorHover.Hide();

				return;
			}

			_actorHover.Show(_text, _session, _hovered.Character, anchor);
		}

		private void UpdateActorCrystal()
		{
			if (_actorCrystal == null)
			{
				return;
			}

			if (_camera == null || _markerHead == null || ControlledActorView == null)
			{
				_actorCrystal.Hide();

				return;
			}

			Vector3 head = _markerHead.position;
			float panelHeight = _document.rootVisualElement.layout.height;

			if (float.IsNaN(panelHeight) || panelHeight <= 0f)
			{
				return;
			}

			float depth = Mathf.Max(_camera.nearClipPlane, Vector3.Dot(head - _camera.transform.position, _camera.transform.forward));
			float visibleHeight = _camera.orthographic
				? _camera.orthographicSize * 2f
				: 2f * depth * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
			float radius = ActorMarkerRules.WorldRadius(visibleHeight / panelHeight);
			float pitch = Mathf.Abs(Mathf.DeltaAngle(0f, _camera.transform.eulerAngles.x));
			Vector3 position = head + Vector3.up * ActorMarkerRules.Lift(radius, pitch);
			bool isAsleep = _session.Actions.IsPerforming(_ringActorId, ActionService.SleepActionId);
			ActorMarkerState state = ActorMarkerRules.StateOf(_session.Characters.Get(_ringActorId).Needs, isAsleep);
			_actorCrystal.Show(state, position, _camera.transform.rotation, radius, Time.unscaledTime, Time.unscaledDeltaTime, _settings != null && _settings.ReducedMotion);
		}

		private bool PlaceMarker(VisualElement marker, Vector3 world, float radiusMeters)
		{
			if (marker == null || _camera == null)
			{
				return false;
			}

			Vector3 depthAxis = Vector3.ProjectOnPlane(_camera.transform.forward, Vector3.up).normalized;

			if (!TryProject(world, out Vector2 center)
				|| !TryProject(world + _camera.transform.right * radiusMeters, out Vector2 side)
				|| !TryProject(world + depthAxis * radiusMeters, out Vector2 depth))
			{
				marker.AddToClassList(HiddenClass);

				return false;
			}

			Rect ellipse = ScreenAnchor.Ellipse(center, side, depth);
			marker.style.left = ellipse.x;
			marker.style.top = ellipse.y;
			marker.style.width = ellipse.width;
			marker.style.height = ellipse.height;
			marker.RemoveFromClassList(HiddenClass);

			return true;
		}

		private bool TryProject(Vector3 world, out Vector2 panelPosition)
		{
			panelPosition = Vector2.zero;

			if (_camera == null || _document.rootVisualElement.panel == null)
			{
				return false;
			}

			Vector3 screen = _camera.WorldToScreenPoint(world);

			if (!ScreenAnchor.IsOnScreen(screen, Screen.width, Screen.height))
			{
				return false;
			}

			panelPosition = RuntimePanelUtils.ScreenToPanel(_document.rootVisualElement.panel, new Vector2(screen.x, Screen.height - screen.y));

			return true;
		}

		public void ShowMenu(InteractionPoint point, Vector2 screenPosition, Func<InteractionPoint, ActionDefinitionAsset, ActionAvailability> availability)
		{
			if (!TryOpenContext())
			{
				return;
			}

			_choiceAction = null;
			_menuPoint = point;
			_menuAvailability = availability;
			_menuTitle.text = _text.Get(point.LabelKey);
			BuildMenuEntries();
			OpenMenuAt(screenPosition);
			_menuHasTarget = true;
			_menuAnchorOffset = TryProject(point.transform.position, out Vector2 anchor) ? _menuPanelPosition - anchor : Vector2.zero;
			_menuRefresh?.Pause();
			_menuRefresh = _menu.schedule.Execute(RefreshAvailability).Every(RefreshMilliseconds);
		}

		public void ShowCharacterMenu(string characterName, Vector2 screenPosition)
		{
			if (!TryOpenContext())
			{
				return;
			}

			_choiceAction = null;
			_menuPoint = null;
			_menuAvailability = null;
			_menuHasTarget = false;
			_menuTitle.text = characterName;
			_menuActions.Clear();
			Label empty = new Label(_text.Get(NoneKey));
			empty.AddToClassList("menu__meta");
			_menuActions.Add(empty);
			OpenMenuAt(screenPosition);
		}

		public void HideMenu()
		{
			if (_confirmation != null)
			{
				_confirmation = null;
				_router.Close(UiRoute.Modal);
			}

			_router?.Close(UiRoute.Context);
			HideMenuVisual();
		}

		private bool TryOpenContext()
		{
			return _router.Current == UiRoute.Context || _router.Open(UiRoute.Context);
		}

		private void OnRouteChanged()
		{
			if (!_router.Contains(UiRoute.Context))
			{
				_confirmation = null;
				HideMenuVisual();
			}
			else if (_confirmation != null && !_router.Contains(UiRoute.Modal))
			{
				ActionDefinitionAsset action = _confirmation;
				_confirmation = null;
				BuildMenuEntries();
				FindEntry(action).Q<Button>()?.Focus();
			}
		}

		private void HideMenuVisual()
		{
			if (_menu == null)
			{
				return;
			}

			bool wasOpen = IsMenuOpen;
			_menu.AddToClassList(HiddenClass);
			_menu.UnregisterCallback<GeometryChangedEvent>(OnMenuGeometryChanged);
			_menuRefresh?.Pause();
			_menuRefresh = null;
			_targetMarker?.AddToClassList(HiddenClass);
			_menuHasTarget = false;
			_menuPoint = null;
			_menuAvailability = null;
			_choiceAction = null;

			if (wasOpen)
			{
				MenuClosed?.Invoke();
			}
		}

		public void ShowFailure(ActionFailure failure, string factId = null)
		{
			string key = ActionMessages.KeyFor(failure);

			if (key != null)
			{
				string hint = ActionMessages.HintKeyFor(failure);
				Notify(new Notice(NoticeKind.Error, NoticeCategories.Action, key, hint, factId, factId, hint != null));
			}
		}

		public void Notify(Notice notice)
		{
			if (notice.Kind == NoticeKind.Success && _settings != null && !_settings.SuccessNotices)
			{
				return;
			}

			_notices?.Post(notice, Now);
		}

		private void EnsureNoticeView()
		{
			_notices ??= new NoticeQueue(_toastSeconds, _noticeCooldownSeconds);

			if (_noticeView == null && _noticeStack != null && _text != null && isActiveAndEnabled)
			{
				_noticeView = new NoticeStackView(_noticeStack, _text, _notices, () => Now);
			}
		}

		private void OpenMenuAt(Vector2 screenPosition)
		{
			_menu.RemoveFromClassList(HiddenClass);
			_menuPanelPosition = RuntimePanelUtils.ScreenToPanel(_document.rootVisualElement.panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
			_menuSize = Vector2.zero;
			PositionMenu();
			_menu.UnregisterCallback<GeometryChangedEvent>(OnMenuGeometryChanged);
			_menu.RegisterCallback<GeometryChangedEvent>(OnMenuGeometryChanged);
		}

		private void BuildMenuEntries()
		{
			_menuActions.Clear();

			foreach (ActionDefinitionAsset action in _menuPoint.Actions)
			{
				if (_service.IsContentAvailable(action.Id))
				{
					_menuActions.Add(CreateEntry(_menuPoint, action, _menuAvailability(_menuPoint, action)));
				}
			}

			if (_menuActions.childCount == 0)
			{
				Label empty = new Label(_text.Get(NoneKey));
				empty.AddToClassList("menu__meta");
				_menuActions.Add(empty);
			}

			ArrangeFan();
		}

		private void ArrangeFan()
		{
			bool opensLeft = _menu.ClassListContains(MenuLeftClass);

			for (int index = 0; index < _menuActions.childCount; index++)
			{
				float offset = ActionFanLayout.ArcOffset(index, _menuActions.childCount);
				_menuActions[index].style.marginLeft = opensLeft ? 0f : offset;
				_menuActions[index].style.marginRight = opensLeft ? offset : 0f;
			}
		}

		private void RefreshAvailability()
		{
			if (!IsMenuOpen || !_menuHasTarget || _confirmation != null)
			{
				return;
			}

			if (_menuPoint == null)
			{
				HideMenu();

				return;
			}

			foreach (VisualElement entry in _menuActions.Children())
			{
				if (entry.userData is ActionDefinitionAsset action)
				{
					ApplyAvailability(entry, _menuAvailability(_menuPoint, action));
				}
			}

			ScrollView picker = _menuActions.Q<ScrollView>(className: PickerClass);

			if (picker == null)
			{
				return;
			}

			foreach (VisualElement entry in picker.Children())
			{
				if (entry.userData is Choice choice)
				{
					ApplyChoice(entry, choice);
				}
			}
		}

		private void ApplyAvailability(VisualElement entry, ActionAvailability availability)
		{
			entry.Q<Button>().SetEnabled(availability.IsAvailable);
			entry.EnableInClassList("menu__entry--disabled", !availability.IsAvailable);
			Label reason = entry.Q<Label>(className: "menu__reason");

			if (availability.IsAvailable)
			{
				reason?.RemoveFromHierarchy();

				return;
			}

			if (reason == null)
			{
				reason = new Label { pickingMode = PickingMode.Ignore };
				reason.AddToClassList("menu__reason");
				entry.Q(className: "menu__texts").Add(reason);
			}

			reason.text = ActionMessages.Compose(_text, availability.ReasonKey, availability.HintKey);
		}

		private VisualElement CreateEntry(InteractionPoint point, ActionDefinitionAsset action, ActionAvailability availability)
		{
			VisualElement entry = CreatePill(action, _text.Get(action.LabelKey), MetaText(action), () => OnMenuActionClicked(point, action));
			entry.userData = action;
			ApplyAvailability(entry, availability);

			return entry;
		}

		private VisualElement CreatePill(ActionDefinitionAsset action, string title, string details, Action clicked)
		{
			VisualElement entry = new VisualElement();
			entry.AddToClassList("menu__entry");
			Button button = new Button(clicked);
			button.AddToClassList("button");
			button.AddToClassList("menu__pill");
			VisualElement icon = ActionIcon.Create();
			ActionIcon.Show(icon, action.Id);
			button.Add(icon);
			VisualElement texts = new VisualElement { pickingMode = PickingMode.Ignore };
			texts.AddToClassList("menu__texts");
			Label label = new Label(title) { pickingMode = PickingMode.Ignore };
			label.AddToClassList("menu__label");
			texts.Add(label);
			Label meta = new Label(details) { pickingMode = PickingMode.Ignore };
			meta.AddToClassList(MetaClass);
			texts.Add(meta);
			button.Add(texts);
			entry.Add(button);

			return entry;
		}

		private void ShowChoices(InteractionPoint point, ActionDefinitionAsset action)
		{
			_choiceAction = action;
			_menuTitle.text = _text.Get(action.LabelKey);
			_menuActions.Clear();
			ScrollView picker = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
			picker.AddToClassList(PickerClass);

			foreach (Choice choice in ChoicesFor(point, action))
			{
				VisualElement entry = CreatePill(action, choice.Title, choice.Details(), () => Pick(point, choice));
				entry.userData = choice;
				ApplyChoice(entry, choice);
				picker.Add(entry);
			}

			if (picker.childCount == 0)
			{
				Label empty = new Label(_text.Get(NoneKey));
				empty.AddToClassList(MetaClass);
				_menuActions.Add(empty);

				return;
			}

			_menuActions.Add(picker);
			picker.Q<Button>()?.Focus();
		}

		private List<Choice> ChoicesFor(InteractionPoint point, ActionDefinitionAsset action)
		{
			ActionCommand command = InteractionRequests.Command(_session.ControlledActorId, point, action);
			List<Choice> choices = new List<Choice>();

			if (action.Id == FoodPurchaseRequest.ActionId)
			{
				foreach (PurchaseOption option in _kitchenMenu.Purchases(command.ActorId, command.TargetId))
				{
					choices.Add(PurchaseChoice(command, option));
				}

				return choices;
			}

			foreach (RecipeOption option in _kitchenMenu.Recipes(command))
			{
				choices.Add(RecipeChoice(command, option.Recipe));
			}

			return choices;
		}

		private Choice PurchaseChoice(ActionCommand command, PurchaseOption option)
		{
			ActionCommand purchase = string.IsNullOrEmpty(option.StorageId)
				? command
				: KitchenMenu.Buy(command, option.FoodId, option.StorageId);
			string accountId = _session.Characters.Get(command.ActorId).AccountId;

			return new Choice(
				purchase,
				_text.Get(ContentTextKeys.Name(FoodTextPrefix, option.FoodId)),
				() => _text.Format(CostKey, new TextArguments().Money(AmountArgument, option.Price)) + MetaSeparator
					+ _text.Format(InStockKey, new TextArguments().Integer(CountArgument, option.Stored)),
				() => KitchenReasons.For(string.IsNullOrEmpty(option.StorageId)
					? BuyStatus.UnknownStorage
					: _session.Kitchen.CanBuy(accountId, option.StorageId, option.FoodId, 1, _session.Settings.Edition)));
		}

		private Choice RecipeChoice(ActionCommand command, RecipeDefinition recipe)
		{
			ActionCommand cook = KitchenMenu.Cook(command, recipe.Id);
			List<string> ingredients = new List<string>();

			foreach (RecipeIngredient ingredient in recipe.Ingredients)
			{
				ingredients.Add(_text.Get(ContentTextKeys.Name(FoodTextPrefix, ingredient.FoodId)) + " ×" + ingredient.Quantity);
			}

			string details = string.Join(IngredientSeparator, ingredients) + "\n"
				+ _text.Format(DurationKey, new TextArguments().Text(DurationArgument, DurationText((int)recipe.Minutes)));

			return new Choice(
				cook,
				_text.Get(ContentTextKeys.Name(RecipeTextPrefix, recipe.Id)),
				() => details,
				() => KitchenReasons.For(_service.CookFailureOf(cook)));
		}

		private void ApplyChoice(VisualElement entry, Choice choice)
		{
			ActionAvailability availability = _menuAvailability(_menuPoint, _choiceAction);

			if (availability.IsAvailable)
			{
				availability = choice.Kitchen();
			}

			if (availability.IsAvailable)
			{
				availability = ActionAvailability.For(_service.Validate(choice.Command));
			}

			entry.Q<Label>(className: MetaClass).text = choice.Details();
			ApplyAvailability(entry, availability);
		}

		private void Pick(InteractionPoint point, Choice choice)
		{
			if (_router.Current != UiRoute.Context || point == null)
			{
				return;
			}

			HideMenu();
			CommandChosen?.Invoke(choice.Command);
		}

		private string MetaText(ActionDefinitionAsset action)
		{
			string text = _text.Format(DurationKey, new TextArguments().Text(DurationArgument, DurationText(DurationMinutesOf(action))));

			if (action.Cost.IsPositive)
			{
				text += "  " + _text.Format(CostKey, new TextArguments().Money(AmountArgument, action.Cost));
			}

			return text;
		}

		private int DurationMinutesOf(ActionDefinitionAsset action)
		{
			return _catalog.TryGetAction(action.Id, out ActionDefinition definition) ? definition.Minutes : 0;
		}

		private string DurationText(int totalMinutes)
		{
			int hours = totalMinutes / 60;
			int minutes = totalMinutes % 60;

			if (hours == 0)
			{
				return _text.Format(MinutesKey, new TextArguments().Integer(MinutesArgument, minutes));
			}

			if (minutes == 0)
			{
				return _text.Format(HoursKey, new TextArguments().Integer(HoursArgument, hours));
			}

			return _text.Format(HoursMinutesKey, new TextArguments().Integer(HoursArgument, hours).Integer(MinutesArgument, minutes));
		}

		private bool NeedsConfirmation(ActionDefinitionAsset action)
		{
			return action.RequiresConfirmation || (_confirmFromMinorUnits > 0 && action.Cost >= Money.FromMinorUnits(_confirmFromMinorUnits));
		}

		private void ShowConfirmation(VisualElement entry, InteractionPoint point, ActionDefinitionAsset action)
		{
			foreach (VisualElement choice in _menuActions.Children())
			{
				if (choice != entry)
				{
					choice.SetEnabled(false);
				}
			}

			entry.Clear();
			entry.AddToClassList(ConfirmEntryClass);
			Label name = new Label(_text.Get(action.LabelKey));
			name.AddToClassList("menu__prompt");
			entry.Add(name);
			Label meta = new Label(MetaText(action));
			meta.AddToClassList("menu__meta");
			entry.Add(meta);
			VisualElement row = new VisualElement { name = "action-confirmation" };
			row.AddToClassList("menu__confirm");
			Button confirm = new Button(() => Choose(point, action));
			confirm.AddToClassList("button");
			confirm.text = _text.Get(ConfirmKey);
			Button cancel = new Button(() => _router.Close(UiRoute.Modal)) { name = "cancel-confirmation" };
			cancel.AddToClassList("button");
			cancel.AddToClassList("button--secondary");
			cancel.text = _text.Get(CancelKey);
			row.Add(confirm);
			row.Add(cancel);
			entry.Add(row);
			_confirmation = action;
			_router.Open(UiRoute.Modal);
			cancel.Focus();
		}

		private void OnMenuGeometryChanged(GeometryChangedEvent evt)
		{
			Vector2 size = new Vector2(_menu.resolvedStyle.width, _menu.resolvedStyle.height);

			if (size == _menuSize)
			{
				return;
			}

			_menuSize = size;
			PositionMenu();
		}

		private void PositionMenu()
		{
			VisualElement root = _document.rootVisualElement;
			Vector2 panelSize = new Vector2(root.resolvedStyle.width, root.resolvedStyle.height);
			Vector2 menuSize = new Vector2(Mathf.Max(_menu.resolvedStyle.width, MinimumMenuWidth), Mathf.Max(_menu.resolvedStyle.height, MinimumMenuHeight));
			bool opensLeft = ActionFanLayout.OpensLeft(_menuPanelPosition.x, menuSize.x, MenuGapPixels, MenuMarginPixels, panelSize.x);

			if (opensLeft != _menu.ClassListContains(MenuLeftClass))
			{
				_menu.EnableInClassList(MenuLeftClass, opensLeft);
				ArrangeFan();
			}

			Vector2 position = ActionFanLayout.Place(_menuPanelPosition, menuSize, panelSize, MenuGapPixels, MenuMarginPixels);
			_menu.style.left = position.x;
			_menu.style.top = position.y;
		}

		private void OnMenuActionClicked(InteractionPoint point, ActionDefinitionAsset action)
		{
			if (_router.Current != UiRoute.Context)
			{
				return;
			}

			if (point == null)
			{
				HideMenu();

				return;
			}

			if (KitchenMenu.IsChoiceAction(action.Id))
			{
				ShowChoices(point, action);

				return;
			}

			if (NeedsConfirmation(action))
			{
				ShowConfirmation(FindEntry(action), point, action);

				return;
			}

			Choose(point, action);
		}

		private VisualElement FindEntry(ActionDefinitionAsset action)
		{
			foreach (VisualElement entry in _menuActions.Children())
			{
				if (ReferenceEquals(entry.userData, action))
				{
					return entry;
				}
			}

			throw new InvalidOperationException("No menu entry for action " + action.Id);
		}

		private void Choose(InteractionPoint point, ActionDefinitionAsset action)
		{
			HideMenu();
			ActionChosen?.Invoke(point, action);
		}

		private void UnbindCancel()
		{
			if (_statusCancel != null && _cancelExecution != null)
			{
				_statusCancel.clicked -= _cancelExecution;
				_cancelExecution = null;
			}
		}

		private void OnLanguageChanged(string language)
		{
			ApplyStaticTexts();

			if (_tracked != null)
			{
				ShowExecution(_tracked);
			}

			if (IsMenuOpen && _menuHasTarget && _menuPoint != null && _confirmation == null)
			{
				if (_choiceAction != null)
				{
					ShowChoices(_menuPoint, _choiceAction);

					return;
				}

				_menuTitle.text = _text.Get(_menuPoint.LabelKey);
				BuildMenuEntries();
			}
		}

		private void ApplyStaticTexts()
		{
			if (_statusCancel != null && _text != null)
			{
				_statusCancel.text = _text.Get(CancelKey);
			}
		}

		private void OnControlledActorChanged(string actorId)
		{
			if (_status == null)
			{
				return;
			}

			HideMenu();
			_notices?.Clear();
			_tracked = null;
			UnbindCancel();
			_status.AddToClassList(HiddenClass);
			ActionExecution current = _service.CurrentOf(actorId);

			if (current != null)
			{
				ShowExecution(current);
			}
		}

		private void OnExecutionChanged(ActionExecution execution)
		{
			RefreshAvailability();

			if (_status == null || execution.Command.ActorId != _session.ControlledActorId)
			{
				return;
			}

			if (execution.Stage == ActionStage.Finished)
			{
				if (_tracked?.ExecutionId != execution.ExecutionId)
				{
					return;
				}

				_tracked = null;
				UnbindCancel();
				_status.AddToClassList(HiddenClass);

				if (execution.Outcome == ActionOutcome.Completed)
				{
					Notify(new Notice(NoticeKind.Success, NoticeCategories.Action, ActionDoneKey, null, execution.ExecutionId, "done:" + execution.ExecutionId,
						false, new NoticeArgument(ActionArgumentName, _playerActions.Describe(execution).ActionKey)));
				}
				else
				{
					ShowFailure(execution.Failure, "failed:" + execution.ExecutionId);
				}

				return;
			}

			ShowExecution(execution);
		}

		private void ShowExecution(ActionExecution execution)
		{
			ActionQueueEntry entry = _playerActions.Describe(execution);
			UnbindCancel();
			_cancelExecution = () => _playerActions.Cancel(entry.ActorId, entry.ExecutionId);
			_statusCancel.clicked += _cancelExecution;
			_tracked = execution;
			string label = _text.Get(entry.ActionKey);
			ActionIcon.Show(_statusIcon, execution.Command.ActionId);
			_statusText.text = execution.Stage == ActionStage.Approach ? _text.Format(StatusApproachKey, new TextArguments().Text(ActionArgumentName, label)) : label;
			_statusTarget.text = entry.TargetKey == null ? string.Empty : _text.Get(entry.TargetKey);
			_statusTarget.EnableInClassList(HiddenClass, entry.TargetKey == null);
			bool performing = entry.Stage != ActionStage.Approach;
			_statusStage.text = performing ? _text.Get("hud.action_performing") : string.Empty;
			_statusStage.EnableInClassList(HiddenClass, !performing);
			_statusFill.parent.EnableInClassList(HiddenClass, !performing);
			_statusFill.style.width = Length.Percent(entry.Progress * 100f);
			_status.RemoveFromClassList(HiddenClass);
		}

		private sealed class Choice
		{
			public Choice(ActionCommand command, string title, Func<string> details, Func<ActionAvailability> kitchen)
			{
				Command = command;
				Title = title;
				Details = details;
				Kitchen = kitchen;
			}

			public ActionCommand Command { get; }

			public string Title { get; }

			public Func<string> Details { get; }

			public Func<ActionAvailability> Kitchen { get; }
		}
	}
}
