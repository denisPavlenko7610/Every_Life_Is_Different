using System;
using System.Collections.Generic;
using LifeSim.Presentation.Animation;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace LifeSim.Editor.Animation
{
	public static class RootTrackBaker
	{
		private const float SampleRate = 30f;
		private const float SmallestTravel = 0.02f;
		private const float SmallestYaw = 2f;
		private const float KeyTolerance = 0.002f;
		private const float StillPose = 0.025f;
		private const int ShortestActiveFrames = 10;
		private const int MarginFrames = 3;
		private const float ContactHeight = 0.035f;
		private const float ContactSpeed = 0.35f;

		public static RootTrack Bake(GameObject prefab, AnimationClip clip)
		{
			if (clip == null)
			{
				throw new ArgumentNullException(nameof(clip));
			}

			Animator source = prefab.GetComponentInChildren<Animator>(true);
			GameObject body = UnityEngine.Object.Instantiate(source.gameObject);
			body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
			PlayableGraph graph = PlayableGraph.Create(nameof(RootTrackBaker));

			try
			{
				Animator animator = body.GetComponent<Animator>();
				animator.runtimeAnimatorController = null;
				animator.applyRootMotion = true;
				animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
				graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
				AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Root", animator);
				output.SetSourcePlayable(AnimationClipPlayable.Create(graph, clip));
				graph.Play();
				graph.Evaluate(0f);
				body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

				return Measure(graph, animator, clip.length, clip.isLooping);
			}
			finally
			{
				graph.Destroy();
				UnityEngine.Object.DestroyImmediate(body);
			}
		}

		private static RootTrack Measure(PlayableGraph graph, Animator animator, float length, bool isLoop)
		{
			Transform body = animator.transform;
			int frames = Mathf.Max(1, Mathf.RoundToInt(length * SampleRate));
			Frame[] samples = new Frame[frames + 1];
			samples[0] = new Frame(animator, 0f);

			for (int frame = 1; frame <= frames; frame++)
			{
				float previous = body.eulerAngles.y;
				graph.Evaluate(length / frames);
				samples[frame] = new Frame(animator, samples[frame - 1].Yaw + Mathf.DeltaAngle(previous, body.eulerAngles.y));
			}

			(int first, int last) = isLoop ? (0, frames) : ActiveFrames(samples);
			Quaternion straight = Quaternion.Euler(0f, -samples[first].Yaw, 0f);
			Vector2 travel = PathOf(samples, first, last, straight);
			float yaw = samples[last].Yaw - samples[first].Yaw;
			bool isMoving = travel.magnitude > SmallestTravel || Mathf.Abs(yaw) > SmallestYaw;
			int count = last - first + 1;
			float[] travelProgress = new float[count];
			float[] yawProgress = new float[count];
			float[] pathX = new float[count];
			float[] pathZ = new float[count];

			for (int index = 0; index < count; index++)
			{
				float time = (float)index / (count - 1);
				Vector2 path = PathOf(samples, first, first + index, straight);
				travelProgress[index] = travel.magnitude > SmallestTravel ? Vector2.Dot(path, travel) / travel.sqrMagnitude : time;
				yawProgress[index] = Mathf.Abs(yaw) > SmallestYaw ? (samples[first + index].Yaw - samples[first].Yaw) / yaw : time;
				pathX[index] = path.x;
				pathZ[index] = path.y;
			}

			bool keepsFeetDown = isLoop && !isMoving;

			return new RootTrack(length * first / frames, length * (last - first) / frames, travel, yaw, CurveOf(travelProgress), CurveOf(yawProgress),
				isMoving ? CurveOf(pathX) : new AnimationCurve(), isMoving ? CurveOf(pathZ) : new AnimationCurve(),
				keepsFeetDown ? new AnimationCurve() : CurveOf(ContactsOf(samples, first, last, sample => sample.LeftToe)),
				keepsFeetDown ? new AnimationCurve() : CurveOf(ContactsOf(samples, first, last, sample => sample.RightToe)));
		}

		private static AnimationCurve CurveOf(float[] values)
		{
			List<Keyframe> keys = new List<Keyframe>();
			int from = 0;
			float arriving = 0f;

			while (from < values.Length - 1)
			{
				int to = from + 1;

				while (to < values.Length - 1 && IsStraight(values, from, to + 1))
				{
					to++;
				}

				float step = (float)(to - from) / (values.Length - 1);
				float slope = (values[to] - values[from]) / step;
				keys.Add(new Keyframe((float)from / (values.Length - 1), values[from], arriving, slope));
				arriving = slope;
				from = to;
			}

			keys.Add(new Keyframe(1f, values[values.Length - 1], arriving, 0f));

			return new AnimationCurve(keys.ToArray());
		}

		private static bool IsStraight(float[] values, int from, int to)
		{
			for (int index = from + 1; index < to; index++)
			{
				float straight = Mathf.Lerp(values[from], values[to], (float)(index - from) / (to - from));

				if (Mathf.Abs(values[index] - straight) > KeyTolerance)
				{
					return false;
				}
			}

			return true;
		}

		private static (int First, int Last) ActiveFrames(Frame[] samples)
		{
			int first = 0;
			int last = samples.Length - 1;

			while (first < last && samples[first + 1].IsNear(samples[0]))
			{
				first++;
			}

			while (last > first && samples[last - 1].IsNear(samples[samples.Length - 1]))
			{
				last--;
			}

			return last - first < ShortestActiveFrames ? (0, samples.Length - 1) : (Mathf.Max(0, first - MarginFrames), Mathf.Min(samples.Length - 1, last + MarginFrames));
		}

		private static Vector2 PathOf(Frame[] samples, int first, int frame, Quaternion straight)
		{
			Vector3 path = straight * (samples[frame].Position - samples[first].Position);

			return new Vector2(path.x, path.z);
		}

		private static float[] ContactsOf(Frame[] samples, int first, int last, Func<Frame, Vector3> toeOf)
		{
			float lowest = float.PositiveInfinity;

			for (int frame = first; frame <= last; frame++)
			{
				lowest = Mathf.Min(lowest, toeOf(samples[frame]).y);
			}

			float[] contacts = new float[last - first + 1];

			for (int frame = first; frame <= last; frame++)
			{
				Vector3 toe = toeOf(samples[frame]);
				Vector3 moved = toeOf(samples[Mathf.Min(last, frame + 1)]) - toeOf(samples[Mathf.Max(first, frame - 1)]);
				float speed = moved.magnitude * SampleRate / Mathf.Max(1, Mathf.Min(last, frame + 1) - Mathf.Max(first, frame - 1));
				bool isDown = toe.y - lowest < ContactHeight && speed < ContactSpeed;
				contacts[frame - first] = isDown ? 1f : 0f;
			}

			return contacts;
		}

		private readonly struct Frame
		{
			public readonly Vector3 Position;
			public readonly float Yaw;
			public readonly Vector3 LeftToe;
			public readonly Vector3 RightToe;
			private readonly Vector3 _hips;
			private readonly Vector3 _head;

			public Frame(Animator animator, float yaw)
			{
				Position = animator.transform.position;
				Yaw = yaw;
				LeftToe = PositionOf(animator, HumanBodyBones.LeftToes);
				RightToe = PositionOf(animator, HumanBodyBones.RightToes);
				_hips = PositionOf(animator, HumanBodyBones.Hips);
				_head = PositionOf(animator, HumanBodyBones.Head);
			}

			public bool IsNear(Frame other)
			{
				return Mathf.Abs(Yaw - other.Yaw) < SmallestYaw && Vector3.Distance(_hips, other._hips) < StillPose && Vector3.Distance(_head, other._head) < StillPose * 2f
					&& Vector3.Distance(LeftToe, other.LeftToe) < StillPose && Vector3.Distance(RightToe, other.RightToe) < StillPose;
			}

			private static Vector3 PositionOf(Animator animator, HumanBodyBones bone)
			{
				return animator.GetBoneTransform(bone).position;
			}
		}
	}
}
