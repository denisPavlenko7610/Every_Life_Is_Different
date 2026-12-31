using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Housing;
using RD.DependencyInjection;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Build
{
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	public sealed class BuildModeView : IStartable, ITickable, IDisposable
	{
		private const string Hidden = "hidden";
		private const string BuildClass = "build-mode";
		private const string ToolSelected = "build-tool--selected";
		private const string FloorSelected = "build-floor--selected";
		private const string Refused = "build-message--refused";
		private const string AmountArgument = "amount";
		private const string CategoryPrefix = "build-goods-";
		private const string RestBonusKey = "build.rest_bonus";

		private static readonly Dictionary<HomeFloor, string> FloorNames = new Dictionary<HomeFloor, string>
		{
			{ HomeFloor.Wood, "wood" },
			{ HomeFloor.LightWood, "light" },
			{ HomeFloor.Tile, "tile" },
			{ HomeFloor.Stone, "stone" },
			{ HomeFloor.None, "none" }
		};

		private static readonly Dictionary<HomeFence, string> FenceNames = new Dictionary<HomeFence, string>
		{
			{ HomeFence.Picket, "picket" },
			{ HomeFence.Board, "board" },
			{ HomeFence.Hedge, "hedge" }
		};

		private static readonly Dictionary<HomePlant, string> PlantNames = new Dictionary<HomePlant, string>
		{
			{ HomePlant.FreshTree, "fresh" },
			{ HomePlant.DeepTree, "deep" },
			{ HomePlant.BlossomTree, "blossom" },
			{ HomePlant.Pine, "pine" },
			{ HomePlant.Bush, "bush" },
			{ HomePlant.FlowerBush, "flowers" }
		};

		private static readonly Dictionary<HomeWallFinish, string> FinishNames = new Dictionary<HomeWallFinish, string>
		{
			{ HomeWallFinish.WhitePaint, "white" },
			{ HomeWallFinish.SagePaint, "sage" },
			{ HomeWallFinish.BluePaint, "blue" },
			{ HomeWallFinish.RosePaint, "rose" },
			{ HomeWallFinish.StripedPaper, "stripes" },
			{ HomeWallFinish.FloralPaper, "floral" },
			{ HomeWallFinish.Tile, "tile" },
			{ HomeWallFinish.Planks, "planks" },
			{ HomeWallFinish.Siding, "siding" },
			{ HomeWallFinish.Brick, "brick" },
			{ HomeWallFinish.None, "none" }
		};

		private static readonly Dictionary<bool, string> FinishReachNames = new Dictionary<bool, string>
		{
			{ false, "wall" },
			{ true, "room" }
		};

		private readonly UIDocument _document;
		private readonly VisualTreeAsset _layout;
		private readonly TextService _text;
		private readonly BuildModeController _build;
		private readonly HomeViewController _home;
		private readonly Dictionary<BuildTool, Button> _tools = new Dictionary<BuildTool, Button>();
		private readonly Dictionary<HomeFloor, Button> _floors = new Dictionary<HomeFloor, Button>();
		private readonly Dictionary<HomeFence, Button> _fences = new Dictionary<HomeFence, Button>();
		private readonly Dictionary<HomePlant, Button> _plants = new Dictionary<HomePlant, Button>();
		private readonly Dictionary<HomeWallFinish, Button> _finishes = new Dictionary<HomeWallFinish, Button>();
		private readonly Dictionary<bool, Button> _finishReaches = new Dictionary<bool, Button>();
		private readonly Dictionary<HomeGoodCategory, Button> _categories = new Dictionary<HomeGoodCategory, Button>();
		private readonly Dictionary<string, Button> _goods = new Dictionary<string, Button>(StringComparer.Ordinal);
		private List<HomeGood> _shown = new List<HomeGood>();
		private VisualElement _goodsPanel;
		private VisualElement _cards;
		private TextField _search;
		private Button _sort;
		private Label _nothing;
		private GoodsOrder _order;
		private Button _turn;
		private VisualElement _hudRoot;
		private VisualElement _panel;
		private VisualElement _floorRow;
		private VisualElement _fenceRow;
		private VisualElement _plantRow;
		private VisualElement _finishRow;
		private VisualElement _message;
		private Label _hint;
		private Label _cost;
		private Button _open;
		private Button _undo;
		private Button _redo;

		public BuildModeView(UIDocument document, [InjectKey("buildLayout")] VisualTreeAsset layout, TextService text, BuildModeController build,
			HomeViewController home)
		{
			_document = document;
			_layout = layout;
			_text = text;
			_build = build;
			_home = home;
		}

		public void Start()
		{
			_hudRoot = _document.rootVisualElement.Q("hud-root");
			VisualElement root = _layout.Instantiate();
			root.AddToClassList("ui-layer");
			root.pickingMode = PickingMode.Ignore;
			_hudRoot.Q("panel-layer").Add(root);
			_panel = root.Q("build-mode");
			_floorRow = root.Q("build-floors");
			_fenceRow = root.Q("build-fences");
			_plantRow = root.Q("build-plants");
			_finishRow = root.Q("build-finishes");
			_goodsPanel = root.Q("build-goods-panel");
			_message = root.Q("build-message");
			_hint = root.Q<Label>("build-hint");
			_cost = root.Q<Label>("build-cost");
			_open = _hudRoot.Q<Button>("camera-build");
			_open.clicked += _build.Toggle;

			foreach (BuildTool tool in Enum.GetValues(typeof(BuildTool)))
			{
				_tools.Add(tool, Wire("build-" + NameOf(tool), () => _build.Select(tool)));
			}

			foreach (KeyValuePair<HomeFloor, string> floor in FloorNames)
			{
				_floors.Add(floor.Key, Wire("build-floor-" + floor.Value, () => _build.SelectFloor(floor.Key)));
			}

			foreach (KeyValuePair<HomeFence, string> fence in FenceNames)
			{
				_fences.Add(fence.Key, Wire("build-fence-" + fence.Value, () => _build.SelectFence(fence.Key)));
			}

			foreach (KeyValuePair<HomePlant, string> plant in PlantNames)
			{
				_plants.Add(plant.Key, Wire("build-plant-" + plant.Value, () => _build.SelectPlant(plant.Key)));
			}

			foreach (KeyValuePair<HomeWallFinish, string> finish in FinishNames)
			{
				_finishes.Add(finish.Key, Wire("build-finish-" + finish.Value, () => _build.SelectFinish(finish.Key)));
			}

			foreach (KeyValuePair<bool, string> reach in FinishReachNames)
			{
				_finishReaches.Add(reach.Key, Wire("build-finish-" + reach.Value, () => _build.SelectFinishReach(reach.Key)));
			}

			foreach (HomeGoodCategory category in Enum.GetValues(typeof(HomeGoodCategory)))
			{
				_categories.Add(category, Wire(CategoryPrefix + NameOf(category), () => OpenCategory(category)));
			}

			_cards = root.Q("build-goods-cards");
			AddGoods(_cards);
			_search = root.Q<TextField>("build-search");
			_search.RegisterValueChangedCallback(OnSearchChanged);
			_nothing = root.Q<Label>("build-nothing");
			_sort = Wire("build-sort", CycleOrder);
			_build.SearchBackHandler = LeaveSearch;
			_build.WorldPressed += BlurSearch;
			_turn = Wire("build-rotate", () => _build.Turn(1));
			_undo = Wire("build-undo", _build.Undo);
			_redo = Wire("build-redo", _build.Redo);
			Wire("build-done", _build.Toggle);
			_build.Changed += Refresh;
			_text.LanguageChanged += RefreshText;
			RefreshText(_text.Language);
		}

		public void Tick()
		{
			_open?.EnableInClassList(Hidden, !_home.ShowsOwnInterior || _build.IsOpen);
		}

		public void Dispose()
		{
			_build.Changed -= Refresh;
			_build.WorldPressed -= BlurSearch;
			_build.SearchBackHandler = null;
			_search?.UnregisterValueChangedCallback(OnSearchChanged);
			_text.LanguageChanged -= RefreshText;

			if (_open != null)
			{
				_open.clicked -= _build.Toggle;
			}

			_open = null;
		}

		private void AddGoods(VisualElement cards)
		{
			foreach (HomeGood good in _build.Goods.All)
			{
				Button card = new Button(() => Choose(good.Id)) { name = "build-good-" + good.Id };
				card.AddToClassList("button");
				card.AddToClassList("build-good");
				VisualElement icon = new VisualElement { pickingMode = PickingMode.Ignore };
				icon.AddToClassList("build-good__icon");
				icon.style.backgroundImage = new StyleBackground(_build.Catalogue.EntryOf(good.Id).Icon);
				card.Add(icon);
				card.Add(CardLabel("build-good__name"));
				card.Add(CardLabel("build-good__price"));
				card.Add(CardLabel("build-good__bonus"));
				cards.Add(card);
				_goods.Add(good.Id, card);
			}
		}

		private void Choose(string goodId)
		{
			BlurSearch();
			_build.SelectGood(goodId);
		}

		private void OpenCategory(HomeGoodCategory category)
		{
			BlurSearch();
			_search.SetValueWithoutNotify(string.Empty);
			_build.SelectCategory(category);
		}

		private void CycleOrder()
		{
			_order = GoodsListRules.Next(_order);
			RefreshSortLabel();
			RefreshGoods();
		}

		private void OnSearchChanged(ChangeEvent<string> change)
		{
			RefreshGoods();
		}

		private bool IsSearchFocused()
		{
			return _search.focusController?.focusedElement is VisualElement focused && (focused == _search || _search.Contains(focused));
		}

		private void BlurSearch()
		{
			if (IsSearchFocused())
			{
				_search.Blur();
			}
		}

		private bool LeaveSearch()
		{
			if (_build.Tool != BuildTool.Goods || !IsSearchFocused() && string.IsNullOrEmpty(_search.value))
			{
				return false;
			}

			BlurSearch();
			_search.value = string.Empty;

			return true;
		}

		private void RefreshSortLabel()
		{
			_sort.text = _text.Get("build.sort_" + NameOf(_order));
		}

		private void RefreshGoods()
		{
			CultureInfo culture = CultureInfo.GetCultureInfo(LocaleCodes.IsSupported(_text.Language)
				? _text.Language.Replace('_', '-')
				: LocaleCodes.English);
			List<HomeGood> shown = GoodsListRules.Arrange(_build.Goods.All, _build.Category, _search.value, _order,
				good => _text.Get(_build.Catalogue.EntryOf(good.Id).NameKey), culture);

			_nothing.EnableInClassList(Hidden, shown.Count > 0);

			if (_shown.SequenceEqual(shown))
			{
				return;
			}

			_shown = shown;

			foreach (Button card in _goods.Values)
			{
				card.AddToClassList(Hidden);
			}

			foreach (HomeGood good in shown)
			{
				Button card = _goods[good.Id];
				card.RemoveFromClassList(Hidden);
				_cards.Add(card);
			}
		}

		private static Label CardLabel(string style)
		{
			Label label = new Label { pickingMode = PickingMode.Ignore };
			label.AddToClassList(style);

			return label;
		}

		private Button Wire(string name, Action action)
		{
			Button button = _panel.Q<Button>(name);
			button.clicked += action;

			return button;
		}

		private void RefreshText(string language)
		{
			_open.tooltip = _text.Get("hud.build");
			_panel.Q<Label>("build-title").text = _text.Get("build.title");

			foreach (BuildTool tool in _tools.Keys)
			{
				SetLabel(NameOf(tool));
			}

			SetVariantLabels("floor", FloorNames.Values);
			SetVariantLabels("fence", FenceNames.Values);
			SetVariantLabels("plant", PlantNames.Values);
			SetVariantLabels("finish", FinishNames.Values);
			SetVariantLabels("finish", FinishReachNames.Values);

			foreach (HomeGoodCategory category in _categories.Keys)
			{
				_categories[category].text = _text.Get("build.goods_" + NameOf(category));
			}

			foreach (HomeGood good in _build.Goods.All)
			{
				HomeGoodsAsset.Entry entry = _build.Catalogue.EntryOf(good.Id);
				Button card = _goods[good.Id];
				card.tooltip = _text.Get(entry.DescriptionKey);
				card.Q<Label>(className: "build-good__name").text = _text.Get(entry.NameKey);
				card.Q<Label>(className: "build-good__price").text = _text.FormatValue(AmountArgument,
					new TextArguments().Money(AmountArgument, Money.FromMinorUnits(good.Price)));

				if (good.RestBonusPercent > 0)
				{
					card.Q<Label>(className: "build-good__bonus").text = _text.Format(RestBonusKey,
						new TextArguments().Percent(AmountArgument, good.RestBonusPercent));
				}
			}

			_search.textEdition.placeholder = _text.Get("build.search");
			_nothing.text = _text.Get("build.nothing_found");
			RefreshSortLabel();
			SetLabel("rotate");
			SetLabel("undo");
			SetLabel("redo");
			SetLabel("done");
			Refresh();
		}

		private void SetVariantLabels(string group, IEnumerable<string> names)
		{
			foreach (string name in names)
			{
				_panel.Q<Label>("build-" + group + "-" + name + "-label").text = _text.Get("build." + group + "_" + name);
			}
		}

		private static void Mark<T>(Dictionary<T, Button> buttons, T selected, string style)
		{
			foreach (KeyValuePair<T, Button> button in buttons)
			{
				button.Value.EnableInClassList(style, EqualityComparer<T>.Default.Equals(button.Key, selected));
			}
		}

		private void SetLabel(string name)
		{
			_panel.Q<Label>("build-" + name + "-label").text = _text.Get("build." + name);
		}

		private void Refresh()
		{
			_panel.EnableInClassList(Hidden, !_build.IsOpen);
			_hudRoot.EnableInClassList(BuildClass, _build.IsOpen);

			Mark(_tools, _build.Tool, ToolSelected);
			Mark(_floors, _build.Variants.Floor, FloorSelected);
			Mark(_fences, _build.Variants.Fence, FloorSelected);
			Mark(_plants, _build.Variants.Plant, FloorSelected);
			Mark(_finishes, _build.Variants.Finish, FloorSelected);
			Mark(_finishReaches, _build.Variants.WholeRoom, FloorSelected);
			Mark(_categories, _build.Category, FloorSelected);
			Mark(_goods, _build.Good, FloorSelected);
			_goodsPanel.EnableInClassList(Hidden, _build.Tool != BuildTool.Goods);
			RefreshGoods();

			if (!_build.IsOpen || _build.Tool != BuildTool.Goods)
			{
				BlurSearch();
			}

			_turn.SetEnabled(_build.CanTurn);
			_fenceRow.EnableInClassList(Hidden, _build.Tool != BuildTool.Fence);
			_plantRow.EnableInClassList(Hidden, _build.Tool != BuildTool.Plant);
			_finishRow.EnableInClassList(Hidden, _build.Tool != BuildTool.Finish);
			_floorRow.EnableInClassList(Hidden, _build.Tool != BuildTool.Floor);
			_undo.SetEnabled(_build.CanUndo);
			_redo.SetEnabled(_build.CanRedo);
			HomeQuote quote = _build.Quote;
			string reason = ReasonFor(quote.Failure);
			_message.EnableInClassList(Refused, reason != null);
			_hint.text = _text.Get(reason ?? (_build.IsCarrying ? "build.hint_carry" : HintFor(_build.Tool)));
			bool hasPrice = quote.Plan != null && !quote.Cost.IsZero;
			_cost.EnableInClassList(Hidden, !hasPrice);

			if (hasPrice)
			{
				bool isPaid = quote.Cost.IsPositive;
				Money amount = isPaid ? quote.Cost : -quote.Cost;
				_cost.text = _text.Format(isPaid ? "build.cost" : "build.refund", new TextArguments().Money(AmountArgument, amount));
			}
		}

		private static string NameOf(Enum value)
		{
			return value.ToString().ToLowerInvariant();
		}

		private static string HintFor(BuildTool tool)
		{
			switch (tool)
			{
				case BuildTool.Door:
				case BuildTool.Window:
					return "build.hint_opening";
				default:
					return "build.hint_" + NameOf(tool);
			}
		}

		private static string ReasonFor(HomeEditFailure failure)
		{
			switch (failure)
			{
				case HomeEditFailure.OutsideLot:
					return "build.fail_outside";
				case HomeEditFailure.ObjectInTheWay:
					return "build.fail_object";
				case HomeEditFailure.PersonInTheWay:
					return "build.fail_person";
				case HomeEditFailure.PathBlocked:
					return "build.fail_path";
				case HomeEditFailure.NeedsWall:
					return "build.fail_wall";
				case HomeEditFailure.OpeningInTheWay:
					return "build.fail_opening";
				case HomeEditFailure.FloorNeeded:
					return "build.fail_floor";
				case HomeEditFailure.NotEnoughMoney:
					return "build.fail_money";
				case HomeEditFailure.NeedsYard:
					return "build.fail_yard";
				case HomeEditFailure.NeedsFence:
					return "build.fail_fence";
				case HomeEditFailure.PoolInTheWay:
					return "build.fail_pool";
				case HomeEditFailure.PoolTooNarrow:
					return "build.fail_narrow";
				case HomeEditFailure.NeedsRoof:
					return "build.fail_roof";
				case HomeEditFailure.NeedsAccess:
					return "build.fail_access";
				case HomeEditFailure.InUse:
					return "build.fail_use";
				case HomeEditFailure.NeedsSurface:
					return "build.fail_surface";
				default:
					return null;
			}
		}
	}
}
