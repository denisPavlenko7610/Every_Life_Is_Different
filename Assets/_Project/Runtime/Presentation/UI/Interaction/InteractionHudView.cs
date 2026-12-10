using System;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Presentation.Interaction;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace LifeSim.Presentation.UI.Interaction
{
	[RequireComponent(typeof(UIDocument))]
	[DisallowMultipleComponent]
	public sealed class InteractionHudView : MonoBehaviour
	{
		private const string HiddenClass = "hidden";
		private const float MenuOffsetPixels = 12f;
		private const string StatusApproachKey = "status.approach";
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

		[SerializeField] private UIDocument _document;
		[SerializeField, Min(0.5f)] private float _toastSeconds = 3f;
		[SerializeField, Min(0)] private long _confirmFromMinorUnits = 5000;

		private TextService _text;
		private ActionService _service;
		private GameSession _session;
		private GameDataCatalog _catalog;
		private VisualElement _menu;
		private Label _menuTitle;
		private VisualElement _menuActions;
		private VisualElement _status;
		private Label _statusText;
		private VisualElement _statusFill;
		private Button _statusCancel;
		private Label _toast;
		private IVisualElementScheduledItem _toastTimer;
		private ActionExecution _tracked;
		private Vector2 _menuPanelPosition;
		private InteractionPoint _menuPoint;
		private Func<InteractionPoint, ActionDefinitionAsset, ActionAvailability> _menuAvailability;
		private Vector2 _menuSize;

		public event Action<InteractionPoint, ActionDefinitionAsset> ActionChosen;

		public event Action CancelRequested;

		public bool IsMenuOpen => _menu != null && !_menu.ClassListContains(HiddenClass);

		public bool IsStatusVisible => _status != null && !_status.ClassListContains(HiddenClass);

		public string StatusTextValue => _statusText?.text;

		public string ToastTextValue => _toast != null && !_toast.ClassListContains(HiddenClass) ? _toast.text : null;

		[Inject]
		public void Construct(TextService text, ActionService service, GameDataCatalog catalog, GameSession session)
		{
			_catalog = catalog;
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
			ApplyStaticTexts();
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
			_statusFill = root.Q<VisualElement>("status-fill");
			_statusCancel = root.Q<Button>("status-cancel");
			_toast = root.Q<Label>("toast");
			_statusCancel.clicked += OnCancelClicked;
			ApplyStaticTexts();
		}

		private void OnDisable()
		{
			if (_statusCancel != null)
			{
				_statusCancel.clicked -= OnCancelClicked;
			}

			_toastTimer?.Pause();
		}

		private void OnDestroy()
		{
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
		}

		public void ShowMenu(InteractionPoint point, Vector2 screenPosition, Func<InteractionPoint, ActionDefinitionAsset, ActionAvailability> availability)
		{
			_menuPoint = point;
			_menuAvailability = availability;
			_menuTitle.text = _text.Get(point.LabelKey);
			BuildMenuEntries();
			OpenMenuAt(screenPosition);
		}

		public void ShowCharacterMenu(string characterName, Vector2 screenPosition)
		{
			_menuPoint = null;
			_menuAvailability = null;
			_menuTitle.text = characterName;
			_menuActions.Clear();
			Label empty = new Label(_text.Get(NoneKey));
			empty.AddToClassList("menu__meta");
			_menuActions.Add(empty);
			OpenMenuAt(screenPosition);
		}

		public void HideMenu()
		{
			_menu.AddToClassList(HiddenClass);
			_menu.UnregisterCallback<GeometryChangedEvent>(OnMenuGeometryChanged);
			_menuPoint = null;
			_menuAvailability = null;
		}

		public void ShowFailure(ActionFailure failure)
		{
			string text = ActionMessages.Describe(_text, failure);

			if (text != null)
			{
				ShowToastText(text);
			}
		}

		public void ShowToastText(string text)
		{
			_toast.text = text;
			_toast.RemoveFromClassList(HiddenClass);
			_toastTimer?.Pause();
			_toastTimer = _toast.schedule.Execute(() => _toast.AddToClassList(HiddenClass)).StartingIn((long)(_toastSeconds * 1000f));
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
				_menuActions.Add(CreateEntry(_menuPoint, action, _menuAvailability(_menuPoint, action)));
			}
		}

		private VisualElement CreateEntry(InteractionPoint point, ActionDefinitionAsset action, ActionAvailability availability)
		{
			VisualElement entry = new VisualElement();
			entry.AddToClassList("menu__entry");
			Button button = new Button(() => OnMenuActionClicked(point, action));
			button.AddToClassList("button");
			button.text = _text.Get(action.LabelKey);
			button.SetEnabled(availability.IsAvailable);
			entry.Add(button);
			Label meta = new Label(MetaText(action));
			meta.AddToClassList("menu__meta");
			entry.Add(meta);

			if (!availability.IsAvailable)
			{
				Label reason = new Label(ActionMessages.Compose(_text, availability.ReasonKey, availability.HintKey));
				reason.AddToClassList("menu__reason");
				entry.Add(reason);
			}

			return entry;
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
			entry.Clear();
			Label name = new Label(_text.Get(action.LabelKey));
			name.AddToClassList("menu__prompt");
			entry.Add(name);
			Label meta = new Label(MetaText(action));
			meta.AddToClassList("menu__meta");
			entry.Add(meta);
			VisualElement row = new VisualElement();
			row.AddToClassList("menu__confirm");
			Button confirm = new Button(() => Choose(point, action));
			confirm.AddToClassList("button");
			confirm.text = _text.Get(ConfirmKey);
			Button cancel = new Button(BuildMenuEntries);
			cancel.AddToClassList("button");
			cancel.AddToClassList("button--secondary");
			cancel.text = _text.Get(CancelKey);
			row.Add(confirm);
			row.Add(cancel);
			entry.Add(row);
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
			float width = Mathf.Max(_menu.resolvedStyle.width, 220f);
			float height = Mathf.Max(_menu.resolvedStyle.height, 80f);
			float left = Mathf.Clamp(_menuPanelPosition.x + MenuOffsetPixels, MenuOffsetPixels, Mathf.Max(MenuOffsetPixels, root.resolvedStyle.width - width - MenuOffsetPixels));
			float top = Mathf.Clamp(_menuPanelPosition.y + MenuOffsetPixels, MenuOffsetPixels, Mathf.Max(MenuOffsetPixels, root.resolvedStyle.height - height - MenuOffsetPixels));
			_menu.style.left = left;
			_menu.style.top = top;
		}

		private void OnMenuActionClicked(InteractionPoint point, ActionDefinitionAsset action)
		{
			if (NeedsConfirmation(action))
			{
				ShowConfirmation(FindEntry(action), point, action);

				return;
			}

			Choose(point, action);
		}

		private VisualElement FindEntry(ActionDefinitionAsset action)
		{
			string name = _text.Get(action.LabelKey);

			foreach (VisualElement entry in _menuActions.Children())
			{
				Button button = entry.Q<Button>();

				if (button != null && button.text == name)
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

		private void OnCancelClicked()
		{
			CancelRequested?.Invoke();
		}

		private void OnLanguageChanged(string language)
		{
			ApplyStaticTexts();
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
			_tracked = null;
			_status.AddToClassList(HiddenClass);
			ActionExecution current = _service.CurrentOf(actorId);

			if (current != null)
			{
				ShowExecution(current);
			}
		}

		private void OnExecutionChanged(ActionExecution execution)
		{
			if (_status == null || execution.Command.ActorId != _session.ControlledActorId)
			{
				return;
			}

			if (execution.Stage == ActionStage.Finished)
			{
				_tracked = null;
				_status.AddToClassList(HiddenClass);
				ShowFailure(execution.Failure);

				return;
			}

			ShowExecution(execution);
		}

		private void ShowExecution(ActionExecution execution)
		{
			_tracked = execution;
			string label = _text.Get(execution.Definition.NameKey);
			_statusText.text = execution.Stage == ActionStage.Approach ? _text.Format(StatusApproachKey, new TextArguments().Text(ActionArgumentName, label)) : label;
			_statusFill.style.width = Length.Percent(execution.PerformProgress * 100f);
			_status.RemoveFromClassList(HiddenClass);
		}
	}
}
