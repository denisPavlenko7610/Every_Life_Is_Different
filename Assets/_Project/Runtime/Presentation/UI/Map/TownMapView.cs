using System;
using System.Collections.Generic;
using LifeSim.Application.Text;
using LifeSim.Application.World;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.World;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.UI.Notifications;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace LifeSim.Presentation.UI.Map
{
	public sealed class TownMapView : IStartable, ITickable, IDisposable
	{
		private const string VisitQueuedKey = "map.visit_queued";
		private const string Hidden = "hidden";
		private const string MapMode = "town-map-mode";
		private const string Residential = "map.residential";
		private const string Public = "map.public";
		private const string Address = "map.address";
		private const string Selected = "map-pin--selected";
		private const float NominalOrthographicSize = 140f;
		private const float MinPinScale = 0.8f;
		private const float MaxPinScale = 1.15f;
		private readonly UIDocument _document;
		private readonly VisualTreeAsset _layout;
		private readonly TownVisits _visits;
		private readonly UiRouter _router;
		private readonly WorldInputContext _input;
		private readonly TextService _text;
		private readonly PrototypeCameraController _rig;
		private readonly Transform _locations;
		private readonly List<Pin> _pins = new List<Pin>();
		private Camera _camera;
		private VisualElement _root;
		private VisualElement _hudRoot;
		private VisualElement _overview;
		private VisualElement _card;
		private Button _open;
		private Button _all;
		private Button _homes;
		private Button _public;
		private Button _visit;
		private Pin _selected;
		private TownEntrance _destination;
		private int _filter;

		public TownMapView(UIDocument document, VisualTreeAsset layout, TownVisits visits, UiRouter router,
			WorldInputContext input, TextService text, PrototypeCameraController rig, Transform locations)
		{
			_document = document;
			_layout = layout;
			_visits = visits;
			_router = router;
			_input = input;
			_text = text;
			_rig = rig;
			_locations = locations;
		}

		public void Start()
		{
			_camera = _rig.GetComponentInChildren<Camera>();
			_root = _layout.Instantiate();
			_root.AddToClassList("ui-layer");
			_root.pickingMode = PickingMode.Ignore;
			_hudRoot = _document.rootVisualElement.Q("hud-root");
			_hudRoot.Q("panel-layer").Add(_root);
			_overview = _root.Q("map-overview");
			_card = _root.Q("map-lot");
			_open = Wire("map-open", ToggleOverview);
			Wire("map-close", ToggleOverview);
			_all = Wire("map-all", () => SetFilter(0));
			_homes = Wire("map-home-filter", () => SetFilter(1));
			_public = Wire("map-public-filter", () => SetFilter(2));
			Wire("map-focus", Focus);
			_visit = Wire("map-visit", Visit);
			VisualElement markers = _root.Q("map-markers");

			foreach (LotDefinition lot in _visits.City.Lots)
			{
				Transform site = _locations.Find(lot.Id);
				Pin pin = new Pin(lot, site);
				pin.Button = CreatePinButton(pin);
				markers.Add(pin.Button);
				_pins.Add(pin);
			}

			_text.LanguageChanged += RefreshText;
			_router.Changed += RefreshRoute;
			RefreshText(_text.Language);
			RefreshRoute();
		}

		public void Tick()
		{
			if (_root == null)
			{
				return;
			}

			_input.Sample();

			if (_input.Cancel)
			{
				_router.Back();
			}

			bool showingMap = _router.Current == UiRoute.Map && _root.panel != null;

			foreach (Pin pin in _pins)
			{
				if (pin.Site == null && !pin.Removed)
				{
					pin.Removed = true;
					pin.Button.RemoveFromHierarchy();
					_visits.RemoveLot(pin.Lot.Id);

					if (_selected == pin)
					{
						Select(null);
					}
				}

				if (!showingMap || pin.Removed || !PassesFilter(pin.Lot))
				{
					continue;
				}

				Vector3 point = pin.Center;
				Vector3 viewport = _camera.WorldToViewportPoint(point);
				bool visible = viewport.z > 0f && viewport.x >= 0.02f && viewport.x <= 0.98f
					&& viewport.y >= 0.04f && viewport.y <= 0.96f;
				pin.Button.EnableInClassList(Hidden, !visible);

				if (visible)
				{
					Vector2 position = RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, point, _camera);
					Vector2 local = _root.WorldToLocal(position);
					pin.Button.style.left = local.x;
					pin.Button.style.top = local.y;
					pin.Button.style.scale = new Scale(Vector2.one * Mathf.Clamp(NominalOrthographicSize / _rig.Current.OrthographicSize,
						MinPinScale, MaxPinScale));
				}
			}

			if (_selected != null && _visits.DestinationFor(_selected.Lot) != _destination)
			{
				RefreshCard();
			}
		}

		public void Dispose()
		{
			_router.Changed -= RefreshRoute;
			_text.LanguageChanged -= RefreshText;
			_root?.RemoveFromHierarchy();
			_hudRoot?.RemoveFromClassList(MapMode);
			_pins.Clear();
			_selected = null;
			_destination = null;
			_root = null;
		}

		private Button CreatePinButton(Pin pin)
		{
			bool home = _visits.IsHome(pin.Lot);
			bool isPublic = pin.Lot.PlaceId != null;
			Button button = new Button(() => Select(pin)) { name = "lot-" + pin.Lot.AddressCode.ToLowerInvariant() };
			button.AddToClassList("button");
			button.AddToClassList("map-pin");
			button.EnableInClassList("map-pin--public", isPublic);
			button.EnableInClassList("map-pin--home", home);
			VisualElement bubble = new VisualElement { pickingMode = PickingMode.Ignore };
			bubble.AddToClassList("map-pin__bubble");
			VisualElement badge = new VisualElement { pickingMode = PickingMode.Ignore };
			badge.AddToClassList("map-pin__badge");
			VisualElement icon = new VisualElement { pickingMode = PickingMode.Ignore };
			icon.AddToClassList("ui-icon");
			icon.AddToClassList("map-pin__icon");
			icon.AddToClassList(IconOf(pin.Lot, home));
			badge.Add(icon);
			bubble.Add(badge);
			pin.Label = new Label { pickingMode = PickingMode.Ignore };
			pin.Label.AddToClassList("map-pin__label");
			bubble.Add(pin.Label);
			button.Add(bubble);
			VisualElement tail = new VisualElement { pickingMode = PickingMode.Ignore };
			tail.AddToClassList("map-pin__tail");
			button.Add(tail);

			return button;
		}

		private static string IconOf(LotDefinition lot, bool home)
		{
			if (home || lot.PlaceId == null)
			{
				return "ui-icon--home";
			}

			return lot.Kind switch
			{
				"cafe" => "ui-icon--relationships",
				"market" => "ui-icon--inventory",
				"office" => "ui-icon--work",
				_ => "ui-icon--goal"
			};
		}

		private Button Wire(string name, Action action)
		{
			Button button = _root.Q<Button>(name);
			button.clicked += action;

			return button;
		}

		private void RefreshRoute()
		{
			UiRoute route = _router.Current;
			_hudRoot.EnableInClassList(MapMode, route == UiRoute.Map);
			_open.EnableInClassList(Hidden, route != UiRoute.Live);
			_overview.EnableInClassList(Hidden, route != UiRoute.Map);

			if (route == UiRoute.Map)
			{
				_root.schedule.Execute(() =>
				{
					if (_router.Current == UiRoute.Map)
					{
						_all.Focus();
					}
				});
			}
			else
			{
				Select(null);
			}
		}

		private void ToggleOverview()
		{
			if (_router.Current == UiRoute.Live || _router.Current == UiRoute.Map)
			{
				_rig.ToggleTownOverview();
			}
		}

		private void SetFilter(int filter)
		{
			_filter = filter;
			_all.EnableInClassList("button--active", filter == 0);
			_homes.EnableInClassList("button--active", filter == 1);
			_public.EnableInClassList("button--active", filter == 2);

			foreach (Pin pin in _pins)
			{
				pin.Button.EnableInClassList(Hidden, !PassesFilter(pin.Lot));
			}

			if (_selected != null && !PassesFilter(_selected.Lot))
			{
				Select(null);
			}
		}

		private bool PassesFilter(LotDefinition lot)
		{
			return _filter == 0 || (_filter == 2) == (lot.PlaceId != null);
		}

		private void Select(Pin pin)
		{
			if (pin != null && (_router.Current != UiRoute.Map || pin.Site == null || !PassesFilter(pin.Lot)))
			{
				return;
			}

			_selected?.Button.RemoveFromClassList(Selected);
			_selected = pin;
			_selected?.Button.AddToClassList(Selected);
			RefreshCard();
		}

		private void Focus()
		{
			if (_router.Current == UiRoute.Map && _selected?.Site != null)
			{
				TownBounds area = _selected.Lot.Bounds;
				_rig.FocusLot(new Bounds(_selected.Center,
					new Vector3(area.MaxX - area.MinX, 0f, area.MaxZ - area.MinZ)));
			}
		}

		private void Visit()
		{
			if (_router.Current != UiRoute.Map || _selected?.Site == null)
			{
				return;
			}

			TownEntrance entrance = _visits.DestinationFor(_selected.Lot);

			if (entrance == null)
			{
				RefreshCard();

				return;
			}

			EnqueueResult result = _visits.Visit(entrance.DestinationId, entrance.Id);

			if (result.Failure == ActionFailure.None)
			{
				_rig.ToggleTownOverview();
				_document.GetComponent<InteractionHudView>()?.Notify(new Notice(NoticeKind.Success, NoticeCategories.Travel, VisitQueuedKey, correlationId: entrance.Id));
			}
			else
			{
				_document.GetComponent<InteractionHudView>()?.ShowFailure(result.Failure);
			}
		}

		private void RefreshText(string language)
		{
			_root.Q<Label>("map-open-label").text = _text.Get("map.open");
			_root.Q<Label>("map-city").text = _text.Get("map.city." + _visits.City.Id);
			_root.Q<Label>("map-hint").text = _text.Get("map.hint");
			_root.Q<Button>("map-close").tooltip = _text.Get("common.close");
			_root.Q<Label>("map-all-label").text = _text.Get("common.all");
			_root.Q<Label>("map-home-label").text = _text.Get(Residential);
			_root.Q<Label>("map-public-label").text = _text.Get(Public);
			_root.Q<Button>("map-focus").text = _text.Get("map.focus");

			foreach (Pin pin in _pins)
			{
				pin.Label.text = _visits.IsHome(pin.Lot) ? _text.Get("map.legend_home")
					: pin.Lot.LabelKey != null ? _text.Get(pin.Lot.LabelKey) : pin.Lot.AddressCode;
				pin.Button.tooltip = LotName(pin.Lot);
			}

			SetFilter(_filter);
			RefreshCard();
		}

		private string LotName(LotDefinition lot)
		{
			return lot.LabelKey != null ? _text.Get(lot.LabelKey)
				: _text.Format(Address, new TextArguments().Text("id", lot.AddressCode));
		}

		private void RefreshCard()
		{
			_card.EnableInClassList(Hidden, _selected == null);
			_destination = _selected == null ? null : _visits.DestinationFor(_selected.Lot);

			if (_selected == null)
			{
				return;
			}

			LotDefinition lot = _selected.Lot;
			bool home = _visits.IsHome(lot);
			bool residential = lot.PlaceId == null;
			_card.EnableInClassList("map-lot--home", home);
			_card.EnableInClassList("map-lot--public", !residential);
			VisualElement icon = _card.Q("map-lot-icon");
			icon.ClearClassList();
			icon.AddToClassList("ui-icon");
			icon.AddToClassList("map-lot__icon");
			icon.AddToClassList(IconOf(lot, home));
			_card.Q<Label>("map-lot-type").text = _text.Get(home ? "home.current" : residential ? Residential : Public);
			_card.Q<Label>("map-lot-name").text = LotName(lot);
			Label residents = _card.Q<Label>("map-lot-residents");
			residents.EnableInClassList(Hidden, !residential);
			residents.text = ResidentsText(lot);
			Label access = _card.Q<Label>("map-lot-access");
			_card.Q("map-lot-access-chip").EnableInClassList("map-lot__chip--limited", _destination == null);
			access.text = _text.Get(_destination == null
				? (residential && !home ? "map.private" : "map.closed") : "map.accessible");
			_visit.text = _text.Get(home ? "map.go_home" : "map.visit");
			_visit.SetEnabled(_destination != null);
		}

		private string ResidentsText(LotDefinition lot)
		{
			IReadOnlyList<Character> known = _visits.KnownResidentsOf(lot);

			if (known.Count == 0)
			{
				return _text.Get("map.residents_unknown");
			}

			List<string> names = new List<string>(known.Count);

			foreach (Character resident in known)
			{
				names.Add(resident.Id == resident.Name ? _text.Get("hud.player") : resident.Name);
			}

			return _text.Format("map.residents", new TextArguments().Text("names", string.Join(", ", names)));
		}

		private sealed class Pin
		{
			public Pin(LotDefinition lot, Transform site)
			{
				Lot = lot;
				Site = site;
				TownBounds bounds = lot.Bounds;
				Center = new Vector3((bounds.MinX + bounds.MaxX) * 0.5f, 0.25f, (bounds.MinZ + bounds.MaxZ) * 0.5f);
			}

			public LotDefinition Lot { get; }
			public Transform Site { get; }
			public Vector3 Center { get; }
			public Button Button { get; set; }
			public Label Label { get; set; }
			public bool Removed { get; set; }
		}
	}
}
