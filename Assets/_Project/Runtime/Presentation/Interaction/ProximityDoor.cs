using System.Collections.Generic;
using LifeSim.Presentation.Characters;
using UnityEngine;

namespace LifeSim.Presentation.Interaction
{
	[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
	[DisallowMultipleComponent]
	public sealed class ProximityDoor : MonoBehaviour
	{
		private const float OpenAngle = 95f;
		private const float DegreesPerSecond = 260f;

		[SerializeField] private Transform _hinge;

		private readonly HashSet<CharacterView> _visitors = new HashSet<CharacterView>();
		private float _angle;

		public bool IsOpen => _angle >= OpenAngle;

		public void Configure(Transform hinge)
		{
			_hinge = hinge;
		}

		private void OnTriggerEnter(Collider other)
		{
			if (other.TryGetComponent(out CharacterView visitor))
			{
				_visitors.Add(visitor);
			}
		}

		private void OnTriggerExit(Collider other)
		{
			if (other.TryGetComponent(out CharacterView visitor))
			{
				_visitors.Remove(visitor);
			}
		}

		private void Update()
		{
			_visitors.RemoveWhere(IsGone);
			float target = _visitors.Count > 0 ? OpenAngle : 0f;

			if (Mathf.Approximately(_angle, target))
			{
				return;
			}

			_angle = Mathf.MoveTowards(_angle, target, DegreesPerSecond * Time.deltaTime);
			_hinge.localRotation = Quaternion.Euler(0f, _angle, 0f);
		}

		private static bool IsGone(CharacterView visitor)
		{
			return visitor == null || !visitor.isActiveAndEnabled;
		}
	}
}
