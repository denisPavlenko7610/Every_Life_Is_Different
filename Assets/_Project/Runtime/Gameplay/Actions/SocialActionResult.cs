using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Actions
{
	public sealed class SocialActionResult
	{
		private readonly IReadOnlyList<string> _targetActorIds;

		internal SocialActionResult(string actionId, string actorId, IEnumerable<string> targetActorIds, SocialActionResponse response, string factId, long gameTick)
		{
			ActionId = actionId;
			ActorId = actorId;
			_targetActorIds = Array.AsReadOnly(new List<string>(targetActorIds).ToArray());
			Response = response;
			FactId = factId;
			GameTick = gameTick;
		}

		public string ActionId { get; }

		public string ActorId { get; }

		public IReadOnlyList<string> TargetActorIds => _targetActorIds;

		public SocialActionResponse Response { get; }

		public string FactId { get; }

		public long GameTick { get; }
	}
}
