using System.Collections.Generic;
using LifeSim.Presentation.Housing;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class CellRectsTests
	{
		[Test]
		public void Of_ZeroByZeroGridReturnsNoRects()
		{
			List<RectInt> rects = CellRects.Of(0, 0, (int x, int z) => 1);

			Assert.That(rects, Is.Empty);
		}

		[Test]
		public void Of_SkippedCellsReturnNoRects()
		{
			List<RectInt> rects = CellRects.Of(2, 2, (int x, int z) => CellRects.Skipped);

			Assert.That(rects, Is.Empty);
		}

		[Test]
		public void Of_OneGroupProducesSingleRectangle()
		{
			List<RectInt> rects = CellRects.Of(3, 2, (int x, int z) => 1);

			Assert.That(rects, Is.EqualTo(new[] { new RectInt(0, 0, 3, 2) }));
		}

		[Test]
		public void Of_DifferentGroupsInAdjacentColumnsProduceSeparateRectangles()
		{
			List<RectInt> rects = CellRects.Of(2, 2, (int x, int z) => x == 0 ? 1 : 2);

			Assert.That(rects, Is.EqualTo(new[]
			{
				new RectInt(0, 0, 1, 2),
				new RectInt(1, 0, 1, 2)
			}));
		}

		[Test]
		public void Of_LShapedGroupProducesNonOverlappingRectangles()
		{
			List<RectInt> rects = CellRects.Of(2, 2, (int x, int z) => x == 1 && z == 1 ? CellRects.Skipped : 1);

			Assert.That(rects, Is.EqualTo(new[]
			{
				new RectInt(0, 0, 2, 1),
				new RectInt(0, 1, 1, 1)
			}));
		}
	}
}