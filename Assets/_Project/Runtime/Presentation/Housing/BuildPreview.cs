using System;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Gameplay.Housing;
using UnityEngine;
using UnityEngine.Rendering;

namespace LifeSim.Presentation.Housing
{
	public sealed class BuildPreview : IDisposable
	{
		private const float GridLevel = 0.07f;
		private const float GridLine = 0.025f;
		private const float FloorLevel = 0.09f;
		private const float GroundLevel = 0.16f;
		private const float PlantHeight = 1.8f;
		private const float PlantBreadth = 0.7f;
		private const float WallBreadth = 0.26f;
		private const float WallHeight = 1f;
		private const float NodeBreadth = 0.3f;
		private const float GateHeight = 1.3f;
		private const float GhostMargin = 0.03f;
		private const float FinishMark = 0.08f;
		private const float FinishDepth = 0.2f;

		private readonly HomeBuilding _building;
		private readonly HomeFurnishings _furnishings;
		private readonly Dictionary<(string Good, string Item), GoodGhost> _ghosts = new Dictionary<(string Good, string Item), GoodGhost>();
		private readonly Mesh _gridMesh;
		private readonly Mesh _editMesh;
		private readonly MeshRenderer _grid;
		private readonly MeshRenderer _edit;

		public BuildPreview(HomeBuilding building, HomeFurnishings furnishings)
		{
			_building = building;
			_furnishings = furnishings;
			_gridMesh = new Mesh { name = "Build Grid" };
			_editMesh = new Mesh { name = "Build Preview" };
			_grid = Create(_gridMesh);
			_edit = Create(_editMesh);
		}

		public bool ShowsEdit => _edit != null && _edit.enabled;

		public void ShowGrid(HomePlan plan)
		{
			MeshSketch sketch = new MeshSketch();
			float width = plan.Width * HomePlan.CellSize;
			float depth = plan.Depth * HomePlan.CellSize;

			for (int x = 0; x <= plan.Width; x++)
			{
				sketch.Box(_building.Style.Grid, At(x * HomePlan.CellSize, depth * 0.5f, GridLevel), new Vector3(GridLine, 0.002f, depth));
			}

			for (int z = 0; z <= plan.Depth; z++)
			{
				sketch.Box(_building.Style.Grid, At(width * 0.5f, z * HomePlan.CellSize, GridLevel), new Vector3(width, 0.002f, GridLine));
			}

			Draw(_grid, _gridMesh, sketch);
		}

		public void ShowCursor(Vector2 point)
		{
			MeshSketch sketch = new MeshSketch();
			Vector2 node = new Vector2(Mathf.Round(point.x / HomePlan.CellSize), Mathf.Round(point.y / HomePlan.CellSize)) * HomePlan.CellSize;
			sketch.Box(_building.Style.PreviewAccepted, At(node.x, node.y, WallHeight * 0.5f), new Vector3(NodeBreadth, WallHeight, NodeBreadth));
			Draw(_edit, _editMesh, sketch);
		}

		public void ShowEdit(HomeEdit edit, HomePlan plan, bool accepted)
		{
			HideGhosts();
			MeshSketch sketch = new MeshSketch();
			Material material = accepted ? _building.Style.PreviewAccepted : _building.Style.PreviewRefused;

			switch (edit.Kind)
			{
				case HomeEditKind.Floor:
					Box(sketch, material, edit.FromX, edit.FromZ, edit.ToX + 1, edit.ToZ + 1, 0f, FloorLevel, 0f);
					break;
				case HomeEditKind.Ground:
					Box(sketch, material, edit.FromX, edit.FromZ, edit.ToX + 1, edit.ToZ + 1, 0f, GroundLevel, 0f);
					break;
				case HomeEditKind.FillPool:
					Pool(sketch, material, edit, plan);
					break;
				case HomeEditKind.Plant:
				case HomeEditKind.RemovePlant:
					Box(sketch, material, edit.FromX, edit.FromZ, edit.FromX, edit.FromZ, 0f, PlantHeight, PlantBreadth);
					break;
				case HomeEditKind.Fence:
				case HomeEditKind.Wall:
					Box(sketch, material, edit.FromX, edit.FromZ, edit.ToX, edit.ToZ, 0f, WallHeight, WallBreadth);
					break;
				case HomeEditKind.Room:
					Box(sketch, material, edit.FromX, edit.FromZ, edit.ToX, edit.FromZ, 0f, WallHeight, WallBreadth);
					Box(sketch, material, edit.FromX, edit.ToZ, edit.ToX, edit.ToZ, 0f, WallHeight, WallBreadth);
					Box(sketch, material, edit.FromX, edit.FromZ, edit.FromX, edit.ToZ, 0f, WallHeight, WallBreadth);
					Box(sketch, material, edit.ToX, edit.FromZ, edit.ToX, edit.ToZ, 0f, WallHeight, WallBreadth);
					break;
				case HomeEditKind.PlaceItem:
					Ghost(sketch, material, new HomeFurnishing(edit.Item, edit.Item, edit.FromX, edit.FromZ, edit.Turns, edit.Support), plan, accepted);
					break;
				case HomeEditKind.MoveItem:
					if (plan.TryGetItem(edit.Item, out HomeFurnishing moved))
					{
						HomeFurnishing target = new HomeFurnishing(moved.Id, moved.Good, edit.FromX, edit.FromZ, edit.Turns, edit.Support);
						Ghost(sketch, material, target, plan, accepted);

						foreach (HomeFurnishing carried in plan.ItemsOn(moved.Id))
						{
							Ghost(sketch, material, carried.CarriedBy(moved, target), plan, accepted);
						}
					}

					break;
				case HomeEditKind.SellItem:
					Outline(sketch, material, plan, edit.Item);
					break;
				case HomeEditKind.WallFinish:
				case HomeEditKind.RoomFinish:
					Finish(sketch, material, edit, plan, accepted);
					break;
				case HomeEditKind.Demolish:
					Demolition(sketch, material, edit, plan);
					break;
				default:
					Opening(sketch, material, edit, plan);
					break;
			}

			Draw(_edit, _editMesh, sketch);
		}

		public void ShowItem(string itemId, HomePlan plan, bool accepted)
		{
			HideGhosts();
			MeshSketch sketch = new MeshSketch();
			Outline(sketch, accepted ? _building.Style.PreviewAccepted : _building.Style.PreviewRefused, plan, itemId);
			Draw(_edit, _editMesh, sketch);
		}

		public void HideEdit()
		{
			HideGhosts();

			if (_edit != null)
			{
				_edit.enabled = false;
			}
		}

		public void Hide()
		{
			HideEdit();

			if (_grid != null)
			{
				_grid.enabled = false;
			}
		}

		public void Dispose()
		{
			foreach (MeshRenderer renderer in new[] { _grid, _edit })
			{
				if (renderer != null)
				{
					UnityEngine.Object.Destroy(renderer.gameObject);
				}
			}

			foreach (GoodGhost ghost in _ghosts.Values)
			{
				ghost.Dispose();
			}

			_ghosts.Clear();
			UnityEngine.Object.Destroy(_gridMesh);
			UnityEngine.Object.Destroy(_editMesh);
		}

		private void Ghost(MeshSketch sketch, Material material, HomeFurnishing item, HomePlan plan, bool accepted)
		{
			float level = _furnishings.Catalogue.LevelOf(plan, item);

			if (!_ghosts.TryGetValue((item.Good, item.Id), out GoodGhost ghost))
			{
				ghost = new GoodGhost(_building.transform, _furnishings.Catalogue.EntryOf(item.Good));
				_ghosts.Add((item.Good, item.Id), ghost);
			}

			ghost.Show(At(item.Position.X, item.Position.Z, level), item.Turns, accepted ? null : material);
			Area(sketch, material, item, level, item.Support == null ? FloorLevel - GhostMargin : 0f);
		}

		private void Outline(MeshSketch sketch, Material material, HomePlan plan, string itemId)
		{
			if (!plan.TryGetItem(itemId, out HomeFurnishing item))
			{
				return;
			}

			HomeGoodsAsset catalogue = _furnishings.Catalogue;
			Area(sketch, material, item, catalogue.LevelOf(plan, item), catalogue.EntryOf(item.Good).Height);

			foreach (HomeFurnishing carried in plan.ItemsOn(itemId))
			{
				Area(sketch, material, carried, catalogue.LevelOf(plan, carried), catalogue.EntryOf(carried.Good).Height);
			}
		}

		private void Area(MeshSketch sketch, Material material, HomeFurnishing item, float level, float height)
		{
			if (!_furnishings.Goods.TryGet(item.Good, out HomeGood good))
			{
				return;
			}

			HomeObstacle area = good.AreaOf(item);
			float top = height + GhostMargin;
			sketch.Box(material, At((area.MinX + area.MaxX) * 0.5f, (area.MinZ + area.MaxZ) * 0.5f, level + top * 0.5f),
				new Vector3(area.MaxX - area.MinX + GhostMargin * 2f, top, area.MaxZ - area.MinZ + GhostMargin * 2f));
		}

		private void HideGhosts()
		{
			foreach (GoodGhost ghost in _ghosts.Values)
			{
				ghost.Hide();
			}
		}

		private void Demolition(MeshSketch sketch, Material material, HomeEdit edit, HomePlan plan)
		{
			foreach (HomeEdge wall in plan.Walls.Concat(plan.Fences))
			{
				HomeEdge end = wall.Step(1);

				if (wall.X >= edit.FromX && end.X <= edit.ToX && wall.Z >= edit.FromZ && end.Z <= edit.ToZ)
				{
					Box(sketch, material, wall.X, wall.Z, end.X, end.Z, 0f, WallHeight, WallBreadth);
				}
			}

			foreach (HomePlanting plant in plan.SortedPlants())
			{
				if (plant.X >= edit.FromX && plant.X <= edit.ToX && plant.Z >= edit.FromZ && plant.Z <= edit.ToZ)
				{
					Box(sketch, material, plant.X, plant.Z, plant.X, plant.Z, 0f, PlantHeight, PlantBreadth);
				}
			}

			foreach (RectInt area in CellRects.Of(plan.Width, plan.Depth, (x, z) => x >= edit.FromX && x < edit.ToX && z >= edit.FromZ && z < edit.ToZ
				&& plan.GroundAt(x, z) != HomeGround.Lawn ? 1 : CellRects.Skipped))
			{
				Box(sketch, material, area.xMin, area.yMin, area.xMax, area.yMax, 0f, GroundLevel, 0f);
			}

			if (sketch.IsEmpty)
			{
				Box(sketch, material, edit.FromX, edit.FromZ, edit.ToX, edit.ToZ, 0f, FloorLevel, WallBreadth);
			}
		}

		private void Finish(MeshSketch sketch, Material material, HomeEdit edit, HomePlan plan, bool accepted)
		{
			if (HomeEditor.TryEdit(plan, edit, out HomePlan finished) != HomeEditFailure.None)
			{
				return;
			}

			Material surface = accepted && edit.Finish != HomeWallFinish.None ? _building.Style.Finish(edit.Finish) : material;

			foreach (HomeEdge edge in plan.Walls)
			{
				foreach (HomeWallSide side in new[] { HomeWallSide.Low, HomeWallSide.High })
				{
					HomeWallFace face = new HomeWallFace(edge, side);
					bool isDoor = plan.TryGetOpening(edge, out HomeOpening opening) && opening.Kind == HomeOpeningKind.Door;

					if (!isDoor && plan.FinishOf(face) != finished.FinishOf(face))
					{
						FaceBox(sketch, surface, face, 0f, WallHeight);
						FaceBox(sketch, material, face, WallHeight, WallHeight + FinishMark);
					}
				}
			}
		}

		private void FaceBox(MeshSketch sketch, Material material, HomeWallFace face, float bottom, float top)
		{
			HomeEdge end = face.Edge.Step(1);
			Vector3 middle = At((face.Edge.X + end.X) * 0.5f * HomePlan.CellSize, (face.Edge.Z + end.Z) * 0.5f * HomePlan.CellSize, (bottom + top) * 0.5f);
			bool isAlongX = face.Edge.Axis == HomeAxis.X;
			Vector3 size = new Vector3(isAlongX ? HomePlan.CellSize : FinishDepth, top - bottom, isAlongX ? FinishDepth : HomePlan.CellSize);
			sketch.Box(material, middle + HomeWallRuns.OutwardOf(face) * (FinishDepth * 0.5f), size);
		}

		private void Pool(MeshSketch sketch, Material material, HomeEdit edit, HomePlan plan)
		{
			if (HomeEditor.TryEdit(plan, edit, out HomePlan filled) != HomeEditFailure.None)
			{
				return;
			}

			foreach (RectInt area in CellRects.Of(plan.Width, plan.Depth, (x, z) => plan.GroundAt(x, z) != filled.GroundAt(x, z) ? 1 : CellRects.Skipped))
			{
				Box(sketch, material, area.xMin, area.yMin, area.xMax, area.yMax, 0f, GroundLevel, 0f);
			}
		}

		private void Opening(MeshSketch sketch, Material material, HomeEdit edit, HomePlan plan)
		{
			HomeEdge start = new HomeEdge(edit.FromX, edit.FromZ, edit.Axis);
			bool isWindow = edit.Kind == HomeEditKind.Window;
			bool isGate = edit.Kind == HomeEditKind.Gate;

			if (edit.Kind == HomeEditKind.RemoveOpening && plan.TryGetOpening(start, out HomeOpening opening))
			{
				start = opening.Start;
				isWindow = opening.Kind == HomeOpeningKind.Window;
				isGate = opening.Kind == HomeOpeningKind.Gate;
			}

			HomeEdge end = start.Step(HomeOpening.EdgeCount);
			Box(sketch, material, start.X, start.Z, end.X, end.Z, isWindow ? WallSketch.SillHeight : 0f,
				isWindow ? WallSketch.HeadHeight : isGate ? GateHeight : WallSketch.DoorHeight, WallBreadth);
		}

		private void Box(MeshSketch sketch, Material material, int fromX, int fromZ, int toX, int toZ, float bottom, float top, float breadth)
		{
			Vector3 from = _building.ToLocal(fromX * HomePlan.CellSize, fromZ * HomePlan.CellSize);
			Vector3 to = _building.ToLocal(toX * HomePlan.CellSize, toZ * HomePlan.CellSize);
			sketch.Box(material, (from + to) * 0.5f + Vector3.up * ((bottom + top) * 0.5f), to - from + new Vector3(breadth, top - bottom, breadth));
		}

		private Vector3 At(float x, float z, float level)
		{
			return _building.ToLocal(x, z) + Vector3.up * level;
		}

		private MeshRenderer Create(Mesh mesh)
		{
			GameObject part = new GameObject(mesh.name);
			part.transform.SetParent(_building.transform, false);
			part.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer renderer = part.AddComponent<MeshRenderer>();
			renderer.sharedMaterial = _building.Style.Grid;
			renderer.shadowCastingMode = ShadowCastingMode.Off;
			renderer.receiveShadows = false;
			renderer.enabled = false;

			return renderer;
		}

		private static void Draw(MeshRenderer renderer, Mesh mesh, MeshSketch sketch)
		{
			sketch.WriteTo(mesh);
			Material[] materials = new Material[sketch.Materials.Count];

			for (int index = 0; index < materials.Length; index++)
			{
				materials[index] = sketch.Materials[index];
			}

			renderer.sharedMaterials = materials;
			renderer.enabled = true;
		}
	}
}
