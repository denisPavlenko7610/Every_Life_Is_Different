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

		public ActionEffectLedgerSnapshot CaptureSnapshot()
		{
			List<string> runIds = new List<string>(_committed);
			runIds.Sort(StringComparer.Ordinal);

			return new ActionEffectLedgerSnapshot { CommittedRunIds = runIds.ToArray() };
		}

		public bool TryRestoreSnapshot(ActionEffectLedgerSnapshot snapshot)
		{
			if (snapshot == null || snapshot.CommittedRunIds == null)
			{
				return false;
			}

			HashSet<string> committed = new HashSet<string>(StringComparer.Ordinal);

			foreach (string runId in snapshot.CommittedRunIds)
			{
				if (string.IsNullOrWhiteSpace(runId) || !committed.Add(runId))
				{
					return false;
				}
			}

			_committed.Clear();

			foreach (string runId in committed)
			{
				_committed.Add(runId);
			}

			return true;
		}

		public bool TryCommit(string runId)
		{
			return _committed.Add(runId);
		}
	}

	[Serializable]
	public sealed class ActionEffectLedgerSnapshot
	{
		public string[] CommittedRunIds;
	}
}
