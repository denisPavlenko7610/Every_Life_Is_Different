using LifeSim.Presentation.Housing;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class MeshSketchTests
	{
		private Material _material;
		private Mesh _mesh;

		[SetUp]
		public void SetUp()
		{
			_material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
			_mesh = new Mesh();
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(_material);
			Object.DestroyImmediate(_mesh);
		}

		[Test]
		public void BoxFacesPointOutwardInARotatedSpace()
		{
			MeshSketch sketch = new MeshSketch { Space = Matrix4x4.Rotate(Quaternion.Euler(0f, 130f, 0f)) };
			sketch.Box(_material, Vector3.zero, new Vector3(2f, 1f, 3f));

			AssertClosedAround(sketch, Vector3.zero);
		}

		[Test]
		public void RoundShapesPointOutward()
		{
			MeshSketch cylinder = new MeshSketch();
			cylinder.Cylinder(_material, Vector3.zero, 1f, 0.6f, 2f, 12);
			AssertClosedAround(cylinder, Vector3.up);
			MeshSketch ellipsoid = new MeshSketch();
			ellipsoid.Ellipsoid(_material, Vector3.up, new Vector3(1f, 2f, 1.5f), 6, 10);
			AssertClosedAround(ellipsoid, Vector3.up);
		}

		[Test]
		public void SlabKeepsItsThicknessBelowTheGivenSurface()
		{
			MeshSketch sketch = new MeshSketch();
			sketch.Slab(_material, new Vector3(0f, 1f, 0f), new Vector3(2f, 1f, 0f), new Vector3(2f, 2f, 2f), new Vector3(0f, 2f, 2f), 0.2f);

			AssertClosedAround(sketch, new Vector3(1f, 1.4f, 1f));
			Assert.AreEqual(0.8f, _mesh.bounds.min.y, 0.0001f);
			Assert.AreEqual(2f, _mesh.bounds.max.y, 0.0001f);
		}

		private void AssertClosedAround(MeshSketch sketch, Vector3 inside)
		{
			sketch.WriteTo(_mesh);
			Vector3[] vertices = _mesh.vertices;
			Vector3[] normals = _mesh.normals;
			int[] triangles = _mesh.triangles;
			Assert.Greater(triangles.Length, 0);

			for (int index = 0; index < triangles.Length; index += 3)
			{
				Vector3 a = vertices[triangles[index]];
				Vector3 facing = Vector3.Cross(vertices[triangles[index + 1]] - a, vertices[triangles[index + 2]] - a);

				if (facing.sqrMagnitude < 0.0000001f)
				{
					continue;
				}

				Assert.Greater(Vector3.Dot(facing, a - inside), 0f, "Winding of triangle " + index / 3);
				Assert.Greater(Vector3.Dot(facing, normals[triangles[index]]), 0f, "Normal of triangle " + index / 3);
			}
		}
	}
}
