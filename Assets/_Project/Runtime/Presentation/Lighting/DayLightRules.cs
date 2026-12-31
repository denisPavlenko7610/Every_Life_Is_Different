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

		private static readonly DayLight Night = new DayLight(48f, -35f, new Color(0.56f, 0.68f, 1f), 0.36f,
			new Color(0.21f, 0.27f, 0.5f), new Color(0.17f, 0.2f, 0.36f), new Color(0.09f, 0.1f, 0.17f), new Color(0.07f, 0.1f, 0.2f), 1f);

		private static readonly DayLight Dawn = new DayLight(14f, -75f, new Color(1f, 0.72f, 0.52f), 0.9f,
			new Color(0.46f, 0.48f, 0.68f), new Color(0.48f, 0.42f, 0.44f), new Color(0.24f, 0.22f, 0.21f), new Color(0.88f, 0.72f, 0.68f), 0.35f);

		private static readonly DayLight Morning = new DayLight(36f, -48f, new Color(1f, 0.93f, 0.82f), 1.2f,
			new Color(0.47f, 0.59f, 0.82f), new Color(0.47f, 0.49f, 0.5f), new Color(0.32f, 0.32f, 0.25f), new Color(0.68f, 0.82f, 0.91f), 0f);

		private static readonly DayLight Noon = new DayLight(54f, -18f, new Color(1f, 0.98f, 0.93f), 1.28f,
			new Color(0.47f, 0.61f, 0.86f), new Color(0.47f, 0.51f, 0.53f), new Color(0.33f, 0.34f, 0.26f), new Color(0.66f, 0.82f, 0.93f), 0f);

		private static readonly DayLight Evening = new DayLight(22f, 52f, new Color(1f, 0.8f, 0.6f), 1.2f,
			new Color(0.46f, 0.5f, 0.76f), new Color(0.48f, 0.43f, 0.46f), new Color(0.27f, 0.25f, 0.23f), new Color(0.95f, 0.7f, 0.52f), 0.55f);

		private static readonly DayLight Dusk = new DayLight(12f, 68f, new Color(0.9f, 0.6f, 0.64f), 0.5f,
			new Color(0.32f, 0.36f, 0.62f), new Color(0.32f, 0.29f, 0.42f), new Color(0.16f, 0.16f, 0.21f), new Color(0.33f, 0.28f, 0.47f), 0.9f);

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
