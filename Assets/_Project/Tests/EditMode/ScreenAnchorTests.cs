using LifeSim.Presentation.UI.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class ScreenAnchorTests
	{
		private const float Width = 1280f;
		private const float Height = 720f;

		[Test]
		public void PointsBehindTheCameraOrOutsideTheViewAreNotOnScreen()
		{
			Assert.IsTrue(ScreenAnchor.IsOnScreen(new Vector3(640f, 360f, 5f), Width, Height));
			Assert.IsTrue(ScreenAnchor.IsOnScreen(new Vector3(0f, Height, 5f), Width, Height));
			Assert.IsFalse(ScreenAnchor.IsOnScreen(new Vector3(640f, 360f, -1f), Width, Height));
			Assert.IsFalse(ScreenAnchor.IsOnScreen(new Vector3(-1f, 360f, 5f), Width, Height));
			Assert.IsFalse(ScreenAnchor.IsOnScreen(new Vector3(640f, Height + 1f, 5f), Width, Height));
		}

		[Test]
		public void EllipseIsCenteredAndFlattenedByTheViewAngle()
		{
			Rect ellipse = ScreenAnchor.Ellipse(new Vector2(100f, 200f), new Vector2(130f, 200f), new Vector2(100f, 188f));

			Assert.AreEqual(100f, ellipse.center.x, 0.001f);
			Assert.AreEqual(200f, ellipse.center.y, 0.001f);
			Assert.AreEqual(60f, ellipse.width, 0.001f);
			Assert.AreEqual(24f, ellipse.height, 0.001f);
		}

		[Test]
		public void DegenerateProjectionKeepsAVisibleMinimumSize()
		{
			Rect ellipse = ScreenAnchor.Ellipse(Vector2.zero, Vector2.zero, Vector2.zero);

			Assert.AreEqual(ScreenAnchor.MinRadius * 2f, ellipse.width, 0.001f);
			Assert.AreEqual(ScreenAnchor.MinRadius * 2f, ellipse.height, 0.001f);
		}
	}
}
