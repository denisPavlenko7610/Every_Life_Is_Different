using LifeSim.Gameplay.Housing;
using LifeSim.Gameplay.Simulation.Clock;
using UnityEngine;

namespace LifeSim.Presentation.Lighting
{
	public static class DayLightRules
	{
		public const float HomeDayIntensity = 8f;
		public const float HomeLampIntensity = 18f;
		public const float HomeFillBesideLampsIntensity = 5f;
		public const int MaxShadowedLamps = 4;
		public const float LitThreshold = 0.01f;

		private static readonly Color HomeDayColor = new Color(1f, 0.95f, 0.86f);
		private static readonly Color HomeLampColor = new Color(1f, 0.76f, 0.46f);

		private static readonly DayLight Night = new DayLight(48f, -35f, new Color(0.55f, 0.68f, 1f), 0.2f,
			new Color(0.24f, 0.31f, 0.52f), new Color(0.2f, 0.25f, 0.4f), new Color(0.12f, 0.13f, 0.2f), new Color(0.07f, 0.1f, 0.2f), 1f);

		private static readonly DayLight Dawn = new DayLight(12f, -75f, new Color(1f, 0.74f, 0.55f), 0.55f,
			new Color(0.55f, 0.55f, 0.72f), new Color(0.6f, 0.5f, 0.48f), new Color(0.3f, 0.28f, 0.26f), new Color(0.88f, 0.72f, 0.68f), 0.35f);

		private static readonly DayLight Morning = new DayLight(36f, -48f, new Color(1f, 0.95f, 0.88f), 0.95f,
			new Color(0.66f, 0.76f, 0.92f), new Color(0.66f, 0.66f, 0.64f), new Color(0.44f, 0.45f, 0.35f), new Color(0.68f, 0.82f, 0.91f), 0f);

		private static readonly DayLight Noon = new DayLight(56f, -10f, Color.white, 1f,
			new Color(0.66f, 0.77f, 0.94f), new Color(0.66f, 0.68f, 0.66f), new Color(0.46f, 0.47f, 0.36f), new Color(0.66f, 0.82f, 0.93f), 0f);

		private static readonly DayLight Evening = new DayLight(20f, 52f, new Color(1f, 0.72f, 0.46f), 0.75f,
			new Color(0.56f, 0.56f, 0.76f), new Color(0.66f, 0.52f, 0.44f), new Color(0.34f, 0.3f, 0.26f), new Color(0.95f, 0.7f, 0.52f), 0.55f);

		private static readonly DayLight Dusk = new DayLight(9f, 68f, new Color(0.86f, 0.56f, 0.62f), 0.3f,
			new Color(0.34f, 0.36f, 0.62f), new Color(0.36f, 0.3f, 0.42f), new Color(0.18f, 0.17f, 0.22f), new Color(0.33f, 0.28f, 0.47f), 0.9f);

		private static readonly (int Minute, DayLight Light)[] Keys =
		{
			(At(0, 0), Night),
			(At(5, 0), Night),
			(At(6, 30), Dawn),
			(At(8, 0), Morning),
			(At(12, 30), Noon),
			(At(16, 30), Morning),
			(At(18, 30), Evening),
			(At(20, 0), Dusk),
			(At(21, 30), Night),
			(At(24, 0), Night)
		};

		public static DayLight At(float minuteOfDay)
		{
			float minute = Mathf.Repeat(minuteOfDay, GameCalendar.MinutesPerDay);
			int next = 1;

			while (next < Keys.Length - 1 && Keys[next].Minute <= minute)
			{
				next++;
			}

			(int Minute, DayLight Light) from = Keys[next - 1];
			(int Minute, DayLight Light) to = Keys[next];

			return DayLight.Lerp(from.Light, to.Light, Mathf.InverseLerp(from.Minute, to.Minute, minute));
		}

		public static bool IsLampLit(HomeLightMode mode, float lamps)
		{
			return mode == HomeLightMode.On || mode == HomeLightMode.Auto && lamps > LitThreshold;
		}

		public static float HomeLightIntensity(float lamps, bool hasOwnLamps = false)
		{
			return Mathf.Lerp(HomeDayIntensity, hasOwnLamps ? HomeFillBesideLampsIntensity : HomeLampIntensity, lamps);
		}

		public static Color HomeLightColor(float lamps)
		{
			return Color.Lerp(HomeDayColor, HomeLampColor, lamps);
		}

		private static int At(int hour, int minute)
		{
			return hour * GameCalendar.MinutesPerHour + minute;
		}
	}
}
