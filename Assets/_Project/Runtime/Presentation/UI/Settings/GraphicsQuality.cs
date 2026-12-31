using System;
using UnityEngine;

namespace LifeSim.Presentation.UI.Settings
{
	public static class GraphicsQuality
	{
		public const string Low = "Low";
		public const string Medium = "Medium";
		public const string High = "High";

		private const int HighMemoryMegabytes = 5500;
		private const int MediumMemoryMegabytes = 2500;

		public static string Recommended(int graphicsMemoryMegabytes)
		{
			if (graphicsMemoryMegabytes >= HighMemoryMegabytes)
			{
				return High;
			}

			return graphicsMemoryMegabytes >= MediumMemoryMegabytes ? Medium : Low;
		}

		public static void Apply(string level)
		{
			int index = Array.IndexOf(QualitySettings.names, level);

			if (index < 0)
			{
				throw new InvalidOperationException("Quality level is missing: " + level);
			}

			if (index == QualitySettings.GetQualityLevel())
			{
				return;
			}

			int vSyncCount = QualitySettings.vSyncCount;
			QualitySettings.SetQualityLevel(index, true);
			QualitySettings.vSyncCount = vSyncCount;
		}
	}
}
