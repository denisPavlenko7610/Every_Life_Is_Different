using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace LifeSim.Presentation.Animation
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
		private int _next = -1;
		private float _timeScale = 1f;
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
			if (!_graph.IsValid() || _timeScale <= 0f)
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

			AdvanceSequence();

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

		public void SetTimeScale(float scale)
		{
			_timeScale = scale;

			if (_graph.IsValid())
			{
				_mixer.SetSpeed(scale);
			}
		}

		public bool Has(string key)
		{
			return IndexOf(key) >= 0;
		}

		public float LengthOf(string key)
		{
			int index = IndexOf(key);

			return index >= 0 && _entries[index].Clip != null ? _entries[index].Clip.length : 0f;
		}

		public bool Play(string key)
		{
			_next = -1;

			return Select(key);
		}

		public bool PlayThen(string key, string nextKey)
		{
			int next = IndexOf(nextKey);

			if (!Select(key))
			{
				return Play(nextKey);
			}

			_next = next;

			return true;
		}

		private bool Select(string key)
		{
			int index = IndexOf(key);

			if (index < 0)
			{
				Debug.LogWarning("No clip is mapped to key '" + key + "'.", this);

				return false;
			}

			if (_target != index && _players != null)
			{
				_players[index].SetTime(0d);
			}

			_target = index;
			ApplyPlacement(_entries[index]);

			return true;
		}

		private int IndexOf(string key)
		{
			if (_entries == null)
			{
				return -1;
			}

			for (int index = 0; index < _entries.Length; index++)
			{
				if (_entries[index].Key == key)
				{
					return index;
				}
			}

			return -1;
		}

		private void AdvanceSequence()
		{
			if (_next < 0 || _target < 0 || _entries[_target].Clip.isLooping)
			{
				return;
			}

			if (_players[_target].GetTime() < _entries[_target].Clip.length)
			{
				return;
			}

			int next = _next;
			_next = -1;
			_players[next].SetTime(0d);
			_target = next;
			ApplyPlacement(_entries[next]);
		}

		private void ApplyPlacement(ClipEntry entry)
		{
			_targetPosition = entry.OverridePlacement ? entry.LocalPosition : _defaultPosition;
			_targetRotation = entry.OverridePlacement ? Quaternion.Euler(entry.LocalEuler) : _defaultRotation;
		}

		private void WrapTime(int index)
		{
			float length = _entries[index].Clip.length;

			if (length <= 0f || !_entries[index].Clip.isLooping)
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
