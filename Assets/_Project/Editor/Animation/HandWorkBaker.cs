using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace LifeSim.Editor.Animation
{
	public static class HandWorkBaker
	{
		private const float FrameRate = 30f;
		private const float BaseWindowSeconds = 2.4f;
		private const float KeyTolerance = 0.002f;
		private const float LongestReach = 0.985f;
		private const float NeckShare = 0.4f;
		private const float FlutterTurns = 17f;
		private const float FlutterStep = 1.9f;
		private const string FingerStretched = " Stretched";

		private static readonly Vector3 MouthFromHead = new Vector3(0f, 0.045f, 0.105f);
		private static readonly string[] BodyCurves = { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
		private static readonly string[] FootGoals = { "LeftFoot", "RightFoot" };
		private static readonly string[] Fingers = { "Index", "Middle", "Ring", "Little" };
		private static readonly HumanBodyBones[] LeanBones = { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest };

		public static AnimationClip Bake(GameObject prefab, AnimationClip standing, AnimationClip source, HandWorkMotion motion)
		{
			Animator original = prefab.GetComponentInChildren<Animator>(true);
			GameObject body = UnityEngine.Object.Instantiate(original.gameObject);
			body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
			PlayableGraph graph = PlayableGraph.Create(nameof(HandWorkBaker));

			try
			{
				Animator animator = body.GetComponent<Animator>();
				animator.runtimeAnimatorController = null;
				animator.applyRootMotion = false;
				animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
				graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
				AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Body", animator);
				Sample(graph, output, standing, 0f);
				Quaternion straightHead = animator.GetBoneTransform(HumanBodyBones.Head).rotation;
				int frames = Mathf.RoundToInt(motion.Seconds * FrameRate);
				float[][] values = new float[frames + 1][];
				AnimationCurve[][] footCurves = Array.ConvertAll(FootGoals, goal => GoalCurvesOf(source, goal));

				using (HumanPoseHandler handler = new HumanPoseHandler(animator.avatar, body.transform))
				{
					HumanPose pose = new HumanPose();

					for (int frame = 0; frame <= frames; frame++)
					{
						float phase = (float)frame / frames;
						float window = Mathf.Min(BaseWindowSeconds, source.length);
						float time = window * 0.5f * (1f - Mathf.Cos(phase * Mathf.PI * 2f));
						Sample(graph, output, source, time);
						handler.GetHumanPose(ref pose);
						Pose[] feet = Array.ConvertAll(footCurves, curves => GoalAt(curves, time).GetTransformedBy(BodyOf(pose)));
						Apply(animator, motion, phase, straightHead);
						handler.GetHumanPose(ref pose);
						StretchFingers(ref pose, motion, phase);
						values[frame] = ValuesOf(pose, feet, frame > 0 ? values[frame - 1] : null);
					}
				}

				return ClipOf(motion, values);
			}
			finally
			{
				graph.Destroy();
				UnityEngine.Object.DestroyImmediate(body);
			}
		}

		private static void Sample(PlayableGraph graph, AnimationPlayableOutput output, AnimationClip clip, float time)
		{
			Playable previous = output.GetSourcePlayable();

			if (previous.IsValid())
			{
				previous.Destroy();
			}

			AnimationClipPlayable playable = AnimationClipPlayable.Create(graph, clip);
			output.SetSourcePlayable(playable);
			playable.SetTime(time);
			graph.Evaluate(0f);
		}

		private static void Apply(Animator animator, HandWorkMotion motion, float phase, Quaternion straightHead)
		{
			Quaternion lean = Quaternion.Euler(motion.Lean / LeanBones.Length, 0f, 0f);

			foreach (HumanBodyBones bone in LeanBones)
			{
				Transform spine = animator.GetBoneTransform(bone);
				spine.rotation = lean * spine.rotation;
			}

			Transform neck = animator.GetBoneTransform(HumanBodyBones.Neck);
			Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
			Quaternion gaze = Quaternion.Euler(motion.Nod, 0f, 0f);
			Quaternion toGaze = gaze * straightHead * Quaternion.Inverse(head.rotation);
			neck.rotation = Quaternion.Slerp(Quaternion.identity, toGaze, NeckShare) * neck.rotation;
			head.rotation = gaze * straightHead;
			HandWorkFrame frame = motion.FrameAt(phase, head.position + gaze * MouthFromHead);
			Reach(animator, false, frame.Left);
			Reach(animator, true, frame.Right);
		}

		private static void Reach(Animator animator, bool isRight, HandTarget target)
		{
			Transform upper = animator.GetBoneTransform(isRight ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
			Transform lower = animator.GetBoneTransform(isRight ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
			Transform hand = animator.GetBoneTransform(isRight ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
			Vector3 shoulder = upper.position;
			float upperLength = Vector3.Distance(shoulder, lower.position);
			float lowerLength = Vector3.Distance(lower.position, hand.position);
			Vector3 toTarget = target.Wrist - shoulder;
			float distance = Mathf.Min(toTarget.magnitude, (upperLength + lowerLength) * LongestReach);
			Vector3 direction = toTarget.normalized;
			Vector3 wrist = shoulder + direction * distance;
			float along = (upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * distance);
			float aside = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
			Vector3 pole = Vector3.ProjectOnPlane(new Vector3(isRight ? 0.45f : -0.45f, -1f, -0.35f), direction).normalized;
			Vector3 elbow = shoulder + direction * along + pole * aside;
			upper.rotation = Quaternion.FromToRotation(lower.position - shoulder, elbow - shoulder) * upper.rotation;
			lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, wrist - lower.position) * lower.rotation;
			Quaternion handRotation = Quaternion.LookRotation(target.Fingers, target.Palm) * Quaternion.Inverse(FrameOf(animator, hand, isRight)) * hand.rotation;
			Vector3 axis = (hand.position - lower.position).normalized;
			lower.rotation = TwistAround(handRotation * Quaternion.Inverse(hand.rotation), axis) * lower.rotation;
			hand.rotation = handRotation;
		}

		private static Quaternion FrameOf(Animator animator, Transform hand, bool isRight)
		{
			Vector3 middle = animator.GetBoneTransform(isRight ? HumanBodyBones.RightMiddleProximal : HumanBodyBones.LeftMiddleProximal).position;
			Vector3 index = animator.GetBoneTransform(isRight ? HumanBodyBones.RightIndexProximal : HumanBodyBones.LeftIndexProximal).position;
			Vector3 little = animator.GetBoneTransform(isRight ? HumanBodyBones.RightLittleProximal : HumanBodyBones.LeftLittleProximal).position;
			Vector3 fingers = middle - hand.position;
			Vector3 toThumb = index - little;

			return Quaternion.LookRotation(fingers, isRight ? Vector3.Cross(fingers, toThumb) : Vector3.Cross(toThumb, fingers));
		}

		private static Quaternion TwistAround(Quaternion rotation, Vector3 axis)
		{
			Vector3 projected = Vector3.Project(new Vector3(rotation.x, rotation.y, rotation.z), axis);
			Quaternion twist = new Quaternion(projected.x, projected.y, projected.z, rotation.w);

			return Quaternion.Normalize(twist);
		}

		private static void StretchFingers(ref HumanPose pose, HandWorkMotion motion, float phase)
		{
			HandWorkFrame frame = motion.FrameAt(phase, Vector3.zero);

			for (int muscle = 0; muscle < pose.muscles.Length; muscle++)
			{
				string name = HumanTrait.MuscleName[muscle];
				int finger = Array.FindIndex(Fingers, candidate => name.Contains(candidate));

				if (finger < 0 || !name.EndsWith(FingerStretched, StringComparison.Ordinal))
				{
					continue;
				}

				bool isRight = name.StartsWith("Right", StringComparison.Ordinal);
				HandTarget hand = isRight ? frame.Right : frame.Left;
				float order = (finger + (isRight ? Fingers.Length : 0)) * FlutterStep;
				float press = name.Contains("1") ? Mathf.Max(0f, Mathf.Sin(phase * Mathf.PI * 2f * FlutterTurns + order)) * hand.Flutter : 0f;
				pose.muscles[muscle] = hand.Stretch - press;
			}
		}

		private static float[] ValuesOf(HumanPose pose, Pose[] feet, float[] previous)
		{
			List<float> values = new List<float>();
			Pose body = BodyOf(pose);
			AddPose(values, body, previous);

			foreach (Pose foot in feet)
			{
				Quaternion toBody = Quaternion.Inverse(body.rotation);
				AddPose(values, new Pose(toBody * (foot.position - body.position), toBody * foot.rotation), previous);
			}

			values.AddRange(pose.muscles);

			return values.ToArray();
		}

		private static void AddPose(List<float> values, Pose pose, float[] previous)
		{
			Quaternion rotation = pose.rotation;
			int start = values.Count + 3;

			if (previous != null && rotation.x * previous[start] + rotation.y * previous[start + 1] + rotation.z * previous[start + 2] + rotation.w * previous[start + 3] < 0f)
			{
				rotation = new Quaternion(-rotation.x, -rotation.y, -rotation.z, -rotation.w);
			}

			values.AddRange(new[] { pose.position.x, pose.position.y, pose.position.z, rotation.x, rotation.y, rotation.z, rotation.w });
		}

		private static Pose BodyOf(HumanPose pose)
		{
			return new Pose(pose.bodyPosition, pose.bodyRotation);
		}

		private static AnimationCurve[] GoalCurvesOf(AnimationClip clip, string goal)
		{
			return Array.ConvertAll(BodyCurves, property =>
			{
				EditorCurveBinding binding = EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), GoalCurveName(goal, property));

				return AnimationUtility.GetEditorCurve(clip, binding) ?? throw new InvalidOperationException(clip.name + " has no curve " + binding.propertyName);
			});
		}

		private static string GoalCurveName(string goal, string bodyCurve)
		{
			return goal + bodyCurve.Substring("Root".Length);
		}

		private static Pose GoalAt(AnimationCurve[] curves, float time)
		{
			float[] values = Array.ConvertAll(curves, curve => curve.Evaluate(time));

			return new Pose(new Vector3(values[0], values[1], values[2]), Quaternion.Normalize(new Quaternion(values[3], values[4], values[5], values[6])));
		}

		private static AnimationClip ClipOf(HandWorkMotion motion, float[][] values)
		{
			AnimationClip clip = new AnimationClip
			{
				frameRate = FrameRate
			};
			List<string> properties = new List<string>(BodyCurves);

			foreach (string goal in FootGoals)
			{
				properties.AddRange(Array.ConvertAll(BodyCurves, property => GoalCurveName(goal, property)));
			}

			foreach (string muscle in HumanTrait.MuscleName)
			{
				properties.Add(CurveNameOf(muscle));
			}

			for (int index = 0; index < properties.Count; index++)
			{
				EditorCurveBinding binding = EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), properties[index]);
				AnimationUtility.SetEditorCurve(clip, binding, CurveOf(values, index));
			}

			AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
			settings.loopTime = true;
			settings.loopBlendOrientation = true;
			settings.loopBlendPositionXZ = true;
			settings.loopBlendPositionY = true;
			settings.keepOriginalOrientation = true;
			settings.keepOriginalPositionXZ = true;
			settings.keepOriginalPositionY = true;
			AnimationUtility.SetAnimationClipSettings(clip, settings);

			return clip;
		}

		private static string CurveNameOf(string muscle)
		{
			foreach (string side in new[] { "Left", "Right" })
			{
				foreach (string finger in new[] { "Thumb", "Index", "Middle", "Ring", "Little" })
				{
					string prefix = side + " " + finger + " ";

					if (muscle.StartsWith(prefix, StringComparison.Ordinal))
					{
						return side + "Hand." + finger + "." + muscle.Substring(prefix.Length);
					}
				}
			}

			return muscle;
		}

		private static AnimationCurve CurveOf(float[][] values, int property)
		{
			int last = values.Length - 1;
			SortedSet<int> kept = new SortedSet<int> { 0, last };
			Stack<(int From, int To)> spans = new Stack<(int From, int To)>();
			spans.Push((0, last));

			while (spans.Count > 0)
			{
				(int from, int to) = spans.Pop();
				int furthest = -1;
				float largest = KeyTolerance;

				for (int frame = from + 1; frame < to; frame++)
				{
					float straight = Mathf.Lerp(values[from][property], values[to][property], (float)(frame - from) / (to - from));
					float error = Mathf.Abs(values[frame][property] - straight);

					if (error > largest)
					{
						largest = error;
						furthest = frame;
					}
				}

				if (furthest >= 0)
				{
					kept.Add(furthest);
					spans.Push((from, furthest));
					spans.Push((furthest, to));
				}
			}

			int[] frames = new int[kept.Count];
			kept.CopyTo(frames);
			Keyframe[] keys = new Keyframe[frames.Length];

			for (int index = 0; index < frames.Length; index++)
			{
				float arriving = index > 0 ? SlopeOf(values, property, frames[index - 1], frames[index]) : 0f;
				float leaving = index < frames.Length - 1 ? SlopeOf(values, property, frames[index], frames[index + 1]) : 0f;
				keys[index] = new Keyframe(frames[index] / FrameRate, values[frames[index]][property], arriving, leaving);
			}

			return new AnimationCurve(keys);
		}

		private static float SlopeOf(float[][] values, int property, int from, int to)
		{
			return (values[to][property] - values[from][property]) * FrameRate / (to - from);
		}
	}
}
