using System;
using RD.Foundation;

namespace LifeSim.Presentation.UI.Onboarding
{
	public enum FirstRunHint
	{
		Camera,
		Selection,
		TimeSpeed
	}

	public sealed class FirstRunHints
	{
		public const string FinishedKey = "first_run_hints";
		private const string FinishedValue = "finished";
		private const int AllDone = (1 << (int)FirstRunHint.Camera) | (1 << (int)FirstRunHint.Selection) | (1 << (int)FirstRunHint.TimeSpeed);

		private readonly IKeyValueStore _store;
		private int _done;

		public FirstRunHints(IKeyValueStore store)
		{
			_store = store ?? throw new ArgumentNullException(nameof(store));

			if (_store.TryRead(FinishedKey, out string value) && value == FinishedValue)
			{
				_done = AllDone;
			}
		}

		public event Action Changed;

		public bool IsFinished => _done == AllDone;

		public FirstRunHint? Current
		{
			get
			{
				for (FirstRunHint hint = FirstRunHint.Camera; hint <= FirstRunHint.TimeSpeed; hint++)
				{
					if ((_done & (1 << (int)hint)) == 0)
					{
						return hint;
					}
				}

				return null;
			}
		}

		public void Complete(FirstRunHint hint)
		{
			Mark(1 << (int)hint);
		}

		public void Skip()
		{
			Mark(AllDone);
		}

		private void Mark(int hints)
		{
			if ((_done | hints) == _done)
			{
				return;
			}

			_done |= hints;

			if (IsFinished)
			{
				_store.Write(FinishedKey, FinishedValue);
				_store.Flush();
			}

			Changed?.Invoke();
		}
	}
}
