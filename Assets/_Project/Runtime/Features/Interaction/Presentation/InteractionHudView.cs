using System;
using LifeSim.Application.Text;
using LifeSim.Interaction.Application;
using LifeSim.Interaction.Content;
using LifeSim.Interaction.Domain;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer;

namespace LifeSim.Interaction.Presentation
{
	[RequireComponent(typeof(UIDocument))]
	[DisallowMultipleComponent]
	public sealed class InteractionHudView : MonoBehaviour
	{
		private const string HiddenClass = "hidden";
		private const float MenuOffsetPixels = 12f;
		private const string StatusApproachKey = "status.approach";
		private const string CancelKey = "hud.cancel";

		[SerializeField] private UIDocument _document;
		[SerializeField, Min(0.5f)] private float _toastSeconds = 3f;

		private ITextProvider _text;
		private ActionService _service;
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

		public event Action<InteractionPoint, ActionDefinitionAsset> ActionChosen;

		public event Action CancelRequested;

		public bool IsMenuOpen => _menu != null && !_menu.ClassListContains(HiddenClass);

		public bool IsStatusVisible => _status != null && !_status.ClassListContains(HiddenClass);

		public string StatusTextValue => _statusText?.text;

		public string ToastTextValue => _toast != null && !_toast.ClassListContains(HiddenClass) ? _toast.text : null;

		[Inject]
		public void Construct(ITextProvider text, ActionService service)
		{
			_text = text;

			if (_service != null)
			{
				_service.ExecutionChanged -= OnExecutionChanged;
			}

			_service = service;
			_service.ExecutionChanged += OnExecutionChanged;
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
			if (_service != null)
			{
				_service.ExecutionChanged -= OnExecutionChanged;
			}
		}

		private void Update()
		{
			if (_tracked != null && IsStatusVisible)
			{
				_statusFill.style.width = Length.Percent(_tracked.PerformProgress * 100f);
			}
		}

		public void ShowMenu(InteractionPoint point, Vector2 screenPosition)
		{
			_menuTitle.text = _text.Get(point.LabelKey);
			_menuActions.Clear();

			foreach (ActionDefinitionAsset action in point.Actions)
			{
				ActionDefinitionAsset captured = action;
				Button button = new Button(() => OnMenuActionClicked(point, captured));
				button.AddToClassList("button");
				button.text = _text.Get(action.LabelKey);
				_menuActions.Add(button);
			}

			_menu.RemoveFromClassList(HiddenClass);
			_menuPanelPosition = RuntimePanelUtils.ScreenToPanel(_document.rootVisualElement.panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
			PositionMenu();
			_menu.RegisterCallback<GeometryChangedEvent>(OnMenuGeometryChanged);
		}

		public void HideMenu()
		{
			_menu.AddToClassList(HiddenClass);
			_menu.UnregisterCallback<GeometryChangedEvent>(OnMenuGeometryChanged);
		}

		public void ShowToast(string key)
		{
			_toast.text = _text.Get(key);
			_toast.RemoveFromClassList(HiddenClass);
			_toastTimer?.Pause();
			_toastTimer = _toast.schedule.Execute(() => _toast.AddToClassList(HiddenClass)).StartingIn((long)(_toastSeconds * 1000f));
		}

		private void OnMenuGeometryChanged(GeometryChangedEvent evt)
		{
			PositionMenu();
			_menu.UnregisterCallback<GeometryChangedEvent>(OnMenuGeometryChanged);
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
			HideMenu();
			ActionChosen?.Invoke(point, action);
		}

		private void OnCancelClicked()
		{
			CancelRequested?.Invoke();
		}

		private void ApplyStaticTexts()
		{
			if (_statusCancel != null && _text != null)
			{
				_statusCancel.text = _text.Get(CancelKey);
			}
		}

		private void OnExecutionChanged(ActionExecution execution)
		{
			if (_status == null)
			{
				return;
			}

			if (execution.Stage == ActionStage.Finished)
			{
				_tracked = null;
				_status.AddToClassList(HiddenClass);
				string failureKey = ActionMessages.KeyFor(execution.Failure);

				if (failureKey != null)
				{
					ShowToast(failureKey);
				}

				return;
			}

			_tracked = execution;
			string label = _text.Get(execution.Definition.LabelKey);
			_statusText.text = execution.Stage == ActionStage.Approach ? _text.Format(StatusApproachKey, label) : label;
			_statusFill.style.width = Length.Percent(execution.PerformProgress * 100f);
			_status.RemoveFromClassList(HiddenClass);
		}
	}
}
