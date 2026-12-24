using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = System.Random;

namespace LifeSim.Editor.Survival
{
	public sealed class CampMeshSketch
	{
		private const float BarkTileMeters = 0.6f;
		private const float PlankTileMeters = 1.9f;
		private const float ClothTileMeters = 1.6f;
		private const float ChamferShare = 0.18f;
		private const float NormalStep = 0.01f;
		private const int PoleRings = 7;
		private const int CoilPointsPerTurn = 12;

		private static readonly Rect EndGrain = new Rect(0.18f, 0.222f, 0.135f, 0.142f);
		private static readonly Rect PlankBand = new Rect(0f, 0.7f, 1f, 0.28f);

		private readonly List<Vector3> _vertices = new List<Vector3>();
		private readonly List<Vector3> _normals = new List<Vector3>();
		private readonly List<Vector2> _uvs = new List<Vector2>();
		private readonly List<Material> _materials = new List<Material>();
		private readonly Dictionary<Material, List<int>> _triangles = new Dictionary<Material, List<int>>();
		private readonly Random _random;

		public CampMeshSketch(Material endMaterial, int seed)
		{
			EndMaterial = endMaterial;
			_random = new Random(seed);
		}

		public Vector3 Origin { get; set; }

		public Material EndMaterial { get; set; }

		public IReadOnlyList<Material> Materials => _materials;

		public bool IsEmpty => _vertices.Count == 0;

		public void Pole(Material material, Vector3 from, Vector3 to, float fromRadius, float toRadius, float bend, int segments = 10)
		{
			Quaternion frame = Quaternion.LookRotation(to - from);
			Vector3[] path = new Vector3[PoleRings];
			float[] radii = new float[PoleRings];
			float direction = Range(0f, Mathf.PI * 2f);
			Vector3 side = frame * new Vector3(Mathf.Cos(direction), Mathf.Sin(direction), 0f);

			for (int index = 0; index < PoleRings; index++)
			{
				float share = index / (PoleRings - 1f);
				bool isEnd = index == 0 || index == PoleRings - 1;
				path[index] = Vector3.Lerp(from, to, share) + side * (Mathf.Sin(share * Mathf.PI) * bend);
				radii[index] = Mathf.Lerp(fromRadius, toRadius, share) * (isEnd ? 1f : Range(0.94f, 1.07f));
			}

			Tube(material, EndMaterial, path, radii, segments);
		}

		public void Rope(Material material, Vector3 from, Vector3 to, float radius, float sag)
		{
			Vector3[] path = new Vector3[PoleRings];
			float[] radii = new float[PoleRings];

			for (int index = 0; index < PoleRings; index++)
			{
				float share = index / (PoleRings - 1f);
				path[index] = Vector3.Lerp(from, to, share) + Vector3.down * (Mathf.Sin(share * Mathf.PI) * sag);
				radii[index] = radius;
			}

			Tube(material, material, path, radii, 6);
		}

		public void Coil(Material material, Vector3 from, Vector3 to, float coilRadius, float radius, float turns)
		{
			Quaternion frame = Quaternion.LookRotation(to - from);
			int count = Mathf.CeilToInt(turns * CoilPointsPerTurn) + 1;
			Vector3[] path = new Vector3[count];
			float[] radii = new float[count];

			for (int index = 0; index < count; index++)
			{
				float share = index / (count - 1f);
				float angle = share * turns * Mathf.PI * 2f;
				path[index] = Vector3.Lerp(from, to, share) + frame * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * coilRadius;
				radii[index] = radius;
			}

			Tube(material, material, path, radii, 5);
		}

		public void Plank(Material material, Vector3 from, Vector3 to, Vector3 widthDirection, float width, float thickness)
		{
			Vector3 along = (to - from).normalized;
			Vector3 a = Vector3.ProjectOnPlane(widthDirection, along).normalized;
			Vector3 b = Vector3.Cross(along, a);
			float chamfer = Mathf.Min(width, thickness) * ChamferShare;
			float x = width * 0.5f;
			float y = thickness * 0.5f;
			Vector2[] outline =
			{
				new Vector2(x, -y + chamfer), new Vector2(x, y - chamfer), new Vector2(x - chamfer, y), new Vector2(-x + chamfer, y),
				new Vector2(-x, y - chamfer), new Vector2(-x, -y + chamfer), new Vector2(-x + chamfer, -y), new Vector2(x - chamfer, -y)
			};
			float length = Vector3.Distance(from, to);
			float shift = Range(0f, 1f);
			Vector3[] start = new Vector3[outline.Length];
			Vector3[] end = new Vector3[outline.Length];

			for (int index = 0; index < outline.Length; index++)
			{
				Vector3 offset = a * outline[index].x + b * outline[index].y;
				start[index] = from + offset;
				end[index] = to + offset;
			}

			for (int index = 0; index < outline.Length; index++)
			{
				int next = (index + 1) % outline.Length;
				float height = Mathf.Min(Vector3.Distance(start[index], start[next]) / PlankTileMeters, PlankBand.height);
				float bottom = PlankBand.yMin + Range(0f, PlankBand.height - height);
				Vector3 normal = Vector3.Cross(start[next] - start[index], along).normalized;
				int corner = _vertices.Count;
				Append(start[index], normal, new Vector2(shift, bottom));
				Append(start[next], normal, new Vector2(shift, bottom + height));
				Append(end[index], normal, new Vector2(shift + length / PlankTileMeters, bottom));
				Append(end[next], normal, new Vector2(shift + length / PlankTileMeters, bottom + height));
				AddQuad(TrianglesOf(material), corner, corner + 1, corner + 2, corner + 3);
			}

			Cap(EndMaterial, from, -along, start, true);
			Cap(EndMaterial, to, along, end, false);
		}

		public void Cloth(Material material, Func<float, float, Vector3> surface, int columns, int rows, float thickness, bool isClosed)
		{
			int front = AppendSheet(surface, columns, rows, thickness * 0.5f);
			int back = AppendSheet(surface, columns, rows, -thickness * 0.5f);
			List<int> triangles = TrianglesOf(material);
			int stride = columns + 1;

			for (int row = 0; row < rows; row++)
			{
				for (int column = 0; column < columns; column++)
				{
					int corner = row * stride + column;
					AddQuad(triangles, front + corner, front + corner + 1, front + corner + stride, front + corner + stride + 1);
					AddQuad(triangles, back + corner + 1, back + corner, back + corner + stride + 1, back + corner + stride);
				}
			}

			for (int column = 0; column < columns; column++)
			{
				int last = rows * stride + column;
				AddHem(triangles, front + column + 1, front + column, back + column + 1, back + column);
				AddHem(triangles, front + last, front + last + 1, back + last, back + last + 1);
			}

			if (isClosed)
			{
				return;
			}

			for (int row = 0; row < rows; row++)
			{
				int left = row * stride;
				int right = left + columns;
				AddHem(triangles, front + left, front + left + stride, back + left, back + left + stride);
				AddHem(triangles, front + right + stride, front + right, back + right + stride, back + right);
			}
		}

		public void WriteTo(Mesh mesh)
		{
			mesh.Clear();
			mesh.indexFormat = _vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
			mesh.SetVertices(_vertices);
			mesh.SetNormals(_normals);
			mesh.SetUVs(0, _uvs);
			mesh.subMeshCount = _materials.Count;

			for (int index = 0; index < _materials.Count; index++)
			{
				mesh.SetTriangles(_triangles[_materials[index]], index);
			}

			mesh.RecalculateBounds();
			mesh.RecalculateTangents();
		}

		public void Tube(Material material, Material capMaterial, Vector3[] path, float[] radii, int segments)
		{
			int start = _vertices.Count;
			float travelled = Range(0f, 1f);
			float widest = Mathf.Max(radii);
			float tiles = Mathf.Max(1f, Mathf.Round(widest * Mathf.PI * 2f / BarkTileMeters));
			Vector3 tangent = (path[1] - path[0]).normalized;
			Vector3 right = Vector3.Cross(Mathf.Abs(tangent.y) > 0.9f ? Vector3.forward : Vector3.up, tangent).normalized;
			Vector3[] first = new Vector3[segments];
			Vector3[] last = new Vector3[segments];

			for (int ring = 0; ring < path.Length; ring++)
			{
				Vector3 previous = path[Mathf.Max(0, ring - 1)];
				Vector3 following = path[Mathf.Min(path.Length - 1, ring + 1)];
				tangent = (following - previous).normalized;
				right = Vector3.ProjectOnPlane(right, tangent).normalized;
				Vector3 up = Vector3.Cross(tangent, right);
				travelled += ring == 0 ? 0f : Vector3.Distance(previous, path[ring]) / BarkTileMeters;

				for (int segment = 0; segment <= segments; segment++)
				{
					float angle = segment * Mathf.PI * 2f / segments;
					Vector3 radial = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
					Vector3 point = path[ring] + radial * radii[ring];
					Append(point, radial, new Vector2(tiles * segment / segments, travelled));

					if (segment < segments && ring == 0)
					{
						first[segment] = point;
					}

					if (segment < segments && ring == path.Length - 1)
					{
						last[segment] = point;
					}
				}
			}

			List<int> triangles = TrianglesOf(material);
			int stride = segments + 1;

			for (int ring = 0; ring < path.Length - 1; ring++)
			{
				for (int segment = 0; segment < segments; segment++)
				{
					int corner = start + ring * stride + segment;
					AddQuad(triangles, corner, corner + 1, corner + stride, corner + stride + 1);
				}
			}

			Cap(capMaterial, path[0], (path[0] - path[1]).normalized, first, true);
			Cap(capMaterial, path[path.Length - 1], tangent, last, false);
		}

		public void Lathe(Material material, Vector3 center, Vector3 axis, Vector2[] profile, int segments)
		{
			List<int> triangles = TrianglesOf(material);
			Vector3 direction = axis.normalized;
			Vector3 right = Vector3.Cross(Mathf.Abs(direction.y) > 0.9f ? Vector3.forward : Vector3.up, direction).normalized;
			Vector3 up = Vector3.Cross(direction, right);
			int stride = segments + 1;

			for (int index = 0; index < profile.Length - 1; index++)
			{
				Vector2 step = (profile[index + 1] - profile[index]).normalized;
				int start = _vertices.Count;

				for (int ring = 0; ring < 2; ring++)
				{
					Vector2 point = profile[index + ring];

					for (int segment = 0; segment <= segments; segment++)
					{
						float angle = segment * Mathf.PI * 2f / segments;
						Vector3 radial = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
						Append(center + radial * point.x + direction * point.y, radial * step.y - direction * step.x, new Vector2(segment / (float)segments, point.x + point.y));
					}
				}

				for (int segment = 0; segment < segments; segment++)
				{
					AddQuad(triangles, start + segment, start + segment + 1, start + segment + stride, start + segment + stride + 1);
				}
			}
		}

		public void Drum(Material material, Vector3 from, Vector3 to, float radius, float bevel, int segments = 24)
		{
			float length = Vector3.Distance(from, to);
			Vector2[] profile =
			{
				new Vector2(0f, 0f), new Vector2(radius - bevel, 0f), new Vector2(radius, bevel),
				new Vector2(radius, length - bevel), new Vector2(radius - bevel, length), new Vector2(0f, length)
			};
			Lathe(material, from, to - from, profile, segments);
		}

		public void Ring(Material material, Vector3 center, Vector3 axis, float innerRadius, float outerRadius, float height, int segments = 32)
		{
			float bevel = Mathf.Min(height, outerRadius - innerRadius) * ChamferShare;
			Vector2[] profile =
			{
				new Vector2(innerRadius, 0f), new Vector2(outerRadius, 0f), new Vector2(outerRadius, height - bevel),
				new Vector2(outerRadius - bevel, height), new Vector2(innerRadius + bevel, height), new Vector2(innerRadius, height - bevel), new Vector2(innerRadius, 0f)
			};
			Lathe(material, center, axis, profile, segments);
		}

		public void Box(Material material, Vector3 center, Vector3 size, float bevel)
		{
			Box(material, center, size, bevel, Quaternion.identity);
		}

		public void Box(Material material, Vector3 center, Vector3 size, float bevel, Quaternion rotation)
		{
			List<int> triangles = TrianglesOf(material);
			int start = _vertices.Count;

			for (int corner = 0; corner < 8; corner++)
			{
				Vector3 signs = SignsOf(corner);

				for (int axis = 0; axis < 3; axis++)
				{
					Vector3 normal = Vector3.zero;
					normal[axis] = signs[axis];
					Vector3 point = Vector3.Scale(signs, size * 0.5f - Vector3.one * bevel) + normal * bevel;
					Append(center + rotation * point, rotation * normal, new Vector2(point[(axis + 1) % 3], point[(axis + 2) % 3]));
				}
			}

			for (int corner = 0; corner < 8; corner++)
			{
				AddFacing(triangles, start + corner * 3, start + corner * 3 + 1, start + corner * 3 + 2, rotation * SignsOf(corner));
			}

			for (int axis = 0; axis < 3; axis++)
			{
				int first = 1 << (axis + 1) % 3;
				int second = 1 << (axis + 2) % 3;

				for (int side = 0; side < 2; side++)
				{
					int corner = side << axis;
					AddFacingQuad(triangles, start + corner * 3 + axis, start + (corner | first) * 3 + axis,
						start + (corner | second) * 3 + axis, start + (corner | first | second) * 3 + axis, _normals[start + corner * 3 + axis]);
				}

				for (int edge = 0; edge < 4; edge++)
				{
					int corner = ((edge & 1) != 0 ? first : 0) | ((edge & 2) != 0 ? second : 0);
					int opposite = corner | 1 << axis;
					int firstAxis = (axis + 1) % 3;
					int secondAxis = (axis + 2) % 3;
					AddFacingQuad(triangles, start + corner * 3 + firstAxis, start + corner * 3 + secondAxis, start + opposite * 3 + firstAxis,
						start + opposite * 3 + secondAxis, _normals[start + corner * 3 + firstAxis] + _normals[start + corner * 3 + secondAxis]);
				}
			}
		}

		public void Prism(Material material, Vector2[] profile, float fromX, float toX)
		{
			List<int> triangles = TrianglesOf(material);
			Vector2 middle = Vector2.zero;

			foreach (Vector2 point in profile)
			{
				middle += point / profile.Length;
			}

			foreach (float x in new[] { fromX, toX })
			{
				Vector3 normal = Vector3.right * Mathf.Sign(x - (fromX + toX) * 0.5f);
				int start = _vertices.Count;

				foreach (Vector2 point in profile)
				{
					Append(new Vector3(x, point.y, point.x), normal, point);
				}

				for (int index = 1; index < profile.Length - 1; index++)
				{
					AddFacing(triangles, start, start + index, start + index + 1, normal);
				}
			}

			for (int index = 0; index < profile.Length; index++)
			{
				Vector2 from = profile[index];
				Vector2 to = profile[(index + 1) % profile.Length];
				Vector2 side = new Vector2(to.y - from.y, from.x - to.x).normalized;
				side *= Mathf.Sign(Vector2.Dot(side, (from + to) * 0.5f - middle));
				Vector3 normal = new Vector3(0f, side.y, side.x);
				int start = _vertices.Count;
				Append(new Vector3(fromX, from.y, from.x), normal, new Vector2(fromX, 0f));
				Append(new Vector3(toX, from.y, from.x), normal, new Vector2(toX, 0f));
				Append(new Vector3(fromX, to.y, to.x), normal, new Vector2(fromX, Vector2.Distance(from, to)));
				Append(new Vector3(toX, to.y, to.x), normal, new Vector2(toX, Vector2.Distance(from, to)));
				AddFacingQuad(triangles, start, start + 1, start + 2, start + 3, normal);
			}
		}

		public void Shell(Func<float, float, Vector3> surface, Func<float, Vector3> center, Func<float, float, Vector2> warp, float[] rows, float[] angles,
			Func<float, float, bool> isKept, Func<float, float, Material> outer, Material inner, float thickness)
		{
			int rowCount = rows.Length - 1;
			int columnCount = angles.Length - 1;
			bool isClosed = Mathf.Approximately(angles[columnCount] - angles[0], 360f);
			bool[,] kept = new bool[rowCount, columnCount];
			Vector3[,] points = new Vector3[rowCount + 1, columnCount + 1];
			Vector3[,] normals = new Vector3[rowCount + 1, columnCount + 1];

			for (int row = 0; row <= rowCount; row++)
			{
				for (int column = 0; column <= columnCount; column++)
				{
					Vector2 place = warp == null ? new Vector2(rows[row], angles[column]) : warp(rows[row], angles[column]);
					Vector3 alongRow = surface(place.x + NormalStep, place.y) - surface(place.x - NormalStep, place.y);
					Vector3 alongColumn = surface(place.x, place.y + 1f) - surface(place.x, place.y - 1f);
					points[row, column] = surface(place.x, place.y);
					Vector3 normal = Vector3.Cross(alongRow, alongColumn).normalized;
					normals[row, column] = Vector3.Dot(normal, points[row, column] - center(place.x)) < 0f ? -normal : normal;

					if (row < rowCount && column < columnCount)
					{
						kept[row, column] = isKept((rows[row] + rows[row + 1]) * 0.5f, (angles[column] + angles[column + 1]) * 0.5f);
					}
				}
			}

			for (int row = 0; row < rowCount; row++)
			{
				for (int column = 0; column < columnCount; column++)
				{
					if (!kept[row, column])
					{
						continue;
					}

					Vector2Int[] corners = { new Vector2Int(row, column), new Vector2Int(row, column + 1), new Vector2Int(row + 1, column), new Vector2Int(row + 1, column + 1) };
					Material material = outer((rows[row] + rows[row + 1]) * 0.5f, (angles[column] + angles[column + 1]) * 0.5f);
					AddShellFace(material, points, normals, corners, 0f, 1f);
					AddShellFace(inner, points, normals, corners, thickness, -1f);
					Vector3 middle = (points[row, column] + points[row + 1, column + 1]) * 0.5f;
					int previous = isClosed ? (column + columnCount - 1) % columnCount : column - 1;
					int following = isClosed ? (column + 1) % columnCount : column + 1;

					if (row == 0 || !kept[row - 1, column])
					{
						AddShellEdge(material, points, normals, corners[0], corners[1], thickness, middle);
					}

					if (row == rowCount - 1 || !kept[row + 1, column])
					{
						AddShellEdge(material, points, normals, corners[2], corners[3], thickness, middle);
					}

					if (previous < 0 || !kept[row, previous])
					{
						AddShellEdge(material, points, normals, corners[0], corners[2], thickness, middle);
					}

					if (following >= columnCount || !kept[row, following])
					{
						AddShellEdge(material, points, normals, corners[1], corners[3], thickness, middle);
					}
				}
			}
		}

		private void AddShellFace(Material material, Vector3[,] points, Vector3[,] normals, Vector2Int[] corners, float depth, float side)
		{
			List<int> triangles = TrianglesOf(material);
			int start = _vertices.Count;
			Vector3 outward = Vector3.zero;

			foreach (Vector2Int corner in corners)
			{
				Vector3 normal = normals[corner.x, corner.y];
				Vector3 point = points[corner.x, corner.y] - normal * depth;
				outward += normal * side;
				Append(point, normal * side, new Vector2(point.x + point.y, point.z));
			}

			AddFacingQuad(triangles, start, start + 1, start + 2, start + 3, outward);
		}

		private void AddShellEdge(Material material, Vector3[,] points, Vector3[,] normals, Vector2Int from, Vector2Int to, float thickness, Vector3 middle)
		{
			List<int> triangles = TrianglesOf(material);
			Vector3 a = points[from.x, from.y];
			Vector3 b = points[to.x, to.y];
			Vector3 inward = normals[from.x, from.y];
			Vector3 normal = Vector3.Cross(b - a, inward).normalized;
			normal = Vector3.Dot(normal, a - middle) < 0f ? -normal : normal;
			int start = _vertices.Count;
			Append(a, normal, Vector2.zero);
			Append(b, normal, Vector2.right);
			Append(a - inward * thickness, normal, Vector2.up);
			Append(b - normals[to.x, to.y] * thickness, normal, Vector2.one);
			AddFacingQuad(triangles, start, start + 1, start + 2, start + 3, normal);
		}

		private static Vector3 SignsOf(int corner)
		{
			return new Vector3((corner & 1) != 0 ? 1f : -1f, (corner & 2) != 0 ? 1f : -1f, (corner & 4) != 0 ? 1f : -1f);
		}

		private void AddFacingQuad(List<int> triangles, int a, int b, int c, int d, Vector3 outward)
		{
			AddFacing(triangles, a, b, c, outward);
			AddFacing(triangles, b, d, c, outward);
		}

		private void AddFacing(List<int> triangles, int a, int b, int c, Vector3 outward)
		{
			bool isOutward = Vector3.Dot(Vector3.Cross(_vertices[b] - _vertices[a], _vertices[c] - _vertices[a]), outward) > 0f;
			triangles.Add(a);
			triangles.Add(isOutward ? b : c);
			triangles.Add(isOutward ? c : b);
		}

		private void Cap(Material material, Vector3 center, Vector3 normal, Vector3[] outline, bool isReversed)
		{
			List<int> triangles = TrianglesOf(material);
			int start = _vertices.Count;
			Append(center, normal, EndGrain.center);

			for (int index = 0; index < outline.Length; index++)
			{
				float angle = index * Mathf.PI * 2f / outline.Length;
				Vector2 offset = new Vector2(Mathf.Cos(angle) * EndGrain.width, Mathf.Sin(angle) * EndGrain.height) * 0.48f;
				Append(outline[index], normal, EndGrain.center + offset);
			}

			for (int index = 0; index < outline.Length; index++)
			{
				int current = start + 1 + index;
				int next = start + 1 + (index + 1) % outline.Length;
				triangles.Add(start);
				triangles.Add(isReversed ? next : current);
				triangles.Add(isReversed ? current : next);
			}
		}

		private int AppendSheet(Func<float, float, Vector3> surface, int columns, int rows, float offset)
		{
			int start = _vertices.Count;

			for (int row = 0; row <= rows; row++)
			{
				for (int column = 0; column <= columns; column++)
				{
					float u = column / (float)columns;
					float v = row / (float)rows;
					float nextU = u < 0.5f ? u + NormalStep : u - NormalStep;
					float nextV = v < 0.5f ? v + NormalStep : v - NormalStep;
					Vector3 point = surface(u, v);
					Vector3 alongU = (surface(nextU, v) - point) * Mathf.Sign(nextU - u);
					Vector3 alongV = (surface(u, nextV) - point) * Mathf.Sign(nextV - v);
					Vector3 normal = Vector3.Cross(alongU, alongV).normalized;
					Append(point + normal * offset, normal * Mathf.Sign(offset), new Vector2(point.x + point.y * 0.5f, point.z + point.y * 0.5f) / ClothTileMeters);
				}
			}

			return start;
		}

		private void AddHem(List<int> triangles, int frontA, int frontB, int backA, int backB)
		{
			Vector3 a = _vertices[frontA];
			Vector3 normal = Vector3.Cross(_vertices[frontB] - a, _vertices[backA] - a).normalized;
			int start = _vertices.Count;

			foreach (int source in new[] { frontA, frontB, backA, backB })
			{
				_vertices.Add(_vertices[source]);
				_normals.Add(normal);
				_uvs.Add(_uvs[source]);
			}

			AddQuad(triangles, start, start + 1, start + 2, start + 3);
		}

		private static void AddQuad(List<int> triangles, int a, int b, int c, int d)
		{
			triangles.Add(a);
			triangles.Add(b);
			triangles.Add(c);
			triangles.Add(b);
			triangles.Add(d);
			triangles.Add(c);
		}

		private void Append(Vector3 position, Vector3 normal, Vector2 uv)
		{
			_vertices.Add(position - Origin);
			_normals.Add(normal);
			_uvs.Add(uv);
		}

		private List<int> TrianglesOf(Material material)
		{
			if (!_triangles.TryGetValue(material, out List<int> triangles))
			{
				triangles = new List<int>();
				_triangles.Add(material, triangles);
				_materials.Add(material);
			}

			return triangles;
		}

		private float Range(float from, float to)
		{
			return Mathf.Lerp(from, to, (float)_random.NextDouble());
		}
	}
}
