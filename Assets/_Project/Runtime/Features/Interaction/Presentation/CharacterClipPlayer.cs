using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace LifeSim.Interaction.Presentation
{
	[RequireComponent(typeof(Animator))]
	[DisallowMultipleComponent]
	public sealed class CharacterClipPlayer : MonoBehaviour
	{
		public const string IdleKey = "idle";
		public const string WalkKey = "walk";

		[SerializeField] private ClipEntry[] _entries;
		[SerializeField, Min(0.01f)] private float _crossfadeSeconds = 0.25f;
		[SerializeField, Min(0.1f)] private float _placementSharpness = 8f;

		private PlayableGraph _graph;
		private AnimationMixerPlayable _mixer;
		private AnimationClipPlayable[] _players;
		private float[] _weights;
		private int _target = -1;
		private Vector3 _defaultPosition;
		private Quaternion _defaultRotation;
		private Vector3 _targetPosition;
		private Quaternion _targetRotation;

		public string CurrentKey => _target >= 0 ? _entries[_target].Key : null;

		private void Awake()
		{
			_defaultPosition = transform.localPosition;
			_defaultRotation = transform.localRotation;
			_targetPosition = _defaultPosition;
			_targetRotation = _defaultRotation;

			if (_entries == null || _entries.Length == 0)
			{
				return;
			}

			Animator animator = GetComponent<Animator>();
			animator.runtimeAnimatorController = null;
			animator.applyRootMotion = false;

			_graph = PlayableGraph.Create(name + ".Clips");
			_graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
			_mixer = AnimationMixerPlayable.Create(_graph, _entries.Length);
			_players = new AnimationClipPlayable[_entries.Length];
			_weights = new float[_entries.Length];

			for (int index = 0; index < _entries.Length; index++)
			{
				_players[index] = AnimationClipPlayable.Create(_graph, _entries[index].Clip);
				_graph.Connect(_players[index], 0, _mixer, index);
				_mixer.SetInputWeight(index, 0f);
			}

			AnimationPlayableOutput output = AnimationPlayableOutput.Create(_graph, name + ".Output", animator);
			output.SetSourcePlayable(_mixer);
			_graph.Play();
			Play(IdleKey);
		}

		private void Update()
		{
			if (!_graph.IsValid())
			{
				return;
			}

			float deltaTime = Time.deltaTime;
			float step = deltaTime / _crossfadeSeconds;

			for (int index = 0; index < _players.Length; index++)
			{
				float goal = index == _target ? 1f : 0f;
				_weights[index] = Mathf.MoveTowards(_weights[index], goal, step);
				_mixer.SetInputWeight(index, _weights[index]);
				WrapTime(index);
			}

			float blend = 1f - Mathf.Exp(-_placementSharpness * deltaTime);
			transform.SetLocalPositionAndRotation(Vector3.Lerp(transform.localPosition, _targetPosition, blend), Quaternion.Slerp(transform.localRotation, _targetRotation, blend));
		}

		private void OnDestroy()
		{
			if (_graph.IsValid())
			{
				_graph.Destroy();
			}
		}

		public bool Play(string key)
		{
			if (_entries == null)
			{
				return false;
			}

			for (int index = 0; index < _entries.Length; index++)
			{
				if (_entries[index].Key != key)
				{
					continue;
				}

				if (_target != index && _players != null)
				{
					_players[index].SetTime(0d);
				}

				_target = index;
				ApplyPlacement(_entries[index]);

				return true;
			}

			Debug.LogWarning("No clip is mapped to key '" + key + "'.", this);

			return false;
		}

		private void ApplyPlacement(ClipEntry entry)
		{
			_targetPosition = entry.OverridePlacement ? entry.LocalPosition : _defaultPosition;
			_targetRotation = entry.OverridePlacement ? Quaternion.Euler(entry.LocalEuler) : _defaultRotation;
		}

		private void WrapTime(int index)
		{
			float length = _entries[index].Clip.length;

			if (length <= 0f)
			{
				return;
			}

			double time = _players[index].GetTime();

			if (time > length)
			{
				_players[index].SetTime(time % length);
			}
		}

		[Serializable]
		public struct ClipEntry
		{
			public string Key;
			public AnimationClip Clip;
			public bool OverridePlacement;
			public Vector3 LocalPosition;
			public Vector3 LocalEuler;
		}
	}
}
