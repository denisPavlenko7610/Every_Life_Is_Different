using System;
using System.Collections.Generic;
using LifeSim.Presentation.Animation;
using UnityEngine;

namespace LifeSim.Editor.Animation
{
	public readonly struct HandTarget
	{
		public readonly Vector3 Wrist;
		public readonly Vector3 Fingers;
		public readonly Vector3 Palm;
		public readonly float Stretch;
		public readonly float Flutter;

		public HandTarget(Vector3 wrist, Vector3 fingers, Vector3 palm, float stretch, float flutter = 0f)
		{
			Wrist = wrist;
			Fingers = fingers;
			Palm = palm;
			Stretch = stretch;
			Flutter = flutter;
		}
	}

	public readonly struct HandWorkFrame
	{
		public readonly HandTarget Left;
		public readonly HandTarget Right;

		public HandWorkFrame(HandTarget left, HandTarget right)
		{
			Left = left;
			Right = right;
		}
	}

	public sealed class HandWorkMotion
	{
		public HandWorkMotion(string key, string baseKey, float seconds, float lean, float nod, Func<float, Vector3, HandWorkFrame> frameAt)
		{
			Key = key;
			BaseKey = baseKey;
			Seconds = seconds;
			Lean = lean;
			Nod = nod;
			FrameAt = frameAt;
		}

		public string Key { get; }

		public string BaseKey { get; }

		public float Seconds { get; }

		public float Lean { get; }

		public float Nod { get; }

		public Func<float, Vector3, HandWorkFrame> FrameAt { get; }
	}

	public static class HandWorkMotions
	{
		private const string SitKey = "sit_loop";
		private const float FullTurn = Mathf.PI * 2f;

		public static readonly IReadOnlyList<HandWorkMotion> All = new[]
		{
			new HandWorkMotion("cook", CharacterClipPlayer.IdleKey, 8f, 26f, 40f, Cook),
			new HandWorkMotion("wash", CharacterClipPlayer.IdleKey, 6f, 36f, 46f, Wash),
			new HandWorkMotion("type", SitKey, 8f, 24f, 14f, Type),
			new HandWorkMotion("eat", SitKey, 8f, 8f, 12f, Eat),
			new HandWorkMotion("read", SitKey, 10f, 0f, 30f, Read),
			new HandWorkMotion("wave", CharacterClipPlayer.IdleKey, 3f, 0f, 0f, Wave),
			new HandWorkMotion("listen", CharacterClipPlayer.IdleKey, 6f, 3f, 6f, Listen),
			new HandWorkMotion("refuse", CharacterClipPlayer.IdleKey, 2.5f, -3f, 4f, Refuse)
		};

		private static HandWorkFrame Cook(float phase, Vector3 mouth)
		{
			const float chops = 14f;
			float effort = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(phase * FullTurn * 2f) * 2f + 1.4f));
			float chop = Mathf.Abs(Mathf.Sin(phase * FullTurn * chops * 0.5f)) * 0.06f * effort;
			float slide = Mathf.Sin(phase * FullTurn * 2f) * 0.03f;
			HandTarget left = new HandTarget(new Vector3(-0.1f + slide, 0.89f, 0.29f), new Vector3(0.45f, -0.3f, 0.85f), new Vector3(0.15f, -1f, 0f), -0.1f);
			HandTarget right = new HandTarget(new Vector3(0.14f + slide, 0.91f + chop, 0.29f), new Vector3(-0.25f, -0.15f, 0.95f), new Vector3(-0.85f, -0.5f, 0f), -0.8f);

			return new HandWorkFrame(left, right);
		}

		private static HandWorkFrame Wash(float phase, Vector3 mouth)
		{
			const float rubs = 7f;
			float rub = Mathf.Sin(phase * FullTurn * rubs);
			float roll = Mathf.Cos(phase * FullTurn * rubs);
			float turn = Mathf.Sin(phase * FullTurn) * 0.35f;
			HandTarget left = new HandTarget(new Vector3(-0.1f, 0.85f + roll * 0.012f, 0.3f + rub * 0.035f), new Vector3(0.6f, -0.25f, 0.8f), new Vector3(0.8f, turn, -0.6f), 0.35f);
			HandTarget right = new HandTarget(new Vector3(0.1f, 0.87f - roll * 0.012f, 0.3f - rub * 0.035f), new Vector3(-0.6f, -0.25f, 0.8f), new Vector3(-0.8f, -turn, -0.6f), 0.35f);

			return new HandWorkFrame(left, right);
		}

		private static HandWorkFrame Type(float phase, Vector3 mouth)
		{
			float left = Mathf.Sin(phase * FullTurn * 3f) * 0.025f;
			float right = Mathf.Sin(phase * FullTurn * 2f + 1f) * 0.03f;
			float bounce = Mathf.Sin(phase * FullTurn * 19f) * 0.004f;
			HandTarget leftHand = new HandTarget(new Vector3(-0.09f + left, 0.92f + bounce, 0.5f), new Vector3(0.12f, -0.18f, 1f), new Vector3(0f, -1f, -0.15f), 0.15f, 0.45f);
			HandTarget rightHand = new HandTarget(new Vector3(0.13f + right, 0.92f - bounce, 0.5f), new Vector3(-0.12f, -0.18f, 1f), new Vector3(0f, -1f, -0.15f), 0.15f, 0.45f);

			return new HandWorkFrame(leftHand, rightHand);
		}

		private static HandWorkFrame Eat(float phase, Vector3 mouth)
		{
			float bite = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(0.5f - Mathf.Cos(phase * FullTurn * 2f) * 0.9f));
			Vector3 lowered = new Vector3(0.15f, 0.87f, 0.4f);
			Vector3 raised = mouth + new Vector3(0.09f, -0.09f, 0.1f);
			Vector3 wrist = Vector3.Lerp(lowered, raised, bite) + Vector3.forward * (Mathf.Sin(bite * Mathf.PI) * 0.05f);
			Vector3 fingers = Vector3.Slerp(new Vector3(-0.35f, -0.15f, 0.9f), new Vector3(-0.75f, 0.55f, -0.35f), bite);
			Vector3 palm = Vector3.Slerp(new Vector3(-0.6f, -0.8f, 0f), new Vector3(-0.4f, -0.1f, -0.9f), bite);
			HandTarget left = new HandTarget(new Vector3(-0.17f, 0.85f, 0.41f), new Vector3(0.55f, -0.12f, 0.8f), new Vector3(0.1f, -1f, 0f), 0.1f);

			return new HandWorkFrame(left, new HandTarget(wrist, fingers, palm, -0.45f));
		}

		private static HandWorkFrame Wave(float phase, Vector3 mouth)
		{
			const float swings = 4f;
			float swing = Mathf.Sin(phase * FullTurn * swings);
			HandTarget right = new HandTarget(new Vector3(0.36f + swing * 0.05f, mouth.y - 0.06f, 0.2f), new Vector3(swing * 0.35f, 1f, 0.05f), Vector3.forward, 0.4f);

			return new HandWorkFrame(RestingLeft(), right);
		}

		private static HandWorkFrame Listen(float phase, Vector3 mouth)
		{
			float breath = Mathf.Sin(phase * FullTurn) * 0.006f;
			HandTarget left = new HandTarget(new Vector3(-0.09f, 1f + breath, 0.23f), new Vector3(0.95f, -0.2f, 0.15f), new Vector3(0f, -0.25f, -1f), 0f);
			HandTarget right = new HandTarget(new Vector3(0.1f, 1.02f + breath, 0.27f), new Vector3(-0.95f, -0.2f, 0.1f), new Vector3(0f, -0.25f, -1f), 0f);

			return new HandWorkFrame(left, right);
		}

		private static HandWorkFrame Refuse(float phase, Vector3 mouth)
		{
			float shake = Mathf.Sin(phase * FullTurn * 3f) * 0.045f;
			HandTarget left = new HandTarget(new Vector3(-0.17f - shake, 1.2f, 0.33f), new Vector3(0.1f, 1f, 0.15f), Vector3.forward, 0.45f);
			HandTarget right = new HandTarget(new Vector3(0.17f + shake, 1.2f, 0.33f), new Vector3(-0.1f, 1f, 0.15f), Vector3.forward, 0.45f);

			return new HandWorkFrame(left, right);
		}

		private static HandTarget RestingLeft()
		{
			return new HandTarget(new Vector3(-0.27f, 0.86f, 0.06f), new Vector3(0.05f, -1f, 0.15f), new Vector3(1f, 0f, 0f), 0f);
		}

		private static HandWorkFrame Read(float phase, Vector3 mouth)
		{
			const float turnStart = 0.55f;
			const float turnLength = 0.16f;
			float turn = Mathf.Clamp01((phase - turnStart) / turnLength);
			float reach = Mathf.Sin(turn * Mathf.PI);
			float sway = Mathf.Sin(phase * FullTurn) * 0.008f;
			Vector3 hold = mouth + new Vector3(0f, -0.36f + sway, 0.24f);
			HandTarget left = new HandTarget(hold + new Vector3(-0.13f, 0f, 0f), new Vector3(0.35f, 0.55f, 0.6f), new Vector3(0.45f, 0.5f, -0.75f), 0.1f);
			HandTarget right = new HandTarget(hold + new Vector3(0.13f - reach * 0.15f, reach * 0.06f, -reach * 0.02f), new Vector3(-0.35f, 0.55f, 0.6f), new Vector3(-0.45f, 0.5f, -0.75f), 0.1f);

			return new HandWorkFrame(left, right);
		}
	}
}
