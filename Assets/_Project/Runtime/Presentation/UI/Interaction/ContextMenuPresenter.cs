using System;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Economy;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Common;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Interaction
{
	public sealed class ContextMenuPresenter
	{
		private const string HiddenClass = "hidden";
		private const string MenuLeftClass = "menu--left";
		private const string ConfirmEntryClass = "menu__entry--confirm";
		private const string PickerClass = "menu__picker";
		private const string CancelKey = "common.cancel";
		private const string ConfirmKey = "common.confirm";
		private const string NoneKey = "common.none";
		private const float MenuMarginPixels = 12f;
		private const float MenuGapPixels = 88f;
		private const float MinimumMenuWidth = 220f;
		private const float MinimumMenuHeight = 80f;
		private const long RefreshMilliseconds = 250;
		private const float TargetMarkerRadiusMeters = 0.9f;

		private readonly WorldPanelProjector _projector;
		private TextService _text;
		private ActionService _service;
		private UiRouter _router;
		private ActionMenuTexts _texts;
		private KitchenChoiceBuilder _choices;
		private LightChoiceBuilder _lightChoices;
		private long _confirmFromMinorUnits;
		private VisualElement _menu;
		private Label _title;
		private VisualElement _actions;
		private VisualElement _targetMarker;
		private InteractionPoint _point;
		private CharacterView _person;
		private PersonChoiceBuilder _personChoices;
		private Func<InteractionPoint, ActionDefinitionAsset, ActionAvailability> _availability;
		private Vector2 _position;
		private Vector2 _size;
		private Vector2 _anchorOffset;
		private ActionDefinitionAsset _confirmation;
		private ActionDefinitionAsset _choiceAction;
		private bool _hasTarget;
		private IVisualElementScheduledItem _refresh;

		public ContextMenuPresenter(WorldPanelProjector projector)
		{
			_projector = projector;
		}

		public event Action<InteractionPoint, ActionDefinitionAsset> ActionChosen;

		public event Action<ActionCommand> CommandChosen;

		public event Action Closed;

		public bool IsOpen => _menu != null && !_menu.ClassListContains(HiddenClass);

		public void Bind(TextService text, ActionService service, GameDataCatalog catalog, GameSession session, UiRouter router, long confirmFromMinorUnits)
		{
			if (_router != null)
			{
				_router.Changed -= OnRouteChanged;
			}

			_router = router;
			_router.Changed += OnRouteChanged;
			_text = text;
			_service = service;
			_texts = new ActionMenuTexts(text, catalog);
			_choices = new KitchenChoiceBuilder(text, service, session, _texts);
			_personChoices = new PersonChoiceBuilder(text, session, _texts);
			_lightChoices = new LightChoiceBuilder(text, session, _texts);
			_confirmFromMinorUnits = confirmFromMinorUnits;
		}

		public void Unbind()
		{
			if (_router != null)
			{
				_router.Changed -= OnRouteChanged;
			}
		}

		public void Attach(VisualElement root)
		{
			_menu = root.Q<VisualElement>("menu");
			_title = root.Q<Label>("menu-title");
			_actions = root.Q<VisualElement>("menu-actions");
			_targetMarker = root.Q<VisualElement>("target-marker");
		}

		public void Show(InteractionPoint point, Vector2 screenPosition, Func<InteractionPoint, ActionDefinitionAsset, ActionAvailability> availability)
		{
			if (!TryOpenContext())
			{
				return;
			}

			_choiceAction = null;
			_person = null;
			_point = point;
			_availability = availability;
			_title.text = _text.Get(point.LabelKey);
			BuildEntries();
			OpenAt(screenPosition);
			_hasTarget = true;
			_anchorOffset = _projector.TryProject(point.transform.position, out Vector2 anchor) ? _position - anchor : Vector2.zero;
			_refresh?.Pause();
			_refresh = _menu.schedule.Execute(RefreshAvailability).Every(RefreshMilliseconds);
		}

		public void ShowPerson(CharacterView person, Vector2 screenPosition)
		{
			if (!TryOpenContext())
			{
				return;
			}

			_choiceAction = null;
			_point = null;
			_availability = null;
			_person = person;
			BuildPersonEntries();
			OpenAt(screenPosition);
			_hasTarget = true;
			_anchorOffset = _projector.TryProject(person.transform.position, out Vector2 anchor) ? _position - anchor : Vector2.zero;
			_refresh?.Pause();
			_refresh = _menu.schedule.Execute(RefreshAvailability).Every(RefreshMilliseconds);
		}

		public void ShowCharacter(string characterName, Vector2 screenPosition)
		{
			if (!TryOpenContext())
			{
				return;
			}

			_choiceAction = null;
			_point = null;
			_person = null;
			_availability = null;
			_hasTarget = false;
			_title.text = characterName;
			_actions.Clear();
			_actions.Add(ActionMenuElements.Note(_text.Get(NoneKey)));
			OpenAt(screenPosition);
		}

		public void Hide()
		{
			if (_confirmation != null)
			{
				_confirmation = null;
				_router.Close(UiRoute.Modal);
			}

			_router?.Close(UiRoute.Context);
			HideVisual();
		}

		public void FollowTarget()
		{
			if (!IsOpen || !_hasTarget)
			{
				return;
			}

			MonoBehaviour target = Target;

			if (target == null || !target.isActiveAndEnabled)
			{
				Hide();

				return;
			}

			if (_projector.Camera == null)
			{
				return;
			}

			Vector3 anchor = target.transform.position;

			if (!_projector.TryProject(anchor, out Vector2 panelAnchor))
			{
				Hide();

				return;
			}

			Vector2 position = panelAnchor + _anchorOffset;

			if (position != _position)
			{
				_position = position;
				Reposition();
			}

			_projector.PlaceMarker(_targetMarker, anchor, TargetMarkerRadiusMeters);
		}

		public void RefreshAvailability()
		{
			if (!IsOpen || !_hasTarget || _confirmation != null)
			{
				return;
			}

			if (Target == null)
			{
				Hide();

				return;
			}

			if (_person != null)
			{
				RefreshPersonEntries();

				return;
			}

			foreach (VisualElement entry in _actions.Children())
			{
				if (entry.userData is ActionDefinitionAsset action)
				{
					ActionMenuElements.ApplyAvailability(entry, _availability(_point, action), _text);
				}
			}

			ScrollView picker = _actions.Q<ScrollView>(className: PickerClass);

			if (picker == null)
			{
				return;
			}

			foreach (VisualElement entry in picker.Children())
			{
				if (entry.userData is MenuChoice choice)
				{
					ApplyChoice(entry, choice);
				}
			}
		}

		public void RefreshTexts()
		{
			if (!IsOpen || !_hasTarget || Target == null || _confirmation != null)
			{
				return;
			}

			if (_person != null)
			{
				BuildPersonEntries();

				return;
			}

			if (_choiceAction != null)
			{
				ShowChoices(_point, _choiceAction);

				return;
			}

			_title.text = _text.Get(_point.LabelKey);
			BuildEntries();
		}

		private MonoBehaviour Target => _person != null ? _person : _point;

		private void BuildPersonEntries()
		{
			_title.text = _personChoices.NameOf(_person.ActorId);
			_actions.Clear();

			foreach (MenuChoice choice in _personChoices.For(_person.ActorId))
			{
				VisualElement entry = ActionMenuElements.Pill(choice.Command.ActionId, choice.Title, choice.Details(), () => PickPerson(choice));
				entry.userData = choice;
				ActionMenuElements.ApplyAvailability(entry, _personChoices.AvailabilityOf(choice.Command), _text);
				_actions.Add(entry);
			}

			if (_actions.childCount == 0)
			{
				_actions.Add(ActionMenuElements.Note(_text.Get(NoneKey)));
			}

			ArrangeFan();
		}

		private void RefreshPersonEntries()
		{
			foreach (VisualElement entry in _actions.Children())
			{
				if (entry.userData is MenuChoice choice)
				{
					ActionMenuElements.ApplyAvailability(entry, _personChoices.AvailabilityOf(choice.Command), _text);
				}
			}
		}

		private void PickPerson(MenuChoice choice)
		{
			if (_router.Current != UiRoute.Context || _person == null)
			{
				return;
			}

			Hide();
			CommandChosen?.Invoke(choice.Command);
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
				HideVisual();
			}
			else if (_confirmation != null && !_router.Contains(UiRoute.Modal))
			{
				ActionDefinitionAsset action = _confirmation;
				_confirmation = null;
				BuildEntries();
				FindEntry(action).Q<Button>()?.Focus();
			}
		}

		private void HideVisual()
		{
			if (_menu == null)
			{
				return;
			}

			bool wasOpen = IsOpen;
			_menu.AddToClassList(HiddenClass);
			_menu.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
			_refresh?.Pause();
			_refresh = null;
			_targetMarker?.AddToClassList(HiddenClass);
			_hasTarget = false;
			_point = null;
			_person = null;
			_availability = null;
			_choiceAction = null;

			if (wasOpen)
			{
				Closed?.Invoke();
			}
		}

		private void OpenAt(Vector2 screenPosition)
		{
			_menu.RemoveFromClassList(HiddenClass);
			_position = _projector.ScreenToPanel(screenPosition);
			_size = Vector2.zero;
			Reposition();
			_menu.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
			_menu.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
		}

		private void BuildEntries()
		{
			_actions.Clear();

			foreach (ActionDefinitionAsset action in _point.Actions)
			{
				if (_service.IsContentAvailable(action.Id))
				{
					_actions.Add(CreateEntry(_point, action, _availability(_point, action)));
				}
			}

			if (_actions.childCount == 0)
			{
				_actions.Add(ActionMenuElements.Note(_text.Get(NoneKey)));
			}

			ArrangeFan();
		}

		private void ArrangeFan()
		{
			bool opensLeft = _menu.ClassListContains(MenuLeftClass);

			for (int index = 0; index < _actions.childCount; index++)
			{
				float offset = ActionFanLayout.ArcOffset(index, _actions.childCount);
				_actions[index].style.marginLeft = opensLeft ? 0f : offset;
				_actions[index].style.marginRight = opensLeft ? offset : 0f;
			}
		}

		private VisualElement CreateEntry(InteractionPoint point, ActionDefinitionAsset action, ActionAvailability availability)
		{
			VisualElement entry = ActionMenuElements.Pill(action.Id, _text.Get(action.LabelKey), _texts.Meta(action), () => OnActionClicked(point, action));
			entry.userData = action;
			ActionMenuElements.ApplyAvailability(entry, availability, _text);

			return entry;
		}

		private void ShowChoices(InteractionPoint point, ActionDefinitionAsset action)
		{
			_choiceAction = action;
			_title.text = _text.Get(action.LabelKey);
			_actions.Clear();
			ScrollView picker = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
			picker.AddToClassList(PickerClass);

			foreach (MenuChoice choice in IsLight(action) ? _lightChoices.For(point, action) : _choices.For(point, action))
			{
				VisualElement entry = ActionMenuElements.Pill(action.Id, choice.Title, choice.Details(), () => Pick(point, choice));
				entry.userData = choice;
				ApplyChoice(entry, choice);
				picker.Add(entry);
			}

			if (picker.childCount == 0)
			{
				_actions.Add(ActionMenuElements.Note(_text.Get(NoneKey)));

				return;
			}

			_actions.Add(picker);
			picker.Q<Button>()?.Focus();
		}

		private static bool IsLight(ActionDefinitionAsset action)
		{
			return action.Id == ActionCommand.ToggleLightActionId;
		}

		private void ApplyChoice(VisualElement entry, MenuChoice choice)
		{
			ActionAvailability availability = _availability(_point, _choiceAction);

			if (availability.IsAvailable)
			{
				availability = choice.Kitchen();
			}

			if (availability.IsAvailable)
			{
				availability = ActionAvailability.For(_service.Validate(choice.Command));
			}

			entry.Q<Label>(className: ActionMenuElements.MetaClass).text = choice.Details();
			ActionMenuElements.ApplyAvailability(entry, availability, _text);
		}

		private void Pick(InteractionPoint point, MenuChoice choice)
		{
			if (_router.Current != UiRoute.Context || point == null)
			{
				return;
			}

			Hide();
			CommandChosen?.Invoke(choice.Command);
		}

		private bool NeedsConfirmation(ActionDefinitionAsset action)
		{
			return action.RequiresConfirmation || (_confirmFromMinorUnits > 0 && action.Cost >= Money.FromMinorUnits(_confirmFromMinorUnits));
		}

		private void ShowConfirmation(VisualElement entry, InteractionPoint point, ActionDefinitionAsset action)
		{
			foreach (VisualElement choice in _actions.Children())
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
			entry.Add(ActionMenuElements.Note(_texts.Meta(action)));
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

		private void OnGeometryChanged(GeometryChangedEvent evt)
		{
			Vector2 size = new Vector2(_menu.resolvedStyle.width, _menu.resolvedStyle.height);

			if (size == _size)
			{
				return;
			}

			_size = size;
			Reposition();
		}

		private void Reposition()
		{
			VisualElement root = _projector.Root;
			Vector2 panelSize = new Vector2(root.resolvedStyle.width, root.resolvedStyle.height);
			Vector2 menuSize = new Vector2(Mathf.Max(_menu.resolvedStyle.width, MinimumMenuWidth), Mathf.Max(_menu.resolvedStyle.height, MinimumMenuHeight));
			bool opensLeft = ActionFanLayout.OpensLeft(_position.x, menuSize.x, MenuGapPixels, MenuMarginPixels, panelSize.x);

			if (opensLeft != _menu.ClassListContains(MenuLeftClass))
			{
				_menu.EnableInClassList(MenuLeftClass, opensLeft);
				ArrangeFan();
			}

			Vector2 position = ActionFanLayout.Place(_position, menuSize, panelSize, MenuGapPixels, MenuMarginPixels);
			_menu.style.left = position.x;
			_menu.style.top = position.y;
		}

		private void OnActionClicked(InteractionPoint point, ActionDefinitionAsset action)
		{
			if (_router.Current != UiRoute.Context)
			{
				return;
			}

			if (point == null)
			{
				Hide();

				return;
			}

			if (KitchenMenu.IsChoiceAction(action.Id) || IsLight(action))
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
			foreach (VisualElement entry in _actions.Children())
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
			Hide();
			ActionChosen?.Invoke(point, action);
		}
	}
}
