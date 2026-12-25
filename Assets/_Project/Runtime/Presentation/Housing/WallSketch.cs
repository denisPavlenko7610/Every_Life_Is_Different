using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public readonly struct WallOpening
	{
		public readonly float Center;
		public readonly float Width;
		public readonly float Bottom;
		public readonly float Top;

		public WallOpening(float center, float width, float bottom, float top)
		{
			Center = center;
			Width = width;
			Bottom = bottom;
			Top = top;
		}
	}

	public static class WallSketch
	{
		public const float OuterThickness = 0.22f;
		public const float InnerThickness = 0.12f;
		public const float Height = 3f;
		public const float StubHeight = 0.36f;
		public const float DoorHeight = 2.2f;
		public const float SillHeight = 0.85f;
		public const float HeadHeight = 2.25f;
		public const float PlasterThickness = 0.02f;
		public const float TrimProud = 0.02f;
		public const float ShutterReach = 0.55f;

		private const float MinimumPanel = 0.001f;
		private const float LeafGap = 0.01f;
		private const int BlossomCount = 5;

		public static Matrix4x4 Facing(Vector3 position, Vector3 outward)
		{
			return Matrix4x4.TRS(position, Quaternion.LookRotation(outward), Vector3.one);
		}

		public static void Wall(MeshSketch sketch, Material material, Matrix4x4 space, float length, IEnumerable<WallOpening> openings,
			float height, float offset, float thickness)
		{
			Wall(sketch, material, space, -length * 0.5f, length * 0.5f, openings, height, offset, thickness);
		}

		public static void Wall(MeshSketch sketch, Material material, Matrix4x4 space, float from, float to, IEnumerable<WallOpening> openings,
			float height, float offset, float thickness)
		{
			sketch.Space = space * Matrix4x4.Translate(Vector3.forward * offset);
			float start = from;

			foreach (WallOpening opening in openings.OrderBy(entry => entry.Center))
			{
				float left = Mathf.Max(opening.Center - opening.Width * 0.5f, from);
				float right = Mathf.Min(opening.Center + opening.Width * 0.5f, to);

				if (right <= left)
				{
					continue;
				}

				Panel(sketch, material, start, left, 0f, height, thickness);
				Panel(sketch, material, left, right, 0f, Mathf.Min(opening.Bottom, height), thickness);
				Panel(sketch, material, left, right, opening.Top, height, thickness);
				start = right;
			}

			Panel(sketch, material, start, to, 0f, height, thickness);
			sketch.Space = Matrix4x4.identity;
		}

		public static void Window(MeshSketch sketch, Matrix4x4 space, WallOpening opening, Material glass, Material trim, float face)
		{
			sketch.Space = space;
			float middle = (opening.Bottom + opening.Top) * 0.5f;
			float height = opening.Top - opening.Bottom;
			sketch.Box(glass, new Vector3(opening.Center, middle, 0.02f), new Vector3(opening.Width, height, 0.04f));
			WindowTrim(sketch, opening, trim, face);
			sketch.Box(trim, new Vector3(opening.Center, middle, 0.05f), new Vector3(opening.Width, 0.05f, 0.06f));
			int bars = Mathf.Max(1, Mathf.RoundToInt(opening.Width / 0.9f));

			for (int bar = 1; bar <= bars; bar++)
			{
				float offset = opening.Width * (bar / (bars + 1f) - 0.5f);
				sketch.Box(trim, new Vector3(opening.Center + offset, middle, 0.05f), new Vector3(0.05f, height, 0.06f));
			}

			sketch.Space = Matrix4x4.identity;
		}

		public static void WindowTrim(MeshSketch sketch, Matrix4x4 space, WallOpening opening, Material trim, float face)
		{
			sketch.Space = space;
			WindowTrim(sketch, opening, trim, face);
			sketch.Space = Matrix4x4.identity;
		}

		public static void Shutters(MeshSketch sketch, Matrix4x4 space, WallOpening opening, Material material, float face)
		{
			sketch.Space = space;
			float middle = (opening.Bottom + opening.Top) * 0.5f;

			foreach (float side in new[] { -1f, 1f })
			{
				sketch.Box(material, new Vector3(opening.Center + side * (opening.Width * 0.5f + 0.34f), middle, face),
					new Vector3(0.42f, opening.Top - opening.Bottom + 0.06f, 0.07f));
			}

			sketch.Space = Matrix4x4.identity;
		}

		public static void FlowerBox(MeshSketch sketch, Matrix4x4 space, WallOpening opening, Material wood, Material leaves, Material petal,
			Material otherPetal, float face)
		{
			sketch.Space = space;
			float width = opening.Width + 0.1f;
			sketch.Box(wood, new Vector3(opening.Center, opening.Bottom - 0.22f, face + 0.17f), new Vector3(width, 0.24f, 0.28f));
			sketch.Box(leaves, new Vector3(opening.Center, opening.Bottom - 0.06f, face + 0.17f), new Vector3(width - 0.08f, 0.16f, 0.24f));

			for (int blossom = 0; blossom < BlossomCount; blossom++)
			{
				Vector3 center = new Vector3(opening.Center + width * (blossom / (float)BlossomCount - 0.4f), opening.Bottom + 0.04f, face + 0.2f);
				sketch.Ellipsoid(blossom % 2 == 0 ? petal : otherPetal, center, Vector3.one * 0.08f, 4, 6);
			}

			sketch.Space = Matrix4x4.identity;
		}

		public static void DoorFrame(MeshSketch sketch, Matrix4x4 space, float center, float width, Material trim, float face)
		{
			sketch.Space = space;

			foreach (float side in new[] { -0.5f, 0.5f })
			{
				sketch.Box(trim, new Vector3(center + side * (width + 0.14f), DoorHeight * 0.5f, face), new Vector3(0.16f, DoorHeight, 0.12f));
			}

			sketch.Box(trim, new Vector3(center, DoorHeight + 0.1f, face + 0.02f), new Vector3(width + 0.42f, 0.2f, 0.16f));
			sketch.Space = Matrix4x4.identity;
		}

		public static void DoorLamp(MeshSketch sketch, Matrix4x4 space, float center, float width, Material metal, Material glow, float face)
		{
			sketch.Space = space;
			Vector3 lamp = new Vector3(center + width * 0.5f + 0.42f, 1.95f, face + 0.08f);
			sketch.Box(metal, lamp + Vector3.up * 0.16f, new Vector3(0.2f, 0.05f, 0.2f));
			sketch.Box(glow, lamp, new Vector3(0.14f, 0.27f, 0.14f));
			sketch.Space = Matrix4x4.identity;
		}

		public static void DoorLeaf(MeshSketch sketch, float width, Material leaf, Material glass, Material knob, bool glazed)
		{
			sketch.Space = Matrix4x4.Translate(Vector3.right * HingeOffset(width));
			sketch.Box(leaf, new Vector3(0f, DoorHeight * 0.5f, 0f), new Vector3(width - 2f * LeafGap, DoorHeight - 2f * LeafGap, 0.08f));

			if (glazed)
			{
				sketch.Box(glass, new Vector3(0f, 1.25f, 0.01f), new Vector3(width * 0.72f, 1.55f, 0.09f));
			}
			else
			{
				sketch.Box(glass, new Vector3(0f, 1.8f, 0.01f), new Vector3(width * 0.58f, 0.42f, 0.09f));

				foreach (float side in new[] { -0.22f, 0.22f })
				{
					sketch.Box(leaf, new Vector3(side * width, 0.82f, 0.02f), new Vector3(width * 0.3f, 1.1f, 0.1f));
				}
			}

			sketch.Ellipsoid(knob, new Vector3(width * 0.375f, 1.02f, 0.08f), Vector3.one * 0.05f, 5, 8);
			sketch.Space = Matrix4x4.identity;
		}

		public static float HingeOffset(float width)
		{
			return width * 0.5f - LeafGap;
		}

		private static void WindowTrim(MeshSketch sketch, WallOpening opening, Material trim, float face)
		{
			float middle = (opening.Bottom + opening.Top) * 0.5f;
			float height = opening.Top - opening.Bottom;

			foreach (float side in new[] { -0.5f, 0.5f })
			{
				sketch.Box(trim, new Vector3(opening.Center + side * (opening.Width + 0.06f), middle, face), new Vector3(0.12f, height + 0.2f, 0.1f));
			}

			sketch.Box(trim, new Vector3(opening.Center, opening.Top + 0.07f, face + 0.01f), new Vector3(opening.Width + 0.32f, 0.16f, 0.14f));
			sketch.Box(trim, new Vector3(opening.Center, opening.Bottom - 0.05f, face + 0.03f), new Vector3(opening.Width + 0.32f, 0.1f, 0.2f));
		}

		private static void Panel(MeshSketch sketch, Material material, float left, float right, float bottom, float top, float thickness)
		{
			if (right - left > MinimumPanel && top - bottom > MinimumPanel)
			{
				sketch.Box(material, new Vector3((left + right) * 0.5f, (bottom + top) * 0.5f, 0f), new Vector3(right - left, top - bottom, thickness));
			}
		}
	}
}
