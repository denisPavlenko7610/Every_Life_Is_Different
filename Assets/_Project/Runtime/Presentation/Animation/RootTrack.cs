using System;
using UnityEngine;

namespace LifeSim.Presentation.Animation
{
	[Serializable]
	public sealed class RootTrack
	{
		private const float StillDistance = 0.02f;
		private const float StillDegrees = 2f;
		private const float ContactThreshold = 0.5f;

		[SerializeField] private float _start;
		[SerializeField] private float _length;
		[SerializeField] private Vector2 _travel;
		[SerializeField] private float _yaw;
		[SerializeField] private AnimationCurve _travelProgress = new AnimationCurve();
		[SerializeField] private AnimationCurve _yawProgress = new AnimationCurve();
		[SerializeField] private AnimationCurve _pathX = new AnimationCurve();
		[SerializeField] private AnimationCurve _pathZ = new AnimationCurve();
		[SerializeField] private AnimationCurve _leftContact = new AnimationCurve();
		[SerializeField] private AnimationCurve _rightContact = new AnimationCurve();

		public RootTrack()
		{
		}

		public RootTrack(float length, Vector2 travel, float yaw, AnimationCurve travelProgress, AnimationCurve yawProgress)
		{
			_length = length;
			_travel = travel;
			_yaw = yaw;
			_travelProgress = travelProgress;
			_yawProgress = yawProgress;
		}

		public RootTrack(float start, float length, Vector2 travel, float yaw, AnimationCurve travelProgress, AnimationCurve yawProgress,
			AnimationCurve pathX, AnimationCurve pathZ, AnimationCurve leftContact, AnimationCurve rightContact)
			: this(length, travel, yaw, travelProgress, yawProgress)
		{
			_start = start;
			_pathX = pathX;
			_pathZ = pathZ;
			_leftContact = leftContact;
			_rightContact = rightContact;
		}

		public float Start => _start;

		public float Length => _length;

		public Vector2 Travel => _travel;

		public float Yaw => _yaw;

		public float Speed => _length > 0f ? _travel.magnitude / _length : 0f;

		public Vector2 PathAt(float progress)
		{
			if (progress >= 1f)
			{
				return _travel;
			}

			return _pathX.length > 0 && _pathZ.length > 0
				? new Vector2(_pathX.Evaluate(progress), _pathZ.Evaluate(progress))
				: _travel * TravelAt(progress);
		}

		public bool IsFootDown(bool isRight, float clipSeconds)
		{
			AnimationCurve contact = isRight ? _rightContact : _leftContact;

			return contact.length == 0 || _length <= 0f || contact.Evaluate(Mathf.Clamp01((clipSeconds - _start) / _length)) > ContactThreshold;
		}

		public float TravelAt(float progress)
		{
			return _travel.magnitude > StillDistance ? Evaluate(_travelProgress, progress) : Eased(progress);
		}

		public float YawAt(float progress)
		{
			return Mathf.Abs(_yaw) > StillDegrees ? Evaluate(_yawProgress, progress) : Eased(progress);
		}

		public static float Eased(float progress)
		{
			return Mathf.SmoothStep(0f, 1f, progress);
		}

		private static float Evaluate(AnimationCurve curve, float progress)
		{
			return progress >= 1f ? 1f : Mathf.Clamp01(curve.Evaluate(progress));
		}
	}
}
