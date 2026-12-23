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

		public static bool HasCrossingWall(HomePlan plan, int x, int z, HomeAxis axis)
		{
			return axis == HomeAxis.X
				? plan.HasWall(new HomeEdge(x, z, HomeAxis.Z)) || plan.HasWall(new HomeEdge(x, z - 1, HomeAxis.Z))
				: plan.HasWall(new HomeEdge(x, z, HomeAxis.X)) || plan.HasWall(new HomeEdge(x - 1, z, HomeAxis.X));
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
