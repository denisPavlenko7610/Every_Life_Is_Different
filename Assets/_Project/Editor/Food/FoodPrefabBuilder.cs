using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.Food
{
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	public static class FoodPrefabBuilder
	{
		public const string MenuPath = "LifeSim/Food/Build Demo Food Prefabs";
		public const string OutputFolder = "Assets/_Project/Prefabs/Food";
		public const string AnchorPrefix = "Anchor_";
		public const string AnchorsName = "Anchors";
		public const string ModelName = "Model";
		public const string LicensePath = "Assets/ThirdPartyAssets/Packs/Grab3D CC0 Food/License.txt";
		public const string KenneyLicensePath = "Assets/ThirdPartyAssets/Packs/Kenney Food Kit/License.txt";

		private const string UltimateFoodModelFolder = "Assets/ThirdPartyAssets/Packs/Ultimate Food Pack - Oct 2019-20261207T115330Z-1-001/Ultimate Food Pack - Oct 2019/FBX/";
		private const string SushiEnvironmentModelFolder = "Assets/ThirdPartyAssets/Packs/Sushi Restaurant Kit - May 2023/Environment/FBX/";
		private const string SushiFoodModelFolder = "Assets/ThirdPartyAssets/Packs/Sushi Restaurant Kit - May 2023/Food/FBX/";
		private const string Grab3DFoodModelFolder = "Assets/ThirdPartyAssets/Packs/Grab3D CC0 Food/";
		private const string KenneyFoodModelFolder = "Assets/ThirdPartyAssets/Packs/Kenney Food Kit/Models/FBX format/";
		private const float SushiScale = 0.5f;
		private const float ApproachDistance = 0.12f;

		private readonly struct PartSpec
		{
			public readonly string ModelPath;
			public readonly Vector3 LocalScale;
			public readonly Vector3 Offset;

			public PartSpec(string modelPath, float localScale, Vector3 offset)
			{
				ModelPath = modelPath;
				LocalScale = Vector3.one * localScale;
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

		private readonly struct FoodSpec
		{
			public readonly string Id;
			public readonly PartSpec[] Parts;

			public FoodSpec(string id, PartSpec[] parts)
			{
				Id = id;
				Parts = parts;
			}
		}

		private static readonly AnchorSpec[] Anchors =
		{
			new AnchorSpec("food_surface_optional", bounds => new Pose(new Vector3(0f, bounds.max.y, 0f), Quaternion.identity)),
			new AnchorSpec("hand_grip_optional", bounds => new Pose(bounds.center, Quaternion.identity))
		};

		private static readonly FoodSpec[] Foods =
		{
			new FoodSpec("bread", new[] { UltimateFoodPart("Bread") }),
			new FoodSpec("eggs", new[] { UltimateFoodPart("Egg_Whole") }),
			new FoodSpec("milk", new[] { Grab3DFoodPart("milk-bottle.fbx") }),
			new FoodSpec("cheese", new[] { UltimateFoodPart("Cheese_Singles") }),
			new FoodSpec("tomato", new[] { UltimateFoodPart("Tomato") }),
			new FoodSpec("lettuce", new[] { UltimateFoodPart("Lettuce") }),
			new FoodSpec("apple", new[] { UltimateFoodPart("Apple") }),
			new FoodSpec("potato", new[] { Grab3DFoodPart("potato.fbx") }),
			new FoodSpec("rice", new[] { SushiFoodPart("FoodIngredient_Rice") }),
			new FoodSpec("chicken", new[] { UltimateFoodPart("ChickenLeg") }),
			new FoodSpec("water", new[] { Grab3DFoodPart("water-bottle-pack.fbx") }),
			new FoodSpec("juice", new[] { Grab3DFoodPart("juice-carton.fbx") }),
			new FoodSpec("omelette", new[] { UltimateFoodPart("Egg_Fried") }),
			new FoodSpec("salad", new[] { Grab3DFoodPart("salad-bowl.fbx") }),
			new FoodSpec("sandwich", new[] { new PartSpec(KenneyFoodModelFolder + "sandwich.fbx", 1f, Vector3.zero) }),
			new FoodSpec("pasta_meal", new[] { Grab3DFoodPart("pasta-plate.fbx") }),
			new FoodSpec(
				"rice_chicken",
				new[]
				{
					SushiEnvironmentPart("Environment_Bowl", Vector3.zero),
					SushiFoodPart("FoodIngredient_Rice", new Vector3(0f, 0.02f, 0f)),
					UltimateFoodPart("ChickenLeg", new Vector3(0.08f, 0.04f, 0.08f))
				}),
			new FoodSpec(
				"potato_meal",
				new[]
				{
					UltimateFoodPart("Plate", Vector3.zero),
					UltimateFoodPart("Fries", new Vector3(0f, 0.02f, 0f))
				}),
			new FoodSpec("burger", new[] { UltimateFoodPart("Burger") }),
			new FoodSpec("coffee", new[] { Grab3DFoodPart("coffee-cup-saucer.fbx") }),
			new FoodSpec("tea", new[] { Grab3DFoodPart("tea-cup.fbx") })
		};

		private static readonly string[] ExcludedFoodIds = { "pasta", "leftovers" };

		public static string PrefabPath(string id)
		{
			return OutputFolder + "/" + id + ".prefab";
		}

		public static IReadOnlyList<string> FoodIds()
		{
			List<string> ids = new List<string>();

			foreach (FoodSpec food in Foods)
			{
				ids.Add(food.Id);
			}

			return ids;
		}

		public static IReadOnlyList<string> ExcludedIds()
		{
			return ExcludedFoodIds;
		}

		public static IReadOnlyList<string> AnchorRoles()
		{
			List<string> roles = new List<string>();

			foreach (AnchorSpec anchor in Anchors)
			{
				roles.Add(anchor.Role);
			}

			return roles;
		}

		[MenuItem(MenuPath)]
		public static void Build()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Debug.LogError("Food prefab build is not available in Play mode.");

				return;
			}

			EnsureFolder("Assets/_Project/Prefabs");
			EnsureFolder(OutputFolder);

			foreach (FoodSpec food in Foods)
			{
				if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(food.Id)) != null)
				{
					continue;
				}

				BuildPrefab(food);
			}

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
		}

		private static void BuildPrefab(FoodSpec food)
		{
			GameObject root = new GameObject(food.Id);

			try
			{
				GameObject model = new GameObject(ModelName);
				model.transform.SetParent(root.transform, false);

				foreach (PartSpec part in food.Parts)
				{
					PlacePart(model.transform, part);
				}

				Bounds bounds = BoundsOf(model);
				model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
				Bounds localBounds = BoundsOf(model);
				GameObject anchors = new GameObject(AnchorsName);
				anchors.transform.SetParent(root.transform, false);

				foreach (AnchorSpec anchor in Anchors)
				{
					Pose pose = anchor.Place(localBounds);
					GameObject marker = new GameObject(AnchorPrefix + anchor.Role);
					marker.transform.SetParent(anchors.transform, false);
					marker.transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
				}

				PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(food.Id));
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}

		private static void PlacePart(Transform parent, PartSpec part)
		{
			GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(part.ModelPath);

			if (asset == null)
			{
				throw new InvalidOperationException("Model not found: " + part.ModelPath);
			}

			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
			instance.transform.localScale = part.LocalScale;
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

		private static PartSpec UltimateFoodPart(string model)
		{
			return UltimateFoodPart(model, Vector3.zero);
		}

		private static PartSpec UltimateFoodPart(string model, Vector3 offset)
		{
			return new PartSpec(UltimateFoodModelFolder + model + ".fbx", 1f, offset);
		}

		private static PartSpec SushiEnvironmentPart(string model, Vector3 offset)
		{
			return new PartSpec(SushiEnvironmentModelFolder + model + ".fbx", SushiScale, offset);
		}

		private static PartSpec SushiFoodPart(string model)
		{
			return SushiFoodPart(model, Vector3.zero);
		}

		private static PartSpec SushiFoodPart(string model, Vector3 offset)
		{
			return new PartSpec(SushiFoodModelFolder + model + ".fbx", SushiScale, offset);
		}

		private static PartSpec Grab3DFoodPart(string model)
		{
			return new PartSpec(Grab3DFoodModelFolder + model, 1f, Vector3.zero);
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