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
using RD.DependencyInjection;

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
		private const float MarkerMargin = 24f;
		private const float MarkerGap = 8f;
		private readonly UIDocument _document;
		private readonly VisualTreeAsset _layout;
		private readonly TownVisits _visits;
		private readonly UiRouter _router;
		private readonly WorldInputContext _input;
		private readonly TextService _text;
		private readonly PrototypeCameraController _rig;
		private readonly Transform _locations;
		private readonly List<Pin> _pins = new List<Pin>();
		private readonly List<Rect> _placedPinBounds = new List<Rect>();
		private readonly List<Rect> _reservedPinBounds = new List<Rect>();
		private Camera _camera;
		private VisualElement _root;
		private VisualElement _hudRoot;
		private VisualElement _overview;
		private VisualElement _heading;
		private VisualElement _card;
		private VisualElement _timePanel;
		private Button _open;
		private Button _all;
		private Button _homes;
		private Button _public;
		private Button _visit;
		private TextField _search;
		private Pin _selected;
		private TownEntrance _destination;
		private int _filter;

		public TownMapView(UIDocument document, [InjectKey("townMapLayout")] VisualTreeAsset layout, TownVisits visits,
			UiRouter router, WorldInputContext input, TextService text, PrototypeCameraController rig,
			[InjectKey("townLocations")] Transform locations)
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
			_heading = _root.Q("map-heading");
			_card = _root.Q("map-lot");
			_timePanel = _hudRoot.Q("time-panel");
			_open = Wire("map-open", ToggleOverview);
			Wire("map-close", ToggleOverview);
			_all = Wire("map-all", () => SetFilter(0));
			_homes = Wire("map-home-filter", () => SetFilter(1));
			_public = Wire("map-public-filter", () => SetFilter(2));
			_search = _root.Q<TextField>("map-search");
			_search.RegisterValueChangedCallback(OnSearchChanged);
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
			_placedPinBounds.Clear();
			_reservedPinBounds.Clear();

			if (showingMap)
			{
				AddReservedBounds(_heading);

				if (!_card.ClassListContains(Hidden))
				{
					AddReservedBounds(_card);
				}

				AddReservedBounds(_timePanel);
			}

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

				if (!showingMap || pin.Removed || !PassesFilter(pin.Lot) || !pin.SearchMatch)
				{
					pin.Button.EnableInClassList(Hidden, true);

					continue;
				}

				Vector3 point = pin.Center;
				Vector3 viewport = _camera.WorldToViewportPoint(point);

				if (viewport.z <= 0f)
				{
					pin.Button.EnableInClassList(Hidden, true);

					continue;
				}

				pin.Button.EnableInClassList(Hidden, false);
				Vector2 position = RuntimePanelUtils.CameraTransformWorldToPanel(_root.panel, point, _camera);
				Vector2 local = _root.WorldToLocal(position);
				float scale = Mathf.Clamp(NominalOrthographicSize / _rig.Current.OrthographicSize, MinPinScale, MaxPinScale);
				pin.Button.style.scale = new Scale(Vector2.one * scale);
				PositionPin(pin, local, _root.contentRect, scale);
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
			_search?.UnregisterValueChangedCallback(OnSearchChanged);
			_root?.RemoveFromHierarchy();
			_hudRoot?.RemoveFromClassList(MapMode);
			_pins.Clear();
			_selected = null;
			_destination = null;
			_root = null;
		}

		private void OnSearchChanged(ChangeEvent<string> changeEvent)
		{
			foreach (Pin pin in _pins)
			{
				pin.SearchMatch = MatchesSearch(pin.Lot);
				pin.Button.EnableInClassList(Hidden, pin.Removed || !PassesFilter(pin.Lot) || !pin.SearchMatch);
			}

			if (_selected != null && !_selected.SearchMatch)
			{
				Select(null);
			}
		}

		private void AddReservedBounds(VisualElement element)
		{
			if (element == null || element.resolvedStyle.display == DisplayStyle.None)
			{
				return;
			}

			Rect bounds = LocalBounds(element);

			if (bounds.width <= 0f || bounds.height <= 0f)
			{
				return;
			}

			_reservedPinBounds.Add(bounds);
		}

		private Rect LocalBounds(VisualElement element)
		{
			Rect worldBounds = element.worldBound;
			Vector2 min = _root.WorldToLocal(worldBounds.min);
			Vector2 max = _root.WorldToLocal(worldBounds.max);

			return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
		}

		private void PositionPin(Pin pin, Vector2 desired, Rect area, float scale)
		{
			Rect currentBounds = LocalBounds(pin.Button);
			float width = Mathf.Max(Mathf.Max(pin.Button.layout.width * scale, currentBounds.width), 120f * scale)
				+ MarkerGap * 2f;
			float height = Mathf.Max(Mathf.Max(pin.Button.layout.height * scale, currentBounds.height), 48f * scale)
				+ MarkerGap * 2f;
			Vector2 position = ClampMarker(desired, width, height, area);
			Rect bounds = MarkerBounds(position, width, height);

			for (int attempt = 0; attempt < _pins.Count * 8 && OverlapsMarker(bounds); attempt++)
			{
				position = ClampMarker(desired + MarkerOffset(attempt, width, height), width, height, area);
				bounds = MarkerBounds(position, width, height);
			}

			pin.Button.style.left = position.x;
			pin.Button.style.top = position.y;
			_placedPinBounds.Add(bounds);
		}

		private bool OverlapsMarker(Rect bounds)
		{
			foreach (Rect reserved in _reservedPinBounds)
			{
				if (bounds.Overlaps(reserved))
				{
					return true;
				}
			}

			foreach (Rect placed in _placedPinBounds)
			{
				if (bounds.Overlaps(placed))
				{
					return true;
				}
			}

			return false;
		}

		private static Vector2 ClampMarker(Vector2 position, float width, float height, Rect area)
		{
			float minX = area.xMin + MarkerMargin + width * 0.5f;
			float maxX = area.xMax - MarkerMargin - width * 0.5f;
			float minY = area.yMin + MarkerMargin + height;
			float maxY = area.yMax - MarkerMargin;

			return new Vector2(
				Mathf.Clamp(position.x, minX, Mathf.Max(minX, maxX)),
				Mathf.Clamp(position.y, minY, Mathf.Max(minY, maxY)));
		}

		private static Rect MarkerBounds(Vector2 position, float width, float height)
		{
			return new Rect(position.x - width * 0.5f, position.y - height, width, height);
		}

		private static Vector2 MarkerOffset(int attempt, float width, float height)
		{
			int ring = attempt / 8 + 1;
			float horizontal = (width + MarkerGap) * ring;
			float vertical = (height + MarkerGap) * ring;

			switch (attempt % 8)
			{
				case 0:
					return new Vector2(horizontal, 0f);
				case 1:
					return new Vector2(-horizontal, 0f);
				case 2:
					return new Vector2(0f, -vertical);
				case 3:
					return new Vector2(0f, vertical);
				case 4:
					return new Vector2(horizontal, -vertical);
				case 5:
					return new Vector2(-horizontal, -vertical);
				case 6:
					return new Vector2(horizontal, vertical);
				default:
					return new Vector2(-horizontal, vertical);
			}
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
				pin.SearchMatch = MatchesSearch(pin.Lot);
				pin.Button.EnableInClassList(Hidden, pin.Removed || !PassesFilter(pin.Lot) || !pin.SearchMatch);
			}

			if (_selected != null && (!PassesFilter(_selected.Lot) || !_selected.SearchMatch))
			{
				Select(null);
			}
		}

		private bool PassesFilter(LotDefinition lot)
		{
			return _filter == 0 || (_filter == 2) == (lot.PlaceId != null);
		}

		private bool MatchesSearch(LotDefinition lot)
		{
			string query = _search.value.Trim();

			if (string.IsNullOrEmpty(query))
			{
				return true;
			}

			if (ContainsSearchText(LotName(lot), query) || ContainsSearchText(lot.AddressCode, query)
				|| ContainsSearchText(lot.Id, query))
			{
				return true;
			}

			IReadOnlyList<Character> knownResidents = _visits.KnownResidentsOf(lot);

			foreach (Character resident in knownResidents)
			{
				string name = resident.Id == resident.Name ? _text.Get("hud.player") : resident.Name;

				if (ContainsSearchText(name, query))
				{
					return true;
				}
			}

			return false;
		}

		private static bool ContainsSearchText(string value, string query)
		{
			return !string.IsNullOrEmpty(value) && value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
		}

		private void Select(Pin pin)
		{
			if (pin != null && (_router.Current != UiRoute.Map || pin.Site == null || !PassesFilter(pin.Lot) || !pin.SearchMatch))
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
			_search.label = _text.Get("common.search");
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
			public bool SearchMatch { get; set; } = true;
		}
	}
}
