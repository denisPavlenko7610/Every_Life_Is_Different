using LifeSim.Presentation.UI.Notifications;
using NUnit.Framework;

namespace LifeSim.EditModeTests
{
	public sealed class NoticeQueueTests
	{
		private const double Lifetime = 3d;
		private const double Cooldown = 2d;

		[Test]
		public void AtMostTwoAreVisibleAndTheRestWaitInOrder()
		{
			NoticeQueue queue = new NoticeQueue(Lifetime, Cooldown);

			queue.Post(Info("a"), 0d);
			queue.Post(Info("b"), 0d);
			queue.Post(Info("c"), 0d);

			Assert.AreEqual(NoticeQueue.MaxVisible, queue.Visible.Count);
			Assert.AreEqual(1, queue.PendingCount);

			queue.Tick(Lifetime);

			Assert.AreEqual(1, queue.Visible.Count);
			Assert.AreEqual("c", queue.Visible[0].Notice.MessageKey);
			Assert.AreEqual(0, queue.PendingCount);
		}

		[Test]
		public void RepeatedNoticesGroupIntoOneCardAndExtendItsLife()
		{
			NoticeQueue queue = new NoticeQueue(Lifetime, Cooldown);

			for (int i = 0; i < 10; i++)
			{
				queue.Post(Info("done"), i * 0.5d);
			}

			Assert.AreEqual(1, queue.Visible.Count);
			Assert.AreEqual(10, queue.Visible[0].Count);
			Assert.AreEqual(4.5d + Lifetime, queue.Visible[0].ExpiresAt, 0.0001d);
			Assert.AreEqual(1, queue.History.Count);
		}

		[Test]
		public void TheSameFactIsShownExactlyOnce()
		{
			NoticeQueue queue = new NoticeQueue(Lifetime, Cooldown);
			Notice failure = new Notice(NoticeKind.Error, NoticeCategories.Action, "msg.unreachable", factId: "failed:7");

			Assert.IsTrue(queue.Post(failure, 0d));
			Assert.IsFalse(queue.Post(new Notice(NoticeKind.Error, NoticeCategories.Action, "msg.unreachable", factId: "failed:7"), 0.1d));
			Assert.AreEqual(1, queue.Visible[0].Count);
		}

		[Test]
		public void ARepeatRightAfterHidingReturnsTheSameCardWithItsCount()
		{
			NoticeQueue queue = new NoticeQueue(Lifetime, Cooldown);
			queue.Post(Info("done"), 0d);
			queue.Tick(Lifetime);

			Assert.IsTrue(queue.Post(Info("done"), Lifetime + 1d));
			Assert.AreEqual(1, queue.Visible.Count);
			Assert.AreEqual(2, queue.Visible[0].Count);
			Assert.AreEqual(1, queue.History.Count);

			queue.Tick(Lifetime * 3d);
			queue.Post(Info("done"), Lifetime * 3d + Cooldown + 0.1d);

			Assert.AreEqual(1, queue.Visible[0].Count);
			Assert.AreEqual(2, queue.History.Count);
		}

		[Test]
		public void NoticesThatNeedActionStayUntilDismissed()
		{
			NoticeQueue queue = new NoticeQueue(Lifetime, Cooldown);
			queue.Post(new Notice(NoticeKind.Error, NoticeCategories.Action, "msg.slot_occupied", "hint.busy", requiresAction: true), 0d);

			queue.Tick(Lifetime * 10d);

			Assert.AreEqual(1, queue.Visible.Count);
			Assert.IsTrue(queue.Dismiss(queue.Visible[0], Lifetime * 10d));
			Assert.AreEqual(0, queue.Visible.Count);
		}

		[Test]
		public void ClearForgetsVisiblePendingHistoryAndFacts()
		{
			NoticeQueue queue = new NoticeQueue(Lifetime, Cooldown);
			queue.Post(new Notice(NoticeKind.Error, NoticeCategories.Action, "msg.unreachable", factId: "failed:1"), 0d);
			queue.Post(Info("a"), 0d);
			queue.Post(Info("b"), 0d);

			queue.Clear();

			Assert.AreEqual(0, queue.Visible.Count);
			Assert.AreEqual(0, queue.PendingCount);
			Assert.AreEqual(0, queue.History.Count);
			Assert.IsTrue(queue.Post(new Notice(NoticeKind.Error, NoticeCategories.Action, "msg.unreachable", factId: "failed:1"), 1d));
		}

		[Test]
		public void HistoryIsSmallAndKeepsTheNewest()
		{
			NoticeQueue queue = new NoticeQueue(Lifetime, Cooldown);

			for (int i = 0; i < NoticeQueue.HistoryLimit + 5; i++)
			{
				queue.Post(Info("n" + i), i);
			}

			Assert.AreEqual(NoticeQueue.HistoryLimit, queue.History.Count);
			Assert.AreEqual("n" + (NoticeQueue.HistoryLimit + 4), queue.History[NoticeQueue.HistoryLimit - 1].Notice.MessageKey);
		}

		[Test]
		public void ArgumentsTakePartInGrouping()
		{
			NoticeQueue queue = new NoticeQueue(Lifetime, Cooldown);
			queue.Post(new Notice(NoticeKind.Success, NoticeCategories.Action, "notice.action_done", arguments: new NoticeArgument("action", "action.sleep.name")), 0d);
			queue.Post(new Notice(NoticeKind.Success, NoticeCategories.Action, "notice.action_done", arguments: new NoticeArgument("action", "action.eat.name")), 0d);

			Assert.AreEqual(2, queue.Visible.Count);
		}

		private static Notice Info(string key)
		{
			return new Notice(NoticeKind.Info, NoticeCategories.Action, key);
		}
	}
}
