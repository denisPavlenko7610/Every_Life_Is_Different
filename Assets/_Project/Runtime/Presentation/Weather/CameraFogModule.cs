using DynamicWeatherSystem;
using UnityEngine;

namespace LifeSim.Presentation.Weather
{
	public sealed class CameraFogModule : WeatherModule
	{
		private const float ReferenceDistance = 40f;

		[SerializeField] private Transform _camera;
		[SerializeField] private Transform _focus;

		private Color _color = Color.gray;
		private float _density;

		public void Configure(Transform cameraTransform, Transform focus)
		{
			_camera = cameraTransform;
			_focus = focus;
		}

		public override void Blend(WeatherStateData from, WeatherStateData to, float t)
		{
			_color = Color.Lerp(from.fogColor, to.fogColor, t);
			_density = Mathf.Lerp(from.fogEnabled ? from.fogDensity : 0f, to.fogEnabled ? to.fogDensity : 0f, t);
		}

		private void LateUpdate()
		{
			float distance = Vector3.Distance(_camera.position, _focus.position);

			RenderSettings.fog = _density > 0f;
			RenderSettings.fogMode = FogMode.ExponentialSquared;
			RenderSettings.fogColor = _color;
			RenderSettings.fogDensity = _density * ReferenceDistance / Mathf.Max(ReferenceDistance, distance);
		}
	}
}
