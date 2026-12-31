using System.Collections.Generic;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.Navigation;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	[DisallowMultipleComponent]
	public sealed class SeatSlide : MonoBehaviour
	{
		private const float PullDistance = 0.4f;
		private const float LongestPull = 0.56f;
		private const float ShortestPull = 0.33f;
		private const float RestAtTable = 0.12f;
		private const float WallGap = 0.02f;
		private const float ReturnSpeed = 0.7f;
		private const float ProbeShrink = 0.9f;

		private readonly List<Transform> _parts = new List<Transform>();
		private readonly List<Vector3> _places = new List<Vector3>();
		private float _offset;
		private bool _isReturning;
		private float _timeScale = 1f;

		public static bool TryUse(InteractionPoint point, out SeatSlide slide, out SeatPull pull)
		{
			slide = null;
			pull = default;

			if (!point.TryGetComponent(out HomeFurniture furniture))
			{
				return false;
			}

			HomeFurniture seat = furniture.Seat != null ? furniture.Seat : furniture;
			Vector3 local = seat.transform.InverseTransformPoint(point.ApproachPosition);

			if (Mathf.Abs(local.x) <= Mathf.Abs(local.z) || !seat.TryGetComponent(out BoxCollider body))
			{
				return false;
			}

			float room = RoomBehind(seat.transform, body);

			if (room < ShortestPull)
			{
				return false;
			}

			slide = seat.TryGetComponent(out SeatSlide existing) ? existing : seat.gameObject.AddComponent<SeatSlide>();
			pull = new SeatPull(Mathf.Min(room, PullDistance), furniture.Seat != null ? 0f : RestAtTable, room);

			return true;
		}

		public void Show(float offset, float timeScale)
		{
			_isReturning = false;
			_timeScale = timeScale;
			Apply(offset);
		}

		public void Return()
		{
			_isReturning = true;
		}

		private void Awake()
		{
			foreach (Transform part in transform)
			{
				if (part.GetComponentInChildren<Renderer>(true) != null)
				{
					_parts.Add(part);
					_places.Add(part.localPosition);
				}
			}
		}

		private void Update()
		{
			if (_isReturning && _offset > 0f)
			{
				Apply(Mathf.MoveTowards(_offset, 0f, ReturnSpeed * Time.deltaTime * _timeScale));
			}
		}

		private void Apply(float offset)
		{
			_offset = offset;

			for (int index = 0; index < _parts.Count; index++)
			{
				if (_parts[index] != null)
				{
					_parts[index].localPosition = _places[index] + Vector3.back * offset;
				}
			}
		}

		private static float RoomBehind(Transform seat, BoxCollider body)
		{
			Vector3 center = seat.TransformPoint(body.center);
			RaycastHit[] hits = Physics.BoxCastAll(center, body.size * (0.5f * ProbeShrink), -seat.forward, seat.rotation, LongestPull + WallGap,
				Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
			float room = LongestPull;

			foreach (RaycastHit hit in hits)
			{
				if (hit.collider.transform.IsChildOf(seat) || hit.collider.GetComponentInParent<CharacterMover>() != null || hit.distance <= 0f)
				{
					continue;
				}

				room = Mathf.Min(room, hit.distance - WallGap - body.size.z * 0.5f * (1f - ProbeShrink));
			}

			return room;
		}
	}
}
