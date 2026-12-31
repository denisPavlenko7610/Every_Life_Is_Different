using LifeSim.Presentation.Lighting;
using NUnit.Framework;

namespace LifeSim.EditModeTests
{
	public sealed class ShadowFitRulesTests
	{
		private const float FieldOfView = 30f;
		private const float Aspect = 16f / 9f;

		[TestCase(5f, 50f)]
		[TestCase(30f, 35f)]
		[TestCase(300f, 45f)]
		[TestCase(700f, 75f)]
		public void DistanceReachesTheFarthestVisibleGround(float height, float pitch)
		{
			double farthestRay = height / System.Math.Sin((pitch - FieldOfView * 0.5f) * System.Math.PI / 180d);

			Assert.GreaterOrEqual(Fit(height, pitch, 4).Distance, System.Math.Min(farthestRay, ShadowFitRules.MaxDistance));
		}

		[Test]
		public void CloseCameraUsesMuchShorterShadowsThanTownView()
		{
			Assert.Less(Fit(15f, 50f, 4).Distance * 5f, Fit(300f, 50f, 4).Distance);
		}

		[TestCase(1)]
		[TestCase(2)]
		[TestCase(3)]
		[TestCase(4)]
		public void SplitsStayOrderedInsideTheDistance(int cascades)
		{
			ShadowFit fit = Fit(30f, 45f, cascades);

			Assert.Greater(fit.Split0, 0f);
			Assert.LessOrEqual(fit.Split0, fit.Split1);
			Assert.LessOrEqual(fit.Split1, fit.Split2);
			Assert.LessOrEqual(fit.Split2, 1.001f);
		}

		[Test]
		public void DistanceIsLimitedNearTheHorizonAndOnTheGround()
		{
			Assert.LessOrEqual(Fit(5000f, 5f, 4).Distance, ShadowFitRules.MaxDistance);
			Assert.GreaterOrEqual(Fit(0f, 45f, 4).Distance, ShadowFitRules.MinDistance);
		}

		[Test]
		public void SmallCameraMovesKeepTheSameDistance()
		{
			Assert.AreEqual(Fit(30f, 45f, 4).Distance, Fit(30.05f, 45f, 4).Distance);
		}

		private static ShadowFit Fit(float height, float pitch, int cascades)
		{
			return ShadowFitRules.For(height, pitch, FieldOfView, Aspect, cascades);
		}
	}
}
