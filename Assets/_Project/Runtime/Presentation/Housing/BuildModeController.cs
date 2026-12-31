using System;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.UI.Common;
using RD.DependencyInjection;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public sealed class BuildModeController : IStartable, ITickable, IDisposable
	{
		private const float PickDistance = 500f;

		private readonly HomeConstruction _construction;
		private readonly HomeBuilding _building;
		private readonly HomeViewController _view;
		private readonly PrototypeCameraController _rig;
		private readonly WorldInputContext _input;
		private readonly UiRouter _router;
		private readonly UiToolkitPointerBlocker _blocker;
		private BuildPreview _preview;
		private CameraPose _previousPose;
		private WallView _previousView;
		private Vector2 _dragStart;
		private HomePlan _plan;
		private bool _isDragging;
		private string _carriedId;
		private Vector2 _lastPoint;

		public BuildModeController(HomeConstruction construction, HomeBuilding building, HomeViewController view, PrototypeCameraController rig,
			WorldInputContext input, UiRouter router, UiToolkitPointerBlocker blocker)
		{
			_construction = construction;
			_building = building;
			_view = view;
			_rig = rig;
			_input = input;
			_router = router;
			_blocker = blocker;
		}

		public event Action Changed;

		public event Action WorldPressed;

		public Func<bool> SearchBackHandler { get; set; }

		public bool IsOpen { get; private set; }

		public BuildTool Tool { get; private set; }

		public BuildVariants Variants { get; private set; } = new BuildVariants(HomeFloor.Wood, HomeFence.Picket, HomePlant.FreshTree,
			HomeWallFinish.SagePaint, false);

		public HomeGoodsAsset Catalogue => _construction.Furnishings.Catalogue;

		public HomeGoods Goods => _construction.Furnishings.Goods;

		public HomeGoodCategory Category { get; private set; }

		public string Good { get; private set; }

		public int Turns { get; private set; }

		public bool IsCarrying => _carriedId != null;

		public bool CanTurn => IsCarrying || Tool == BuildTool.Goods && Good != null;

		public HomeEdit? Edit { get; private set; }

		public HomeQuote Quote { get; private set; }

		public bool CanUndo => _construction.CanUndo;

		public bool CanRedo => _construction.CanRedo;

		public void Start()
		{
			_preview = new BuildPreview(_building, _construction.Furnishings);
			_router.BuildBackHandler = StepBack;
			_router.Changed += OnRouteChanged;
			_construction.Changed += OnHomeChanged;
		}

		public void Dispose()
		{
			_router.Changed -= OnRouteChanged;
			_router.BuildBackHandler = null;
			_construction.Changed -= OnHomeChanged;
			_preview?.Dispose();
		}

		public void Tick()
		{
			_input.Sample();
			bool isTyping = _blocker.IsTextInputFocused;

			if (_input.Build && !isTyping)
			{
				Toggle();
			}

			if (!IsOpen)
			{
				return;
			}

			if (!isTyping)
			{
				ReadShortcuts();
			}

			TrackPointer();
		}

		private void ReadShortcuts()
		{
			if (_input.Undo)
			{
				Undo();
			}
			else if (_input.Redo)
			{
				Redo();
			}

			if (_input.Turn != 0)
			{
				Turn(_input.Turn);
			}
		}

		public void Toggle()
		{
			if (IsOpen)
			{
				_router.Close(UiRoute.Build);
			}
			else if (_view.ShowsOwnInterior)
			{
				_router.Open(UiRoute.Build);
			}
		}

		public void Select(BuildTool tool)
		{
			Tool = tool;
			CancelDrag();
			PutBack();
			Suggest(null);
			Changed?.Invoke();
		}

		public void SelectFloor(HomeFloor floor)
		{
			Variants = new BuildVariants(floor, Variants.Fence, Variants.Plant, Variants.Finish, Variants.WholeRoom);
			Select(BuildTool.Floor);
		}

		public void SelectFence(HomeFence fence)
		{
			Variants = new BuildVariants(Variants.Floor, fence, Variants.Plant, Variants.Finish, Variants.WholeRoom);
			Select(BuildTool.Fence);
		}

		public void SelectPlant(HomePlant plant)
		{
			Variants = new BuildVariants(Variants.Floor, Variants.Fence, plant, Variants.Finish, Variants.WholeRoom);
			Select(BuildTool.Plant);
		}

		public void SelectFinish(HomeWallFinish finish)
		{
			Variants = new BuildVariants(Variants.Floor, Variants.Fence, Variants.Plant, finish, Variants.WholeRoom);
			Select(BuildTool.Finish);
		}

		public void SelectFinishReach(bool wholeRoom)
		{
			Variants = new BuildVariants(Variants.Floor, Variants.Fence, Variants.Plant, Variants.Finish, wholeRoom);
			Select(BuildTool.Finish);
		}

		public void SelectCategory(HomeGoodCategory category)
		{
			Category = category;
			Good = null;
			Select(BuildTool.Goods);
		}

		public void SelectGood(string goodId)
		{
			if (!Goods.TryGet(goodId, out HomeGood good))
			{
				throw new ArgumentException("The catalogue has no good '" + goodId + "'.", nameof(goodId));
			}

			Category = good.Category;
			Good = goodId;
			Select(BuildTool.Goods);
		}

		public void Turn(int quarters)
		{
			if (!CanTurn)
			{
				return;
			}

			Turns = (Turns + quarters + HomeFurnishing.TurnsPerCircle) % HomeFurnishing.TurnsPerCircle;

			if (Edit.HasValue)
			{
				Suggest(PlacementAt(_lastPoint));
			}
		}

		public bool PickUp(string itemId)
		{
			if (!IsOpen || !_plan.TryGetItem(itemId, out HomeFurnishing item))
			{
				return false;
			}

			_carriedId = itemId;
			Turns = item.Turns;
			ShowCarried(false);
			Suggest(null);
			Changed?.Invoke();

			return true;
		}

		public void Suggest(HomeEdit? edit)
		{
			if (Nullable.Equals(edit, Edit))
			{
				return;
			}

			Edit = edit;
			Quote = edit.HasValue ? _construction.Check(edit.Value) : default;
			DrawEdit();
			Changed?.Invoke();
		}

		public void Copy(string itemId)
		{
			if (!_plan.TryGetItem(itemId, out HomeFurnishing item))
			{
				return;
			}

			Turns = item.Turns;
			SelectGood(item.Good);
		}

		public bool Confirm(bool isRepeating = false)
		{
			if (!IsOpen || !Edit.HasValue)
			{
				return false;
			}

			ShowCarried(true);
			HomeQuote quote = _construction.Apply(Edit.Value);

			if (!quote.IsAccepted)
			{
				ShowCarried(false);
				Quote = quote;
				Changed?.Invoke();

				return false;
			}

			HomeEdit placed = Edit.Value;
			_carriedId = null;
			Suggest(null);
			KeepPlacing(placed, isRepeating);

			return true;
		}

		private void KeepPlacing(HomeEdit placed, bool isRepeating)
		{
			if (Tool == BuildTool.Goods && !isRepeating)
			{
				Good = null;
				_preview.HideEdit();
				Changed?.Invoke();
			}
			else if (Tool == BuildTool.Move && isRepeating && _plan.TryGetItem(placed.Item, out HomeFurnishing moved))
			{
				Copy(moved.Id);
			}
		}

		public void Undo()
		{
			PutBack();
			Report(_construction.Undo());
		}

		public void Redo()
		{
			PutBack();
			Report(_construction.Redo());
		}

		private void Report(HomeQuote quote)
		{
			CancelDrag();
			PutBack();
			Edit = null;
			Quote = quote.IsAccepted ? default : quote;
			_preview.HideEdit();
			Changed?.Invoke();
		}

		private void TrackPointer()
		{
			bool isOverUi = _blocker.IsPointerOverUi(_input.Position.x, _input.Position.y);

			if (!_isDragging && (isOverUi || !_input.HasPointer || _input.RightHeld || _input.MiddleHeld))
			{
				ClearSuggestion();

				return;
			}

			if (!TryPoint(0f, out Vector2 point))
			{
				return;
			}

			if (_input.LeftPressed && !isOverUi)
			{
				_isDragging = true;
				_dragStart = point;
				WorldPressed?.Invoke();
			}

			if (Tool == BuildTool.Goods || Tool == BuildTool.Move || Tool == BuildTool.Sell || Tool == BuildTool.Copy)
			{
				TrackGoods(point);

				return;
			}

			HomeWallFace? pointedFace = Tool == BuildTool.Finish ? PointedFace() : null;
			HomeEdit? edit = pointedFace.HasValue
				? BuildToolRules.FinishOn(pointedFace, Variants)
				: BuildToolRules.EditFor(Tool, Variants, _plan, _isDragging ? _dragStart : point, point);

			if (edit.HasValue)
			{
				Suggest(edit);
			}
			else
			{
				ClearSuggestion();

				if (Tool == BuildTool.Wall || Tool == BuildTool.Room || Tool == BuildTool.Fence || Tool == BuildTool.Pool)
				{
					_preview.ShowCursor(point);
				}
			}

			if (_isDragging && !_input.LeftHeld)
			{
				_isDragging = false;
				Confirm();
			}
		}

		private void TrackGoods(Vector2 point)
		{
			_lastPoint = point;
			string pointedId = CanTurn ? null : PointedItem(point);
			HomeEdit? edit = CanTurn ? PlacementAt(point) : Tool == BuildTool.Sell && pointedId != null ? HomeEdit.SellItem(pointedId) : (HomeEdit?)null;

			if (edit.HasValue)
			{
				Suggest(edit);
			}
			else
			{
				ClearSuggestion();
			}

			if ((Tool == BuildTool.Move || Tool == BuildTool.Copy) && pointedId != null)
			{
				_preview.ShowItem(pointedId, _plan, true);
			}

			if (!_isDragging || _input.LeftHeld)
			{
				return;
			}

			_isDragging = false;

			if (Tool == BuildTool.Move && !IsCarrying)
			{
				PickUp(pointedId);
			}
			else if (Tool == BuildTool.Copy)
			{
				Copy(pointedId);
			}
			else
			{
				Confirm(_input.Repeat);
			}
		}

		private HomeEdit? PlacementAt(Vector2 point)
		{
			string goodId = Good;

			if (IsCarrying && _plan.TryGetItem(_carriedId, out HomeFurnishing carried))
			{
				goodId = carried.Good;
			}

			if (!Goods.TryGet(goodId, out HomeGood good))
			{
				return null;
			}

			Vector2Int place = GoodsPlacementRules.Snap(_plan, good, Turns, point);
			string supportId = null;

			if (good.NeedsSurface)
			{
				HomeFurnishing? support = GoodsPlacementRules.SupportUnder(_plan, Goods, PointOnSurface, SurfaceHeightOf);

				if (support.HasValue && Goods.TryGet(support.Value.Good, out HomeGood furniture))
				{
					place = GoodsPlacementRules.SnapOnSurface(furniture.SurfaceOf(support.Value).Value, good, Turns, PointOnSurface(support.Value).Value);
					supportId = support.Value.Id;
				}
			}

			return IsCarrying
				? HomeEdit.MoveItem(_carriedId, place.x, place.y, Turns, supportId)
				: HomeEdit.PlaceItem(goodId, place.x, place.y, Turns, supportId);
		}

		private float SurfaceHeightOf(HomeFurnishing item)
		{
			return Catalogue.EntryOf(item.Good).SurfaceHeight;
		}

		private Vector2? PointOnSurface(HomeFurnishing item)
		{
			return TryPoint(SurfaceHeightOf(item), out Vector2 point) ? point : (Vector2?)null;
		}

		private string PointedItem(Vector2 point)
		{
			Ray ray = _rig.ViewCamera.ScreenPointToRay(_input.Position);
			string nearestId = null;
			float nearest = float.PositiveInfinity;

			foreach (RaycastHit hit in Physics.RaycastAll(ray, PickDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
			{
				if (hit.distance < nearest && hit.collider.TryGetComponent(out HomeFurniture furniture))
				{
					nearestId = furniture.Item.Id;
					nearest = hit.distance;
				}
			}

			return nearestId ?? GoodsPlacementRules.ItemAt(_plan, Goods, point)?.Id;
		}

		private HomeWallFace? PointedFace()
		{
			Ray ray = _rig.ViewCamera.ScreenPointToRay(_input.Position);
			HomeWallFace? nearestFace = null;
			float nearest = float.PositiveInfinity;

			foreach (RaycastHit hit in Physics.RaycastAll(ray, PickDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
			{
				if (hit.distance >= nearest || !hit.collider.transform.IsChildOf(_building.Structure) || IsAboveLoweredWall(hit.point))
				{
					continue;
				}

				HomeWallFace? face = BuildToolRules.FaceAt(_plan, _building.ToPlan(hit.point), _building.transform.InverseTransformDirection(hit.normal));

				if (face.HasValue)
				{
					nearestFace = face;
					nearest = hit.distance;
				}
			}

			return nearestFace;
		}

		private bool IsAboveLoweredWall(Vector3 surfacePoint)
		{
			return _building.transform.InverseTransformPoint(surfacePoint).y > WallSketch.StubHeight && _view.IsSeeThrough(surfacePoint);
		}

		private void ShowCarried(bool isShown)
		{
			if (_construction.Furnishings.TryGet(_carriedId, out HomeFurniture furniture))
			{
				furniture.gameObject.SetActive(isShown);
			}
		}

		private bool PutBack()
		{
			if (!IsCarrying)
			{
				return false;
			}

			ShowCarried(true);
			_carriedId = null;

			return true;
		}

		private bool StepBack()
		{
			if (SearchBackHandler != null && SearchBackHandler())
			{
				return true;
			}

			bool isStepped = CancelDrag() | PutBack();

			if (!isStepped && Tool == BuildTool.Goods && Good != null)
			{
				Good = null;
				isStepped = true;
			}

			if (isStepped)
			{
				Suggest(null);
				Changed?.Invoke();
			}

			return isStepped;
		}

		private bool TryPoint(float height, out Vector2 point)
		{
			point = default;
			Ray ray = _rig.ViewCamera.ScreenPointToRay(_input.Position);

			if (!new Plane(Vector3.up, _building.transform.position + Vector3.up * height).Raycast(ray, out float distance))
			{
				return false;
			}

			point = _building.ToPlan(ray.GetPoint(distance));

			return true;
		}

		private void ClearSuggestion()
		{
			_preview.HideEdit();

			if (Edit.HasValue)
			{
				Suggest(null);
			}
		}

		private bool CancelDrag()
		{
			if (!_isDragging)
			{
				return false;
			}

			_isDragging = false;
			Suggest(null);

			return true;
		}

		private void DrawEdit()
		{
			if (Edit.HasValue)
			{
				_preview.ShowEdit(Edit.Value, _plan, Quote.IsAccepted);
			}
			else
			{
				_preview.HideEdit();
			}
		}

		private void OnRouteChanged()
		{
			bool isOpen = _router.Contains(UiRoute.Build);

			if (isOpen == IsOpen)
			{
				return;
			}

			IsOpen = isOpen;
			_isDragging = false;
			PutBack();
			Edit = null;
			Quote = default;

			if (isOpen)
			{
				_previousPose = _rig.Target;
				_previousView = _view.View;
				_construction.Survey();
				_plan = _construction.Plan;
				_preview.ShowGrid(_plan);
			}
			else
			{
				_preview.Hide();
				_view.SetView(_previousView);
				_rig.MoveTo(_previousPose);
			}

			Changed?.Invoke();
		}

		private void OnHomeChanged()
		{
			_plan = _construction.Plan;
			Changed?.Invoke();
		}
	}
}
