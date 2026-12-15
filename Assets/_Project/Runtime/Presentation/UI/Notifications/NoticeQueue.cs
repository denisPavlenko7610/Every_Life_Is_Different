using System;
using System.Collections.Generic;

namespace LifeSim.Presentation.UI.Notifications
{
	public sealed class NoticeEntry
	{
		public NoticeEntry(Notice notice, double postedAt)
		{
			Notice = notice;
			PostedAt = postedAt;
			Count = 1;
		}

		public Notice Notice { get; }

		public double PostedAt { get; }

		public int Count { get; internal set; }

		public double ExpiresAt { get; internal set; }

		public double HiddenAt { get; internal set; }
	}

	public sealed class NoticeQueue
	{
		public const int MaxVisible = 2;
		public const int HistoryLimit = 20;

		private readonly double _lifetimeSeconds;
		private readonly double _cooldownSeconds;
		private readonly List<NoticeEntry> _visible = new List<NoticeEntry>();
		private readonly List<NoticeEntry> _pending = new List<NoticeEntry>();
		private readonly List<NoticeEntry> _history = new List<NoticeEntry>();
		private readonly Dictionary<string, NoticeEntry> _lastHidden = new Dictionary<string, NoticeEntry>(StringComparer.Ordinal);
		private readonly HashSet<string> _facts = new HashSet<string>(StringComparer.Ordinal);

		public NoticeQueue(double lifetimeSeconds, double cooldownSeconds)
		{
			if (lifetimeSeconds <= 0d)
			{
				throw new ArgumentOutOfRangeException(nameof(lifetimeSeconds));
			}

			if (cooldownSeconds < 0d)
			{
				throw new ArgumentOutOfRangeException(nameof(cooldownSeconds));
			}

			_lifetimeSeconds = lifetimeSeconds;
			_cooldownSeconds = cooldownSeconds;
		}

		public event Action Changed;

		public IReadOnlyList<NoticeEntry> Visible => _visible;

		public IReadOnlyList<NoticeEntry> History => _history;

		public int PendingCount => _pending.Count;

		public bool Post(Notice notice, double now)
		{
			if (notice == null)
			{
				throw new ArgumentNullException(nameof(notice));
			}

			if (notice.FactId != null && !_facts.Add(notice.FactId))
			{
				return false;
			}

			NoticeEntry shown = Find(_visible, notice.GroupKey) ?? Find(_pending, notice.GroupKey);

			if (shown != null)
			{
				shown.Count++;
				shown.ExpiresAt = now + _lifetimeSeconds;
				Changed?.Invoke();

				return true;
			}

			NoticeEntry entry;

			if (_lastHidden.TryGetValue(notice.GroupKey, out NoticeEntry recent) && now - recent.HiddenAt < _cooldownSeconds)
			{
				entry = recent;
				entry.Count++;
				_lastHidden.Remove(notice.GroupKey);
			}
			else
			{
				entry = new NoticeEntry(notice, now);
				Remember(entry);
			}

			if (_visible.Count < MaxVisible)
			{
				Show(entry, now);
			}
			else
			{
				_pending.Add(entry);
			}

			Changed?.Invoke();

			return true;
		}

		public void Tick(double now)
		{
			bool changed = false;

			for (int i = _visible.Count - 1; i >= 0; i--)
			{
				NoticeEntry entry = _visible[i];

				if (!entry.Notice.RequiresAction && now >= entry.ExpiresAt)
				{
					Hide(i, now);
					changed = true;
				}
			}

			if (changed)
			{
				Promote(now);
				Changed?.Invoke();
			}
		}

		public bool Dismiss(NoticeEntry entry, double now)
		{
			int index = _visible.IndexOf(entry);

			if (index < 0)
			{
				return false;
			}

			Hide(index, now);
			Promote(now);
			Changed?.Invoke();

			return true;
		}

		public void Clear()
		{
			_visible.Clear();
			_pending.Clear();
			_history.Clear();
			_lastHidden.Clear();
			_facts.Clear();
			Changed?.Invoke();
		}

		private void Show(NoticeEntry entry, double now)
		{
			entry.ExpiresAt = now + _lifetimeSeconds;
			_visible.Add(entry);
		}

		private void Hide(int index, double now)
		{
			NoticeEntry entry = _visible[index];
			entry.HiddenAt = now;
			_lastHidden[entry.Notice.GroupKey] = entry;
			_visible.RemoveAt(index);
		}

		private void Promote(double now)
		{
			while (_visible.Count < MaxVisible && _pending.Count > 0)
			{
				NoticeEntry next = _pending[0];
				_pending.RemoveAt(0);
				Show(next, now);
			}
		}

		private void Remember(NoticeEntry entry)
		{
			_history.Add(entry);

			if (_history.Count > HistoryLimit)
			{
				_history.RemoveAt(0);
			}
		}

		private static NoticeEntry Find(List<NoticeEntry> entries, string groupKey)
		{
			foreach (NoticeEntry entry in entries)
			{
				if (entry.Notice.GroupKey == groupKey)
				{
					return entry;
				}
			}

			return null;
		}
	}
}
