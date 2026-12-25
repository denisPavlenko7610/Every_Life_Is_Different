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

				return Measure(graph, body.transform, clip.length);
			}
			finally
			{
				graph.Destroy();
				UnityEngine.Object.DestroyImmediate(body);
			}
		}

		private static RootTrack Measure(PlayableGraph graph, Transform body, float length)
		{
			int frames = Mathf.Max(1, Mathf.RoundToInt(length * SampleRate));
			List<Vector2> positions = new List<Vector2> { Vector2.zero };
			List<float> yaws = new List<float> { 0f };

			for (int frame = 1; frame <= frames; frame++)
			{
				float previous = body.eulerAngles.y;
				graph.Evaluate(length / frames);
				positions.Add(new Vector2(body.position.x, body.position.z));
				yaws.Add(yaws[frame - 1] + Mathf.DeltaAngle(previous, body.eulerAngles.y));
			}

			Vector2 travel = positions[frames];
			float yaw = yaws[frames];
			AnimationCurve travelProgress = new AnimationCurve();
			AnimationCurve yawProgress = new AnimationCurve();

			for (int frame = 0; frame <= frames; frame++)
			{
				float time = (float)frame / frames;
				travelProgress.AddKey(time, travel.magnitude > SmallestTravel ? Vector2.Dot(positions[frame], travel) / travel.sqrMagnitude : time);
				yawProgress.AddKey(time, Mathf.Abs(yaw) > SmallestYaw ? yaws[frame] / yaw : time);
			}

			return new RootTrack(length, travel, yaw, travelProgress, yawProgress);
		}
	}
}
