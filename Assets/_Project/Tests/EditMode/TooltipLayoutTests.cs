using LifeSim.Presentation.UI.Common;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class TooltipLayoutTests
	{
		private const float Gap = 10f;
		private const float Margin = 12f;
		private static readonly Vector2 Panel = new Vector2(1920f, 1080f);
		private static readonly Vector2 Size = new Vector2(200f, 40f);

		[Test]
		public void SitsCenteredAboveTheTarget()
		{
			Vector2 position = TooltipLayout.Place(new Rect(900f, 900f, 60f, 60f), Size, Panel, Gap, Margin);

			Assert.AreEqual(new Vector2(830f, 850f), position);
		}

		[Test]
		public void DropsBelowATargetAtTheTopEdge()
		{
			Vector2 position = TooltipLayout.Place(new Rect(900f, 26f, 60f, 60f), Size, Panel, Gap, Margin);

			Assert.AreEqual(96f, position.y);
		}

		[TestCase(0f, 1040f)]
		[TestCase(1880f, 1040f)]
		[TestCase(0f, 0f)]
		[TestCase(1880f, 0f)]
		public void NeverLeavesThePanel(float x, float y)
		{
			Vector2 position = TooltipLayout.Place(new Rect(x, y, 40f, 40f), Size, Panel, Gap, Margin);

			Assert.GreaterOrEqual(position.x, Margin);
			Assert.GreaterOrEqual(position.y, Margin);
			Assert.LessOrEqual(position.x + Size.x, Panel.x - Margin);
			Assert.LessOrEqual(position.y + Size.y, Panel.y - Margin);
		}
	}
}
