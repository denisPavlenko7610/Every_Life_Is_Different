using UnityEngine;

namespace LifeSim.Presentation.Animation
{
	[RequireComponent(typeof(Animator), typeof(CharacterClipPlayer))]
	[DisallowMultipleComponent]
	public sealed class FootPlanter : MonoBehaviour
	{
		private const float LongestDrift = 0.09f;
		private const float WidestTwist = 28f;
		private const float StepSeconds = 0.26f;
		private const float HighestStep = 0.06f;
		private const float AnkleHeight = 0.09f;
		private const float FastestPlantedTime = 3f;
		private const float JumpDistance = 0.7f;
		private const float SmallestShift = 0.0005f;

		private readonly Foot _left = new Foot();
		private readonly Foot _right = new Foot();
		private CharacterClipPlayer _clips;
		private Renderer[] _renderers;
		private Transform _body;
		private Vector3 _lastBody;
		private FootRule? _rule;

		public void Attach(Transform body)
		{
			_body = body;
			_clips = GetComponent<CharacterClipPlayer>();
			_renderers = GetComponentsInChildren<Renderer>(true);
			Animator animator = GetComponent<Animator>();
			_left.Find(animator, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes);
			_right.Find(animator, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes);
			_lastBody = body.position;
			enabled = _left.IsComplete && _right.IsComplete;
		}

		public void Follow(FootRule? rule)
		{
			_rule = rule;
		}

		private void LateUpdate()
		{
			if (_body == null)
			{
				return;
			}

			Vector3 body = _body.position;
			bool isJump = Vector3.Distance(body, _lastBody) > JumpDistance;
			_lastBody = body;

			if (isJump || !IsSeen())
			{
				_left.Forget();
				_right.Forget();

				if (!isJump)
				{
					return;
				}
			}

			float seconds = Time.deltaTime * _clips.TimeScale;
			FootRule rule = _rule ?? FootRule.Standing(body.y);
			bool plants = rule.Plants && _clips.TimeScale <= FastestPlantedTime;
			Place(_left, _right, false, rule, plants, seconds);
			Place(_right, _left, true, rule, plants, seconds);
		}

		private bool IsSeen()
		{
			foreach (Renderer part in _renderers)
			{
				if (part != null && part.isVisible)
				{
					return true;
				}
			}

			return false;
		}

		private void Place(Foot foot, Foot other, bool isRight, FootRule rule, bool plants, float seconds)
		{
			Vector3 ankle = foot.Ankle.position;
			Vector3 toe = foot.Toe.position;
			Vector3 shift = rule.FollowsFloor ? Vector3.up * (rule.Floor - _body.position.y) : Vector3.zero;

			if (rule.HasReach)
			{
				Vector3 forward = rule.Seat.rotation * Vector3.forward;
				float excess = Vector3.Dot(toe - rule.Seat.position, forward) - rule.Reach;
				shift -= forward * Mathf.Max(0f, excess);
			}

			ankle += shift;
			toe += shift;
			float yaw = YawOf(toe - ankle);
			bool isDown = plants && (rule.StaysPut || _clips.IsFootDown(isRight));

			if (seconds > 0f)
			{
				foot.Advance(toe, yaw, isDown, !other.IsStepping, rule.StaysPut, seconds);
			}

			Quaternion twist = Quaternion.Euler(0f, foot.Twist, 0f);
			Vector3 placedToe = toe + foot.Offset;
			placedToe.y += foot.Lift;
			Vector3 placedAnkle = placedToe + twist * (ankle - toe);
			float lift = Mathf.Max(0f, rule.Lowest - placedToe.y, rule.Lowest + AnkleHeight - placedAnkle.y);
			placedAnkle.y += lift;

			if ((placedAnkle - foot.Ankle.position).sqrMagnitude > SmallestShift * SmallestShift || foot.Twist != 0f)
			{
				LegSolver.Solve(foot.Upper, foot.Lower, foot.Ankle, placedAnkle, twist * foot.Ankle.rotation, _body.forward);
			}
		}

		private static float YawOf(Vector3 direction)
		{
			return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
		}

		private sealed class Foot
		{
			private bool _isPlanted;
			private Vector3 _spot;
			private float _yaw;
			private float _released = StepSeconds;
			private Vector3 _releasedOffset;
			private float _releasedTwist;

			public Transform Upper { get; private set; }

			public Transform Lower { get; private set; }

			public Transform Ankle { get; private set; }

			public Transform Toe { get; private set; }

			public Vector3 Offset { get; private set; }

			public float Twist { get; private set; }

			public bool IsStepping { get; private set; }

			public float Lift { get; private set; }

			public bool IsComplete => Upper != null && Lower != null && Ankle != null && Toe != null;

			public void Find(Animator animator, HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones ankle, HumanBodyBones toe)
			{
				Upper = animator.GetBoneTransform(upper);
				Lower = animator.GetBoneTransform(lower);
				Ankle = animator.GetBoneTransform(ankle);
				Toe = animator.GetBoneTransform(toe);
			}

			public void Forget()
			{
				_isPlanted = false;
				IsStepping = false;
				_released = StepSeconds;
				Offset = Vector3.zero;
				Twist = 0f;
				Lift = 0f;
			}

			public void Advance(Vector3 toe, float yaw, bool isDown, bool mayStep, bool staysPut, float seconds)
			{
				if (!isDown)
				{
					if (_isPlanted)
					{
						Release();
					}

					IsStepping = false;
				}
				else if (!_isPlanted && (!IsStepping || _released >= StepSeconds))
				{
					_isPlanted = true;
					IsStepping = false;
					Lift = 0f;
					_spot = toe + Offset;
					_yaw = yaw + Twist;
				}

				if (_isPlanted)
				{
					Vector3 offset = _spot - toe;
					Offset = new Vector3(offset.x, 0f, offset.z);
					Twist = Mathf.DeltaAngle(yaw, _yaw);
					bool isStretched = Offset.magnitude > LongestDrift || Mathf.Abs(Twist) > WidestTwist;
					bool isTorn = Offset.magnitude > LongestDrift * 2.5f || Mathf.Abs(Twist) > WidestTwist * 2f;

					if (!staysPut && (isStretched && mayStep || isTorn))
					{
						Release();
						IsStepping = true;
					}

					return;
				}

				_released = Mathf.Min(StepSeconds, _released + seconds);
				float progress = _released / StepSeconds;
				float kept = 1f - Mathf.SmoothStep(0f, 1f, progress);
				Offset = _releasedOffset * kept;
				Twist = _releasedTwist * kept;
				Lift = IsStepping ? HighestStep * Mathf.Sin(Mathf.PI * progress) : 0f;
			}

			private void Release()
			{
				_isPlanted = false;
				_released = 0f;
				_releasedOffset = Offset;
				_releasedTwist = Twist;
			}
		}
	}
}
