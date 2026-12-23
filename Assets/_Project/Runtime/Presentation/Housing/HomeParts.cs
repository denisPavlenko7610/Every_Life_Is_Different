using System.Collections.Generic;
using System.Linq;
using LifeSim.Gameplay.Housing;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public sealed class HomeParts
	{
		private readonly Transform _root;
		private readonly Vector2 _origin;
		private readonly List<Mesh> _meshes = new List<Mesh>();

		public HomeParts(Transform root, Vector2 origin)
		{
			_root = root;
			_origin = origin;
		}

		public IReadOnlyList<Mesh> Meshes => _meshes;

		public Vector3 At(int nodeX, int nodeZ)
		{
			return At(nodeX * HomePlan.CellSize, nodeZ * HomePlan.CellSize);
		}

		public Vector3 At(float planX, float planZ)
		{
			return new Vector3(_origin.x + planX, 0f, _origin.y + planZ);
		}

		public GameObject Holder(string name)
		{
			GameObject holder = new GameObject(name);
			holder.transform.SetParent(_root, false);

			return holder;
		}

		public MeshRenderer Add(string name, MeshSketch sketch, Transform parent = null)
		{
			Mesh mesh = new Mesh { name = name };
			sketch.WriteTo(mesh);
			_meshes.Add(mesh);
			GameObject part = new GameObject(name);
			part.transform.SetParent(parent == null ? _root : parent, false);
			part.AddComponent<MeshFilter>().sharedMesh = mesh;
			MeshRenderer renderer = part.AddComponent<MeshRenderer>();
			renderer.sharedMaterials = sketch.Materials.ToArray();

			return renderer;
		}
	}
}
