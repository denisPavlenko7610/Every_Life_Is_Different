using LifeSim.Gameplay.World;
using LifeSim.Infrastructure.Content;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class LayoutRectangleTests
	{
		[Test]
		public void ToBoundsPreservesSignedCoordinatesAndArea()
		{
			LayoutRectangle rectangle = new LayoutRectangle { minX = -5, maxX = 7, minZ = -3, maxZ = 9 };

			TownBounds bounds = rectangle.ToBounds();

			Assert.That(bounds.MinX, Is.EqualTo(-5));
			Assert.That(bounds.MaxX, Is.EqualTo(7));
			Assert.That(bounds.MinZ, Is.EqualTo(-3));
			Assert.That(bounds.MaxZ, Is.EqualTo(9));
			Assert.That(bounds.HasArea, Is.True);
		}

		[Test]
		public void ToBoundsPreservesDegenerateEdge()
		{
			LayoutRectangle rectangle = new LayoutRectangle { minX = 4, maxX = 4, minZ = -2, maxZ = 3 };

			TownBounds bounds = rectangle.ToBounds();

			Assert.That(bounds.MinX, Is.EqualTo(4));
			Assert.That(bounds.MaxX, Is.EqualTo(4));
			Assert.That(bounds.HasArea, Is.False);
		}
	}
}