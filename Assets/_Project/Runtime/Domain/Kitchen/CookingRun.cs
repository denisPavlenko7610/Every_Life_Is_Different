using System;
using LifeSim.Domain.Content;

namespace LifeSim.Domain.Kitchen
{
	public enum CookingRunState
	{
		Running,
		Committed,
		Cancelled
	}

	public sealed class CookingRun
	{
		internal CookingRun(string runId, RecipeDefinition recipe, string storageId, int durationTicks)
		{
			RunId = runId;
			Recipe = recipe;
			StorageId = storageId;
			DurationTicks = durationTicks;
			State = CookingRunState.Running;
		}

		public string RunId { get; }

		public RecipeDefinition Recipe { get; }

		public string StorageId { get; }

		public int DurationTicks { get; }

		public CookingRunState State { get; internal set; }
	}

	public readonly struct CookStartResult
	{
		public CookStartResult(CookFailure failure, CookingRun run)
		{
			Failure = failure;
			Run = run;
		}

		public CookFailure Failure { get; }

		public CookingRun Run { get; }

		public bool Started => Run != null;
	}
}
