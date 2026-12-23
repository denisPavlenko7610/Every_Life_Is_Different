using LifeSim.Presentation.Housing;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class WallViewRulesTests
	{
		private static readonly Rect Footprint = Rect.MinMaxRect(-3.5f, 0f, 3.5f, 6f);

		[Test]
		public void ViewsCycleThroughAllModes()
		{
			Assert.AreEqual(WallView.Down, WallViewRules.Next(WallView.Cut));
			Assert.AreEqual(WallView.Whole, WallViewRules.Next(WallView.Down));
			Assert.AreEqual(WallView.Cut, WallViewRules.Next(WallView.Whole));
		}

		[Test]
		public void CutLowersOnlyWallsFacingTheCamera()
		{
			Assert.IsTrue(WallViewRules.IsLowered(WallView.Cut, Vector3.back, Vector3.forward, false));
			Assert.IsFalse(WallViewRules.IsLowered(WallView.Cut, Vector3.forward, Vector3.forward, false));
			Assert.IsFalse(WallViewRules.IsLowered(WallView.Cut, Vector3.right, Vector3.forward, false));
			Assert.IsTrue(WallViewRules.IsLowered(WallView.Cut, Vector3.zero, Vector3.forward, false));
			Assert.IsTrue(WallViewRules.IsLowered(WallView.Down, Vector3.forward, Vector3.forward, false));
			Assert.IsFalse(WallViewRules.IsLowered(WallView.Whole, Vector3.back, Vector3.forward, true));
			Assert.IsFalse(WallViewRules.IsLowered(WallView.Whole, Vector3.zero, Vector3.forward, true));
		}

		[Test]
		public void WallDoesNotFlickerAtTheTurningAngle()
		{
			Vector3 forward = Quaternion.Euler(0f, 77f, 0f) * Vector3.forward;

			Assert.IsFalse(WallViewRules.IsLowered(WallView.Cut, Vector3.back, forward, false));
			Assert.IsTrue(WallViewRules.IsLowered(WallView.Cut, Vector3.back, forward, true));
		}

		[Test]
		public void InteriorShowsOnlyNearTheHouseAndCloseEnough()
		{
			Assert.IsTrue(WallViewRules.ShowsInterior(Footprint, new Vector2(0f, 3f), 10f, false));
			Assert.IsTrue(WallViewRules.ShowsInterior(Footprint, new Vector2(0f, -2f), 10f, false));
			Assert.IsFalse(WallViewRules.ShowsInterior(Footprint, new Vector2(20f, 3f), 10f, false));
			Assert.IsFalse(WallViewRules.ShowsInterior(Footprint, new Vector2(0f, 3f), 60f, false));
			Assert.IsFalse(WallViewRules.ShowsInterior(Footprint, new Vector2(0f, 3f), 10f, true));
		}
	}
}
