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
		public const string JogKey = "jog";
		public const float DefaultFade = 0.25f;

		[SerializeField] private CharacterClipSet _set;
		[SerializeField, Min(0.1f)] private float _placementSharpness = 8f;

		private PlayableGraph _graph;
		private AnimationMixerPlayable _mixer;
		private AnimationClipPlayable[] _players;
		private float[] _weights;
		private int _target = -1;
		private int _next = -1;
		private float _timeScale = 1f;
		private float _fadeSeconds = DefaultFade;
		private Vector3 _defaultPosition;
		private Vector3 _targetPosition;

		public string CurrentKey => _target >= 0 ? _set.Entries[_target].Key : null;

		public float TimeScale => _timeScale;

		private void Awake()
		{
			_defaultPosition = transform.localPosition;
			_targetPosition = _defaultPosition;

			if (_set == null || _set.Entries.Count == 0)
			{
				return;
			}

			Animator animator = GetComponent<Animator>();
			animator.runtimeAnimatorController = null;
			animator.applyRootMotion = false;

			int count = _set.Entries.Count;
			_graph = PlayableGraph.Create(name + ".Clips");
			_graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
			_mixer = AnimationMixerPlayable.Create(_graph, count);
			_players = new AnimationClipPlayable[count];
			_weights = new float[count];

			for (int index = 0; index < count; index++)
			{
				_players[index] = AnimationClipPlayable.Create(_graph, _set.Entries[index].Clip);
				_graph.Connect(_players[index], 0, _mixer, index);
				_mixer.SetInputWeight(index, 0f);
			}

			AnimationPlayableOutput output = AnimationPlayableOutput.Create(_graph, name + ".Output", animator);
			output.SetSourcePlayable(_mixer);
			_graph.Play();
			Play(IdleKey);

			if (_target >= 0)
			{
				_weights[_target] = 1f;
				_mixer.SetInputWeight(_target, 1f);
			}
		}

		private void Update()
		{
			if (!_graph.IsValid() || _timeScale <= 0f || _target < 0)
			{
				return;
			}

			float deltaTime = Time.deltaTime * _timeScale;
			ClipWeights.Advance(_weights, _target, deltaTime / _fadeSeconds);

			for (int index = 0; index < _players.Length; index++)
			{
				_mixer.SetInputWeight(index, _weights[index]);
				WrapTime(index);
			}

			AdvanceSequence();

			float blend = 1f - Mathf.Exp(-_placementSharpness * deltaTime);
			transform.localPosition = Vector3.Lerp(transform.localPosition, _targetPosition, blend);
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

		public void SetRate(float rate)
		{
			if (_target >= 0 && _players != null)
			{
				_players[_target].SetSpeed(rate);
			}
		}

		public bool Has(string key)
		{
			return IndexOf(key) >= 0;
		}

		public float LengthOf(string key)
		{
			int index = IndexOf(key);

			return index >= 0 && _set.Entries[index].Clip != null ? _set.Entries[index].Clip.length : 0f;
		}

		public RootTrack TrackOf(string key)
		{
			int index = IndexOf(key);

			return index >= 0 ? _set.Entries[index].Root : null;
		}

		public bool IsFootDown(bool isRight)
		{
			if (_weights == null)
			{
				return true;
			}

			float down = 0f;

			for (int index = 0; index < _weights.Length; index++)
			{
				RootTrack track = _set.Entries[index].Root;

				if (_weights[index] > 0f && (track == null || track.IsFootDown(isRight, (float)_players[index].GetTime())))
				{
					down += _weights[index];
				}
			}

			return down > 0.5f;
		}

		public bool Play(string key, float fadeSeconds = DefaultFade)
		{
			_next = -1;

			return Select(key, fadeSeconds);
		}

		public bool PlayThen(string key, string nextKey)
		{
			int next = IndexOf(nextKey);

			if (!Select(key, DefaultFade))
			{
				return Play(nextKey);
			}

			_next = next;

			return true;
		}

		private bool Select(string key, float fadeSeconds)
		{
			int index = IndexOf(key);

			if (index < 0)
			{
				Debug.LogWarning("No clip is mapped to key '" + key + "'.", this);

				return false;
			}

			_fadeSeconds = Mathf.Max(Mathf.Epsilon, fadeSeconds);

			if (_target != index && _players != null)
			{
				_players[index].SetTime(_set.Entries[index].Root?.Start ?? 0f);
				_players[index].SetSpeed(1d);
			}

			_target = index;
			_targetPosition = _defaultPosition + _set.Entries[index].Offset;

			return true;
		}

		private int IndexOf(string key)
		{
			return _set == null ? -1 : _set.IndexOf(key);
		}

		private void AdvanceSequence()
		{
			if (_next < 0 || _set.Entries[_target].Clip.isLooping)
			{
				return;
			}

			if (_players[_target].GetTime() < _set.Entries[_target].Clip.length)
			{
				return;
			}

			Play(_set.Entries[_next].Key);
		}

		private void WrapTime(int index)
		{
			AnimationClip clip = _set.Entries[index].Clip;
			float length = clip.length;

			if (length <= 0f || !clip.isLooping)
			{
				return;
			}

			double time = _players[index].GetTime();

			if (time > length)
			{
				_players[index].SetTime(time % length);
			}
		}
	}
}
