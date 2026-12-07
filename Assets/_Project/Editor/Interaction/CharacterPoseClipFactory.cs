using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.Interaction
{
	internal static class CharacterPoseClipFactory
	{
		private const string ArmatureName = "CharacterArmature";
		private const float ThighAngle = 90f;
		private const float ClipFrameRate = 30f;
		private const string LeftSide = "L";
		private const string RightSide = "R";

		public static AnimationClip LoadOrCreateSit(GameObject prefabAsset, AnimationClip neutralClip, string assetPath)
		{
			AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);

			if (existing != null)
			{
				return existing;
			}

			GameObject temporary = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset);
			AnimationClip clip;

			try
			{
				temporary.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
				temporary.transform.localScale = Vector3.one;
				neutralClip.SampleAnimation(temporary, 0f);
				BendLeg(temporary.transform, LeftSide);
				BendLeg(temporary.transform, RightSide);
				clip = Record(temporary.transform, "Pose_Sit");
			}
			finally
			{
				Object.DestroyImmediate(temporary);
			}

			AssetDatabase.CreateAsset(clip, assetPath);

			return clip;
		}

		private static void BendLeg(Transform root, string side)
		{
			Transform upper = Find(root, "UpperLeg." + side);
			Transform lower = Find(root, "LowerLeg." + side);
			Transform lowerEnd = Find(root, "LowerLeg." + side + "_end");
			Transform foot = Find(root, "Foot." + side);

			Vector3 ankleBefore = lowerEnd.position;
			Vector3 footBefore = foot.position;
			Quaternion footRotation = foot.rotation;

			upper.rotation = Quaternion.AngleAxis(-ThighAngle, Vector3.right) * upper.rotation;
			lower.rotation = Quaternion.AngleAxis(ThighAngle, Vector3.right) * lower.rotation;
			foot.position = footBefore + (lowerEnd.position - ankleBefore);
			foot.rotation = footRotation;
		}

		private static AnimationClip Record(Transform root, string name)
		{
			AnimationClip clip = new AnimationClip
			{
				name = name,
				frameRate = ClipFrameRate
			};

			Transform armature = Find(root, ArmatureName);

			foreach (Transform bone in armature.GetComponentsInChildren<Transform>(true))
			{
				string path = AnimationUtility.CalculateTransformPath(bone, root);
				Vector3 position = bone.localPosition;
				Quaternion rotation = bone.localRotation;

				SetConstant(clip, path, "m_LocalPosition.x", position.x);
				SetConstant(clip, path, "m_LocalPosition.y", position.y);
				SetConstant(clip, path, "m_LocalPosition.z", position.z);
				SetConstant(clip, path, "m_LocalRotation.x", rotation.x);
				SetConstant(clip, path, "m_LocalRotation.y", rotation.y);
				SetConstant(clip, path, "m_LocalRotation.z", rotation.z);
				SetConstant(clip, path, "m_LocalRotation.w", rotation.w);
			}

			AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
			settings.loopTime = true;
			AnimationUtility.SetAnimationClipSettings(clip, settings);

			return clip;
		}

		private static void SetConstant(AnimationClip clip, string path, string property, float value)
		{
			EditorCurveBinding binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), property);
			AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0f, 1f, value));
		}

		private static Transform Find(Transform root, string name)
		{
			foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
			{
				if (candidate.name == name)
				{
					return candidate;
				}
			}

			throw new System.InvalidOperationException("Bone " + name + " not found under " + root.name);
		}
	}
}
