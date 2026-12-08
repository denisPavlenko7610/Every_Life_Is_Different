using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.Furniture
{
	public static class FurniturePrefabBuilder
	{
		public const string MenuPath = "LifeSim/Furniture/Build Kenney Furniture Prefabs";
		public const string OutputFolder = "Assets/_Project/Prefabs/Furniture";
		public const string ModelFolder = "Assets/ThirdPartyAssets/Packs/Kenney Furniture Kit/FBX/";
		public const float ImportScale = 0.2f;
		public const string AnchorPrefix = "Anchor_";
		public const string AnchorsName = "Anchors";
		public const string ModelName = "Model";

		private const float ApproachDistance = 0.55f;
		private const float SeatHeight = 0.45f;
		private const float SeatPoseOffset = 0.3f;
		private const float ScreenHeightFraction = 0.55f;

		private readonly struct PartSpec
		{
			public readonly string Model;
			public readonly Vector3 Offset;

			public PartSpec(string model, Vector3 offset)
			{
				Model = model;
				Offset = offset;
			}
		}

		private readonly struct AnchorSpec
		{
			public readonly string Role;
			public readonly Func<Bounds, Pose> Place;

			public AnchorSpec(string role, Func<Bounds, Pose> place)
			{
				Role = role;
				Place = place;
			}
		}

		private readonly struct ItemSpec
		{
			public readonly string Id;
			public readonly PartSpec[] Parts;
			public readonly AnchorSpec[] Anchors;

			public ItemSpec(string id, PartSpec[] parts, AnchorSpec[] anchors)
			{
				Id = id;
				Parts = parts;
				Anchors = anchors;
			}
		}

		private static readonly Quaternion FacingBack = Quaternion.Euler(0f, 180f, 0f);

		private static readonly ItemSpec[] Items =
		{
			new ItemSpec(
				"computer_basic",
				new[]
				{
					new PartSpec("computerScreen", Vector3.zero),
					new PartSpec("computerKeyboard", new Vector3(0f, 0f, 0.3f)),
					new PartSpec("computerMouse", new Vector3(0.45f, 0f, 0.3f))
				},
				new[]
				{
					new AnchorSpec("device_access", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack))
				}),
			new ItemSpec(
				"tv_basic",
				new[] { new PartSpec("televisionModern", Vector3.zero) },
				new[]
				{
					new AnchorSpec("look_target", bounds => new Pose(new Vector3(0f, bounds.size.y * ScreenHeightFraction, bounds.max.z), Quaternion.identity))
				}),
			new ItemSpec(
				"desk_basic",
				new[] { new PartSpec("desk", Vector3.zero) },
				new[]
				{
					new AnchorSpec("surface_slot", bounds => new Pose(new Vector3(0f, bounds.max.y, 0f), Quaternion.identity))
				}),
			new ItemSpec(
				"chair_office",
				new[] { new PartSpec("chairDesk", Vector3.zero) },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(bounds.max.x + ApproachDistance, 0f, 0f), Quaternion.Euler(0f, -90f, 0f))),
					new AnchorSpec("seat_pose", bounds => new Pose(new Vector3(0f, SeatHeight - SeatPoseOffset, 0f), Quaternion.identity))
				}),
			new ItemSpec(
				"wardrobe_basic",
				new[] { new PartSpec("bookcaseClosedDoors", Vector3.zero) },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("storage_access", bounds => new Pose(new Vector3(0f, 1f, bounds.max.z), Quaternion.identity))
				}),
			new ItemSpec(
				"book_basic",
				new[] { new PartSpec("books", Vector3.zero) },
				new AnchorSpec[0])
		};

		public static string PrefabPath(string id)
		{
			return OutputFolder + "/" + id + ".prefab";
		}

		public static IReadOnlyList<string> ItemIds()
		{
			List<string> ids = new List<string>();

			foreach (ItemSpec item in Items)
			{
				ids.Add(item.Id);
			}

			return ids;
		}

		public static IReadOnlyList<string> AnchorRoles(string id)
		{
			List<string> roles = new List<string>();

			foreach (ItemSpec item in Items)
			{
				if (item.Id != id)
				{
					continue;
				}

				foreach (AnchorSpec anchor in item.Anchors)
				{
					roles.Add(anchor.Role);
				}
			}

			return roles;
		}

		[MenuItem(MenuPath)]
		public static void Build()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Debug.LogError("Furniture prefab build is not available in Play mode.");

				return;
			}

			EnsureFolder("Assets/_Project/Prefabs");
			EnsureFolder(OutputFolder);

			foreach (ItemSpec item in Items)
			{
				foreach (PartSpec part in item.Parts)
				{
					ApplyImportScale(ModelFolder + part.Model + ".fbx");
				}

				if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(item.Id)) == null)
				{
					BuildPrefab(item);
				}
			}

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
		}

		private static void ApplyImportScale(string modelPath)
		{
			ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;

			if (importer == null)
			{
				throw new InvalidOperationException("Model not found: " + modelPath);
			}

			if (Mathf.Approximately(importer.globalScale, ImportScale))
			{
				return;
			}

			importer.globalScale = ImportScale;
			importer.SaveAndReimport();
		}

		private static void BuildPrefab(ItemSpec item)
		{
			GameObject root = new GameObject(item.Id);

			try
			{
				GameObject model = new GameObject(ModelName);
				model.transform.SetParent(root.transform, false);

				foreach (PartSpec part in item.Parts)
				{
					PlacePart(model.transform, part);
				}

				Bounds bounds = BoundsOf(model);
				model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
				Bounds local = BoundsOf(model);
				GameObject anchors = new GameObject(AnchorsName);
				anchors.transform.SetParent(root.transform, false);

				foreach (AnchorSpec anchor in item.Anchors)
				{
					Pose pose = anchor.Place(local);
					GameObject marker = new GameObject(AnchorPrefix + anchor.Role);
					marker.transform.SetParent(anchors.transform, false);
					marker.transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
				}

				PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(item.Id));
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}

		private static void PlacePart(Transform parent, PartSpec part)
		{
			GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + part.Model + ".fbx");

			if (asset == null)
			{
				throw new InvalidOperationException("Model not found: " + part.Model);
			}

			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
			instance.transform.localPosition = Vector3.zero;
			Bounds bounds = BoundsOf(instance);
			instance.transform.localPosition = new Vector3(part.Offset.x - bounds.center.x, part.Offset.y - bounds.min.y, part.Offset.z - bounds.center.z);
		}

		private static Bounds BoundsOf(GameObject target)
		{
			Renderer[] renderers = target.GetComponentsInChildren<Renderer>();

			if (renderers.Length == 0)
			{
				throw new InvalidOperationException("No renderers under " + target.name);
			}

			Bounds bounds = renderers[0].bounds;

			for (int index = 1; index < renderers.Length; index++)
			{
				bounds.Encapsulate(renderers[index].bounds);
			}

			return bounds;
		}

		private static void EnsureFolder(string path)
		{
			if (AssetDatabase.IsValidFolder(path))
			{
				return;
			}

			int split = path.LastIndexOf('/');
			AssetDatabase.CreateFolder(path.Substring(0, split), path.Substring(split + 1));
		}
	}
}
