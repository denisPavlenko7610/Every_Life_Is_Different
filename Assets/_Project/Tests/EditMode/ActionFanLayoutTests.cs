using LifeSim.Presentation.UI.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class ActionFanLayoutTests
	{
		private const float Gap = 40f;
		private const float Margin = 12f;
		private static readonly Vector2 Panel = new Vector2(1920f, 1080f);
		private static readonly Vector2 Menu = new Vector2(320f, 300f);

		[TestCase(3)]
		[TestCase(4)]
		[TestCase(5)]
		[TestCase(6)]
		public void FanIsSymmetricAndBulgesInTheMiddle(int count)
		{
			Assert.AreEqual(0f, ActionFanLayout.ArcOffset(0, count), 0.01f);
			Assert.AreEqual(0f, ActionFanLayout.ArcOffset(count - 1, count), 0.01f);

			for (int index = 1; index < count - 1; index++)
			{
				float offset = ActionFanLayout.ArcOffset(index, count);
				Assert.Greater(offset, 0f);
				Assert.LessOrEqual(offset, ActionFanLayout.ArcDepth);
				Assert.AreEqual(offset, ActionFanLayout.ArcOffset(count - 1 - index, count), 0.01f);
			}
		}

		[TestCase(1)]
		[TestCase(2)]
		[TestCase(7)]
		[TestCase(20)]
		public void ShortAndLongMenusFallBackToAStraightList(int count)
		{
			for (int index = 0; index < count; index++)
			{
				Assert.AreEqual(0f, ActionFanLayout.ArcOffset(index, count));
			}
		}

		[Test]
		public void MenuOpensToTheRightAndIsCentredOnTheTarget()
		{
			Vector2 anchor = new Vector2(900f, 500f);

			Assert.IsFalse(ActionFanLayout.OpensLeft(anchor.x, Menu.x, Gap, Margin, Panel.x));
			Assert.AreEqual(new Vector2(940f, 350f), ActionFanLayout.Place(anchor, Menu, Panel, Gap, Margin));
		}

		[Test]
		public void MenuNearTheRightEdgeOpensToTheLeft()
		{
			Vector2 anchor = new Vector2(1800f, 500f);

			Assert.IsTrue(ActionFanLayout.OpensLeft(anchor.x, Menu.x, Gap, Margin, Panel.x));
			Assert.AreEqual(new Vector2(1440f, 350f), ActionFanLayout.Place(anchor, Menu, Panel, Gap, Margin));
		}

		[TestCase(0f, 0f)]
		[TestCase(1920f, 0f)]
		[TestCase(0f, 1080f)]
		[TestCase(1920f, 1080f)]
		public void MenuStaysInsideThePanelAtEveryCorner(float x, float y)
		{
			Vector2 position = ActionFanLayout.Place(new Vector2(x, y), Menu, Panel, Gap, Margin);

			Assert.GreaterOrEqual(position.x, Margin);
			Assert.GreaterOrEqual(position.y, Margin);
			Assert.LessOrEqual(position.x + Menu.x, Panel.x - Margin);
			Assert.LessOrEqual(position.y + Menu.y, Panel.y - Margin);
		}
	}
}
