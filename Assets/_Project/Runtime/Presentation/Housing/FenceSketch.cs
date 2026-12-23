using System;
using LifeSim.Gameplay.Housing;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public static class FenceSketch
	{
		public const float HingeInset = 0.07f;

		private const float PostSpacing = 2f;
		private const float PicketSpacing = 0.25f;
		private const float PicketHeight = 1f;
		private const float BoardHeight = 1.6f;
		private const float HedgeHeight = 0.95f;
		private const float HedgeBreadth = 0.5f;
		private const float LeafGap = 0.03f;

		public static void Run(MeshSketch sketch, HomeStyle style, HomeFence fence, float length)
		{
			switch (fence)
			{
				case HomeFence.Picket:
					Posts(sketch, style, fence, length);
					Pickets(sketch, style.Trim, 0f, length);
					break;
				case HomeFence.Board:
					Posts(sketch, style, fence, length);
					Boards(sketch, style, 0f, length);
					sketch.Box(style.FlowerBox, new Vector3(length * 0.5f, 1.5f, 0f), new Vector3(length, 0.08f, 0.16f));
					break;
				case HomeFence.Hedge:
					Hedge(sketch, style.Leaves, length);
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(fence), "Unknown fence.");
			}
		}

		public static void GatePosts(MeshSketch sketch, HomeStyle style, HomeFence fence, float length)
		{
			Post(sketch, style, fence, 0f);
			Post(sketch, style, fence, length);
		}

		public static void GateLeaf(MeshSketch sketch, HomeStyle style, HomeFence fence, float length)
		{
			float width = length - HingeInset * 2f;

			if (fence == HomeFence.Board)
			{
				Boards(sketch, style, LeafGap, width - LeafGap);
				sketch.Beam(style.FlowerBox, new Vector3(LeafGap * 2f, 0.3f, 0.05f), new Vector3(width - LeafGap * 2f, 1.3f, 0.05f), 0.04f, 0.09f);
			}
			else
			{
				Pickets(sketch, style.Trim, LeafGap, width - LeafGap);
				sketch.Beam(style.Trim, new Vector3(LeafGap * 2f, 0.3f, -0.02f), new Vector3(width - LeafGap * 2f, 0.68f, -0.02f), 0.03f, 0.07f);
			}

			sketch.Ellipsoid(style.Knob, new Vector3(width - 0.1f, 0.8f, 0.08f), Vector3.one * 0.035f, 5, 8);
		}

		public static float HeightOf(HomeFence fence)
		{
			return fence == HomeFence.Picket ? PicketHeight : fence == HomeFence.Board ? BoardHeight : HedgeHeight;
		}

		public static float BreadthOf(HomeFence fence)
		{
			return fence == HomeFence.Hedge ? HedgeBreadth : 0.13f;
		}

		private static void Posts(MeshSketch sketch, HomeStyle style, HomeFence fence, float length)
		{
			for (float position = 0f; position < length - HomePlan.CellSize * 0.5f; position += PostSpacing)
			{
				Post(sketch, style, fence, position);
			}

			Post(sketch, style, fence, length);
		}

		private static void Post(MeshSketch sketch, HomeStyle style, HomeFence fence, float position)
		{
			if (fence == HomeFence.Board)
			{
				sketch.Box(style.Wood, new Vector3(position, 0.82f, 0f), new Vector3(0.14f, 1.64f, 0.14f));

				return;
			}

			sketch.Box(style.Trim, new Vector3(position, 0.5f, 0f), new Vector3(0.12f, 1f, 0.12f));
			sketch.Box(style.Trim, new Vector3(position, 1.04f, 0f), new Vector3(0.17f, 0.08f, 0.17f));
		}

		private static void Pickets(MeshSketch sketch, Material material, float from, float to)
		{
			float middle = (from + to) * 0.5f;
			sketch.Box(material, new Vector3(middle, 0.3f, 0f), new Vector3(to - from, 0.08f, 0.05f));
			sketch.Box(material, new Vector3(middle, 0.68f, 0f), new Vector3(to - from, 0.08f, 0.05f));
			int count = Mathf.Max(1, Mathf.RoundToInt((to - from) / PicketSpacing));

			for (int index = 0; index < count; index++)
			{
				sketch.Box(material, new Vector3(Mathf.Lerp(from, to, (index + 0.5f) / count), 0.47f, 0.035f), new Vector3(0.1f, 0.82f, 0.03f));
			}
		}

		private static void Boards(MeshSketch sketch, HomeStyle style, float from, float to)
		{
			sketch.Box(style.Wood, new Vector3((from + to) * 0.5f, 0.78f, 0f), new Vector3(to - from, 1.36f, 0.06f));
		}

		private static void Hedge(MeshSketch sketch, Material leaves, float length)
		{
			float half = HedgeBreadth * 0.5f;
			sketch.Box(leaves, new Vector3(length * 0.5f, 0.41f, 0f), new Vector3(length + HedgeBreadth, 0.82f, HedgeBreadth));
			float inset = half - 0.09f;
			sketch.Slab(leaves, new Vector3(-inset, HedgeHeight, -inset), new Vector3(length + inset, HedgeHeight, -inset),
				new Vector3(length + inset, HedgeHeight, inset), new Vector3(-inset, HedgeHeight, inset), 0.14f);
		}
	}
}
