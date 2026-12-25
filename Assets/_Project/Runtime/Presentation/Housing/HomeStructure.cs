using System.Collections.Generic;
using System.Linq;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Interaction;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public sealed class HomeStructure
	{
		private const float FloorTop = 0.055f;
		private const float FoundationHeight = 0.34f;
		private const float FoundationThickness = 0.06f;
		private const float PostBreadth = 0.3f;
		private const float DoorWidth = HomeOpening.EdgeCount * HomePlan.CellSize;
		private const float FrameWidth = 0.14f;
		private const float RoofThickness = 0.16f;
		private const float RoofEdgeBreadth = 0.1f;
		private const float RoofEdgeHeight = 0.24f;

		private readonly HomePlan _plan;
		private readonly HomeStyle _style;
		private readonly HomeParts _parts;
		private readonly Transform _root;
		private readonly GameObject _colliders;
		private readonly List<HouseCutaway.WallPart> _walls = new List<HouseCutaway.WallPart>();

		private HomeStructure(Transform root, HomePlan plan, HomeStyle style, Vector2 origin)
		{
			_plan = plan;
			_style = style;
			_parts = new HomeParts(root, origin);
			_root = root;
			_colliders = _parts.Holder("Colliders");
			HomeRooms rooms = new HomeRooms(plan);
			List<HomeWallRun> runs = HomeWallRuns.RunsOf(plan, rooms);
			MeshSketch ground = new MeshSketch();
			Floors(ground);

			for (int index = 0; index < runs.Count; index++)
			{
				Wall(runs[index], index, ground);
			}

			List<HomeCorner> corners = HomeWallRuns.CornersOf(runs);

			for (int index = 0; index < corners.Count; index++)
			{
				Corner(corners[index], index);
			}

			if (!ground.IsEmpty)
			{
				Part("Ground", ground);
			}

			MeshSketch roof = new MeshSketch();
			Roof(roof, rooms);
			RoofRenderer = roof.IsEmpty ? null : Part("Roof", roof);
			YardStructure.Build(_parts, plan, style);
			Footprint = Bounds(runs);
		}

		public Renderer RoofRenderer { get; }

		public Rect Footprint { get; }

		public HouseCutaway.WallPart[] Walls => _walls.ToArray();

		public IReadOnlyList<Mesh> Meshes => _parts.Meshes;

		public static HomeStructure Build(Transform root, HomePlan plan, HomeStyle style, Vector2 origin)
		{
			return new HomeStructure(root, plan, style, origin);
		}

		private void Floors(MeshSketch sketch)
		{
			for (int z = 0; z < _plan.Depth; z++)
			{
				int start = 0;

				while (start < _plan.Width)
				{
					HomeFloor floor = _plan.FloorAt(start, z);
					int end = start + 1;

					while (end < _plan.Width && _plan.FloorAt(end, z) == floor)
					{
						end++;
					}

					if (floor != HomeFloor.None)
					{
						Slab(sketch, _style.Floor(floor), start, end, z, 0f, FloorTop);
					}

					start = end;
				}
			}
		}

		private void Wall(HomeWallRun run, int index, MeshSketch ground)
		{
			bool isAlongX = run.Start.Axis == HomeAxis.X;
			HomeEdge end = run.Start.Step(run.Length);
			float half = run.Thickness * 0.5f;
			float overlap = run.Kind == HomeWallKind.Outer ? 0f : isAlongX ? half : -half;
			Vector3 along = isAlongX ? Vector3.right : Vector3.forward;
			Vector3 from = At(run.Start.X, run.Start.Z) - along * (Crosses(run.Start) ? overlap : 0f);
			Vector3 to = At(end.X, end.Z) + along * (Crosses(end) ? overlap : 0f);
			Vector3 middle = (from + to) * 0.5f;
			float length = Vector3.Distance(from, to);
			Matrix4x4 space = WallSketch.Facing(middle, run.Facing);
			Matrix4x4 behind = WallSketch.Facing(middle, -run.Facing);
			Vector3 right = space.MultiplyVector(Vector3.right);
			MeshSketch full = new MeshSketch();
			MeshSketch stub = new MeshSketch();
			List<WallOpening> openings = new List<WallOpening>();
			List<Renderer> leaves = new List<Renderer>();
			float face = half + WallSketch.TrimProud;

			foreach (HomeOpening opening in run.Openings)
			{
				HomeEdge center = opening.Start.Step(1);
				float offset = Vector3.Dot(At(center.X, center.Z) - middle, right);

				if (opening.Kind == HomeOpeningKind.Door)
				{
					openings.Add(new WallOpening(offset, DoorWidth, 0f, WallSketch.DoorHeight));
					Door(run, full, space, behind, offset, face);
					leaves.Add(Leaf(run, At(center.X, center.Z)));
				}
				else
				{
					WallOpening window = new WallOpening(offset, DoorWidth, WallSketch.SillHeight, WallSketch.HeadHeight);
					openings.Add(window);
					Window(run, full, space, behind, window, opening, face);
				}
			}

			Material skin = run.Kind == HomeWallKind.Inner ? _style.Plaster : _style.Siding;
			WallSketch.Wall(full, skin, space, length, openings, WallSketch.Height, 0f, run.Thickness);
			WallSketch.Wall(stub, skin, space, length, openings, WallSketch.StubHeight, 0f, run.Thickness);

			if (run.Kind == HomeWallKind.Outer)
			{
				Foundation(ground, space, length, openings);
			}

			foreach (HomeWallCover cover in HomeWallRuns.CoversOf(_plan, run))
			{
				Material material = cover.Finish == HomeWallFinish.None ? _style.Plaster : _style.Finish(cover.Finish);
				HomeEdge first = run.Start.Step(cover.From);
				HomeEdge last = run.Start.Step(cover.To);
				float near = Vector3.Dot(At(first.X, first.Z) - along * cover.LeadIn - middle, right);
				float far = Vector3.Dot(At(last.X, last.Z) + along * cover.LeadOut - middle, right);
				float offset = (cover.Outward == run.Facing ? 1f : -1f) * (run.Thickness + WallSketch.PlasterThickness) * 0.5f;

				foreach ((MeshSketch sketch, float height) in new[] { (full, WallSketch.Height), (stub, WallSketch.StubHeight) })
				{
					WallSketch.Wall(sketch, material, space, Mathf.Min(near, far), Mathf.Max(near, far), openings, height, offset,
						WallSketch.PlasterThickness);
				}
			}

			AddColliders(space, length, run.Thickness, openings);
			string name = "Wall" + index;
			List<Renderer> renderers = new List<Renderer> { Part(name, full) };
			renderers.AddRange(leaves);
			Rect area = Rect.MinMaxRect(Mathf.Min(from.x, to.x), Mathf.Min(from.z, to.z), Mathf.Max(from.x, to.x), Mathf.Max(from.z, to.z));
			_walls.Add(new HouseCutaway.WallPart(run.Outward, Vector3.zero, area, renderers.ToArray(), Part(name + "Stub", stub)));
		}

		private void Door(HomeWallRun run, MeshSketch wall, Matrix4x4 space, Matrix4x4 behind, float offset, float face)
		{
			WallSketch.DoorFrame(wall, space, offset, DoorWidth, _style.Trim, face);
			WallSketch.DoorFrame(wall, behind, -offset, DoorWidth, _style.Trim, face);

			if (run.Kind == HomeWallKind.Outer)
			{
				WallSketch.DoorLamp(wall, space, offset, DoorWidth, _style.LampMetal, _style.LampGlow, face);
			}
		}

		private void Window(HomeWallRun run, MeshSketch wall, Matrix4x4 space, Matrix4x4 behind, WallOpening window, HomeOpening opening, float face)
		{
			WallSketch.Window(wall, space, window, _style.WindowGlass, _style.Trim, face);
			WallSketch.WindowTrim(wall, behind, new WallOpening(-window.Center, window.Width, window.Bottom, window.Top), _style.Trim, face);

			if (run.Kind != HomeWallKind.Outer)
			{
				return;
			}

			if (IsPlainWall(run, opening.Start.Step(-1)) && IsPlainWall(run, opening.Start.Step(HomeOpening.EdgeCount)))
			{
				WallSketch.Shutters(wall, space, window, _style.Shutter, face);
			}

			if (run.Facing == Vector3.back)
			{
				WallSketch.FlowerBox(wall, space, window, _style.FlowerBox, _style.Leaves, _style.Petal, _style.OtherPetal, face);
			}
		}

		private bool IsPlainWall(HomeWallRun run, HomeEdge edge)
		{
			int position = run.Start.Axis == HomeAxis.X ? edge.X - run.Start.X : edge.Z - run.Start.Z;

			return position >= 0 && position < run.Length && !_plan.TryGetOpening(edge, out HomeOpening _);
		}

		private Renderer Leaf(HomeWallRun run, Vector3 center)
		{
			GameObject door = new GameObject("Door");
			Quaternion rotation = Quaternion.LookRotation(run.Facing);
			door.transform.SetParent(_root, false);
			door.transform.SetLocalPositionAndRotation(center - rotation * Vector3.right * WallSketch.HingeOffset(DoorWidth), rotation);
			MeshSketch leaf = new MeshSketch();
			bool isOuter = run.Kind == HomeWallKind.Outer;
			WallSketch.DoorLeaf(leaf, DoorWidth, isOuter ? _style.FrontDoor : _style.InnerDoor, isOuter ? _style.DoorGlass : _style.InnerDoor, _style.Knob, false);
			Renderer renderer = Part("Leaf", leaf, door.transform);
			ProximityDoor.Attach(door, renderer.transform, DoorWidth);

			return renderer;
		}

		private void Corner(HomeCorner corner, int index)
		{
			MeshSketch full = new MeshSketch();
			MeshSketch stub = new MeshSketch();
			Vector3 foot = At(corner.X, corner.Z);
			full.Box(_style.Trim, foot + Vector3.up * (WallSketch.Height * 0.5f), new Vector3(PostBreadth, WallSketch.Height, PostBreadth));
			stub.Box(_style.Trim, foot + Vector3.up * (WallSketch.StubHeight * 0.5f), new Vector3(PostBreadth, WallSketch.StubHeight, PostBreadth));
			string name = "Corner" + index;
			_walls.Add(new HouseCutaway.WallPart(corner.Outward, corner.SecondOutward, default, new[] { Part(name, full) }, Part(name + "Stub", stub)));
		}

		private void Foundation(MeshSketch sketch, Matrix4x4 space, float length, List<WallOpening> openings)
		{
			IEnumerable<WallOpening> gaps = openings.Where(opening => opening.Bottom <= 0f)
				.Select(opening => new WallOpening(opening.Center, opening.Width + FrameWidth * 2f, 0f, FoundationHeight));
			WallSketch.Wall(sketch, _style.Foundation, space, length, gaps, FoundationHeight, WallSketch.OuterThickness * 0.5f, FoundationThickness);
		}

		private void Roof(MeshSketch sketch, HomeRooms rooms)
		{
			HomeRoofShape shape = new HomeRoofShape(_plan, rooms);
			Vector3 underside = _parts.At(0, 0) + Vector3.up * WallSketch.Height;
			Vector3 top = underside + Vector3.up * RoofThickness;

			foreach (Vector3[] face in shape.Faces)
			{
				sketch.Face(_style.Roof, Vector3.up, Moved(face, top));
				sketch.Face(_style.Trim, Vector3.down, Moved(face, underside));
			}

			foreach (RoofLine eave in shape.Eaves)
			{
				Vector3 drop = top + Vector3.down * (RoofThickness * 0.5f);
				sketch.Beam(_style.Trim, eave.From + drop, eave.To + drop, RoofEdgeBreadth, RoofEdgeHeight);
			}

			foreach (RoofLine gable in shape.Gables)
			{
				Vector3 foot = _parts.At(0, 0) + Vector3.up * WallSketch.Height + gable.Outward * (WallSketch.OuterThickness * 0.5f);
				Vector3 from = new Vector3(gable.From.x, 0f, gable.From.z);
				Vector3 to = new Vector3(gable.To.x, 0f, gable.To.z);
				List<Vector3> corners = new List<Vector3> { foot + from, foot + to };

				if (gable.To.y > 0f)
				{
					corners.Add(foot + to + Vector3.up * gable.To.y);
				}

				if (gable.From.y > 0f)
				{
					corners.Add(foot + from + Vector3.up * gable.From.y);
				}

				sketch.Face(GableMaterial(gable), gable.Outward, corners.ToArray());
			}
		}

		private Material GableMaterial(RoofLine gable)
		{
			HomeWallFinish finish = _plan.FinishOf(HomeWallRuns.FaceUnder(gable));

			return finish == HomeWallFinish.None ? _style.Siding : _style.Finish(finish);
		}

		private static Vector3[] Moved(Vector3[] face, Vector3 offset)
		{
			return face.Select(point => point + offset).ToArray();
		}

		private void AddColliders(Matrix4x4 space, float length, float thickness, List<WallOpening> openings)
		{
			float start = -length * 0.5f;

			foreach (WallOpening door in openings.Where(opening => opening.Bottom <= 0f).OrderBy(opening => opening.Center))
			{
				float left = door.Center - door.Width * 0.5f;
				AddCollider(space, start, left, 0f, thickness);
				AddCollider(space, left, left + door.Width, door.Top, thickness);
				start = left + door.Width;
			}

			AddCollider(space, start, length * 0.5f, 0f, thickness);
		}

		private void AddCollider(Matrix4x4 space, float left, float right, float bottom, float thickness)
		{
			if (right - left < thickness * 0.5f)
			{
				return;
			}

			Vector3 size = space.MultiplyVector(new Vector3(right - left, WallSketch.Height - bottom, thickness));
			BoxCollider box = _colliders.AddComponent<BoxCollider>();
			box.center = space.MultiplyPoint3x4(new Vector3((left + right) * 0.5f, (WallSketch.Height + bottom) * 0.5f, 0f));
			box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
		}

		private void Slab(MeshSketch sketch, Material material, int fromX, int toX, int z, float bottom, float top)
		{
			Vector3 from = At(fromX, z);
			Vector3 to = At(toX, z + 1);
			sketch.Box(material, new Vector3((from.x + to.x) * 0.5f, (bottom + top) * 0.5f, (from.z + to.z) * 0.5f),
				new Vector3(to.x - from.x, top - bottom, to.z - from.z));
		}

		private Renderer Part(string name, MeshSketch sketch, Transform parent = null)
		{
			return _parts.Add(name, sketch, parent);
		}

		private bool Crosses(HomeEdge node)
		{
			return HomeWallRuns.HasCrossingWall(_plan, node.X, node.Z, node.Axis);
		}

		private Vector3 At(int x, int z)
		{
			return _parts.At(x, z);
		}

		private Rect Bounds(List<HomeWallRun> runs)
		{
			if (runs.Count == 0)
			{
				return new Rect(At(0, 0).x, At(0, 0).z, 0f, 0f);
			}

			int minX = runs.Min(run => run.Start.X);
			int minZ = runs.Min(run => run.Start.Z);
			int maxX = runs.Max(run => run.Start.Step(run.Length).X);
			int maxZ = runs.Max(run => run.Start.Step(run.Length).Z);
			Vector3 from = At(minX, minZ);
			Vector3 to = At(maxX, maxZ);

			return Rect.MinMaxRect(from.x, from.z, to.x, to.z);
		}
	}
}
