using System;
using DynamicWeatherSystem;
using LifeSim.Application.Session;
using LifeSim.Gameplay.World.Weather;
using LifeSim.Presentation.Audio;
using LifeSim.Presentation.Housing;
using RD.DependencyInjection;
using UnityEngine;
using UnityEngine.Audio;

namespace LifeSim.Presentation.Weather
{
	[DisallowMultipleComponent]
	public sealed class WeatherView : MonoBehaviour
	{
		private const float RoofHeight = 3.5f;
		private const float OpenHouseHeight = 20f;
		private const int IgnoreRaycastLayer = 2;

		[SerializeField] private WeatherManager _manager;
		[SerializeField] private AudioMixer _mixer;
		[SerializeField] private WeatherStateData[] _states;
		[SerializeField, Min(0f)] private float _transitionSeconds = 20f;

		private GameSession _session;
		private HomeBuilding _home;
		private BoxCollider _shelter;
		private WeatherKind? _shown;

		public WeatherKind? Shown => _shown;

		public void Configure(WeatherManager manager, AudioMixer mixer, WeatherStateData[] states)
		{
			_manager = manager;
			_mixer = mixer;
			_states = states;
		}

		[Inject]
		public void Construct(GameSession session, HomeBuilding home)
		{
			_session = session;
			_home = home;
		}

		private void Start()
		{
			if (_manager == null || _mixer == null || _states == null || _states.Length != Enum.GetValues(typeof(WeatherKind)).Length)
			{
				throw new InvalidOperationException("WeatherView is missing references; run LifeSim/World/Configure Willowbrook Weather.");
			}

			RouteAudio();
			BuildShelter();
		}

		private void LateUpdate()
		{
			if (_session == null || _session.IsDisposed)
			{
				return;
			}

			FitShelter();
			WeatherKind kind = _session.Weather.At(_session.Clock.Tick);

			if (kind == _shown)
			{
				return;
			}

			_manager.SetWeather(_states[(int)kind], _shown.HasValue ? _transitionSeconds : 0f);
			_shown = kind;
		}

		private void RouteAudio()
		{
			AudioMixerGroup group = AudioMixerBuses.FindGroup(_mixer, AudioBus.Ambience);

			foreach (AudioSource source in _manager.GetModule<AudioModule>().Sources)
			{
				source.outputAudioMixerGroup = group;
			}

			_manager.GetModule<LightningModule>().ThunderSource.outputAudioMixerGroup = group;
		}

		private void BuildShelter()
		{
			GameObject shelter = new GameObject("Rain Shelter")
			{
				layer = IgnoreRaycastLayer
			};
			shelter.transform.SetParent(transform, false);
			_shelter = shelter.AddComponent<BoxCollider>();
			_shelter.isTrigger = true;
			FitShelter();

			ParticleSystem.TriggerModule trigger = _manager.GetModule<RainModule>().Particles.trigger;
			trigger.enabled = true;
			trigger.inside = ParticleSystemOverlapAction.Kill;
			trigger.outside = ParticleSystemOverlapAction.Ignore;
			trigger.enter = ParticleSystemOverlapAction.Ignore;
			trigger.exit = ParticleSystemOverlapAction.Ignore;
			trigger.AddCollider(_shelter);
		}

		private void FitShelter()
		{
			Rect footprint = _home.Cutaway.Footprint;
			Transform home = _home.transform;
			float height = _home.Cutaway.ShowsInterior ? OpenHouseHeight : RoofHeight;
			_shelter.transform.SetPositionAndRotation(home.TransformPoint(new Vector3(footprint.center.x, height * 0.5f, footprint.center.y)), home.rotation);
			_shelter.size = new Vector3(footprint.width, height, footprint.height);
		}
	}
}
