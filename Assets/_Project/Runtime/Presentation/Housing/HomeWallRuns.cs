using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Housing;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public enum HomeWallKind
	{
		Outer,
		Inner,
		Garden
	}

	public sealed class HomeWallRun
	{
		public HomeWallRun(HomeEdge start, int length, HomeWallKind kind, Vector3 facing, IReadOnlyList<HomeOpening> openings)
		{
			Start = start;
			Length = length;
			Kind = kind;
			Facing = facing;
			Openings = openings;
		}

		public HomeEdge Start { get; }

		public int Length { get; }

		public HomeWallKind Kind { get; }

		public Vector3 Facing { get; }

		public IReadOnlyList<HomeOpening> Openings { get; }

		public Vector3 Outward => Kind == HomeWallKind.Outer ? Facing : Vector3.zero;

		public float Thickness => Kind == HomeWallKind.Outer ? WallSketch.OuterThickness : WallSketch.InnerThickness;
	}

	public readonly struct HomeCorner
	{
		public readonly int X;
		public readonly int Z;
		public readonly Vector3 Outward;
		public readonly Vector3 SecondOutward;

		public HomeCorner(int x, int z, Vector3 outward, Vector3 secondOutward)
		{
			X = x;
			Z = z;
			Outward = outward;
			SecondOutward = secondOutward;
		}
	}

	public readonly struct HomeWallCover
	{
		public readonly int From;
		public readonly int To;
		public readonly Vector3 Outward;
		public readonly HomeWallFinish Finish;
		public readonly float LeadIn;
		public readonly float LeadOut;

		public HomeWallCover(int from, int to, Vector3 outward, HomeWallFinish finish, float leadIn, float leadOut)
		{
			From = from;
			To = to;
			Outward = outward;
			Finish = finish;
			LeadIn = leadIn;
			LeadOut = leadOut;
		}
	}

	public static class HomeWallRuns
	{
		public static List<HomeWallRun> RunsOf(HomePlan plan, HomeRooms rooms)
		{
			List<HomeWallRun> runs = new List<HomeWallRun>();
			List<HomeEdge> walls = plan.SortedWalls();
			int first = 0;

			while (first < walls.Count)
			{
				(HomeWallKind kind, Vector3 facing) = Describe(rooms, walls[first]);
				int length = 1;

				while (first + length < walls.Count && walls[first + length].Equals(walls[first].Step(length))
					&& Describe(rooms, walls[first + length]) == (kind, facing))
				{
					length++;
				}

				runs.Add(new HomeWallRun(walls[first], length, kind, facing, OpeningsIn(plan, walls[first], length)));
				first += length;
			}

			return runs;
		}

		public static List<HomeCorner> CornersOf(IReadOnlyList<HomeWallRun> runs)
		{
			Dictionary<(int x, int z), Vector3> alongX = new Dictionary<(int x, int z), Vector3>();
			List<HomeCorner> corners = new List<HomeCorner>();
			HashSet<(int x, int z)> taken = new HashSet<(int x, int z)>();

			foreach (HomeWallRun run in runs)
			{
				if (run.Kind == HomeWallKind.Outer && run.Start.Axis == HomeAxis.X)
				{
					for (int step = 0; step <= run.Length; step++)
					{
						alongX[(run.Start.X + step, run.Start.Z)] = run.Facing;
					}
				}
			}

			foreach (HomeWallRun run in runs)
			{
				if (run.Kind != HomeWallKind.Outer || run.Start.Axis != HomeAxis.Z)
				{
					continue;
				}

				for (int step = 0; step <= run.Length; step++)
				{
					(int x, int z) node = (run.Start.X, run.Start.Z + step);

					if (alongX.TryGetValue(node, out Vector3 across) && taken.Add(node))
					{
						corners.Add(new HomeCorner(node.x, node.z, run.Facing, across));
					}
				}
			}

			return corners;
		}

		public static List<HomeWallCover> CoversOf(HomePlan plan, HomeWallRun run)
		{
			List<HomeWallCover> covers = new List<HomeWallCover>();

			foreach (HomeWallSide side in new[] { HomeWallSide.Low, HomeWallSide.High })
			{
				HomeWallFace first = new HomeWallFace(run.Start, side);
				Vector3 outward = OutwardOf(first);
				bool needsPlaster = run.Kind == HomeWallKind.Outer && outward != run.Facing;
				int from = 0;

				for (int step = 1; step <= run.Length; step++)
				{
					HomeWallFinish finish = plan.FinishOf(first.Step(from));

					if (step < run.Length && plan.FinishOf(first.Step(step)) == finish)
					{
						continue;
					}

					if (needsPlaster || finish != HomeWallFinish.None)
					{
						covers.Add(new HomeWallCover(from, step, outward, finish,
							from == 0 ? LeadAt(plan, run, first, true) : 0f,
							step == run.Length ? LeadAt(plan, run, first.Step(run.Length), false) : 0f));
					}

					from = step;
				}
			}

			return covers;
		}

		public static Vector3 OutwardOf(HomeWallFace face)
		{
			Vector3 high = face.Edge.Axis == HomeAxis.X ? Vector3.forward : Vector3.right;

			return face.Side == HomeWallSide.High ? high : -high;
		}

		public static HomeWallFace FaceUnder(RoofLine gable)
		{
			Vector3 middle = (gable.From + gable.To) * 0.5f / HomePlan.CellSize;
			bool isAlongX = Mathf.Abs(gable.Outward.z) > Mathf.Abs(gable.Outward.x);
			HomeEdge edge = isAlongX
				? new HomeEdge(Mathf.FloorToInt(middle.x), Mathf.RoundToInt(middle.z), HomeAxis.X)
				: new HomeEdge(Mathf.RoundToInt(middle.x), Mathf.FloorToInt(middle.z), HomeAxis.Z);

			return new HomeWallFace(edge, (isAlongX ? gable.Outward.z : gable.Outward.x) > 0f ? HomeWallSide.High : HomeWallSide.Low);
		}

		public static bool HasCrossingWall(HomePlan plan, int x, int z, HomeAxis axis)
		{
			return axis == HomeAxis.X
				? plan.HasWall(new HomeEdge(x, z, HomeAxis.Z)) || plan.HasWall(new HomeEdge(x, z - 1, HomeAxis.Z))
				: plan.HasWall(new HomeEdge(x, z, HomeAxis.X)) || plan.HasWall(new HomeEdge(x - 1, z, HomeAxis.X));
		}

		private static float LeadAt(HomePlan plan, HomeWallRun run, HomeWallFace end, bool isStart)
		{
			HomeEdge node = end.Edge;
			bool isAlongX = node.Axis == HomeAxis.X;

			if (run.Kind == HomeWallKind.Outer || !HasCrossingWall(plan, node.X, node.Z, node.Axis))
			{
				return 0f;
			}

			float half = run.Thickness * 0.5f;
			bool continues = plan.HasWall(isStart ? node.Step(-1) : node);
			bool isInnerCorner = plan.HasWall(isAlongX ? new HomeEdge(node.X, end.CellZ, HomeAxis.Z) : new HomeEdge(end.CellX, node.Z, HomeAxis.X));

			if (continues || isInnerCorner)
			{
				return isAlongX ? half : -half;
			}

			return isAlongX ? half + WallSketch.PlasterThickness : half;
		}

		private static (HomeWallKind kind, Vector3 facing) Describe(HomeRooms rooms, HomeEdge edge)
		{
			bool isAlongX = edge.Axis == HomeAxis.X;
			bool before = isAlongX ? rooms.IsIndoors(edge.X, edge.Z - 1) : rooms.IsIndoors(edge.X - 1, edge.Z);
			bool after = rooms.IsIndoors(edge.X, edge.Z);
			Vector3 back = isAlongX ? Vector3.back : Vector3.left;

			if (before == after)
			{
				return (before ? HomeWallKind.Inner : HomeWallKind.Garden, back);
			}

			return (HomeWallKind.Outer, before ? -back : back);
		}

		private static List<HomeOpening> OpeningsIn(HomePlan plan, HomeEdge start, int length)
		{
			List<HomeOpening> openings = new List<HomeOpening>();

			for (int index = 0; index < length; index++)
			{
				HomeEdge edge = start.Step(index);

				if (plan.TryGetOpening(edge, out HomeOpening opening) && opening.Start.Equals(edge))
				{
					openings.Add(opening);
				}
			}

			return openings;
		}
	}
}
