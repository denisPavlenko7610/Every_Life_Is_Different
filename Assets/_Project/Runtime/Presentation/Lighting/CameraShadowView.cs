using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LifeSim.Presentation.Lighting
{
	[DisallowMultipleComponent]
	public sealed class CameraShadowView : MonoBehaviour
	{
		[SerializeField] private Camera _camera;
		[SerializeField] private Volume _volume;

		private ShadowsVolumeOverride _shadows;

		public void Configure(Camera viewCamera, Volume volume)
		{
			_camera = viewCamera;
			_volume = volume;
		}

		private void Start()
		{
			if (_camera == null || _volume == null || !_volume.profile.TryGet(out _shadows))
			{
				throw new InvalidOperationException("CameraShadowView is missing references; run LifeSim/World/Configure Willowbrook Day Light.");
			}
		}

		private void LateUpdate()
		{
			ShadowsVolumeOverride current = VolumeManager.instance.stack?.GetComponent<ShadowsVolumeOverride>();

			if (current == null)
			{
				return;
			}

			int cascades = current.cascadeCount.value;
			Transform view = _camera.transform;
			ShadowFit fit = ShadowFitRules.For(view.position.y, view.eulerAngles.x, _camera.fieldOfView, _camera.aspect, cascades);
			_shadows.maxShadowDistance.Override(fit.Distance);
			_shadows.cascadeSplit0.Override(fit.Split0);
			_shadows.cascadeSplit1.Override(fit.Split1);
			_shadows.cascadeSplit2.Override(fit.Split2);
		}
	}
}
