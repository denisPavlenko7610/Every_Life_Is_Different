using LifeSim.Presentation.UI.Onboarding;
using NUnit.Framework;
using RD.Foundation;
using System.Collections.Generic;

namespace LifeSim.Tests.EditMode
{
	public sealed class FirstRunHintsTests
	{
		[Test]
		public void HintsAdvanceInOrderAndStayFinished()
		{
			MemoryStore store = new MemoryStore();
			FirstRunHints hints = new FirstRunHints(store);

			Assert.AreEqual(FirstRunHint.Camera, hints.Current);
			hints.Complete(FirstRunHint.Selection);
			Assert.AreEqual(FirstRunHint.Camera, hints.Current);
			hints.Complete(FirstRunHint.Camera);
			Assert.AreEqual(FirstRunHint.TimeSpeed, hints.Current);
			hints.Complete(FirstRunHint.TimeSpeed);

			Assert.IsNull(hints.Current);
			Assert.IsTrue(new FirstRunHints(store).IsFinished);
		}

		[Test]
		public void SkipFinishesOnce()
		{
			MemoryStore store = new MemoryStore();
			FirstRunHints hints = new FirstRunHints(store);
			int changes = 0;
			hints.Changed += () => changes++;

			hints.Skip();
			hints.Skip();

			Assert.AreEqual(1, changes);
			Assert.IsTrue(new FirstRunHints(store).IsFinished);
		}

		private sealed class MemoryStore : IKeyValueStore
		{
			private readonly Dictionary<string, string> _values = new Dictionary<string, string>();

			public bool TryRead(string key, out string value)
			{
				return _values.TryGetValue(key, out value);
			}

			public void Write(string key, string value)
			{
				_values[key] = value;
			}

			public void Delete(string key)
			{
				_values.Remove(key);
			}

			public void Flush()
			{
			}
		}
	}
}
