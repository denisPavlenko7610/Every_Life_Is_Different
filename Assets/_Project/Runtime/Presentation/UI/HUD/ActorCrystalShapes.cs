using System;
using System.Collections.Generic;
using UnityEngine;

namespace LifeSim.Presentation.UI.HUD
{
	public static class ActorCrystalShapes
	{
		private const float CubeInset = 0.2f;
		private const float PyramidInset = 0.16f;
		private const float StarCore = 0.58f;
		private const float MoonRadius = 0.72f;
		private const float MoonThickness = 0.3f;
		private const float MoonHalfArc = 2.15f;
		private const int MoonSegments = 9;
		private const int MoonSides = 6;
		private static readonly float Golden = (1f + Mathf.Sqrt(5f)) * 0.5f;

		private static readonly Vector3[] CubeCorners =
		{
			new Vector3(-1f, -1f, -1f), new Vector3(1f, -1f, -1f), new Vector3(1f, 1f, -1f), new Vector3(-1f, 1f, -1f),
			new Vector3(-1f, -1f, 1f), new Vector3(1f, -1f, 1f), new Vector3(1f, 1f, 1f), new Vector3(-1f, 1f, 1f)
		};

		private static readonly int[][] CubeFaces =
		{
			new[] { 0, 1, 2, 3 }, new[] { 4, 5, 6, 7 }, new[] { 0, 1, 5, 4 },
			new[] { 3, 2, 6, 7 }, new[] { 0, 3, 7, 4 }, new[] { 1, 2, 6, 5 }
		};

		private static readonly Vector3[] PyramidCorners =
		{
			new Vector3(0f, 1f, 0f), new Vector3(0f, -0.62f, 0.95f), new Vector3(0.823f, -0.62f, -0.475f), new Vector3(-0.823f, -0.62f, -0.475f)
		};

		private static readonly int[][] PyramidFaces =
		{
			new[] { 0, 1, 2 }, new[] { 0, 2, 3 }, new[] { 0, 3, 1 }, new[] { 1, 2, 3 }
		};

		private static readonly Vector3[] BallCorners =
		{
			new Vector3(-1f, Golden, 0f), new Vector3(1f, Golden, 0f), new Vector3(-1f, -Golden, 0f), new Vector3(1f, -Golden, 0f),
			new Vector3(0f, -1f, Golden), new Vector3(0f, 1f, Golden), new Vector3(0f, -1f, -Golden), new Vector3(0f, 1f, -Golden),
			new Vector3(Golden, 0f, -1f), new Vector3(Golden, 0f, 1f), new Vector3(-Golden, 0f, -1f), new Vector3(-Golden, 0f, 1f)
		};

		private static readonly int[] BallFaces =
		{
			0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
			3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
		};

		public static Vector3[] Triangles(ActorMarkerState state)
		{
			List<Vector3> triangles = new List<Vector3>();

			switch (state)
			{
				case ActorMarkerState.Calm:
					AddChamfered(triangles, CubeCorners, CubeFaces, CubeInset);
					break;
				case ActorMarkerState.Happy:
					AddBall(triangles);
					break;
				case ActorMarkerState.Warning:
					AddChamfered(triangles, PyramidCorners, PyramidFaces, PyramidInset);
					break;
				case ActorMarkerState.Critical:
					AddStar(triangles);
					break;
				case ActorMarkerState.Asleep:
					AddMoon(triangles);
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(state), "Unknown marker state.");
			}

			return Normalized(triangles);
		}

		public static Mesh Build(ActorMarkerState state)
		{
			Vector3[] vertices = Triangles(state);
			int[] indices = new int[vertices.Length];

			for (int index = 0; index < indices.Length; index++)
			{
				indices[index] = index;
			}

			Mesh mesh = new Mesh { name = "ActorCrystal" + state, hideFlags = HideFlags.HideAndDontSave };
			mesh.SetVertices(vertices);
			mesh.SetTriangles(indices, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();

			return mesh;
		}

		private static void AddChamfered(List<Vector3> triangles, Vector3[] corners, int[][] faces, float inset)
		{
			Vector3[][] inner = new Vector3[faces.Length][];

			for (int face = 0; face < faces.Length; face++)
			{
				Vector3 center = Vector3.zero;

				foreach (int corner in faces[face])
				{
					center += corners[corner] / faces[face].Length;
				}

				inner[face] = new Vector3[corners.Length];

				foreach (int corner in faces[face])
				{
					inner[face][corner] = Vector3.Lerp(corners[corner], center, inset);
				}

				for (int index = 2; index < faces[face].Length; index++)
				{
					Add(triangles, inner[face][faces[face][0]], inner[face][faces[face][index - 1]], inner[face][faces[face][index]], Vector3.zero);
				}
			}

			for (int first = 0; first < faces.Length; first++)
			{
				for (int second = first + 1; second < faces.Length; second++)
				{
					int[] shared = Array.FindAll(faces[first], corner => Array.IndexOf(faces[second], corner) >= 0);

					if (shared.Length == 2)
					{
						Add(triangles, inner[first][shared[0]], inner[first][shared[1]], inner[second][shared[1]], Vector3.zero);
						Add(triangles, inner[first][shared[0]], inner[second][shared[1]], inner[second][shared[0]], Vector3.zero);
					}
				}
			}

			for (int corner = 0; corner < corners.Length; corner++)
			{
				int[] around = Array.FindAll(new[] { 0, 1, 2, 3, 4, 5 }, face => face < faces.Length && Array.IndexOf(faces[face], corner) >= 0);
				Add(triangles, inner[around[0]][corner], inner[around[1]][corner], inner[around[2]][corner], Vector3.zero);
			}
		}

		private static void AddBall(List<Vector3> triangles)
		{
			for (int index = 0; index < BallFaces.Length; index += 3)
			{
				Add(triangles, BallCorners[BallFaces[index]], BallCorners[BallFaces[index + 1]], BallCorners[BallFaces[index + 2]], Vector3.zero);
			}
		}

		private static void AddStar(List<Vector3> triangles)
		{
			foreach (Vector3 corner in CubeCorners)
			{
				Vector3 first = Vector3.right * (corner.x * StarCore);
				Vector3 second = Vector3.up * (corner.y * StarCore);
				Vector3 third = Vector3.forward * (corner.z * StarCore);
				Vector3 tip = corner.normalized;
				Add(triangles, first, second, tip, Vector3.zero);
				Add(triangles, second, third, tip, Vector3.zero);
				Add(triangles, third, first, tip, Vector3.zero);
			}
		}

		private static void AddMoon(List<Vector3> triangles)
		{
			for (int segment = 0; segment < MoonSegments; segment++)
			{
				Vector3 inside = (MoonCenter(segment) + MoonCenter(segment + 1)) * 0.5f;

				for (int side = 0; side < MoonSides; side++)
				{
					Vector3 first = MoonPoint(segment, side);
					Vector3 second = MoonPoint(segment, side + 1);
					Vector3 third = MoonPoint(segment + 1, side + 1);
					Vector3 fourth = MoonPoint(segment + 1, side);

					if (segment > 0)
					{
						Add(triangles, first, second, third, inside);
					}

					if (segment < MoonSegments - 1)
					{
						Add(triangles, first, third, fourth, inside);
					}
				}
			}
		}

		private static float MoonAngle(int segment)
		{
			return Mathf.PI + Mathf.Lerp(-MoonHalfArc, MoonHalfArc, (float)segment / MoonSegments);
		}

		private static Vector3 MoonCenter(int segment)
		{
			float angle = MoonAngle(segment);

			return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * MoonRadius;
		}

		private static Vector3 MoonPoint(int segment, int side)
		{
			float thickness = segment == 0 || segment == MoonSegments ? 0f : MoonThickness * Mathf.Sin(Mathf.PI * segment / MoonSegments);
			float turn = Mathf.PI * 2f * (side % MoonSides) / MoonSides;
			Vector3 center = MoonCenter(segment);

			return center + (center.normalized * Mathf.Cos(turn) + Vector3.forward * Mathf.Sin(turn)) * thickness;
		}

		private static void Add(List<Vector3> triangles, Vector3 first, Vector3 second, Vector3 third, Vector3 inside)
		{
			Vector3 normal = Vector3.Cross(second - first, third - first);
			bool facesOut = Vector3.Dot(normal, (first + second + third) / 3f - inside) >= 0f;
			triangles.Add(first);
			triangles.Add(facesOut ? second : third);
			triangles.Add(facesOut ? third : second);
		}

		private static Vector3[] Normalized(List<Vector3> triangles)
		{
			Bounds bounds = new Bounds(triangles[0], Vector3.zero);

			foreach (Vector3 point in triangles)
			{
				bounds.Encapsulate(point);
			}

			float reach = 0f;

			foreach (Vector3 point in triangles)
			{
				reach = Mathf.Max(reach, (point - bounds.center).magnitude);
			}

			Vector3[] result = new Vector3[triangles.Count];

			for (int index = 0; index < result.Length; index++)
			{
				result[index] = (triangles[index] - bounds.center) / reach;
			}

			return result;
		}
	}
}
