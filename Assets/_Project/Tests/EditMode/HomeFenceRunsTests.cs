using System.Collections.Generic;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Housing;
using NUnit.Framework;

namespace LifeSim.EditModeTests
{
	public sealed class HomeFenceRunsTests
	{
		private static readonly HomeEdge Start = new HomeEdge(10, 6, HomeAxis.X);

		[Test]
		public void RunsOf_EmptyPlanReturnsNoRuns()
		{
			List<HomeFenceRun> runs = HomeFenceRuns.RunsOf(new HomePlan(20, 20));

			Assert.That(runs, Is.Empty);
		}

		[Test]
		public void RunsOf_ConsecutiveFencesOfSameTypeProducesOneRun()
		{
			HomePlan plan = new HomePlan(20, 20);
			plan.SetFence(Start, HomeFence.Picket);
			plan.SetFence(Start.Step(1), HomeFence.Picket);
			plan.SetFence(Start.Step(2), HomeFence.Picket);

			List<HomeFenceRun> runs = HomeFenceRuns.RunsOf(plan);

			Assert.That(runs, Has.Count.EqualTo(1));
			Assert.That(runs[0].Start, Is.EqualTo(Start));
			Assert.That(runs[0].Length, Is.EqualTo(3));
			Assert.That(runs[0].Fence, Is.EqualTo(HomeFence.Picket));
			Assert.That(runs[0].IsGate, Is.False);
		}

		[Test]
		public void RunsOf_AdjacentDifferentFenceTypesProducesSeparateRuns()
		{
			HomePlan plan = new HomePlan(20, 20);
			plan.SetFence(Start, HomeFence.Picket);
			plan.SetFence(Start.Step(1), HomeFence.Board);

			List<HomeFenceRun> runs = HomeFenceRuns.RunsOf(plan);

			Assert.That(runs, Has.Count.EqualTo(2));
			Assert.That(runs[0].Start, Is.EqualTo(Start));
			Assert.That(runs[0].Length, Is.EqualTo(1));
			Assert.That(runs[0].Fence, Is.EqualTo(HomeFence.Picket));
			Assert.That(runs[0].IsGate, Is.False);
			Assert.That(runs[1].Start, Is.EqualTo(Start.Step(1)));
			Assert.That(runs[1].Length, Is.EqualTo(1));
			Assert.That(runs[1].Fence, Is.EqualTo(HomeFence.Board));
			Assert.That(runs[1].IsGate, Is.False);
		}

		[Test]
		public void RunsOf_SameFenceWithGapProducesSeparateRuns()
		{
			HomePlan plan = new HomePlan(20, 20);
			plan.SetFence(Start, HomeFence.Picket);
			plan.SetFence(Start.Step(2), HomeFence.Picket);

			List<HomeFenceRun> runs = HomeFenceRuns.RunsOf(plan);

			Assert.That(runs, Has.Count.EqualTo(2));
			Assert.That(runs[0].Start, Is.EqualTo(Start));
			Assert.That(runs[0].Length, Is.EqualTo(1));
			Assert.That(runs[0].IsGate, Is.False);
			Assert.That(runs[1].Start, Is.EqualTo(Start.Step(2)));
			Assert.That(runs[1].Length, Is.EqualTo(1));
			Assert.That(runs[1].IsGate, Is.False);
		}
	}
}