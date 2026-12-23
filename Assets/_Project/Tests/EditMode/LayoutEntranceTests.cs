using LifeSim.Infrastructure.Content;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class LayoutEntranceTests
	{
		private static LayoutEntrance Entrance(string side)
		{
			return new LayoutEntrance
			{
				side = side,
				center = 5,
				halfWidth = 1,
				roadEdge = side == "n" || side == "e" ? 14 : -4
			};
		}

		[Test]
		public void CorridorBuildsApproachesForEverySideAndDefaultsForUnknownSide()
		{
			LayoutRectangle lot = new LayoutRectangle { minX = 0, maxX = 10, minZ = 0, maxZ = 10 };

			LayoutRectangle north = Entrance("n").Corridor(lot);
			Assert.That((north.minX, north.maxX, north.minZ, north.maxZ), Is.EqualTo((4, 6, 10, 14)));

			LayoutRectangle south = Entrance("s").Corridor(lot);
			Assert.That((south.minX, south.maxX, south.minZ, south.maxZ), Is.EqualTo((4, 6, -4, 0)));

			LayoutRectangle east = Entrance("e").Corridor(lot);
			Assert.That((east.minX, east.maxX, east.minZ, east.maxZ), Is.EqualTo((10, 14, 4, 6)));

			LayoutRectangle west = Entrance("w").Corridor(lot);
			Assert.That((west.minX, west.maxX, west.minZ, west.maxZ), Is.EqualTo((-4, 0, 4, 6)));

			LayoutRectangle unknown = Entrance("unknown").Corridor(lot);
			Assert.That((unknown.minX, unknown.maxX, unknown.minZ, unknown.maxZ), Is.EqualTo((0, 0, 0, 0)));
		}

		[Test]
		public void ConnectsRequiresRoadToCoverEntranceAtItsRoadEdge()
		{
			LayoutRectangle lot = new LayoutRectangle { minX = 0, maxX = 10, minZ = 0, maxZ = 10 };

			Assert.That(Entrance("n").Connects(
				Entrance("n").Corridor(lot),
				new LayoutRectangle { minX = 0, maxX = 10, minZ = 14, maxZ = 18 }), Is.True);
			Assert.That(Entrance("s").Connects(
				Entrance("s").Corridor(lot),
				new LayoutRectangle { minX = 0, maxX = 10, minZ = -8, maxZ = -4 }), Is.True);
			Assert.That(Entrance("e").Connects(
				Entrance("e").Corridor(lot),
				new LayoutRectangle { minX = 14, maxX = 18, minZ = 0, maxZ = 10 }), Is.True);
			Assert.That(Entrance("w").Connects(
				Entrance("w").Corridor(lot),
				new LayoutRectangle { minX = -8, maxX = -4, minZ = 0, maxZ = 10 }), Is.True);

			LayoutRectangle northEntrance = Entrance("n").Corridor(lot);
			Assert.That(Entrance("n").Connects(northEntrance,
				new LayoutRectangle { minX = 5, maxX = 10, minZ = 14, maxZ = 18 }), Is.False);
			Assert.That(Entrance("unknown").Connects(northEntrance, new LayoutRectangle()), Is.False);
		}
	}
}