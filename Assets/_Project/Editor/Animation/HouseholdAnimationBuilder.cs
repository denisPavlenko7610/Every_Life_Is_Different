using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.Animation
{
	public static class HouseholdAnimationBuilder
	{
		public const string MenuPath = "LifeSim/Animation/Build Household Clips and Avatars";
		public const string OutputFolder = "Assets/_Project/Art/Animation/Household";

		private const string ScratchFolder = "Assets/_Project/Art/Animation/_HouseholdScratch";
		private const string LibraryOne = "Assets/ThirdPartyAssets/Animations/Universal Animation Library[Standard]/Unity/UAL1_Standard.fbx";
		private const string LibraryTwo = "Assets/ThirdPartyAssets/Animations/Universal Animation Library 2[Standard]/Unity/UAL2_Standard.fbx";
		private const string MenCasual = "Assets/ThirdPartyAssets/Characters/Ultimate Modular Men- Feb 2022-20261207T115237Z-1-001/Ultimate Modular Men- Feb 2022/Humanoid Rig/Individual Characters/FBX/Casual.fbx";
		private const string WomenCasual = "Assets/ThirdPartyAssets/Characters/Ultimate Modular Women - April 2022-20261207T115250Z-1-001/Ultimate Modular Women - April 2022/Humanoid Rigs/Individual Characters/FBX/Casual.fbx";
		private const string ClipPrefix = "Household_";
		private const string AvatarPrefix = "Avatar_";
		private const string SourceClipPrefix = "Armature|";
		private const float BakeFrameRate = 30f;
		private const float HoldSeconds = 1f / BakeFrameRate;
		private const float SwimLift = 1.2f;
		private const string BodyHeightProperty = "RootT.y";

		private enum Variant
		{
			Direct,
			Reversed,
			HeldFirstFrame
		}

		private readonly struct ClipSpec
		{
			public readonly string Key;
			public readonly string Library;
			public readonly string SourceClip;
			public readonly bool Loop;
			public readonly Variant Variant;
			public readonly float Lift;

			public ClipSpec(string key, string library, string sourceClip, bool loop, Variant variant, float lift = 0f)
			{
				Key = key;
				Library = library;
				SourceClip = sourceClip;
				Loop = loop;
				Variant = variant;
				Lift = lift;
			}
		}

		private static readonly ClipSpec[] Specs =
		{
			new ClipSpec("idle", LibraryOne, "Idle_Loop", true, Variant.Direct),
			new ClipSpec("walk", LibraryOne, "Walk_Loop", true, Variant.Direct),
			new ClipSpec("interact", LibraryOne, "Interact", true, Variant.Direct),
			new ClipSpec("sit_enter", LibraryOne, "Sitting_Enter", false, Variant.Direct),
			new ClipSpec("sit_loop", LibraryOne, "Sitting_Idle_Loop", true, Variant.Direct),
			new ClipSpec("sit_exit", LibraryOne, "Sitting_Exit", false, Variant.Direct),
			new ClipSpec("lie_enter", LibraryTwo, "LayToIdle", false, Variant.Reversed),
			new ClipSpec("lie_loop", LibraryTwo, "LayToIdle", true, Variant.HeldFirstFrame),
			new ClipSpec("lie_exit", LibraryTwo, "LayToIdle", false, Variant.Direct),
			new ClipSpec("swim_loop", LibraryOne, "Swim_Fwd_Loop", true, Variant.Direct, SwimLift),
			new ClipSpec("swim_idle", LibraryOne, "Swim_Idle_Loop", true, Variant.Direct, SwimLift)
		};

		private static readonly (string Name, string Source)[] AvatarSources =
		{
			("Men_Casual", MenCasual),
			("Women_Casual", WomenCasual)
		};

		public static string ClipPath(string key)
		{
			return OutputFolder + "/" + ClipPrefix + key + ".anim";
		}

		public static string AvatarPath(string name)
		{
			return OutputFolder + "/" + AvatarPrefix + name + ".asset";
		}

		public static IReadOnlyList<string> ClipKeys()
		{
			List<string> keys = new List<string>();

			foreach (ClipSpec spec in Specs)
			{
				keys.Add(spec.Key);
			}

			return keys;
		}

		[MenuItem(MenuPath)]
		public static void Build()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Debug.LogError("Household animation build is not available in Play mode.");

				return;
			}

			EnsureFolder("Assets/_Project/Art/Animation");
			EnsureFolder(OutputFolder);
			EnsureFolder(ScratchFolder);

			try
			{
				BuildClips();
				BuildAvatars();
			}
			finally
			{
				AssetDatabase.DeleteAsset(ScratchFolder);
				AssetDatabase.SaveAssets();
				AssetDatabase.Refresh();
			}
		}

		private static void BuildClips()
		{
			Dictionary<string, string> scratchByLibrary = new Dictionary<string, string>();

			foreach (ClipSpec spec in Specs)
			{
				if (AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath(spec.Key)) != null)
				{
					continue;
				}

				if (!scratchByLibrary.TryGetValue(spec.Library, out string scratchPath))
				{
					scratchPath = ImportHumanoidCopy(spec.Library, "Library" + scratchByLibrary.Count);
					scratchByLibrary.Add(spec.Library, scratchPath);
				}

				AnimationClip source = FindClip(scratchPath, spec.SourceClip);
				AnimationClip clip = Create(source, spec);
				AssetDatabase.CreateAsset(clip, ClipPath(spec.Key));
			}
		}

		private static void BuildAvatars()
		{
			foreach ((string name, string source) in AvatarSources)
			{
				if (AssetDatabase.LoadAssetAtPath<Avatar>(AvatarPath(name)) != null)
				{
					continue;
				}

				string scratchPath = ImportHumanoidCopy(source, "Avatar" + name);
				Avatar avatar = FindAvatar(scratchPath);

				if (avatar == null || !avatar.isValid || !avatar.isHuman)
				{
					throw new System.InvalidOperationException("No valid humanoid avatar could be built from " + source);
				}

				AssetDatabase.CreateAsset(Object.Instantiate(avatar), AvatarPath(name));
			}
		}

		private static string ImportHumanoidCopy(string sourcePath, string scratchName)
		{
			string scratchPath = ScratchFolder + "/" + scratchName + ".fbx";

			if (!AssetDatabase.CopyAsset(sourcePath, scratchPath))
			{
				throw new System.InvalidOperationException("Could not copy " + sourcePath);
			}

			ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(scratchPath);
			importer.animationType = ModelImporterAnimationType.Human;
			importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
			importer.SaveAndReimport();

			return scratchPath;
		}

		private static AnimationClip FindClip(string path, string clipName)
		{
			foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
			{
				if (asset is AnimationClip clip && clip.name == SourceClipPrefix + clipName)
				{
					return clip;
				}
			}

			throw new System.InvalidOperationException("Clip " + clipName + " not found in " + path);
		}

		private static Avatar FindAvatar(string path)
		{
			foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
			{
				if (asset is Avatar avatar)
				{
					return avatar;
				}
			}

			return null;
		}

		private static AnimationClip Create(AnimationClip source, ClipSpec spec)
		{
			AnimationClip clip = spec.Variant == Variant.Direct ? Object.Instantiate(source) : Bake(source, spec.Variant);
			clip.name = ClipPrefix + spec.Key;
			Lift(clip, spec.Lift);
			AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
			settings.loopTime = spec.Loop;
			AnimationUtility.SetAnimationClipSettings(clip, settings);

			return clip;
		}

		private static void Lift(AnimationClip clip, float lift)
		{
			if (lift == 0f)
			{
				return;
			}

			foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
			{
				if (binding.propertyName != BodyHeightProperty)
				{
					continue;
				}

				AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
				Keyframe[] keys = curve.keys;

				for (int index = 0; index < keys.Length; index++)
				{
					keys[index].value += lift;
				}

				curve.keys = keys;
				AnimationUtility.SetEditorCurve(clip, binding, curve);
			}
		}

		private static AnimationClip Bake(AnimationClip source, Variant variant)
		{
			AnimationClip clip = new AnimationClip
			{
				frameRate = BakeFrameRate
			};

			foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(source))
			{
				AnimationCurve curve = AnimationUtility.GetEditorCurve(source, binding);
				AnimationUtility.SetEditorCurve(clip, binding, variant == Variant.Reversed ? ReversedCurve(curve, source.length) : HeldCurve(curve));
			}

			AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(source);
			settings.startTime = 0f;
			settings.stopTime = variant == Variant.Reversed ? source.length : HoldSeconds;
			AnimationUtility.SetAnimationClipSettings(clip, settings);

			return clip;
		}

		private static AnimationCurve ReversedCurve(AnimationCurve curve, float length)
		{
			int frames = Mathf.Max(2, Mathf.RoundToInt(length * BakeFrameRate));
			Keyframe[] keys = new Keyframe[frames + 1];

			for (int index = 0; index <= frames; index++)
			{
				float time = length * index / frames;
				keys[index] = new Keyframe(time, curve.Evaluate(length - time));
			}

			AnimationCurve result = new AnimationCurve(keys);

			for (int index = 0; index < result.length; index++)
			{
				AnimationUtility.SetKeyLeftTangentMode(result, index, AnimationUtility.TangentMode.ClampedAuto);
				AnimationUtility.SetKeyRightTangentMode(result, index, AnimationUtility.TangentMode.ClampedAuto);
			}

			return result;
		}

		private static AnimationCurve HeldCurve(AnimationCurve curve)
		{
			float value = curve.Evaluate(0f);

			return new AnimationCurve(new Keyframe(0f, value, 0f, 0f), new Keyframe(HoldSeconds, value, 0f, 0f));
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
