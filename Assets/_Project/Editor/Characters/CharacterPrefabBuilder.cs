using System;
using System.Linq;
using LifeSim.Editor.Animation;
using LifeSim.Presentation.Animation;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace LifeSim.Editor.Characters
{
	public static class CharacterPrefabBuilder
	{
		public const string MenuPath = "LifeSim/Characters/Build Character View Prefabs";
		public const string OutputFolder = "Assets/_Project/Prefabs/Characters";

		private const string GeneratedLabel = "lifesim.character-view.generated";
		private const string MenFolder = "Assets/ThirdPartyAssets/Characters/Ultimate Modular Men- Feb 2022-20261207T115237Z-1-001/Ultimate Modular Men- Feb 2022/";
		private const string WomenFolder = "Assets/ThirdPartyAssets/Characters/Ultimate Modular Women - April 2022-20261207T115250Z-1-001/Ultimate Modular Women - April 2022/";

		private readonly struct PrefabSpec
		{
			public readonly string Name;
			public readonly string ModelPath;
			public readonly string AvatarName;

			public PrefabSpec(string name, string modelPath, string avatarName)
			{
				Name = name;
				ModelPath = modelPath;
				AvatarName = avatarName;
			}
		}

		private static readonly PrefabSpec[] Prefabs =
		{
			new PrefabSpec("character_men_casual_hoodie", MenFolder + "Individual Characters/FBX/Casual_Hoodie.fbx", null),
			new PrefabSpec("character_men_casual", MenFolder + "Humanoid Rig/Individual Characters/FBX/Casual.fbx", "Men_Casual"),
			new PrefabSpec("character_women_casual", WomenFolder + "Humanoid Rigs/Individual Characters/FBX/Casual.fbx", "Women_Casual")
		};

		[MenuItem(MenuPath)]
		public static void Build()
		{
			ValidateInputsAndExistingAssets();

			if (!AssetDatabase.IsValidFolder(OutputFolder))
			{
				AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Characters");
			}

			foreach (PrefabSpec spec in Prefabs)
			{
				string prefabPath = PrefabPath(spec);

				if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
				{
					BuildPrefab(spec, prefabPath);
				}

				if (spec.AvatarName != null)
				{
					EnsureAnimated(spec, prefabPath);
				}
			}

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			Debug.Log("Character view prefab generation completed.");
		}

		private static void ValidateInputsAndExistingAssets()
		{
			foreach (PrefabSpec spec in Prefabs)
			{
				GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(spec.ModelPath);

				if (model == null)
				{
					throw new InvalidOperationException("Character model is missing: " + spec.ModelPath);
				}

				Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);

				if (renderers.Length == 0)
				{
					throw new InvalidOperationException("Character model has no renderers: " + spec.ModelPath);
				}

				foreach (Renderer renderer in renderers)
				{
					foreach (Material material in renderer.sharedMaterials)
					{
						if (material == null)
						{
							throw new InvalidOperationException("Character model has a missing material: " + spec.ModelPath);
						}
					}
				}

				GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(spec));

				if (existing != null && !IsGeneratedPrefab(existing, spec))
				{
					throw new InvalidOperationException("Existing character prefab is not a verified builder output and will not be overwritten: " + PrefabPath(spec));
				}
			}
		}

		private static void BuildPrefab(PrefabSpec spec, string prefabPath)
		{
			GameObject root = new GameObject(spec.Name);

			try
			{
				NavMeshAgent agent = root.AddComponent<NavMeshAgent>();
				root.AddComponent<CharacterView>();
				CapsuleCollider selectionCollider = root.GetComponent<CapsuleCollider>();
				GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(spec.ModelPath);
				GameObject visual = PrefabUtility.InstantiatePrefab(model, root.transform) as GameObject;

				if (visual == null)
				{
					throw new InvalidOperationException("Could not instantiate character model: " + spec.ModelPath);
				}

				visual.name = "Visual";
				visual.transform.localPosition = Vector3.zero;
				visual.transform.localRotation = Quaternion.identity;
				visual.transform.localScale = Vector3.one;
				Bounds bounds = GetBounds(visual, spec.ModelPath);
				float height = bounds.size.y;

				if (height <= 0f || float.IsNaN(height) || float.IsInfinity(height))
				{
					throw new InvalidOperationException("Character model has invalid bounds: " + spec.ModelPath);
				}

				visual.transform.localPosition = Vector3.up * -bounds.min.y;
				agent.height = height;
				agent.radius = 0.3f;
				agent.baseOffset = 0f;
				selectionCollider.height = height;
				selectionCollider.radius = 0.3f;
				selectionCollider.center = Vector3.up * (height * 0.5f);

				bool saved;
				GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath, out saved);

				if (!saved || prefab == null)
				{
					throw new InvalidOperationException("Could not save character prefab: " + prefabPath);
				}

				AssetDatabase.SetLabels(prefab, new[] { GeneratedLabel, SourceLabel(spec) });
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}

		private static void EnsureAnimated(PrefabSpec spec, string prefabPath)
		{
			CharacterClipPlayer current = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath).GetComponentInChildren<CharacterClipPlayer>(true);

			if (current != null && HouseholdAnimationBuilder.ClipKeys().All(current.Has))
			{
				return;
			}

			Avatar avatar = AssetDatabase.LoadAssetAtPath<Avatar>(HouseholdAnimationBuilder.AvatarPath(spec.AvatarName));

			if (avatar == null)
			{
				throw new InvalidOperationException("Household avatar is missing; run " + HouseholdAnimationBuilder.MenuPath + ".");
			}

			GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);

			try
			{
				GameObject visual = root.transform.Find("Visual").gameObject;
				Animator animator = visual.TryGetComponent(out Animator existing) ? existing : visual.AddComponent<Animator>();
				animator.avatar = avatar;
				animator.applyRootMotion = false;
				animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
				SerializedObject player = new SerializedObject(visual.TryGetComponent(out CharacterClipPlayer clips) ? clips : visual.AddComponent<CharacterClipPlayer>());
				SerializedProperty entries = player.FindProperty("_entries");

				foreach (string key in HouseholdAnimationBuilder.ClipKeys())
				{
					if (clips != null && clips.Has(key))
					{
						continue;
					}

					AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(HouseholdAnimationBuilder.ClipPath(key));

					if (clip == null)
					{
						throw new InvalidOperationException("Household clip is missing: " + key);
					}

					entries.arraySize++;
					SerializedProperty entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
					entry.FindPropertyRelative("Key").stringValue = key;
					entry.FindPropertyRelative("Clip").objectReferenceValue = clip;
					entry.FindPropertyRelative("OverridePlacement").boolValue = false;
				}

				player.ApplyModifiedPropertiesWithoutUndo();
				PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
			}
			finally
			{
				PrefabUtility.UnloadPrefabContents(root);
			}
		}

		private static Bounds GetBounds(GameObject model, string modelPath)
		{
			Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);

			if (renderers.Length == 0)
			{
				throw new InvalidOperationException("Character model has no renderers: " + modelPath);
			}

			Bounds bounds = renderers[0].bounds;

			for (int index = 1; index < renderers.Length; index++)
			{
				bounds.Encapsulate(renderers[index].bounds);
			}

			return bounds;
		}

		private static bool IsGeneratedPrefab(GameObject prefab, PrefabSpec spec)
		{
			string[] labels = AssetDatabase.GetLabels(prefab);
			Transform visual = prefab.transform.Find("Visual");

			if (Array.IndexOf(labels, GeneratedLabel) < 0 || Array.IndexOf(labels, SourceLabel(spec)) < 0
				|| prefab.GetComponent<CharacterView>() == null
				|| prefab.GetComponent<CharacterMover>() == null
				|| prefab.GetComponent<NavMeshAgent>() == null
				|| prefab.GetComponent<CapsuleCollider>() == null
				|| visual == null)
			{
				return false;
			}

			UnityEngine.Object source = PrefabUtility.GetCorrespondingObjectFromSource(visual.gameObject);

			return AssetDatabase.GetAssetPath(source) == spec.ModelPath;
		}

		private static string PrefabPath(PrefabSpec spec)
		{
			return OutputFolder + "/" + spec.Name + ".prefab";
		}

		private static string SourceLabel(PrefabSpec spec)
		{
			return "source." + AssetDatabase.AssetPathToGUID(spec.ModelPath);
		}
	}
}