using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LifeSim.Presentation.Housing
{
	public sealed class MeshSketch
	{
		private const float HorizontalNormalThreshold = 0.99f;

		private readonly List<Vector3> _vertices = new List<Vector3>();
		private readonly List<Vector3> _normals = new List<Vector3>();
		private readonly List<Vector2> _uvs = new List<Vector2>();
		private readonly List<Material> _materials = new List<Material>();
		private readonly Dictionary<Material, List<int>> _triangles = new Dictionary<Material, List<int>>();

		public Matrix4x4 Space { get; set; } = Matrix4x4.identity;

		public IReadOnlyList<Material> Materials => _materials;

		public bool IsEmpty => _vertices.Count == 0;

		public void Face(Material material, Vector3 outward, params Vector3[] points)
		{
			Vector3 normal = Vector3.Cross(points[1] - points[0], points[2] - points[0]).normalized;
			bool reversed = Vector3.Dot(normal, outward) < 0f;

			if (reversed)
			{
				normal = -normal;
			}

			int start = _vertices.Count;

			foreach (Vector3 point in points)
			{
				Append(point, normal, Unwrap(point, normal));
			}

			List<int> triangles = TrianglesOf(material);

			for (int index = 1; index < points.Length - 1; index++)
			{
				triangles.Add(start);
				triangles.Add(start + (reversed ? index + 1 : index));
				triangles.Add(start + (reversed ? index : index + 1));
			}
		}

		public void Box(Material material, Vector3 center, Vector3 size)
		{
			Vector3 half = size * 0.5f;
			Vector3 x = new Vector3(half.x, 0f, 0f);
			Vector3 y = new Vector3(0f, half.y, 0f);
			Vector3 z = new Vector3(0f, 0f, half.z);
			Block(material, center, x, y, z);
		}

		public void Beam(Material material, Vector3 from, Vector3 to, float width, float height)
		{
			Quaternion rotation = Quaternion.LookRotation(to - from);
			Block(material, (from + to) * 0.5f, rotation * Vector3.right * (width * 0.5f),
				rotation * Vector3.up * (height * 0.5f), (to - from) * 0.5f);
		}

		public void Slab(Material material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float thickness)
		{
			Vector3 drop = Vector3.down * thickness;
			Vector3 middle = (a + b + c + d) * 0.25f + drop * 0.5f;
			Face(material, Vector3.up, a, b, c, d);
			Face(material, Vector3.down, a + drop, b + drop, c + drop, d + drop);
			Edge(material, middle, a, b, drop);
			Edge(material, middle, b, c, drop);
			Edge(material, middle, c, d, drop);
			Edge(material, middle, d, a, drop);
		}

		public void Cylinder(Material material, Vector3 foot, float bottomRadius, float topRadius, float height, int segments)
		{
			List<int> triangles = TrianglesOf(material);
			int start = _vertices.Count;
			float slope = (bottomRadius - topRadius) / height;
			Vector3[] cap = new Vector3[segments];

			for (int index = 0; index <= segments; index++)
			{
				float angle = index * Mathf.PI * 2f / segments;
				Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
				Vector3 normal = new Vector3(direction.x, slope, direction.z).normalized;
				float around = angle * Mathf.Max(bottomRadius, topRadius);
				Append(foot + direction * bottomRadius, normal, new Vector2(around, 0f));
				Append(foot + direction * topRadius + Vector3.up * height, normal, new Vector2(around, height));

				if (index < segments)
				{
					cap[index] = foot + direction * topRadius + Vector3.up * height;
					int corner = start + index * 2;
					triangles.AddRange(new[] { corner, corner + 1, corner + 2, corner + 2, corner + 1, corner + 3 });
				}
			}

			if (topRadius > 0.001f)
			{
				Face(material, Vector3.up, cap);
			}
		}

		public void Ellipsoid(Material material, Vector3 center, Vector3 radii, int rings, int segments)
		{
			List<int> triangles = TrianglesOf(material);
			int start = _vertices.Count;

			for (int ring = 0; ring <= rings; ring++)
			{
				float polar = Mathf.PI * ring / rings;

				for (int segment = 0; segment <= segments; segment++)
				{
					float angle = Mathf.PI * 2f * segment / segments;
					Vector3 unit = new Vector3(Mathf.Sin(polar) * Mathf.Cos(angle), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(angle));
					Vector3 normal = new Vector3(unit.x / radii.x, unit.y / radii.y, unit.z / radii.z).normalized;
					Append(center + Vector3.Scale(unit, radii), normal, new Vector2(angle * radii.x, polar * radii.y));

					if (ring < rings && segment < segments)
					{
						int corner = start + ring * (segments + 1) + segment;
						int below = corner + segments + 1;
						triangles.AddRange(new[] { corner, corner + 1, below, corner + 1, below + 1, below });
					}
				}
			}
		}

		public void Disc(Material material, Vector3 center, float innerRadius, float outerRadius, int segments)
		{
			for (int index = 0; index < segments; index++)
			{
				Vector3 first = OnCircle(index, segments);
				Vector3 second = OnCircle(index + 1, segments);

				if (innerRadius <= 0f)
				{
					Face(material, Vector3.up, center, center + first * outerRadius, center + second * outerRadius);
				}
				else
				{
					Face(material, Vector3.up, center + first * innerRadius, center + first * outerRadius,
						center + second * outerRadius, center + second * innerRadius);
				}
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
		}

		private void Block(Material material, Vector3 center, Vector3 x, Vector3 y, Vector3 z)
		{
			Side(material, center + x, x, y, z);
			Side(material, center - x, -x, y, z);
			Side(material, center + y, y, x, z);
			Side(material, center - y, -y, x, z);
			Side(material, center + z, z, x, y);
			Side(material, center - z, -z, x, y);
		}

		private void Side(Material material, Vector3 center, Vector3 outward, Vector3 u, Vector3 v)
		{
			Face(material, outward, center - u - v, center + u - v, center + u + v, center - u + v);
		}

		private void Edge(Material material, Vector3 middle, Vector3 from, Vector3 to, Vector3 drop)
		{
			Vector3 outward = (from + to) * 0.5f + drop * 0.5f - middle;
			Face(material, outward, from, to, to + drop, from + drop);
		}

		private void Append(Vector3 position, Vector3 normal, Vector2 uv)
		{
			_vertices.Add(Space.MultiplyPoint3x4(position));
			_normals.Add(Space.MultiplyVector(normal).normalized);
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

		private static Vector3 OnCircle(int index, int segments)
		{
			float angle = index * Mathf.PI * 2f / segments;

			return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
		}

		private static Vector2 Unwrap(Vector3 point, Vector3 normal)
		{
			if (Mathf.Abs(normal.y) > HorizontalNormalThreshold)
			{
				return new Vector2(point.x, point.z);
			}

			Vector3 u = Vector3.Cross(Vector3.up, normal).normalized;
			Vector3 v = Vector3.Cross(normal, u);

			return new Vector2(Vector3.Dot(point, u), Vector3.Dot(point, v));
		}
	}
}
