using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LifeSim.Editor.Clothing
{
	public static class ClothingPrefabBuilder
	{
		public const string MenuPath = "LifeSim/Clothing/Build Demo Clothing Prefabs";
		public const string OutputFolder = "Assets/_Project/Prefabs/Clothing";
		public const string MaterialOutputFolder = "Assets/_Project/Art/Materials/Clothing";
		public const string ModelName = "Model";
		public const string LicensePath = "Assets/ThirdPartyAssets/Characters/Ultimate Modular Men- Feb 2022-20261207T115237Z-1-001/Ultimate Modular Men- Feb 2022/License.txt";
		public const string RigReferenceModelPath = MenModelFolder + "Casual_2/Casual2_Body.fbx";
		public const int ExpectedBoneCount = 62;

		private const string MenModelFolder = "Assets/ThirdPartyAssets/Characters/Ultimate Modular Men- Feb 2022-20261207T115237Z-1-001/Ultimate Modular Men- Feb 2022/Separate Skeletal Meshes and Animations/";
		private const float ColorTolerance = 0.001f;

		private readonly struct ClothingSpec
		{
			public readonly string Id;
			public readonly string Slot;
			public readonly string ModelPath;
			public readonly string MaterialName;
			public readonly string ColorHex;

			public ClothingSpec(string id, string slot, string modelPath, string materialName, string colorHex)
			{
				Id = id;
				Slot = slot;
				ModelPath = modelPath;
				MaterialName = materialName;
				ColorHex = colorHex;
			}
		}

		private static readonly ClothingSpec[] Specs =
		{
			new ClothingSpec("tee_basic", "top", MenModelFolder + "Casual_2/Casual2_Body.fbx", "LightBrown", string.Empty),
			new ClothingSpec("tee_basic_color_white", "top", MenModelFolder + "Casual_2/Casual2_Body.fbx", "LightBrown", "#EBE9E2"),
			new ClothingSpec("tee_basic_color_black", "top", MenModelFolder + "Casual_2/Casual2_Body.fbx", "LightBrown", "#27282B"),
			new ClothingSpec("hoodie", "top", MenModelFolder + "Casual_Hoodie/Casual_Body.fbx", "Purple", string.Empty),
			new ClothingSpec("hoodie_color_gray", "top", MenModelFolder + "Casual_Hoodie/Casual_Body.fbx", "Purple", "#80868A"),
			new ClothingSpec("hoodie_color_black", "top", MenModelFolder + "Casual_Hoodie/Casual_Body.fbx", "Purple", "#27282B"),
			new ClothingSpec("jeans", "bottom", MenModelFolder + "Casual_2/Casual2_Legs.fbx", "LightBlue", string.Empty),
			new ClothingSpec("jeans_color_blue", "bottom", MenModelFolder + "Casual_2/Casual2_Legs.fbx", "LightBlue", "#577EA6"),
			new ClothingSpec("jeans_color_navy", "bottom", MenModelFolder + "Casual_2/Casual2_Legs.fbx", "LightBlue", "#34465F"),
			new ClothingSpec("trousers", "bottom", MenModelFolder + "Suit/Suit_Legs.fbx", "Suit", string.Empty),
			new ClothingSpec("trousers_color_black", "bottom", MenModelFolder + "Suit/Suit_Legs.fbx", "Suit", "#27282B"),
			new ClothingSpec("trousers_color_gray", "bottom", MenModelFolder + "Suit/Suit_Legs.fbx", "Suit", "#80868A"),
			new ClothingSpec("sneakers", "shoes", MenModelFolder + "Casual_2/Casual2_Feet.fbx", "White", string.Empty),
			new ClothingSpec("sneakers_color_white", "shoes", MenModelFolder + "Casual_2/Casual2_Feet.fbx", "White", "#EBE9E2"),
			new ClothingSpec("sneakers_color_black", "shoes", MenModelFolder + "Casual_2/Casual2_Feet.fbx", "White", "#27282B")
		};

		private static readonly string[] ExcludedClothingIds = { "shirt_basic", "shirt_basic_color_white", "shirt_basic_color_blue", "polo", "tee_long", "sweatshirt", "joggers" };

		public static string PrefabPath(string id)
		{
			return OutputFolder + "/" + id + ".prefab";
		}

		public static string VariantMaterialPath(string id)
		{
			return MaterialOutputFolder + "/" + id + ".mat";
		}

		public static IReadOnlyList<string> VerifiedIds()
		{
			List<string> ids = new List<string>();

			foreach (ClothingSpec spec in Specs)
			{
				ids.Add(spec.Id);
			}

			return ids;
		}

		public static IReadOnlyList<string> ExcludedIds()
		{
			return ExcludedClothingIds;
		}

		public static string SlotForId(string id)
		{
			return FindSpec(id).Slot;
		}

		public static string ColorHexForId(string id)
		{
			return FindSpec(id).ColorHex;
		}

		public static string SourcePathForId(string id)
		{
			return FindSpec(id).ModelPath;
		}

		public static string SourceMaterialNameForId(string id)
		{
			return FindSpec(id).MaterialName;
		}

		[MenuItem(MenuPath)]
		public static void Build()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Debug.LogError("Clothing prefab build is not available in Play mode.");

				return;
			}

			EnsureFolder("Assets/_Project/Prefabs");
			EnsureFolder(OutputFolder);
			EnsureFolder("Assets/_Project/Art/Materials");
			EnsureFolder(MaterialOutputFolder);
			bool hasMissingPrefab = false;

			foreach (ClothingSpec spec in Specs)
			{
				ValidateSource(spec);
				GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(spec.Id));

				if (existingPrefab != null)
				{
					ValidatePrefab(existingPrefab, spec);

					continue;
				}

				hasMissingPrefab = true;
			}

			if (!hasMissingPrefab)
			{
				return;
			}

			Scene previousScene = SceneManager.GetActiveScene();
			Scene buildScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

			try
			{
				EditorSceneManager.SetActiveScene(buildScene);

				foreach (ClothingSpec spec in Specs)
				{
					if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(spec.Id)) != null)
					{
						continue;
					}

					BuildPrefab(spec, buildScene);
				}

				AssetDatabase.SaveAssets();
				AssetDatabase.Refresh();
			}
			finally
			{
				EditorSceneManager.CloseScene(buildScene, true);

				if (previousScene.IsValid() && previousScene.isLoaded)
				{
					EditorSceneManager.SetActiveScene(previousScene);
				}
			}
		}

		private static void BuildPrefab(ClothingSpec spec, Scene buildScene)
		{
			GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(spec.ModelPath);

			if (asset == null)
			{
				throw new InvalidOperationException("Clothing model not found: " + spec.ModelPath);
			}

			GameObject root = new GameObject(spec.Id);
			bool createdMaterial = false;
			bool prefabSaved = false;

			try
			{
				SceneManager.MoveGameObjectToScene(root, buildScene);
				GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset, buildScene);
				model.name = ModelName;
				model.transform.SetParent(root.transform, false);
				SkinnedMeshRenderer renderer = ValidateModel(model, spec);

				if (spec.ColorHex.Length > 0)
				{
					Material sourceMaterial = FindMaterial(renderer, spec.MaterialName);
					Material variantMaterial = GetOrCreateVariantMaterial(spec, sourceMaterial, out createdMaterial);
					AssignVariantMaterial(renderer, spec.MaterialName, variantMaterial);
				}

				ValidatePrefab(root, spec);
				GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(spec.Id));

				if (savedPrefab == null)
				{
					throw new InvalidOperationException("Could not save clothing prefab: " + spec.Id);
				}

				prefabSaved = true;
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);

				if (!prefabSaved && createdMaterial)
				{
					AssetDatabase.DeleteAsset(VariantMaterialPath(spec.Id));
				}
			}
		}

		private static void ValidateSource(ClothingSpec spec)
		{
			GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(spec.ModelPath);

			if (source == null)
			{
				throw new InvalidOperationException("Clothing model not found: " + spec.ModelPath);
			}

			SkinnedMeshRenderer renderer = ValidateModel(source, spec);
			FindMaterial(renderer, spec.MaterialName);

			if (spec.ColorHex.Length > 0)
			{
				Material variant = AssetDatabase.LoadAssetAtPath<Material>(VariantMaterialPath(spec.Id));

				if (variant != null)
				{
					ValidateVariantMaterial(variant, spec, FindMaterial(renderer, spec.MaterialName));
				}
			}
		}

		private static SkinnedMeshRenderer ValidateModel(GameObject model, ClothingSpec spec)
		{
			SkinnedMeshRenderer[] renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);

			if (renderers.Length != 1)
			{
				throw new InvalidOperationException("Expected exactly one skinned renderer for " + spec.Id + ", found " + renderers.Length);
			}

			SkinnedMeshRenderer renderer = renderers[0];

			if (renderer.sharedMesh == null || renderer.rootBone == null || renderer.bones.Length != ExpectedBoneCount || renderer.sharedMesh.bindposes.Length != ExpectedBoneCount || renderer.rootBone.name != "Root")
			{
				throw new InvalidOperationException("Clothing model is not compatible with the verified 62-bone rig: " + spec.ModelPath);
			}

			foreach (Transform bone in renderer.bones)
			{
				if (bone == null)
				{
					throw new InvalidOperationException("Clothing model contains a missing bone: " + spec.ModelPath);
				}
			}

			return renderer;
		}

		private static void ValidatePrefab(GameObject prefab, ClothingSpec spec)
		{
			SkinnedMeshRenderer renderer = ValidateModel(prefab, spec);

			if (spec.ColorHex.Length == 0)
			{
				return;
			}

			Material variant = AssetDatabase.LoadAssetAtPath<Material>(VariantMaterialPath(spec.Id));

			if (variant == null)
			{
				throw new InvalidOperationException("Clothing material variant is missing: " + VariantMaterialPath(spec.Id));
			}

			ValidateVariantMaterial(variant, spec, FindSourceMaterial(spec));
			bool assigned = false;

			foreach (Material material in renderer.sharedMaterials)
			{
				if (material == variant)
				{
					assigned = true;
				}
			}

			if (!assigned)
			{
				throw new InvalidOperationException("Clothing prefab does not use its isolated palette material: " + spec.Id);
			}
		}

		private static Material GetOrCreateVariantMaterial(ClothingSpec spec, Material sourceMaterial, out bool created)
		{
			string path = VariantMaterialPath(spec.Id);
			Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);

			if (existing != null)
			{
				ValidateVariantMaterial(existing, spec, sourceMaterial);
				created = false;

				return existing;
			}

			if (!ColorUtility.TryParseHtmlString(spec.ColorHex, out Color color))
			{
				throw new InvalidOperationException("Invalid palette color for " + spec.Id + ": " + spec.ColorHex);
			}

			Material variant = new Material(sourceMaterial);
			variant.name = spec.Id;

			if (variant.HasProperty("_BaseColor"))
			{
				variant.SetColor("_BaseColor", color);
			}

			if (variant.HasProperty("_Color"))
			{
				variant.SetColor("_Color", color);
			}

			AssetDatabase.CreateAsset(variant, path);
			created = true;

			return variant;
		}

		private static Material FindSourceMaterial(ClothingSpec spec)
		{
			GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(spec.ModelPath);

			if (source == null)
			{
				throw new InvalidOperationException("Clothing model not found: " + spec.ModelPath);
			}

			SkinnedMeshRenderer renderer = ValidateModel(source, spec);

			return FindMaterial(renderer, spec.MaterialName);
		}

		private static void ValidateVariantMaterial(Material material, ClothingSpec spec, Material sourceMaterial)
		{
			if (sourceMaterial == null || (!material.HasProperty("_BaseColor") && !material.HasProperty("_Color")) || material.shader != sourceMaterial.shader || material.GetTexture("_BaseMap") != sourceMaterial.GetTexture("_BaseMap"))
			{
				throw new InvalidOperationException("Clothing material variant conflicts with its source: " + VariantMaterialPath(spec.Id));
			}

			if (!ColorUtility.TryParseHtmlString(spec.ColorHex, out Color expectedColor))
			{
				throw new InvalidOperationException("Invalid palette color for " + spec.Id + ": " + spec.ColorHex);
			}

			Color actualColor = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.GetColor("_Color");

			if (!ColorsMatch(actualColor, expectedColor))
			{
				throw new InvalidOperationException("Clothing material color differs from Clothing.csv: " + spec.Id);
			}
		}

		private static Material FindMaterial(SkinnedMeshRenderer renderer, string materialName)
		{
			foreach (Material material in renderer.sharedMaterials)
			{
				if (material != null && material.name == materialName)
				{
					if (!material.HasProperty("_BaseColor") && !material.HasProperty("_Color"))
					{
						throw new InvalidOperationException("Source material has no tint property: " + materialName);
					}

					return material;
				}
			}

			throw new InvalidOperationException("Source material not found: " + materialName);
		}

		private static void AssignVariantMaterial(SkinnedMeshRenderer renderer, string materialName, Material variant)
		{
			Material[] materials = renderer.sharedMaterials;

			for (int index = 0; index < materials.Length; index++)
			{
				if (materials[index] != null && materials[index].name == materialName)
				{
					materials[index] = variant;
					renderer.sharedMaterials = materials;

					return;
				}
			}

			throw new InvalidOperationException("Source material not found: " + materialName);
		}

		private static bool ColorsMatch(Color first, Color second)
		{
			return Mathf.Abs(first.r - second.r) <= ColorTolerance && Mathf.Abs(first.g - second.g) <= ColorTolerance && Mathf.Abs(first.b - second.b) <= ColorTolerance;
		}

		private static ClothingSpec FindSpec(string id)
		{
			foreach (ClothingSpec spec in Specs)
			{
				if (spec.Id == id)
				{
					return spec;
				}
			}

			throw new ArgumentException("No verified clothing item with id " + id, nameof(id));
		}

		private static void EnsureFolder(string path)
		{
			if (AssetDatabase.IsValidFolder(path))
			{
				return;
			}

			int split = path.LastIndexOf('/');
			string parent = path.Substring(0, split);

			if (!AssetDatabase.IsValidFolder(parent))
			{
				EnsureFolder(parent);
			}

			AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
		}
	}
}