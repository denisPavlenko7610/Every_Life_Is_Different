using System.Collections.Generic;
using System.Linq;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Housing;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class HomeRoofShapeTests
	{
		private const float Tolerance = 0.001f;
		private const float CellArea = HomePlan.CellSize * HomePlan.CellSize;

		[Test]
		public void OpenYardHasNoRoof()
		{
			HomeRoofShape roof = RoofOver(HomeEdit.Wall(2, 2, 12, 2));

			Assert.IsEmpty(roof.Faces);
			Assert.IsEmpty(roof.Eaves);
			Assert.IsEmpty(roof.Gables);
		}

		[Test]
		public void SimpleHouseGetsTwoSlopesAndTwoGables()
		{
			HomeRoofShape roof = RoofOver(HomeEdit.Room(10, 10, 24, 22));

			Assert.AreEqual(2, roof.Faces.Count);
			Assert.AreEqual(3f * HomeRoofShape.Pitch, roof.Faces.SelectMany(face => face).Max(point => point.y), Tolerance);
			CollectionAssert.AreEquivalent(new[] { Vector3.left, Vector3.right }, roof.Gables.Select(line => line.Outward).Distinct());
			Assert.AreEqual(16 * 14 * CellArea, AreaOf(roof), Tolerance);
		}

		[Test]
		public void EveryContourIsCoveredWithoutGapsOrSteps()
		{
			HomeEdit[][] houses =
			{
				new[] { HomeEdit.Room(10, 10, 24, 22), HomeEdit.Room(3, 12, 10, 20) },
				new[] { HomeEdit.Room(10, 10, 24, 22), HomeEdit.Room(14, 22, 20, 34) },
				new[] { HomeEdit.Room(10, 10, 20, 20), HomeEdit.Room(20, 14, 30, 24), HomeEdit.Room(4, 20, 14, 26) },
				new[] { HomeEdit.Room(5, 5, 8, 8), HomeEdit.Room(9, 5, 14, 8), HomeEdit.Room(20, 20, 38, 38) },
				new[] { HomeEdit.Room(0, 0, 40, 40) }
			};

			for (int index = 0; index < houses.Length; index++)
			{
				HomePlan plan = PlanOf(houses[index]);
				HomeRooms rooms = new HomeRooms(plan);
				HomeRoofShape roof = new HomeRoofShape(plan, rooms);
				int covered = 0;

				for (int z = -1; z <= plan.Depth; z++)
				{
					for (int x = -1; x <= plan.Width; x++)
					{
						covered += IsNearRoom(rooms, x, z) ? 1 : 0;
					}
				}

				Assert.AreEqual(covered * CellArea, AreaOf(roof), 0.01f, "house " + index);
				Dictionary<(int, int), float> heights = new Dictionary<(int, int), float>();

				foreach (Vector3 point in roof.Faces.SelectMany(face => face))
				{
					(int, int) node = (Mathf.RoundToInt(point.x * 4f), Mathf.RoundToInt(point.z * 4f));

					if (heights.TryGetValue(node, out float height))
					{
						Assert.AreEqual(height, point.y, Tolerance, "house " + index + " " + node);
					}

					heights[node] = point.y;
				}

				Assert.IsTrue(roof.Gables.All(line => line.From.y >= 0f && line.To.y >= 0f), "house " + index);
				Assert.IsTrue(roof.Eaves.All(line => line.From != line.To), "house " + index);
			}
		}

		[Test]
		public void WingGetsItsOwnGable()
		{
			HomeRoofShape roof = RoofOver(HomeEdit.Room(10, 10, 24, 22), HomeEdit.Room(14, 22, 20, 34));

			Assert.IsTrue(roof.Gables.Any(line => line.Outward == Vector3.forward && line.From.z > 16.9f));
		}

		private static HomeRoofShape RoofOver(params HomeEdit[] edits)
		{
			HomePlan plan = PlanOf(edits);

			return new HomeRoofShape(plan, new HomeRooms(plan));
		}

		private static HomePlan PlanOf(HomeEdit[] edits)
		{
			HomePlan plan = new HomePlan(40, 40);

			foreach (HomeEdit edit in edits)
			{
				Assert.AreEqual(HomeEditFailure.None, HomeEditor.TryEdit(plan, edit, out plan));
			}

			return plan;
		}

		private static float AreaOf(HomeRoofShape roof)
		{
			float area = 0f;

			foreach (Vector3[] face in roof.Faces)
			{
				float doubled = 0f;

				for (int index = 0; index < face.Length; index++)
				{
					Vector3 next = face[(index + 1) % face.Length];
					doubled += face[index].x * next.z - next.x * face[index].z;
				}

				area += Mathf.Abs(doubled) * 0.5f;
			}

			return area;
		}

		private static bool IsNearRoom(HomeRooms rooms, int x, int z)
		{
			return Enumerable.Range(-1, 3).Any(offsetZ => Enumerable.Range(-1, 3).Any(offsetX => rooms.IsIndoors(x + offsetX, z + offsetZ)));
		}
	}
}
