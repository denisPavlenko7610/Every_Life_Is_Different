using System.Collections.Generic;
using LifeSim.Presentation.Characters;
using UnityEngine;
using RD.DependencyInjection;

namespace LifeSim.Presentation.Audio
{
	[RequireComponent(typeof(Collider), typeof(Rigidbody))]
	[DisallowMultipleComponent]
	public sealed class AmbienceZone : MonoBehaviour
	{
		public const string SensorLayer = "Ignore Raycast";

		[SerializeField] private string _zoneId;
		[SerializeField] private string _listenerActorId = "actor.a";
		[SerializeField] private AudioClipDefinition _ambience;

		private readonly HashSet<Collider> _occupants = new HashSet<Collider>();
		private AudioLoopRegistry _loops;
		private string _ownerId;

		[Inject]
		public void Construct(AudioLoopRegistry loops)
		{
			_loops = loops;
			_ownerId = string.IsNullOrWhiteSpace(_zoneId) ? null : "ambience." + _zoneId.Trim();
		}

		private void OnTriggerEnter(Collider other)
		{
			if (_ambience == null || !_ambience.TryValidate(out _) || _ambience.Bus != AudioBus.Ambience || !_ambience.Cue.Loop
				|| _loops == null || string.IsNullOrEmpty(_ownerId))
			{
				return;
			}

			CharacterView character = other.GetComponentInParent<CharacterView>();

			if (character == null || character.ActorId != _listenerActorId || !_occupants.Add(other))
			{
				return;
			}

			if (_occupants.Count == 1)
			{
				_loops.TryStart(_ownerId, _ambience.Cue, transform.position);
			}
		}

		private void OnTriggerExit(Collider other)
		{
			CharacterView character = other.GetComponentInParent<CharacterView>();

			if (character == null || character.ActorId != _listenerActorId || !_occupants.Remove(other))
			{
				return;
			}

			if (_occupants.Count == 0 && _loops != null && _ambience != null && _ambience.Cue != null)
			{
				_loops.Stop(_ownerId, _ambience.Cue.FadeOutSeconds);
			}
		}

		private void OnDisable()
		{
			_occupants.Clear();
			_loops?.Stop(_ownerId);
		}

		private void Reset()
		{
			gameObject.layer = LayerMask.NameToLayer(SensorLayer);
			GetComponent<Collider>().isTrigger = true;
			Rigidbody body = GetComponent<Rigidbody>();
			body.isKinematic = true;
			body.useGravity = false;
		}

		private void OnValidate()
		{
			_zoneId = _zoneId?.Trim();
			_listenerActorId = _listenerActorId?.Trim();
		}
	}
}