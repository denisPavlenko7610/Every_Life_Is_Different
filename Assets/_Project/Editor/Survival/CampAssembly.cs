using System;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.Survival
{
	internal sealed class CampAssembly
	{
		private readonly string _id;
		private readonly string _meshFolder;
		private readonly CampMaterials _materials;
		private readonly GameObject _root;
		private readonly Transform _model;
		private readonly Transform _anchors;
		private readonly Transform _colliders;
		private int _seed;

		public CampAssembly(string id, string meshFolder, CampMaterials materials)
		{
			_id = id;
			_meshFolder = meshFolder;
			_materials = materials;
			_root = new GameObject(id);
			_model = Group(SurvivalPrefabBuilder.ModelName, _root.transform, Vector3.zero);
			_anchors = Group(SurvivalPrefabBuilder.AnchorsName, _root.transform, Vector3.zero);
			_colliders = Group(SurvivalPrefabBuilder.CollidersName, _root.transform, Vector3.zero);
			_seed = StableSeed(id);
		}

		public GameObject Root => _root;

		public Transform Model => _model;

		public CampMaterials Materials => _materials;

		public int AnchorCount => _anchors.childCount;

		public int ColliderCount => _colliders.childCount;

		public void Settle(Transform piece, int firstAnchor, int firstCollider, Vector3 pivot, Vector3 target, Quaternion rotation)
		{
			piece.SetPositionAndRotation(target - rotation * pivot, rotation);
			piece.position += Vector3.down * LowestPoint(piece);
			MoveWith(piece, _anchors, firstAnchor);
			MoveWith(piece, _colliders, firstCollider);
		}

		private static void MoveWith(Transform piece, Transform group, int first)
		{
			for (int index = first; index < group.childCount; index++)
			{
				Transform child = group.GetChild(index);
				child.SetPositionAndRotation(piece.TransformPoint(child.position), piece.rotation * child.rotation);
			}
		}

		private static float LowestPoint(Transform piece)
		{
			float lowest = float.MaxValue;

			foreach (MeshFilter filter in piece.GetComponentsInChildren<MeshFilter>())
			{
				foreach (Vector3 vertex in filter.sharedMesh.vertices)
				{
					lowest = Mathf.Min(lowest, filter.transform.TransformPoint(vertex).y);
				}
			}

			return lowest;
		}

		public Transform Part(string name)
		{
			return Part(name, _model, Vector3.zero, null);
		}

		public Transform Part(string name, Action<CampMeshSketch> draw)
		{
			return Part(name, _model, Vector3.zero, draw);
		}

		public Transform Part(string name, Transform parent, Vector3 pivot, Action<CampMeshSketch> draw)
		{
			Transform part = Group(name, parent, pivot);

			if (draw == null)
			{
				return part;
			}

			_seed++;
			CampMeshSketch sketch = new CampMeshSketch(_materials.EndGrain, _seed) { Origin = pivot };
			draw(sketch);
			Mesh mesh = new Mesh { name = _id + "_" + name };
			sketch.WriteTo(mesh);
			AssetDatabase.CreateAsset(mesh, _meshFolder + "/" + mesh.name + ".asset");
			part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
			Material[] materials = new Material[sketch.Materials.Count];

			for (int index = 0; index < materials.Length; index++)
			{
				materials[index] = sketch.Materials[index];
			}

			part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = materials;

			return part;
		}

		public GameObject Place(Transform parent, string modelPath, Vector3 foot, float scale, float yaw)
		{
			GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);

			if (asset == null)
			{
				throw new InvalidOperationException("Model not found: " + modelPath);
			}

			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
			instance.transform.localScale = asset.transform.localScale * scale;
			instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * asset.transform.rotation;
			instance.transform.position = Vector3.zero;
			Bounds bounds = BoundsOf(instance);
			instance.transform.position = foot - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

			return instance;
		}

		public void Anchor(string role, Vector3 position, float yaw)
		{
			Transform marker = Group(SurvivalPrefabBuilder.AnchorPrefix + role, _anchors, position);
			marker.localRotation = Quaternion.Euler(0f, yaw, 0f);
		}

		public void Post(Vector3 foot, float radius, float height)
		{
			CapsuleCollider capsule = Group("Post", _colliders, foot).gameObject.AddComponent<CapsuleCollider>();
			capsule.radius = radius;
			capsule.height = height;
			capsule.center = Vector3.up * (height * 0.5f);
		}

		public void Block(Vector3 center, Vector3 size)
		{
			BoxCollider box = Group("Block", _colliders, center).gameObject.AddComponent<BoxCollider>();
			box.size = size;
		}

		public static Bounds BoundsOf(GameObject target)
		{
			Renderer[] renderers = target.GetComponentsInChildren<Renderer>();

			if (renderers.Length == 0)
			{
				throw new InvalidOperationException("No renderers under " + target.name);
			}

			Bounds bounds = renderers[0].bounds;

			foreach (Renderer renderer in renderers)
			{
				bounds.Encapsulate(renderer.bounds);
			}

			return bounds;
		}

		private static Transform Group(string name, Transform parent, Vector3 worldPosition)
		{
			Transform group = new GameObject(name).transform;
			group.SetParent(parent, false);
			group.position = worldPosition;

			return group;
		}

		private static int StableSeed(string id)
		{
			int seed = 17;

			foreach (char letter in id)
			{
				seed = unchecked(seed * 31 + letter);
			}

			return seed & 0xFFFF;
		}
	}
}
