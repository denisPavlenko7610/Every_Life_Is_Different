using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Housing;
using NUnit.Framework;

namespace LifeSim.EditModeTests
{
	public sealed class SketchPresentationRulesTests
	{
		[TestCase(HomeFence.Picket, 1f, 0.13f)]
		[TestCase(HomeFence.Board, 1.6f, 0.13f)]
		[TestCase(HomeFence.Hedge, 0.95f, 0.5f)]
		public void FenceDimensions_MatchEachFenceStyle(HomeFence fence, float expectedHeight, float expectedBreadth)
		{
			Assert.That(FenceSketch.HeightOf(fence), Is.EqualTo(expectedHeight));
			Assert.That(FenceSketch.BreadthOf(fence), Is.EqualTo(expectedBreadth));
		}

		[TestCase(0.8f, 0.39f)]
		[TestCase(0.9f, 0.44f)]
		[TestCase(1f, 0.49f)]
		public void DoorHingeOffset_UsesHalfWidthAndLeafGap(float width, float expectedOffset)
		{
			Assert.That(WallSketch.HingeOffset(width), Is.EqualTo(expectedOffset).Within(0.0001f));
		}
	}
}