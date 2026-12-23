using System.Collections.Generic;
using LifeSim.Gameplay.Housing;

namespace LifeSim.Presentation.Housing
{
	public readonly struct HomeFenceRun
	{
		public readonly HomeEdge Start;
		public readonly int Length;
		public readonly HomeFence Fence;
		public readonly bool IsGate;

		public HomeFenceRun(HomeEdge start, int length, HomeFence fence, bool isGate)
		{
			Start = start;
			Length = length;
			Fence = fence;
			IsGate = isGate;
		}
	}

	public static class HomeFenceRuns
	{
		public static List<HomeFenceRun> RunsOf(HomePlan plan)
		{
			List<HomeFenceRun> runs = new List<HomeFenceRun>();
			List<HomeEdge> fences = plan.SortedFences();
			int first = 0;

			while (first < fences.Count)
			{
				HomeEdge start = fences[first];
				plan.TryGetFence(start, out HomeFence fence);

				if (plan.TryGetOpening(start, out HomeOpening _))
				{
					runs.Add(new HomeFenceRun(start, HomeOpening.EdgeCount, fence, true));
					first += HomeOpening.EdgeCount;

					continue;
				}

				int length = 1;

				while (Continues(plan, start.Step(length), fence))
				{
					length++;
				}

				runs.Add(new HomeFenceRun(start, length, fence, false));
				first += length;
			}

			return runs;
		}

		private static bool Continues(HomePlan plan, HomeEdge edge, HomeFence fence)
		{
			return plan.TryGetFence(edge, out HomeFence next) && next == fence && !plan.TryGetOpening(edge, out HomeOpening _);
		}
	}
}
