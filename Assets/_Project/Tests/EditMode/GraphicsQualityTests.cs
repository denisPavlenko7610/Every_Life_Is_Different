using System;
using LifeSim.Presentation.UI.Settings;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class GraphicsQualityTests
	{
		[TestCase(1024, GraphicsQuality.Low)]
		[TestCase(4096, GraphicsQuality.Medium)]
		[TestCase(8192, GraphicsQuality.High)]
		public void RecommendationFollowsGraphicsMemory(int megabytes, string expected)
		{
			Assert.AreEqual(expected, GraphicsQuality.Recommended(megabytes));
		}

		[TestCase(GraphicsQuality.Low)]
		[TestCase(GraphicsQuality.Medium)]
		[TestCase(GraphicsQuality.High)]
		public void EveryLevelExistsWithItsOwnPipeline(string level)
		{
			int index = Array.IndexOf(QualitySettings.names, level);

			Assert.GreaterOrEqual(index, 0);
			Assert.IsNotNull(QualitySettings.GetRenderPipelineAssetAt(index));
		}

		[Test]
		public void ApplyKeepsVerticalSync()
		{
			int level = QualitySettings.GetQualityLevel();
			int vSync = QualitySettings.vSyncCount;

			try
			{
				GraphicsQuality.Apply(GraphicsQuality.High);
				QualitySettings.vSyncCount = 1;
				GraphicsQuality.Apply(GraphicsQuality.Low);

				Assert.AreEqual(GraphicsQuality.Low, QualitySettings.names[QualitySettings.GetQualityLevel()]);
				Assert.AreEqual(1, QualitySettings.vSyncCount);
			}
			finally
			{
				QualitySettings.SetQualityLevel(level, true);
				QualitySettings.vSyncCount = vSync;
			}
		}
	}
}
