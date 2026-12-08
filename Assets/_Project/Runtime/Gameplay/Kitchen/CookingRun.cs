using System.Collections.Generic;
using LifeSim.Gameplay.Content;

namespace LifeSim.Gameplay.Kitchen
{
	public enum CookingRunState
	{
		Running,
		Committed,
		Cancelled
	}

	public sealed class CookingRun
	{
		private readonly KitchenService _owner;

		internal CookingRun(KitchenService owner, string runId, RecipeDefinition recipe, string storageId, int durationTicks, IReadOnlyCollection<KeyValuePair<string, int>> ingredients, IReadOnlyCollection<KeyValuePair<string, int>> outputs)
		{
			_owner = owner;
			RunId = runId;
			Recipe = recipe;
			StorageId = storageId;
			DurationTicks = durationTicks;
			Ingredients = ingredients;
			Outputs = outputs;
			State = CookingRunState.Running;
		}

		public string RunId { get; }

		public RecipeDefinition Recipe { get; }

		public string StorageId { get; }

		public int DurationTicks { get; }

		public IReadOnlyCollection<KeyValuePair<string, int>> Ingredients { get; }

		public IReadOnlyCollection<KeyValuePair<string, int>> Outputs { get; }

		public CookingRunState State { get; internal set; }

		internal bool IsOwnedBy(KitchenService owner)
		{
			return ReferenceEquals(_owner, owner);
		}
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
