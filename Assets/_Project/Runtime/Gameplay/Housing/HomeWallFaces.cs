using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Housing
{
	public static class HomeWallFaces
	{
		public static List<HomeWallFace> OfWall(HomePlan plan, HomeWallFace face)
		{
			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			List<HomeWallFace> faces = new List<HomeWallFace>();

			if (!plan.HasWall(face.Edge))
			{
				return faces;
			}

			HomeWallFace first = face;

			while (Continues(plan, first.Step(-1), first))
			{
				first = first.Step(-1);
			}

			faces.Add(first);

			while (Continues(plan, faces[faces.Count - 1], faces[faces.Count - 1].Step(1)))
			{
				faces.Add(faces[faces.Count - 1].Step(1));
			}

			return faces;
		}

		public static List<HomeWallFace> OfRoom(HomePlan plan, HomeWallFace face)
		{
			if (plan == null)
			{
				throw new ArgumentNullException(nameof(plan));
			}

			List<HomeWallFace> faces = new List<HomeWallFace>();

			if (!plan.HasWall(face.Edge))
			{
				return faces;
			}

			HomeRooms rooms = new HomeRooms(plan);
			int room = rooms.RoomAt(face.CellX, face.CellZ);

			foreach (HomeEdge edge in room == HomeRooms.Outdoors ? ConnectedWalls(plan, face.Edge) : plan.SortedWalls())
			{
				foreach (HomeWallSide side in new[] { HomeWallSide.Low, HomeWallSide.High })
				{
					HomeWallFace candidate = new HomeWallFace(edge, side);

					if (rooms.RoomAt(candidate.CellX, candidate.CellZ) == room)
					{
						faces.Add(candidate);
					}
				}
			}

			return faces;
		}

		private static bool Continues(HomePlan plan, HomeWallFace first, HomeWallFace second)
		{
			HomeEdge crossing = second.Edge.Axis == HomeAxis.X
				? new HomeEdge(second.Edge.X, second.CellZ, HomeAxis.Z)
				: new HomeEdge(second.CellX, second.Edge.Z, HomeAxis.X);

			return plan.HasWall(first.Edge) && plan.HasWall(second.Edge) && !plan.HasWall(crossing);
		}

		private static List<HomeEdge> ConnectedWalls(HomePlan plan, HomeEdge start)
		{
			HashSet<HomeEdge> found = new HashSet<HomeEdge> { start };
			Queue<HomeEdge> open = new Queue<HomeEdge>(found);

			while (open.Count > 0)
			{
				HomeEdge edge = open.Dequeue();

				foreach (HomeEdge neighbour in WallsAt(edge.X, edge.Z))
				{
					Enter(neighbour);
				}

				HomeEdge end = edge.Step(1);

				foreach (HomeEdge neighbour in WallsAt(end.X, end.Z))
				{
					Enter(neighbour);
				}
			}

			return new List<HomeEdge>(found);

			void Enter(HomeEdge edge)
			{
				if (plan.HasWall(edge) && found.Add(edge))
				{
					open.Enqueue(edge);
				}
			}
		}

		private static HomeEdge[] WallsAt(int x, int z)
		{
			return new[]
			{
				new HomeEdge(x, z, HomeAxis.X),
				new HomeEdge(x - 1, z, HomeAxis.X),
				new HomeEdge(x, z, HomeAxis.Z),
				new HomeEdge(x, z - 1, HomeAxis.Z)
			};
		}
	}
}
