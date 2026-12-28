using System;
using System.Collections.Generic;
using DynamicWeatherSystem;
using LifeSim.Application.Session;
using LifeSim.Presentation.Housing;
using RD.DependencyInjection;
using UnityEngine;

namespace LifeSim.Presentation.Lighting
{
	[DisallowMultipleComponent]
	public sealed class DayLightView : MonoBehaviour
	{
		private const float DayGlow = 0.25f;
		private const float NightGlow = 1.8f;
		private const float HomeLightHeight = 2.6f;
		private const float HomeLightReach = 0.9f;

		private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

		[SerializeField] private LightModule _weatherLight;
		[SerializeField] private Camera _camera;
		[SerializeField] private Material _lampGlow;
		[SerializeField] private Material _lampLit;
		[SerializeField] private Material[] _windowDays;
		[SerializeField] private Material[] _windowNights;
		[SerializeField] private Light[] _lamps;
		[SerializeField] private float[] _lampIntensities;

		private readonly Dictionary<Material, Material> _replacements = new Dictionary<Material, Material>();

		private GameSession _session;
		private HomeBuilding _home;
		private HomeConstruction _construction;
		private Material _runtimeGlow;
		private Material[] _runtimeWindows;
		private Light _homeLight;
		private HomeLamp[] _homeLamps = Array.Empty<HomeLamp>();
		private Color _glowEmission;
		private bool _materialsStale = true;
		private int? _shownMinute;

		public float LampStrength { get; private set; }

		public Material LampSource => _lampGlow;

		public void Configure(LightModule weatherLight, Camera viewCamera, Material lampGlow, Material lampLit, Material[] windowDays, Material[] windowNights,
			Light[] lamps, float[] lampIntensities)
		{
			_weatherLight = weatherLight;
			_camera = viewCamera;
			_lampGlow = lampGlow;
			_lampLit = lampLit;
			_windowDays = windowDays;
			_windowNights = windowNights;
			_lamps = lamps;
			_lampIntensities = lampIntensities;
		}

		[Inject]
		public void Construct(GameSession session, HomeBuilding home, HomeConstruction construction)
		{
			_session = session;
			_home = home;
			_construction = construction;
		}

		private void Start()
		{
			if (_weatherLight == null || _camera == null || _lampGlow == null || _lampLit == null || _windowDays == null || _windowNights == null || _windowDays.Length != _windowNights.Length || _lamps == null
				|| _lampIntensities == null || _lamps.Length != _lampIntensities.Length)
			{
				throw new InvalidOperationException("DayLightView is missing references; run LifeSim/World/Configure Willowbrook Day Light.");
			}

			_runtimeGlow = new Material(_lampLit);
			_glowEmission = _lampLit.GetColor(EmissionColor);
			_replacements.Add(_lampGlow, _runtimeGlow);
			_runtimeWindows = new Material[_windowDays.Length];

			for (int index = 0; index < _windowDays.Length; index++)
			{
				_runtimeWindows[index] = new Material(_windowNights[index]);
				_replacements.Add(_windowDays[index], _runtimeWindows[index]);
			}

			_homeLight = CreateHomeLight();
			_construction.Changed += OnHomeChanged;
		}

		private void OnDestroy()
		{
			if (_construction != null)
			{
				_construction.Changed -= OnHomeChanged;
			}

			Destroy(_runtimeGlow);

			if (_runtimeWindows == null)
			{
				return;
			}

			foreach (Material window in _runtimeWindows)
			{
				Destroy(window);
			}
		}

		private void LateUpdate()
		{
			if (_session == null || _session.IsDisposed)
			{
				return;
			}

			if (_materialsStale)
			{
				ReplaceMaterials();
				FitHomeLight();
				_homeLamps = _home.GetComponentsInChildren<HomeLamp>();
				ShowHomeLamps();
				_materialsStale = false;
			}

			int minute = _session.Clock.Now.MinuteOfDay;

			if (minute != _shownMinute)
			{
				Show(DayLightRules.At(minute));
				ShowHomeLamps();
				_shownMinute = minute;
			}

			if (RenderSettings.fog)
			{
				RenderSettings.fogColor = _camera.backgroundColor;
			}
		}

		private void Show(in DayLight light)
		{
			LampStrength = light.Lamps;
			_weatherLight.SetMultipliers(light.SunColor, light.SunIntensity, Color.white);
			_weatherLight.DirectionalLight.transform.rotation = Quaternion.Euler(light.SunPitch, light.SunYaw, 0f);
			RenderSettings.ambientSkyColor = light.AmbientSky;
			RenderSettings.ambientEquatorColor = light.AmbientEquator;
			RenderSettings.ambientGroundColor = light.AmbientGround;
			_camera.backgroundColor = light.Sky;
			DynamicGI.UpdateEnvironment();
			ShowLamps(light.Lamps);
		}

		private void ShowLamps(float strength)
		{
			bool lit = strength > DayLightRules.LitThreshold;

			for (int index = 0; index < _lamps.Length; index++)
			{
				_lamps[index].enabled = lit;
				_lamps[index].intensity = _lampIntensities[index] * strength;
			}

			_homeLight.color = DayLightRules.HomeLightColor(strength);
			_runtimeGlow.SetColor(EmissionColor, _glowEmission * Mathf.Lerp(DayGlow, NightGlow, strength));

			for (int index = 0; index < _runtimeWindows.Length; index++)
			{
				_runtimeWindows[index].Lerp(_windowDays[index], _windowNights[index], strength);
			}
		}

		private void ShowHomeLamps()
		{
			int shadowed = 0;
			_homeLight.intensity = DayLightRules.HomeLightIntensity(LampStrength, _homeLamps.Length > 0);

			foreach (HomeLamp lamp in _homeLamps)
			{
				bool isLit = DayLightRules.IsLampLit(lamp.Mode, LampStrength);
				lamp.Show(isLit, isLit && shadowed++ < DayLightRules.MaxShadowedLamps);
			}
		}

		private void OnHomeChanged()
		{
			_materialsStale = true;
		}

		private void ReplaceMaterials()
		{
			foreach (GameObject root in gameObject.scene.GetRootGameObjects())
			{
				foreach (Renderer part in root.GetComponentsInChildren<Renderer>(true))
				{
					Material[] materials = part.sharedMaterials;
					bool changed = false;

					for (int index = 0; index < materials.Length; index++)
					{
						if (materials[index] != null && _replacements.TryGetValue(materials[index], out Material replacement))
						{
							materials[index] = replacement;
							changed = true;
						}
					}

					if (changed)
					{
						part.sharedMaterials = materials;
					}
				}
			}
		}

		private Light CreateHomeLight()
		{
			GameObject holder = new GameObject("Home Light");
			holder.transform.SetParent(transform, false);
			Light light = holder.AddComponent<Light>();
			light.type = LightType.Point;
			light.shadows = LightShadows.None;

			return light;
		}

		private void FitHomeLight()
		{
			Rect footprint = _home.Cutaway.Footprint;
			_homeLight.transform.position = _home.transform.TransformPoint(new Vector3(footprint.center.x, HomeLightHeight, footprint.center.y));
			_homeLight.range = Mathf.Max(footprint.width, footprint.height) * HomeLightReach;
		}
	}
}
