using System;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Editor.Characters;
using LifeSim.Presentation.Animation;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.Animation
{
	public static class HouseholdAnimationBuilder
	{
		public const string MenuPath = "LifeSim/Animation/Build Household Clips";
		public const string HandWorkMenuPath = "LifeSim/Animation/Rebuild Hand Work Clips";
		public const string OutputFolder = "Assets/_Project/Art/Animation/Household";

		private const string ScratchFolder = "Assets/_Project/Art/Animation/_HouseholdScratch";
		private const string LibraryOne = "Assets/ThirdPartyAssets/Animations/Universal Animation Library[Standard]/Unity/UAL1_Standard.fbx";
		private const string LibraryTwo = "Assets/ThirdPartyAssets/Animations/Universal Animation Library 2[Standard]/Unity/UAL2_Standard.fbx";
		private const string RocketboxFolder = "Assets/ThirdPartyAssets/Animations/Microsoft Rocketbox/";
		private const string TalkKey = "talk";
		private const string TalkFemale = "Assets/ThirdPartyAssets/Animations/Human Animations/Animations/Female/Social/Conversation/HumanF@Talk01.fbx";
		private const string TalkMale = "Assets/ThirdPartyAssets/Animations/Human Animations/Animations/Male/Social/Conversation/HumanM@Talk01.fbx";
		private const string StandingFile = "idle_breathe_01.fbx";
		private const string MaleSuffix = "_male";
		private const string FemalePrefix = "f_";
		private const string MalePrefix = "m_";
		private const string FemaleSetPath = OutputFolder + "/HouseholdClips_Female.asset";
		private const string MaleSetPath = OutputFolder + "/HouseholdClips_Male.asset";
		private const string ClipPrefix = "Household_";
		private const string PreviewPrefix = "__preview__";
		private const string SourceClipPrefix = "Armature|";
		private const float BakeFrameRate = 30f;
		private const string SleepLoopKey = "lie_loop";
		private const float SleepBreathSeconds = 4f;
		private const float SleepChestBend = 0.045f;
		private const float SleepArmLift = 0.18f;
		private const string ChestBendProperty = "Chest Front-Back";
		private const string LeftArmLiftProperty = "Left Arm Front-Back";
		private const string RightArmLiftProperty = "Right Arm Front-Back";
		private const float SwimLift = 1.2f;
		private const string BodyHeightProperty = "RootT.y";

		private enum Variant
		{
			Direct,
			Reversed,
			SleepBreathing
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

			public bool IsRocketbox => SourceClip == null;
		}

		private static readonly ClipSpec[] SharedSpecs =
		{
			new ClipSpec("interact", LibraryOne, "Interact", true, Variant.Direct),
			new ClipSpec("lie_enter", LibraryTwo, "LayToIdle", false, Variant.Reversed),
			new ClipSpec(SleepLoopKey, LibraryTwo, "LayToIdle", true, Variant.SleepBreathing),
			new ClipSpec("lie_exit", LibraryTwo, "LayToIdle", false, Variant.Direct),
			new ClipSpec("swim_loop", LibraryOne, "Swim_Fwd_Loop", true, Variant.Direct, SwimLift),
			new ClipSpec("swim_idle", LibraryOne, "Swim_Idle_Loop", true, Variant.Direct, SwimLift)
		};

		private static readonly (string Key, string File, bool Loop)[] PersonClips =
		{
			("idle", "idle_breathe_01", true),
			("idle_look", "idle_look_around_01", false),
			("idle_shift", "idle_breathe_02", false),
			("idle_stretch", "idle_stretch_arms_01", false),
			("walk", "walk_neutral", true),
			("jog", "run_slow_01", true),
			(TurnClips.LeftQuarter, "turn_left_90", false),
			(TurnClips.RightQuarter, "turn_right_90", false),
			(TurnClips.LeftHalf, "turn_left_180", false),
			(TurnClips.RightHalf, "turn_right_180", false),
			("sit_enter", "sit_down_chair_01", false),
			("sit_enter_left", "sit_down_chair_right", false),
			("sit_enter_right", "sit_down_chair_left", false),
			("sit_loop", "sit_chair_idle_neutral_01", true),
			("sit_exit", "sit_stand_up_chair_01", false),
			("sit_exit_left", "sit_stand_up_chair_left", false),
			("sit_exit_right", "sit_stand_up_chair_right", false),
			("drink", "drink_drinking.max", true),
			("phone", "cell_phone_textmessage.max", true)
		};

		private static readonly ClipSpec[] Specs = PersonSpecs(FemalePrefix, string.Empty)
			.Append(new ClipSpec(TalkKey, TalkFemale, null, true, Variant.Direct))
			.Concat(SharedSpecs)
			.ToArray();

		private static readonly ClipSpec[] MaleSpecs = PersonSpecs(MalePrefix, MaleSuffix)
			.Append(new ClipSpec(TalkKey + MaleSuffix, TalkMale, null, true, Variant.Direct))
			.ToArray();

		public static string SetPath(bool isMale)
		{
			return isMale ? MaleSetPath : FemaleSetPath;
		}

		public static string ClipPath(string key, bool isMale)
		{
			bool isPersonal = MaleSpecs.Any(spec => spec.Key == key + MaleSuffix) || HandWorkMotions.All.Any(motion => motion.Key == key);

			return ClipPath(isMale && isPersonal ? key + MaleSuffix : key);
		}

		public static string ClipPath(string key)
		{
			return OutputFolder + "/" + ClipPrefix + key + ".anim";
		}

		public static IReadOnlyList<string> ClipKeys()
		{
			List<string> keys = new List<string>();

			foreach (ClipSpec spec in Specs)
			{
				keys.Add(spec.Key);
			}

			foreach (HandWorkMotion motion in HandWorkMotions.All)
			{
				keys.Add(motion.Key);
			}

			return keys;
		}

		[MenuItem(MenuPath)]
		public static void Build()
		{
			Build(false);
		}

		[MenuItem("LifeSim/Animation/Rebuild Sleep Clip")]
		public static void RebuildSleep()
		{
			Build(true);
		}

		private static void Build(bool rebuildSleep)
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
				BuildClips(rebuildSleep);
				BuildHandWork(false, false);
				BuildHandWork(true, false);
				BuildSet(false);
				BuildSet(true);
			}
			finally
			{
				AssetDatabase.DeleteAsset(ScratchFolder);
				AssetDatabase.SaveAssets();
				AssetDatabase.Refresh();
			}
		}

		[MenuItem("LifeSim/Animation/Measure Clip Movement")]
		public static void MeasureClips()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Debug.LogError("Household animation build is not available in Play mode.");

				return;
			}

			BuildSet(false);
			BuildSet(true);
			AssetDatabase.SaveAssets();
		}

		[MenuItem(HandWorkMenuPath)]
		public static void RebuildHandWork()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Debug.LogError("Household animation build is not available in Play mode.");

				return;
			}

			BuildHandWork(false, true);
			BuildHandWork(true, true);
			BuildSet(false);
			BuildSet(true);
			AssetDatabase.SaveAssets();
		}

		private static void BuildHandWork(bool isMale, bool replaces)
		{
			GameObject body = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPrefabBuilder.ReferencePrefab(isMale));
			AnimationClip standing = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath(CharacterClipPlayer.IdleKey, isMale));

			foreach (HandWorkMotion motion in HandWorkMotions.All)
			{
				string path = ClipPath(motion.Key, isMale);
				AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);

				if (existing != null && !replaces)
				{
					continue;
				}

				AnimationClip source = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath(motion.BaseKey, isMale));
				AnimationClip clip = HandWorkBaker.Bake(body, standing, source, motion);
				clip.name = System.IO.Path.GetFileNameWithoutExtension(path);

				if (existing == null)
				{
					AssetDatabase.CreateAsset(clip, path);

					continue;
				}

				EditorUtility.CopySerialized(clip, existing);
				EditorUtility.SetDirty(existing);
				UnityEngine.Object.DestroyImmediate(clip);
			}
		}

		private static void BuildClips(bool rebuildSleep)
		{
			Dictionary<string, string> scratchByLibrary = new Dictionary<string, string>();

			foreach (ClipSpec spec in Specs.Concat(MaleSpecs))
			{
				string path = ClipPath(spec.Key);
				AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
				if (existing != null && (!rebuildSleep || spec.Key != SleepLoopKey))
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
				if (existing == null)
				{
					AssetDatabase.CreateAsset(clip, path);
				}
				else
				{
					EditorUtility.CopySerialized(clip, existing);
					EditorUtility.SetDirty(existing);
					UnityEngine.Object.DestroyImmediate(clip);
				}
			}
		}

		private static ClipSpec[] PersonSpecs(string prefix, string suffix)
		{
			return PersonClips.Select(clip => new ClipSpec(clip.Key + suffix, RocketboxFolder + prefix + clip.File + ".fbx", null, clip.Loop, Variant.Direct)).ToArray();
		}

		private static void BuildSet(bool isMale)
		{
			GameObject body = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPrefabBuilder.ReferencePrefab(isMale));

			if (body == null)
			{
				throw new InvalidOperationException("The reference character for clip measurement is missing.");
			}

			CharacterClipSet.Entry[] entries = ClipKeys()
				.Select(key => new CharacterClipSet.Entry
				{
					Key = key,
					Clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath(key, isMale)),
					Root = RootTrackBaker.Bake(body, AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath(key, isMale)))
				})
				.ToArray();
			CharacterClipSet set = AssetDatabase.LoadAssetAtPath<CharacterClipSet>(SetPath(isMale));

			if (set == null)
			{
				set = ScriptableObject.CreateInstance<CharacterClipSet>();
				AssetDatabase.CreateAsset(set, SetPath(isMale));
			}

			set.Configure(entries);
			EditorUtility.SetDirty(set);
		}

		private static string ImportHumanoidCopy(string sourcePath, string scratchName)
		{
			string scratchPath = ScratchFolder + "/" + scratchName + ".fbx";

			if (!AssetDatabase.CopyAsset(sourcePath, scratchPath))
			{
				throw new InvalidOperationException("Could not copy " + sourcePath);
			}

			ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(scratchPath);
			importer.animationType = ModelImporterAnimationType.Human;
			importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
			importer.SaveAndReimport();

			if (sourcePath.StartsWith(RocketboxFolder, StringComparison.Ordinal))
			{
				string standing = RocketboxFolder + System.IO.Path.GetFileName(sourcePath).Substring(0, FemalePrefix.Length) + StandingFile;
				GameObject model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(standing));
				model.name = scratchName;

				try
				{
					importer.humanDescription = RocketboxRig.DescribeForImport(model);
					importer.SaveAndReimport();
				}
				finally
				{
					UnityEngine.Object.DestroyImmediate(model);
				}
			}

			return scratchPath;
		}

		private static AnimationClip FindClip(string path, string clipName)
		{
			foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
			{
				if (asset is AnimationClip clip && (clipName == null ? !clip.name.StartsWith(PreviewPrefix, StringComparison.Ordinal) : clip.name == SourceClipPrefix + clipName))
				{
					return clip;
				}
			}

			throw new InvalidOperationException("Clip " + clipName + " not found in " + path);
		}

		private static AnimationClip Create(AnimationClip source, ClipSpec spec)
		{
			AnimationClip clip = spec.Variant == Variant.Direct ? UnityEngine.Object.Instantiate(source) : Bake(source, spec.Variant);
			clip.name = ClipPrefix + spec.Key;
			Lift(clip, spec.Lift);
			AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
			settings.loopTime = spec.Loop;

			if (spec.IsRocketbox)
			{
				settings.loopBlend = spec.Loop;
				settings.loopBlendOrientation = spec.Loop;
				settings.keepOriginalOrientation = true;
				settings.loopBlendPositionY = true;
				settings.keepOriginalPositionY = true;
			}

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
				AnimationCurve baked = variant == Variant.Reversed
					? ReversedCurve(curve, source.length)
					: SleepCurve(curve.Evaluate(0f), binding.propertyName);
				AnimationUtility.SetEditorCurve(clip, binding, baked);
			}

			AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(source);
			settings.startTime = 0f;
			settings.stopTime = variant == Variant.Reversed ? source.length : SleepBreathSeconds;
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

		private static AnimationCurve SleepCurve(float resting, string property)
		{
			if (property == LeftArmLiftProperty || property == RightArmLiftProperty)
			{
				resting -= SleepArmLift;
			}

			Keyframe start = new Keyframe(0f, resting, 0f, 0f);
			Keyframe end = new Keyframe(SleepBreathSeconds, resting, 0f, 0f);

			return property == ChestBendProperty
				? new AnimationCurve(
					start,
					new Keyframe(SleepBreathSeconds * 0.5f, resting - SleepChestBend, 0f, 0f),
					end
				)
				: new AnimationCurve(start, end);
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
