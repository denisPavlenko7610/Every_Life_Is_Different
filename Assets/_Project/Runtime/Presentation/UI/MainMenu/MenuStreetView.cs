using System;
using LifeSim.Presentation.Animation;
using LifeSim.Presentation.UI.Settings;
using RD.DependencyInjection;
using UnityEngine;

namespace LifeSim.Presentation.UI.MainMenu
{
	[DisallowMultipleComponent]
	public sealed class MenuStreetView : MonoBehaviour
	{
		private const float FirstGestureSeconds = 2f;
		private const float GestureStaggerSeconds = 3.5f;
		private const float GestureIntervalSeconds = 11f;
		private const float SwayYawDegrees = 0.7f;
		private const float SwayPitchDegrees = 0.25f;
		private const float SwayPeriodSeconds = 24f;

		private static readonly string[] Gestures = { "idle_look", "idle_shift" };

		[SerializeField] private Camera _camera;
		[SerializeField] private CharacterClipPlayer[] _people;

		private GameSettings _settings;
		private Quaternion _restRotation;
		private float[] _nextGestures;
		private int _gestureTurn;

		public Transform Hero => _people[0].transform;

		public void Configure(Camera streetCamera, CharacterClipPlayer[] people)
		{
			_camera = streetCamera;
			_people = people;
		}

		[Inject]
		public void Construct(GameSettings settings)
		{
			_settings = settings;
		}

		private void Start()
		{
			if (_camera == null || _people == null || _people.Length == 0 || _settings == null)
			{
				throw new InvalidOperationException("MenuStreetView is missing references; run LifeSim/World/Build Main Menu Street.");
			}

			_restRotation = _camera.transform.localRotation;
			_nextGestures = new float[_people.Length];

			for (int index = 0; index < _people.Length; index++)
			{
				_nextGestures[index] = Time.time + FirstGestureSeconds + index * GestureStaggerSeconds;
			}
		}

		private void Update()
		{
			for (int index = 0; index < _people.Length; index++)
			{
				if (Time.time < _nextGestures[index])
				{
					continue;
				}

				_nextGestures[index] = Time.time + GestureIntervalSeconds;
				_people[index].PlayThen(Gestures[_gestureTurn % Gestures.Length], CharacterClipPlayer.IdleKey);
				_gestureTurn++;
			}

			float angle = _settings.ReducedMotion ? 0f : Time.timeSinceLevelLoad / SwayPeriodSeconds * Mathf.PI * 2f;
			Quaternion sway = Quaternion.Euler(Mathf.Sin(angle * 2f) * SwayPitchDegrees, Mathf.Sin(angle) * SwayYawDegrees, 0f);
			_camera.transform.localRotation = _restRotation * sway;
		}
	}
}
