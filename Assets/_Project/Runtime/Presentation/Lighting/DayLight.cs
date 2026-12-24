using UnityEngine;

namespace LifeSim.Presentation.Lighting
{
	public readonly struct DayLight
	{
		public DayLight(float sunPitch, float sunYaw, Color sunColor, float sunIntensity, Color ambientSky, Color ambientEquator,
			Color ambientGround, Color sky, float lamps)
		{
			SunPitch = sunPitch;
			SunYaw = sunYaw;
			SunColor = sunColor;
			SunIntensity = sunIntensity;
			AmbientSky = ambientSky;
			AmbientEquator = ambientEquator;
			AmbientGround = ambientGround;
			Sky = sky;
			Lamps = lamps;
		}

		public float SunPitch { get; }

		public float SunYaw { get; }

		public Color SunColor { get; }

		public float SunIntensity { get; }

		public Color AmbientSky { get; }

		public Color AmbientEquator { get; }

		public Color AmbientGround { get; }

		public Color Sky { get; }

		public float Lamps { get; }

		public static DayLight Lerp(in DayLight from, in DayLight to, float t)
		{
			return new DayLight(
				Mathf.Lerp(from.SunPitch, to.SunPitch, t),
				Mathf.Lerp(from.SunYaw, to.SunYaw, t),
				Color.Lerp(from.SunColor, to.SunColor, t),
				Mathf.Lerp(from.SunIntensity, to.SunIntensity, t),
				Color.Lerp(from.AmbientSky, to.AmbientSky, t),
				Color.Lerp(from.AmbientEquator, to.AmbientEquator, t),
				Color.Lerp(from.AmbientGround, to.AmbientGround, t),
				Color.Lerp(from.Sky, to.Sky, t),
				Mathf.Lerp(from.Lamps, to.Lamps, t));
		}
	}
}
