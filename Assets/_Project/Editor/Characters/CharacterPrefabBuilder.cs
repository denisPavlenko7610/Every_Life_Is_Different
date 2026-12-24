using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LifeSim.Editor.Animation;
using LifeSim.Editor.Interaction;
using LifeSim.Presentation.Animation;
using LifeSim.Presentation.Characters;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace LifeSim.Editor.Characters
{
	public static class CharacterPrefabBuilder
	{
		public const string MenuPath = "LifeSim/Characters/Build Character View Prefabs";
		public const string OutputFolder = "Assets/_Project/Prefabs/Characters";
		public const string MaterialFolder = "Assets/_Project/Art/Materials/Characters";
		public const string AvatarFolder = "Assets/_Project/Art/Animation/Avatars";
		public const string DefaultWoman = "character_female_adult_17";
		public const string DefaultMan = "character_male_adult_02";
		public const float HairCutoff = 0.4f;

		private const string GeneratedLabel = "lifesim.character-view.generated";
		private const string VisualName = "Visual";
		private const string LitShader = "Universal Render Pipeline/Lit";
		private const string TranslucentMarker = "opacity";
		private const float AgentRadius = 0.3f;
		private const float SkinSmoothness = 0.35f;
		private const float ClothSmoothness = 0.15f;
		private const float HairSmoothness = 0f;

		private static readonly Dictionary<string, string> TextureAliases = new Dictionary<string, string>(StringComparer.Ordinal)
		{
			{ "f110_A_head", "f110_head" },
			{ "m172_equpiment", "m172_equipment" }
		};

		private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
		private static readonly int BumpMap = Shader.PropertyToID("_BumpMap");
		private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
		private static readonly int AlphaClip = Shader.PropertyToID("_AlphaClip");
		private static readonly int Cutoff = Shader.PropertyToID("_Cutoff");
		private static readonly int Cull = Shader.PropertyToID("_Cull");
		private static readonly int SpecularHighlights = Shader.PropertyToID("_SpecularHighlights");
		private static readonly int EnvironmentReflections = Shader.PropertyToID("_EnvironmentReflections");

		public static IReadOnlyList<string> ModelPaths()
		{
			return AssetDatabase.FindAssets("t:Model", new[] { RocketboxImportSettings.SourceFolder })
				.Select(AssetDatabase.GUIDToAssetPath)
				.OrderBy(path => path, StringComparer.Ordinal)
				.ToArray();
		}

		public static string NameOf(string modelPath)
		{
			return "character_" + Path.GetFileNameWithoutExtension(modelPath).ToLowerInvariant();
		}

		public static bool IsMale(string name)
		{
			return name.Contains("_male_");
		}

		public static string PrefabPath(string name)
		{
			return OutputFolder + "/" + name + ".prefab";
		}

		[MenuItem(MenuPath)]
		public static void Build()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Debug.LogError("Character prefabs cannot be built in Play mode.");

				return;
			}

			Build(ModelPaths());
		}

		public static void Build(IReadOnlyList<string> modelPaths)
		{
			if (modelPaths.Count == 0)
			{
				throw new InvalidOperationException("No character models found in " + RocketboxImportSettings.SourceFolder);
			}

			foreach (string modelPath in modelPaths)
			{
				string prefabPath = PrefabPath(NameOf(modelPath));
				GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

				if (existing != null && Array.IndexOf(AssetDatabase.GetLabels(existing), GeneratedLabel) < 0)
				{
					throw new InvalidOperationException("Existing character prefab is not a builder output and will not be overwritten: " + prefabPath);
				}
			}

			EnsureFolder(OutputFolder);
			EnsureFolder(MaterialFolder);
			EnsureFolder(AvatarFolder);

			foreach (string modelPath in modelPaths)
			{
				BuildPrefab(modelPath);
			}

			AssetDatabase.SaveAssets();
			Debug.Log("Character view prefabs built: " + modelPaths.Count);
		}

		private static void BuildPrefab(string modelPath)
		{
			string name = NameOf(modelPath);
			GameObject root = new GameObject(name);

			try
			{
				NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
				root.AddComponent<CharacterView>();
				CapsuleCollider selectionCollider = root.GetComponent<CapsuleCollider>();
				GameObject visual = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath), root.transform);
				visual.name = VisualName;
				visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
				SkinnedMeshRenderer renderer = visual.GetComponentInChildren<SkinnedMeshRenderer>(true);

				if (renderer == null)
				{
					throw new InvalidOperationException("Character model has no skinned mesh: " + modelPath);
				}

				renderer.sharedMaterials = renderer.sharedMaterials.Select(material => EnsureMaterial(modelPath, material)).ToArray();
				float height = renderer.bounds.max.y;
				Animator animator = visual.TryGetComponent(out Animator existing) ? existing : visual.AddComponent<Animator>();
				animator.avatar = SaveAvatar(name, RocketboxRig.BuildAvatar(visual));
				animator.applyRootMotion = false;
				animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
				MapClips(visual.AddComponent<CharacterClipPlayer>(), IsMale(name));

				if (!PersonNavMeshAgentType.TryFindId(out int agentType))
				{
					throw new InvalidOperationException("NavMesh agent type " + PersonNavMeshAgentType.Name + " is not registered.");
				}

				agent.agentTypeID = agentType;
				agent.height = height;
				agent.radius = AgentRadius;
				agent.baseOffset = 0f;
				selectionCollider.height = height;
				selectionCollider.radius = AgentRadius;
				selectionCollider.center = Vector3.up * (height * 0.5f);
				GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(name), out bool saved);

				if (!saved)
				{
					throw new InvalidOperationException("Could not save character prefab: " + PrefabPath(name));
				}

				AssetDatabase.SetLabels(prefab, new[] { GeneratedLabel });
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}

		private static Avatar SaveAvatar(string name, Avatar avatar)
		{
			string path = AvatarFolder + "/" + name + ".asset";
			avatar.name = name;
			Avatar existing = AssetDatabase.LoadAssetAtPath<Avatar>(path);

			if (existing == null)
			{
				AssetDatabase.CreateAsset(avatar, path);

				return avatar;
			}

			EditorUtility.CopySerialized(avatar, existing);
			EditorUtility.SetDirty(existing);

			return existing;
		}

		private static void MapClips(CharacterClipPlayer player, bool isMale)
		{
			SerializedObject serialized = new SerializedObject(player);
			SerializedProperty entries = serialized.FindProperty("_entries");
			IReadOnlyList<string> keys = HouseholdAnimationBuilder.ClipKeys();
			entries.arraySize = keys.Count;

			for (int index = 0; index < keys.Count; index++)
			{
				AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(HouseholdAnimationBuilder.ClipPath(keys[index], isMale));

				if (clip == null)
				{
					throw new InvalidOperationException("Household clip is missing: " + keys[index]);
				}

				SerializedProperty entry = entries.GetArrayElementAtIndex(index);
				entry.FindPropertyRelative("Key").stringValue = keys[index];
				entry.FindPropertyRelative("Clip").objectReferenceValue = clip;
				entry.FindPropertyRelative("OverridePlacement").boolValue = false;
			}

			serialized.ApplyModifiedPropertiesWithoutUndo();
		}

		private static Material EnsureMaterial(string modelPath, Material source)
		{
			if (source == null)
			{
				throw new InvalidOperationException("Character model has a missing material: " + modelPath);
			}

			string path = MaterialFolder + "/" + source.name + ".mat";
			Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

			if (material != null)
			{
				return material;
			}

			string folder = Path.GetDirectoryName(modelPath).Replace('\\', '/');
			string textureName = TextureAliases.TryGetValue(source.name, out string alias) ? alias : source.name;
			Texture2D color = FindTexture(folder, textureName, "_color");

			if (color == null)
			{
				throw new InvalidOperationException("No color texture for material " + source.name + " of " + modelPath);
			}

			material = new Material(Shader.Find(LitShader));
			material.SetTexture(BaseMap, color);
			Texture2D normal = FindTexture(folder, textureName, "_normal");

			if (normal != null)
			{
				material.SetTexture(BumpMap, normal);
				material.EnableKeyword("_NORMALMAP");
			}

			bool isTranslucent = color.name.IndexOf(TranslucentMarker, StringComparison.OrdinalIgnoreCase) >= 0;
			bool isHead = source.name.IndexOf("head", StringComparison.OrdinalIgnoreCase) >= 0;
			material.SetFloat(Smoothness, isTranslucent ? HairSmoothness : isHead ? SkinSmoothness : ClothSmoothness);

			if (isTranslucent)
			{
				material.SetFloat(AlphaClip, 1f);
				material.SetFloat(Cutoff, HairCutoff);
				material.SetFloat(Cull, (float)CullMode.Off);
				material.EnableKeyword("_ALPHATEST_ON");
				material.SetFloat(SpecularHighlights, 0f);
				material.SetFloat(EnvironmentReflections, 0f);
				material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
				material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
				material.doubleSidedGI = true;
				material.renderQueue = (int)RenderQueue.AlphaTest;
			}

			AssetDatabase.CreateAsset(material, path);

			return material;
		}

		private static Texture2D FindTexture(string folder, string name, string kind)
		{
			string[] candidates = AssetDatabase.FindAssets("t:Texture2D", new[] { folder })
				.Select(AssetDatabase.GUIDToAssetPath)
				.Where(path => IsTextureOf(Path.GetFileNameWithoutExtension(path), name, kind))
				.OrderBy(path => path.Length)
				.ToArray();

			return candidates.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(candidates[0]);
		}

		private static bool IsTextureOf(string textureName, string name, string kind)
		{
			return textureName.StartsWith(name + "_", StringComparison.OrdinalIgnoreCase)
				&& textureName.IndexOf(kind, name.Length, StringComparison.OrdinalIgnoreCase) >= 0;
		}

		private static void EnsureFolder(string path)
		{
			if (AssetDatabase.IsValidFolder(path))
			{
				return;
			}

			int split = path.LastIndexOf('/');
			EnsureFolder(path.Substring(0, split));
			AssetDatabase.CreateFolder(path.Substring(0, split), path.Substring(split + 1));
		}
	}
}
