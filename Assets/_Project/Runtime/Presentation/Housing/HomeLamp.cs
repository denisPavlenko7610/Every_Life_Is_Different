using LifeSim.Gameplay.Housing;
using UnityEngine;
using UnityEngine.Rendering;

namespace LifeSim.Presentation.Housing
{
	public sealed class HomeLamp : MonoBehaviour
	{
		private const string ObjectName = "Lamp Light";
		private const float BulbDrop = 0.2f;
		private const float Range = 5f;
		private const float Intensity = 14f;

		private static readonly Color Warm = new Color(1f, 0.72f, 0.4f);

		[SerializeField] private Light _light;
		[SerializeField] private HomeLightMode _mode;

		public HomeLightMode Mode => _mode;

		public bool IsLit => _light.enabled;

		public static HomeLamp Create(Transform parent, float height)
		{
			GameObject holder = new GameObject(ObjectName);
			holder.transform.SetParent(parent, false);
			holder.transform.localPosition = Vector3.up * (height - BulbDrop);
			HomeLamp lamp = holder.AddComponent<HomeLamp>();
			lamp._light = holder.AddComponent<Light>();
			lamp._light.type = LightType.Point;
			lamp._light.color = Warm;
			lamp._light.range = Range;
			lamp._light.intensity = Intensity;
			lamp._light.enabled = false;

			foreach (Renderer body in parent.GetComponentsInChildren<Renderer>())
			{
				body.shadowCastingMode = ShadowCastingMode.Off;
			}

			return lamp;
		}

		public void SetMode(HomeLightMode mode)
		{
			_mode = mode;
		}

		public void Show(bool isLit, bool castsShadows)
		{
			_light.enabled = isLit;
			_light.shadows = castsShadows ? LightShadows.Soft : LightShadows.None;
		}
	}
}
