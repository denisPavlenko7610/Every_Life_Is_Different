using System;
using System.Collections.Generic;
using UnityEngine;

namespace LifeSim.Editor.Characters
{
	public static class RocketboxRig
	{
		private const float ArmStretch = 0.05f;
		private const float FeetSpacing = 0f;
		private const float LegStretch = 0.05f;
		private const float LowerLimbTwist = 0.5f;
		private const float UpperLimbTwist = 0.5f;

		private static readonly (string Human, string Bone)[] BodyBones =
		{
			("Hips", "Pelvis"),
			("Spine", "Spine"),
			("Chest", "Spine1"),
			("UpperChest", "Spine2"),
			("Neck", "Neck"),
			("Head", "Head")
		};

		private static readonly (string Human, string Bone)[] SideBones =
		{
			("Shoulder", "Clavicle"),
			("UpperArm", "UpperArm"),
			("LowerArm", "Forearm"),
			("Hand", "Hand"),
			("UpperLeg", "Thigh"),
			("LowerLeg", "Calf"),
			("Foot", "Foot"),
			("Toes", "Toe0")
		};

		private static readonly (string Human, string Bone)[] Fingers =
		{
			("Thumb", "Finger0"),
			("Index", "Finger1"),
			("Middle", "Finger2"),
			("Ring", "Finger3"),
			("Little", "Finger4")
		};

		private static readonly (string Human, string Suffix)[] FingerJoints =
		{
			("Proximal", string.Empty),
			("Intermediate", "1"),
			("Distal", "2")
		};

		private static readonly (string Side, string Bone)[] Sides =
		{
			("Left", "L "),
			("Right", "R ")
		};

		public static Avatar BuildAvatar(GameObject visual)
		{
			Dictionary<string, Transform> bones = CollectBones(visual.transform);
			FixHierarchy(bones);
			Transform[] all = visual.GetComponentsInChildren<Transform>(true);
			Quaternion[] rotations = new Quaternion[all.Length];

			for (int index = 0; index < all.Length; index++)
			{
				rotations[index] = all[index].localRotation;
			}

			PoseAsT(visual.transform, bones);
			Avatar avatar = AvatarBuilder.BuildHumanAvatar(visual, Describe(all, bones));

			for (int index = 0; index < all.Length; index++)
			{
				all[index].localRotation = rotations[index];
			}

			if (avatar == null || !avatar.isValid || !avatar.isHuman)
			{
				throw new InvalidOperationException("No valid humanoid avatar could be built for " + visual.name);
			}

			return avatar;
		}

		public static HumanDescription DescribeForImport(GameObject model)
		{
			Dictionary<string, Transform> bones = CollectBones(model.transform);
			PoseAsT(model.transform, bones);

			return Describe(model.GetComponentsInChildren<Transform>(true), bones);
		}

		private static Dictionary<string, Transform> CollectBones(Transform root)
		{
			Dictionary<string, Transform> bones = new Dictionary<string, Transform>(StringComparer.Ordinal);

			foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
			{
				int split = bone.name.IndexOf(' ');

				if (split > 0 && bone.name.StartsWith("Bip", StringComparison.Ordinal))
				{
					bones[bone.name.Substring(split + 1)] = bone;
				}
			}

			return bones;
		}

		private static void FixHierarchy(Dictionary<string, Transform> bones)
		{
			foreach ((string _, string side) in Sides)
			{
				Require(bones, side + "Thigh").SetParent(Require(bones, "Pelvis"), true);
				Require(bones, side + "Clavicle").SetParent(Require(bones, "Spine2"), true);
			}
		}

		private static void PoseAsT(Transform root, Dictionary<string, Transform> bones)
		{
			foreach ((string side, string prefix) in Sides)
			{
				Vector3 outward = side == "Left" ? -root.right : root.right;
				Aim(bones, prefix + "UpperArm", prefix + "Forearm", outward);
				Aim(bones, prefix + "Forearm", prefix + "Hand", outward);
				Aim(bones, prefix + "Hand", prefix + "Finger2", outward);
				Aim(bones, prefix + "Thigh", prefix + "Calf", -root.up);
				Aim(bones, prefix + "Calf", prefix + "Foot", -root.up);
			}
		}

		private static void Aim(Dictionary<string, Transform> bones, string from, string to, Vector3 direction)
		{
			Transform bone = Require(bones, from);
			Vector3 current = Require(bones, to).position - bone.position;
			bone.rotation = Quaternion.FromToRotation(current, direction) * bone.rotation;
		}

		private static HumanDescription Describe(Transform[] all, Dictionary<string, Transform> bones)
		{
			List<HumanBone> human = new List<HumanBone>();

			foreach ((string humanName, string bone) in BodyBones)
			{
				Map(human, bones, humanName, bone);
			}

			foreach ((string side, string prefix) in Sides)
			{
				foreach ((string humanName, string bone) in SideBones)
				{
					Map(human, bones, side + humanName, prefix + bone);
				}

				foreach ((string finger, string bone) in Fingers)
				{
					foreach ((string joint, string suffix) in FingerJoints)
					{
						Map(human, bones, side + " " + finger + " " + joint, prefix + bone + suffix);
					}
				}
			}

			SkeletonBone[] skeleton = new SkeletonBone[all.Length];

			for (int index = 0; index < all.Length; index++)
			{
				skeleton[index] = new SkeletonBone
				{
					name = all[index].name,
					position = all[index].localPosition,
					rotation = all[index].localRotation,
					scale = all[index].localScale
				};
			}

			return new HumanDescription
			{
				human = human.ToArray(),
				skeleton = skeleton,
				armStretch = ArmStretch,
				feetSpacing = FeetSpacing,
				legStretch = LegStretch,
				lowerArmTwist = LowerLimbTwist,
				upperArmTwist = UpperLimbTwist,
				lowerLegTwist = LowerLimbTwist,
				upperLegTwist = UpperLimbTwist,
				hasTranslationDoF = false
			};
		}

		private static void Map(List<HumanBone> human, Dictionary<string, Transform> bones, string humanName, string bone)
		{
			human.Add(new HumanBone
			{
				humanName = humanName,
				boneName = Require(bones, bone).name,
				limit = new HumanLimit { useDefaultValues = true }
			});
		}

		private static Transform Require(Dictionary<string, Transform> bones, string name)
		{
			if (!bones.TryGetValue(name, out Transform bone))
			{
				throw new InvalidOperationException("Rocketbox skeleton has no bone " + name);
			}

			return bone;
		}
	}
}
