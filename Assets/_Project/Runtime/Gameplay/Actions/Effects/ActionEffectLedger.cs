using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Actions.Effects
{
	public sealed class ActionEffectLedger
	{
		private readonly HashSet<string> _committed = new HashSet<string>(StringComparer.Ordinal);

		public int CommittedCount => _committed.Count;

		public bool IsCommitted(string runId)
		{
			return _committed.Contains(runId);
		}

		public bool TryCommit(string runId)
		{
			return _committed.Add(runId);
		}
	}
}
