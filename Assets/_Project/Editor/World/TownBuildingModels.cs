using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LifeSim.Editor.World
{
	public enum TownRoofStyle
	{
		SideGable,
		CrossGable,
		Hip
	}

	public enum TownPorchStyle
	{
		Stoop,
		Portico,
		Veranda
	}

	public sealed class TownHouseDesign
	{
		public string Name;
		public float Width;
		public float Depth;
		public float[] Doors = { 0f };
		public int Floors = 1;
		public int Siding;
		public int Gable;
		public int Roof;
		public int Door;
		public int Shutter;
		public TownRoofStyle RoofStyle;
		public TownPorchStyle Porch;
		public bool Chimney;
		public bool FlowerBoxes;
	}

	public sealed class TownShopDesign
	{
		public string Name;
		public int Wall;
		public int Accent;
		public bool Brick;
		public bool Awning;
		public string Sign;
	}

	public sealed class TownBuildingModel
	{
		public readonly MeshSketch Body = new MeshSketch();
		public readonly MeshSketch Roof = new MeshSketch();
		public readonly List<(Vector3 hinge, MeshSketch leaf)> Doors = new List<(Vector3 hinge, MeshSketch leaf)>();
		public readonly List<Bounds> Blockers = new List<Bounds>();
	}

	public sealed class TownBuildingModels
	{
		public const float PorchDepth = 2.2f;

		private const float WallThickness = 0.22f;
		private const float FloorHeight = 3f;
		private const float DoorWidth = 1.2f;
		private const float DoorHeight = 2.2f;
		private const float RoofPitch = 0.72f;
		private const float Overhang = 0.45f;
		private const float RoofThickness = 0.16f;
		private const float SillHeight = 0.85f;
		private const float HeadHeight = 2.25f;
		private const int White = 0xF4F1E8;
		private const int Glass = 0x86AFC4;

		private readonly TownMaterialLibrary _library;
		private readonly Material _trim;
		private readonly Material _glass;
		private readonly Material _stone;
		private readonly Material _deck;

		public TownBuildingModels(TownMaterialLibrary library)
		{
			_library = library;
			_trim = library.Plain(White);
			_glass = library.Plain(Glass, 0.92f);
			_stone = library.Brick(0xB7ADA0);
			_deck = library.Planks(0xB98E68);
		}

		private readonly struct Opening
		{
			public readonly float Center;
			public readonly float Width;
			public readonly float Bottom;
			public readonly float Top;

			public Opening(float center, float width, float bottom, float top)
			{
				Center = center;
				Width = width;
				Bottom = bottom;
				Top = top;
			}
		}

		public TownBuildingModel House(TownHouseDesign design)
		{
			TownBuildingModel model = new TownBuildingModel();
			Material siding = _library.Siding(design.Siding);
			float halfWidth = design.Width * 0.5f;

			for (int floor = 0; floor < design.Floors; floor++)
			{
				float level = floor * FloorHeight;
				List<Opening> front = FrontWindows(design, floor == 0);
				List<Opening> frontWithDoors = new List<Opening>(front);

				if (floor == 0)
				{
					frontWithDoors.AddRange(design.Doors.Select(door => new Opening(-door, DoorWidth, 0f, DoorHeight)));
				}

				List<Opening> rear = Evenly(design.Width, design.Width > 10f ? 4 : 2, 1.2f);
				List<Opening> side = Evenly(design.Depth, 2, 1.05f);
				Wall(model.Body, siding, Facing(new Vector3(0f, level, 0f), Vector3.back), design.Width + WallThickness, frontWithDoors);
				Wall(model.Body, siding, Facing(new Vector3(0f, level, design.Depth), Vector3.forward), design.Width + WallThickness, rear);
				Wall(model.Body, siding, Facing(new Vector3(-halfWidth, level, design.Depth * 0.5f), Vector3.left), design.Depth - WallThickness, side);
				Wall(model.Body, siding, Facing(new Vector3(halfWidth, level, design.Depth * 0.5f), Vector3.right), design.Depth - WallThickness, side);
				Windows(model.Body, Facing(new Vector3(0f, level, 0f), Vector3.back), front, design.Shutter, design.FlowerBoxes);
				Windows(model.Body, Facing(new Vector3(0f, level, design.Depth), Vector3.forward), rear, 0, false);
				Windows(model.Body, Facing(new Vector3(-halfWidth, level, design.Depth * 0.5f), Vector3.left), side, design.Shutter, false);
				Windows(model.Body, Facing(new Vector3(halfWidth, level, design.Depth * 0.5f), Vector3.right), side, design.Shutter, false);

				if (floor > 0)
				{
					Band(model.Body, _trim, design.Width, design.Depth, level, 0.2f, 0.05f);
				}
			}

			float height = design.Floors * FloorHeight;
			CornerPosts(model.Body, design.Width, design.Depth, height);
			Foundation(model.Body, design.Width, design.Depth, design.Doors);
			model.Body.Box(_deck, new Vector3(0f, 0.015f, design.Depth * 0.5f), new Vector3(design.Width - WallThickness, 0.05f, design.Depth - WallThickness));

			foreach (float door in design.Doors)
			{
				Doorway(model, door, design.Door, false);
			}

			if (design.RoofStyle == TownRoofStyle.Hip)
			{
				HipRoof(model.Roof, design, height);
			}
			else
			{
				GableRoof(model.Roof, design, height);
			}

			Porch(model, design);

			if (design.Chimney)
			{
				float ridge = height + design.Depth * 0.5f * RoofPitch;
				Vector3 foot = new Vector3(halfWidth * 0.55f, height + 0.3f, design.Depth * 0.68f);
				float top = ridge + 0.75f;
				model.Roof.Box(_library.Brick(0xB06A52), new Vector3(foot.x, (foot.y + top) * 0.5f, foot.z), new Vector3(0.85f, top - foot.y, 0.7f));
				model.Roof.Box(_library.Plain(0xD9D2C4), new Vector3(foot.x, top + 0.06f, foot.z), new Vector3(1.05f, 0.14f, 0.9f));
				model.Roof.Cylinder(_library.Plain(0xA9604A), new Vector3(foot.x, top + 0.13f, foot.z), 0.17f, 0.13f, 0.35f, 10);
			}

			return model;
		}

		public TownBuildingModel Shop(TownShopDesign design)
		{
			const float width = 12f;
			const float depth = 9f;
			const float parapet = 4.3f;
			TownBuildingModel model = new TownBuildingModel();
			Material wall = design.Brick ? _library.Brick(design.Wall) : _library.Siding(design.Wall);
			Material accent = _library.Plain(design.Accent);
			List<Opening> storefront = new List<Opening> { new Opening(-3.35f, 4.2f, 0.45f, 2.65f), new Opening(3.35f, 4.2f, 0.45f, 2.65f) };
			List<Opening> front = new List<Opening>(storefront) { new Opening(0f, DoorWidth, 0f, DoorHeight) };
			List<Opening> side = Evenly(depth, 3, 1.3f);
			List<Opening> rear = Evenly(width, 3, 1.3f);
			Matrix4x4 facade = Facing(Vector3.zero, Vector3.back);
			Matrix4x4 back = Facing(new Vector3(0f, 0f, depth), Vector3.forward);
			Matrix4x4 left = Facing(new Vector3(-width * 0.5f, 0f, depth * 0.5f), Vector3.left);
			Matrix4x4 right = Facing(new Vector3(width * 0.5f, 0f, depth * 0.5f), Vector3.right);
			Wall(model.Body, wall, facade, width + WallThickness, front);
			Wall(model.Body, wall, back, width + WallThickness, rear);
			Wall(model.Body, wall, left, depth - WallThickness, side);
			Wall(model.Body, wall, right, depth - WallThickness, side);
			Windows(model.Body, facade, storefront, 0, false);
			Windows(model.Body, back, rear, 0, false);
			Windows(model.Body, left, side, 0, false);
			Windows(model.Body, right, side, 0, false);
			CornerPosts(model.Body, width, depth, FloorHeight);
			Foundation(model.Body, width, depth, new[] { 0f });
			model.Body.Box(_library.Planks(0xC2A07C), new Vector3(0f, 0.015f, depth * 0.5f), new Vector3(width - WallThickness, 0.05f, depth - WallThickness));
			Doorway(model, 0f, design.Accent, true);

			MeshSketch roof = model.Roof;
			roof.Box(_library.Plain(0xA9A69D), new Vector3(0f, FloorHeight + 0.2f, depth * 0.5f), new Vector3(width, 0.3f, depth));
			Band(roof, wall, width, depth, (FloorHeight + parapet) * 0.5f, parapet - FloorHeight, 0.02f);
			Band(roof, _trim, width, depth, parapet + 0.05f, 0.18f, 0.12f);
			Band(roof, accent, width, depth, FloorHeight + 0.08f, 0.16f, 0.06f);
			roof.Box(_library.Plain(0xC9CCCB), new Vector3(-3.2f, FloorHeight + 0.85f, 6.2f), new Vector3(1.5f, 1f, 1.2f));
			roof.Cylinder(_library.Plain(0x6F777B), new Vector3(-3.2f, FloorHeight + 1.35f, 6.2f), 0.42f, 0.42f, 0.06f, 14);
			roof.Box(_library.Plain(0xC9CCCB), new Vector3(2.8f, FloorHeight + 0.6f, 6.8f), new Vector3(2f, 0.5f, 0.8f));
			roof.Box(_trim, new Vector3(2.8f, FloorHeight + 0.5f, 3.6f), new Vector3(2.4f, 0.4f, 1.6f));
			roof.Box(_glass, new Vector3(2.8f, FloorHeight + 0.72f, 3.6f), new Vector3(2.2f, 0.06f, 1.4f));

			if (design.Awning)
			{
				Awning(roof, accent, -3.35f, 4.7f);
				Awning(roof, accent, 3.35f, 4.7f);
			}
			else
			{
				roof.Box(_library.Planks(0x9B7352), new Vector3(0f, 2.78f, -1.1f), new Vector3(width * 0.94f, 0.16f, 2.2f));

				foreach (float post in new[] { -5.3f, -1.9f, 1.9f, 5.3f })
				{
					model.Body.Box(_library.Plain(0x4D565C), new Vector3(post, 1.35f, -2f), new Vector3(0.14f, 2.7f, 0.14f));
					model.Blockers.Add(new Bounds(new Vector3(post, 1.35f, -2f), new Vector3(0.2f, 2.7f, 0.2f)));
				}
			}

			Sign(roof, design);

			return model;
		}

		private List<Opening> FrontWindows(TownHouseDesign design, bool groundFloor)
		{
			if (!groundFloor)
			{
				return Evenly(design.Width, design.Width > 8f ? 3 : 2, 1.2f);
			}

			List<Opening> windows = new List<Opening>();
			float start = -design.Width * 0.5f;

			foreach (float edge in design.Doors.OrderBy(door => door).Append(float.PositiveInfinity))
			{
				float end = float.IsPositiveInfinity(edge) ? design.Width * 0.5f : edge - DoorWidth * 0.5f;
				float span = end - start;

				if (span > 4.2f)
				{
					windows.Add(new Opening(-(start + span * 0.28f), 1.2f, SillHeight, HeadHeight));
					windows.Add(new Opening(-(start + span * 0.74f), 1.2f, SillHeight, HeadHeight));
				}
				else if (span > 1.7f)
				{
					windows.Add(new Opening(-(start + span * 0.5f), Mathf.Min(1.9f, span - 1.1f), SillHeight, HeadHeight));
				}

				start = edge + DoorWidth * 0.5f;
			}

			return windows;
		}

		private static List<Opening> Evenly(float length, int count, float width)
		{
			List<Opening> windows = new List<Opening>();

			for (int index = 0; index < count; index++)
			{
				windows.Add(new Opening(length * ((index + 0.5f) / count - 0.5f), width, SillHeight, HeadHeight));
			}

			return windows;
		}

		private static Matrix4x4 Facing(Vector3 position, Vector3 outward)
		{
			return Matrix4x4.TRS(position, Quaternion.LookRotation(outward), Vector3.one);
		}

		private static void Wall(MeshSketch sketch, Material material, Matrix4x4 space, float length, List<Opening> openings)
		{
			sketch.Space = space;
			float start = -length * 0.5f;

			foreach (Opening opening in openings.OrderBy(entry => entry.Center))
			{
				float left = opening.Center - opening.Width * 0.5f;
				Panel(sketch, material, start, left, 0f, FloorHeight);
				Panel(sketch, material, left, left + opening.Width, 0f, opening.Bottom);
				Panel(sketch, material, left, left + opening.Width, opening.Top, FloorHeight);
				start = left + opening.Width;
			}

			Panel(sketch, material, start, length * 0.5f, 0f, FloorHeight);
			sketch.Space = Matrix4x4.identity;
		}

		private static void Panel(MeshSketch sketch, Material material, float left, float right, float bottom, float top)
		{
			if (right - left > 0.001f && top - bottom > 0.001f)
			{
				sketch.Box(material, new Vector3((left + right) * 0.5f, (bottom + top) * 0.5f, 0f), new Vector3(right - left, top - bottom, WallThickness));
			}
		}

		private void Windows(MeshSketch sketch, Matrix4x4 space, List<Opening> openings, int shutter, bool flowerBoxes)
		{
			sketch.Space = space;

			foreach (Opening opening in openings)
			{
				float middle = (opening.Bottom + opening.Top) * 0.5f;
				float height = opening.Top - opening.Bottom;
				const float face = WallThickness * 0.5f + 0.02f;
				sketch.Box(_glass, new Vector3(opening.Center, middle, 0.02f), new Vector3(opening.Width, height, 0.04f));

				foreach (float side in new[] { -0.5f, 0.5f })
				{
					sketch.Box(_trim, new Vector3(opening.Center + side * (opening.Width + 0.06f), middle, face), new Vector3(0.12f, height + 0.2f, 0.1f));
				}

				sketch.Box(_trim, new Vector3(opening.Center, opening.Top + 0.07f, face + 0.01f), new Vector3(opening.Width + 0.32f, 0.16f, 0.14f));
				sketch.Box(_trim, new Vector3(opening.Center, opening.Bottom - 0.05f, face + 0.03f), new Vector3(opening.Width + 0.32f, 0.1f, 0.2f));
				sketch.Box(_trim, new Vector3(opening.Center, middle, 0.05f), new Vector3(opening.Width, 0.05f, 0.06f));
				int bars = Mathf.Max(1, Mathf.RoundToInt(opening.Width / 0.9f));

				for (int bar = 1; bar <= bars; bar++)
				{
					float offset = opening.Width * (bar / (bars + 1f) - 0.5f);
					sketch.Box(_trim, new Vector3(opening.Center + offset, middle, 0.05f), new Vector3(0.05f, height, 0.06f));
				}

				if (shutter != 0 && opening.Width < 1.3f)
				{
					foreach (float side in new[] { -1f, 1f })
					{
						sketch.Box(_library.Planks(shutter), new Vector3(opening.Center + side * (opening.Width * 0.5f + 0.34f), middle, face), new Vector3(0.42f, height + 0.06f, 0.07f));
					}
				}

				if (flowerBoxes)
				{
					float width = opening.Width + 0.1f;
					sketch.Box(_library.Planks(0x8F6A4B), new Vector3(opening.Center, opening.Bottom - 0.22f, face + 0.17f), new Vector3(width, 0.24f, 0.28f));
					sketch.Box(_library.Hedge(0x6FA84C), new Vector3(opening.Center, opening.Bottom - 0.06f, face + 0.17f), new Vector3(width - 0.08f, 0.16f, 0.24f));

					for (int blossom = 0; blossom < 5; blossom++)
					{
						Material petal = _library.Plain(blossom % 2 == 0 ? 0xE8657F : 0xF7D25C);
						sketch.Ellipsoid(petal, new Vector3(opening.Center + width * (blossom / 5f - 0.4f), opening.Bottom + 0.04f, face + 0.2f), Vector3.one * 0.08f, 4, 6);
					}
				}
			}

			sketch.Space = Matrix4x4.identity;
		}

		private void Doorway(TownBuildingModel model, float center, int color, bool glazed)
		{
			model.Body.Space = Facing(new Vector3(center, 0f, 0f), Vector3.back);
			const float face = WallThickness * 0.5f + 0.02f;

			foreach (float side in new[] { -0.5f, 0.5f })
			{
				model.Body.Box(_trim, new Vector3(side * (DoorWidth + 0.14f), DoorHeight * 0.5f, face), new Vector3(0.16f, DoorHeight, 0.12f));
			}

			model.Body.Box(_trim, new Vector3(0f, DoorHeight + 0.1f, face + 0.02f), new Vector3(DoorWidth + 0.42f, 0.2f, 0.16f));
			Material leaf = _library.Plain(color, 0.35f);
			const float hinge = DoorWidth * 0.5f - 0.01f;
			MeshSketch panel = new MeshSketch { Space = Matrix4x4.Translate(Vector3.right * hinge) };
			model.Doors.Add((new Vector3(center + hinge, 0f, 0f), panel));
			panel.Box(leaf, new Vector3(0f, DoorHeight * 0.5f, 0f), new Vector3(DoorWidth - 0.02f, DoorHeight - 0.02f, 0.08f));

			if (glazed)
			{
				panel.Box(_glass, new Vector3(0f, 1.25f, 0.01f), new Vector3(0.86f, 1.55f, 0.09f));
			}
			else
			{
				panel.Box(_glass, new Vector3(0f, 1.8f, 0.01f), new Vector3(0.7f, 0.42f, 0.09f));

				foreach (float side in new[] { -0.26f, 0.26f })
				{
					panel.Box(leaf, new Vector3(side, 0.82f, 0.02f), new Vector3(0.36f, 1.1f, 0.1f));
				}
			}

			panel.Ellipsoid(_library.Plain(0xD6B25A, 0.7f), new Vector3(0.45f, 1.02f, 0.08f), Vector3.one * 0.05f, 5, 8);
			Vector3 lamp = new Vector3(DoorWidth * 0.5f + 0.42f, 1.95f, face + 0.08f);
			model.Body.Box(_library.Plain(0x3F474C), lamp + Vector3.up * 0.16f, new Vector3(0.2f, 0.05f, 0.2f));
			model.Body.Box(_library.Glow(0xFFE2A8, 1.2f), lamp, new Vector3(0.14f, 0.27f, 0.14f));
			model.Body.Box(_library.Plain(0x7D5B45), new Vector3(0f, 0.075f, 0.62f), new Vector3(1f, 0.02f, 0.6f));
			model.Body.Space = Matrix4x4.identity;
		}

		private void Foundation(MeshSketch sketch, float width, float depth, float[] doors)
		{
			const float height = 0.34f;
			const float extra = WallThickness * 0.5f + 0.03f;
			float start = -width * 0.5f - extra;

			foreach (float door in doors.OrderBy(value => value).Append(float.PositiveInfinity))
			{
				float end = float.IsPositiveInfinity(door) ? width * 0.5f + extra : door - DoorWidth * 0.5f - 0.14f;
				sketch.Box(_stone, new Vector3((start + end) * 0.5f, height * 0.5f, -WallThickness * 0.5f), new Vector3(end - start, height, 0.06f));
				start = door + DoorWidth * 0.5f + 0.14f;
			}

			sketch.Box(_stone, new Vector3(0f, height * 0.5f, depth + WallThickness * 0.5f), new Vector3(width + extra * 2f, height, 0.06f));

			foreach (float side in new[] { -1f, 1f })
			{
				sketch.Box(_stone, new Vector3(side * (width * 0.5f + WallThickness * 0.5f), height * 0.5f, depth * 0.5f), new Vector3(0.06f, height, depth + extra * 2f));
			}
		}

		private void CornerPosts(MeshSketch sketch, float width, float depth, float height)
		{
			foreach (float x in new[] { -0.5f, 0.5f })
			{
				foreach (float z in new[] { 0f, depth })
				{
					sketch.Box(_trim, new Vector3(x * width, height * 0.5f, z), new Vector3(WallThickness + 0.08f, height, WallThickness + 0.08f));
				}
			}
		}

		private static void Band(MeshSketch sketch, Material material, float width, float depth, float level, float height, float proud)
		{
			float thickness = WallThickness + proud * 2f;

			foreach (float z in new[] { 0f, depth })
			{
				sketch.Box(material, new Vector3(0f, level, z), new Vector3(width + thickness, height, thickness));
			}

			foreach (float side in new[] { -0.5f, 0.5f })
			{
				sketch.Box(material, new Vector3(side * width, level, depth * 0.5f), new Vector3(thickness, height, depth - thickness));
			}
		}

		private void GableRoof(MeshSketch sketch, TownHouseDesign design, float height)
		{
			Material shingles = _library.Shingles(design.Roof);
			Material gable = _library.Siding(design.Gable);
			float middle = design.Depth * 0.5f;
			float halfWidth = design.Width * 0.5f;
			float ridge = height + middle * RoofPitch + RoofThickness;
			float eave = height - Overhang * RoofPitch + RoofThickness;
			float reach = halfWidth + Overhang;

			foreach (float side in new[] { -1f, 1f })
			{
				float edge = middle + side * (middle + Overhang);
				sketch.Slab(shingles, new Vector3(-reach, eave, edge), new Vector3(reach, eave, edge), new Vector3(reach, ridge, middle), new Vector3(-reach, ridge, middle), RoofThickness);
				sketch.Beam(_trim, new Vector3(-reach, eave - 0.08f, edge), new Vector3(reach, eave - 0.08f, edge), 0.1f, 0.2f);

				foreach (float end in new[] { -1f, 1f })
				{
					sketch.Beam(_trim, new Vector3(end * reach, eave - 0.08f, edge), new Vector3(end * reach, ridge - 0.08f, middle), 0.1f, 0.24f);
				}
			}

			sketch.Beam(shingles, new Vector3(-reach, ridge, middle), new Vector3(reach, ridge, middle), 0.3f, 0.12f);

			foreach (float end in new[] { -1f, 1f })
			{
				float x = end * (halfWidth + WallThickness * 0.5f);
				sketch.Face(gable, Vector3.right * end, new Vector3(x, height, -WallThickness * 0.5f), new Vector3(x, height, design.Depth + WallThickness * 0.5f), new Vector3(x, ridge - RoofThickness, middle));
				sketch.Box(_trim, new Vector3(x, height, middle), new Vector3(0.08f, 0.16f, design.Depth + 0.2f));
				sketch.Box(_trim, new Vector3(x, height + middle * RoofPitch * 0.45f, middle), new Vector3(0.1f, 0.95f, 0.8f));
				sketch.Box(_glass, new Vector3(x + end * 0.03f, height + middle * RoofPitch * 0.45f, middle), new Vector3(0.1f, 0.75f, 0.6f));
			}

			if (design.RoofStyle == TownRoofStyle.CrossGable)
			{
				float span = design.Doors.Length > 1 ? 4.4f : Mathf.Min(design.Width * 0.62f, 5.4f);

				foreach (float center in design.Doors)
				{
					FrontGable(sketch, shingles, gable, center, span, height, middle, -0.12f, true);
				}
			}
		}

		private void FrontGable(MeshSketch sketch, Material shingles, Material gable, float center, float span, float height, float back, float front, bool window)
		{
			float half = span * 0.5f;
			float peak = height + half * RoofPitch + RoofThickness;
			float eave = height - 0.3f * RoofPitch + RoofThickness;
			float nose = front - 0.4f;

			foreach (float side in new[] { -1f, 1f })
			{
				float edge = center + side * (half + 0.3f);
				sketch.Slab(shingles, new Vector3(edge, eave, nose), new Vector3(edge, eave, back), new Vector3(center, peak, back), new Vector3(center, peak, nose), RoofThickness);
				sketch.Beam(_trim, new Vector3(edge, eave - 0.08f, nose), new Vector3(center, peak - 0.08f, nose), 0.1f, 0.24f);
			}

			sketch.Beam(shingles, new Vector3(center, peak, nose), new Vector3(center, peak, back), 0.26f, 0.1f);
			sketch.Face(gable, Vector3.back, new Vector3(center - half, height, front), new Vector3(center + half, height, front), new Vector3(center, peak - RoofThickness, front));
			sketch.Box(_trim, new Vector3(center, height, front), new Vector3(span + 0.1f, 0.18f, 0.1f));

			if (window)
			{
				float level = height + half * RoofPitch * 0.42f;
				sketch.Box(_trim, new Vector3(center, level, front), new Vector3(0.86f, 0.86f, 0.12f));
				sketch.Box(_glass, new Vector3(center, level, front - 0.03f), new Vector3(0.64f, 0.64f, 0.12f));
				sketch.Box(_trim, new Vector3(center, level, front - 0.06f), new Vector3(0.05f, 0.64f, 0.1f));
				sketch.Box(_trim, new Vector3(center, level, front - 0.06f), new Vector3(0.64f, 0.05f, 0.1f));
			}
		}

		private void HipRoof(MeshSketch sketch, TownHouseDesign design, float height)
		{
			Material shingles = _library.Shingles(design.Roof);
			float reach = design.Width * 0.5f + Overhang;
			float near = -Overhang;
			float far = design.Depth + Overhang;
			float middle = design.Depth * 0.5f;
			float run = middle + Overhang;
			float peak = height + run * RoofPitch * 0.9f;
			float ridge = Mathf.Max(0.2f, reach - run);
			Vector3 a = new Vector3(-reach, height, near);
			Vector3 b = new Vector3(reach, height, near);
			Vector3 c = new Vector3(reach, height, far);
			Vector3 d = new Vector3(-reach, height, far);
			Vector3 left = new Vector3(-ridge, peak, middle);
			Vector3 right = new Vector3(ridge, peak, middle);
			sketch.Face(shingles, new Vector3(0f, 1f, -1f), a, b, right, left);
			sketch.Face(shingles, new Vector3(0f, 1f, 1f), c, d, left, right);
			sketch.Face(shingles, new Vector3(1f, 1f, 0f), b, c, right);
			sketch.Face(shingles, new Vector3(-1f, 1f, 0f), d, a, left);
			sketch.Face(_trim, Vector3.down, a + Vector3.down * 0.05f, b + Vector3.down * 0.05f, c + Vector3.down * 0.05f, d + Vector3.down * 0.05f);
			Vector3[] corners = { a, b, c, d };

			for (int index = 0; index < corners.Length; index++)
			{
				Vector3 from = corners[index];
				Vector3 to = corners[(index + 1) % corners.Length];
				sketch.Beam(_trim, from + Vector3.down * 0.04f, to + Vector3.down * 0.04f, 0.12f, 0.2f);
				Vector3 top = index == 0 || index == 3 ? left : right;
				sketch.Beam(shingles, from, top, 0.24f, 0.1f);
			}

			sketch.Beam(shingles, left, right, 0.28f, 0.1f);
		}

		private void Porch(TownBuildingModel model, TownHouseDesign design)
		{
			Material shingles = _library.Shingles(design.Roof);
			Material gable = _library.Siding(design.Gable);

			if (design.Porch == TownPorchStyle.Veranda)
			{
				float half = design.Width * 0.5f;
				model.Body.Box(_deck, new Vector3(0f, 0.03f, -PorchDepth * 0.5f), new Vector3(design.Width, 0.08f, PorchDepth));
				model.Roof.Slab(shingles, new Vector3(-half - 0.2f, 2.86f, 0f), new Vector3(half + 0.2f, 2.86f, 0f), new Vector3(half + 0.2f, 2.5f, -PorchDepth - 0.25f), new Vector3(-half - 0.2f, 2.5f, -PorchDepth - 0.25f), 0.1f);
				model.Roof.Box(_trim, new Vector3(0f, 2.4f, -PorchDepth + 0.05f), new Vector3(design.Width, 0.2f, 0.14f));
				List<float> posts = new List<float> { -half + 0.1f, half - 0.1f };

				foreach (float door in design.Doors)
				{
					posts.Add(door - 1.15f);
					posts.Add(door + 1.15f);
				}

				posts.Sort();

				for (int index = 0; index < posts.Count; index++)
				{
					Post(model, posts[index], -PorchDepth + 0.05f, 2.35f);

					if (index + 1 < posts.Count && !design.Doors.Any(door => door > posts[index] && door < posts[index + 1]))
					{
						Railing(model, posts[index], posts[index + 1], -PorchDepth + 0.05f);
					}
				}

				return;
			}

			foreach (float door in design.Doors)
			{
				float depth = design.Porch == TownPorchStyle.Portico ? 1.7f : 1.1f;
				model.Body.Box(_library.Paving(0xD9CFBF), new Vector3(door, 0.03f, -depth * 0.5f), new Vector3(2.7f, 0.08f, depth));

				if (design.Porch == TownPorchStyle.Portico)
				{
					Post(model, door - 1.2f, -depth + 0.1f, 2.4f);
					Post(model, door + 1.2f, -depth + 0.1f, 2.4f);
					FrontGable(model.Roof, shingles, gable, door, 2.7f, 2.48f, 0.1f, -depth, false);
				}
				else
				{
					model.Roof.Slab(shingles, new Vector3(door - 1.15f, 2.78f, 0f), new Vector3(door + 1.15f, 2.78f, 0f), new Vector3(door + 1.15f, 2.46f, -1.1f), new Vector3(door - 1.15f, 2.46f, -1.1f), 0.1f);

					foreach (float side in new[] { -0.95f, 0.95f })
					{
						model.Body.Beam(_trim, new Vector3(door + side, 1.95f, -0.1f), new Vector3(door + side, 2.44f, -0.9f), 0.09f, 0.09f);
					}
				}
			}
		}

		private void Post(TownBuildingModel model, float x, float z, float height)
		{
			model.Body.Box(_trim, new Vector3(x, height * 0.5f, z), new Vector3(0.16f, height, 0.16f));
			model.Body.Box(_trim, new Vector3(x, 0.2f, z), new Vector3(0.26f, 0.32f, 0.26f));
			model.Body.Box(_trim, new Vector3(x, height - 0.06f, z), new Vector3(0.26f, 0.12f, 0.26f));
			model.Blockers.Add(new Bounds(new Vector3(x, height * 0.5f, z), new Vector3(0.26f, height, 0.26f)));
		}

		private void Railing(TownBuildingModel model, float from, float to, float z)
		{
			float length = to - from;
			model.Body.Box(_trim, new Vector3((from + to) * 0.5f, 0.92f, z), new Vector3(length, 0.07f, 0.1f));
			model.Body.Box(_trim, new Vector3((from + to) * 0.5f, 0.2f, z), new Vector3(length, 0.06f, 0.07f));
			int bars = Mathf.Max(1, Mathf.RoundToInt(length / 0.2f));

			for (int bar = 1; bar < bars; bar++)
			{
				model.Body.Box(_trim, new Vector3(Mathf.Lerp(from, to, bar / (float)bars), 0.56f, z), new Vector3(0.045f, 0.68f, 0.045f));
			}

			model.Blockers.Add(new Bounds(new Vector3((from + to) * 0.5f, 0.5f, z), new Vector3(length, 1f, 0.12f)));
		}

		private void Awning(MeshSketch sketch, Material accent, float center, float width)
		{
			int stripes = Mathf.RoundToInt(width / 0.42f);
			float stripe = width / stripes;

			for (int index = 0; index < stripes; index++)
			{
				Material material = index % 2 == 0 ? accent : _trim;
				float left = center - width * 0.5f + index * stripe;
				sketch.Slab(material, new Vector3(left, 3.02f, -0.08f), new Vector3(left + stripe, 3.02f, -0.08f), new Vector3(left + stripe, 2.5f, -1.55f), new Vector3(left, 2.5f, -1.55f), 0.05f);
				sketch.Box(material, new Vector3(left + stripe * 0.5f, 2.38f, -1.55f), new Vector3(stripe, 0.24f, 0.04f));
			}
		}

		private void Sign(MeshSketch sketch, TownShopDesign design)
		{
			Vector3 center = new Vector3(0f, 3.75f, -0.28f);
			Material face = _library.Plain(design.Accent);
			Material icon = _library.Plain(0xFFF6E3);
			sketch.Box(_trim, center, new Vector3(2.5f, 1.5f, 0.16f));
			sketch.Box(face, center + Vector3.back * 0.05f, new Vector3(2.3f, 1.3f, 0.16f));
			Vector3 front = center + Vector3.back * 0.15f;

			switch (design.Sign)
			{
				case "cup":
					sketch.Box(icon, front + new Vector3(-0.1f, -0.05f, 0f), new Vector3(0.7f, 0.5f, 0.08f));
					sketch.Box(icon, front + new Vector3(0.4f, 0f, 0f), new Vector3(0.3f, 0.08f, 0.08f));
					sketch.Box(icon, front + new Vector3(0.4f, -0.2f, 0f), new Vector3(0.3f, 0.08f, 0.08f));
					sketch.Box(icon, front + new Vector3(0.51f, -0.1f, 0f), new Vector3(0.08f, 0.28f, 0.08f));
					sketch.Box(icon, front + new Vector3(-0.1f, -0.42f, 0f), new Vector3(1f, 0.08f, 0.08f));
					sketch.Box(icon, front + new Vector3(-0.25f, 0.38f, 0f), new Vector3(0.07f, 0.2f, 0.08f));
					sketch.Box(icon, front + new Vector3(0.05f, 0.38f, 0f), new Vector3(0.07f, 0.2f, 0.08f));
					break;
				case "bag":
					sketch.Box(icon, front + new Vector3(0f, -0.14f, 0f), new Vector3(0.8f, 0.65f, 0.08f));
					sketch.Box(icon, front + new Vector3(-0.22f, 0.3f, 0f), new Vector3(0.08f, 0.26f, 0.08f));
					sketch.Box(icon, front + new Vector3(0.22f, 0.3f, 0f), new Vector3(0.08f, 0.26f, 0.08f));
					sketch.Box(icon, front + new Vector3(0f, 0.42f, 0f), new Vector3(0.5f, 0.08f, 0.08f));
					break;
				case "case":
					sketch.Box(icon, front + new Vector3(0f, -0.08f, 0f), new Vector3(1.05f, 0.62f, 0.08f));
					sketch.Box(icon, front + new Vector3(0f, 0.36f, 0f), new Vector3(0.46f, 0.08f, 0.08f));
					sketch.Box(icon, front + new Vector3(-0.2f, 0.28f, 0f), new Vector3(0.08f, 0.16f, 0.08f));
					sketch.Box(icon, front + new Vector3(0.2f, 0.28f, 0f), new Vector3(0.08f, 0.16f, 0.08f));
					sketch.Box(face, front + new Vector3(0f, -0.05f, -0.03f), new Vector3(1.05f, 0.06f, 0.08f));
					break;
				default:
					throw new ArgumentException("Unknown sign " + design.Sign, nameof(design));
			}
		}
	}
}
