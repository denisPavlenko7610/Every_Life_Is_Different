using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.UI.Common;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class UiRouterLeaveConfirmTests
	{
		private const string MenuPauseOwner = "ui.pause-menu";
		private const string LoadingPauseOwner = "ui.loading";
		private const string ManualPauseOwner = "manual";

		[Test]
		public void LeaveConfirmOpensOnlyOverThePauseMenu()
		{
			GameClock clock = new GameClock(new GameClockSettings());
			using UiRouter router = new UiRouter(clock);

			Assert.IsFalse(router.Open(UiRoute.LeaveConfirm));
			Assert.IsTrue(router.Open(UiRoute.Context));
			Assert.IsFalse(router.Open(UiRoute.LeaveConfirm));
			Assert.IsTrue(router.Back());
			Assert.IsTrue(router.Open(UiRoute.Pause));
			Assert.IsTrue(router.Open(UiRoute.LeaveConfirm));
			Assert.IsFalse(router.Open(UiRoute.LeaveConfirm));
			Assert.AreEqual(UiRoute.LeaveConfirm, router.Current);
			Assert.IsFalse(router.Open(UiRoute.Build));
			Assert.IsFalse(router.Open(UiRoute.Context));
			Assert.IsFalse(router.AllowsWorldClick);
			Assert.IsFalse(router.AllowsCamera);
		}

		[Test]
		public void EscapeFromLeaveConfirmReturnsToThePauseMenuAndKeepsOnlyItsPause()
		{
			GameClock clock = new GameClock(new GameClockSettings());
			clock.RequestPause(ManualPauseOwner);
			using UiRouter router = new UiRouter(clock);

			Assert.IsTrue(router.Back());
			Assert.IsTrue(router.Open(UiRoute.LeaveConfirm));
			CollectionAssert.AreEquivalent(new[] { ManualPauseOwner, MenuPauseOwner }, clock.PauseOwners);

			Assert.IsTrue(router.Back());
			Assert.AreEqual(UiRoute.Pause, router.Current);
			Assert.IsTrue(clock.IsPausedBy(MenuPauseOwner));

			Assert.IsTrue(router.Back());
			Assert.AreEqual(UiRoute.Live, router.Current);
			CollectionAssert.AreEqual(new[] { ManualPauseOwner }, clock.PauseOwners);
		}

		[Test]
		public void ClosingThePauseMenuDropsTheConfirmationAndReleasesThePause()
		{
			GameClock clock = new GameClock(new GameClockSettings());
			using UiRouter router = new UiRouter(clock);

			Assert.IsTrue(router.Back());
			Assert.IsTrue(router.Open(UiRoute.LeaveConfirm));
			Assert.IsTrue(router.Close(UiRoute.Pause));

			Assert.AreEqual(UiRoute.Live, router.Current);
			Assert.IsFalse(router.Contains(UiRoute.LeaveConfirm));
			Assert.IsFalse(clock.IsPaused);
		}

		[Test]
		public void LoadingFromTheConfirmationRefusesEscapeAndFailureReturnsToIt()
		{
			GameClock clock = new GameClock(new GameClockSettings());
			using UiRouter router = new UiRouter(clock);

			Assert.IsTrue(router.Back());
			Assert.IsTrue(router.Open(UiRoute.LeaveConfirm));
			Assert.IsTrue(router.Open(UiRoute.Loading));
			Assert.IsFalse(router.Open(UiRoute.Loading));
			Assert.IsFalse(router.Back());
			Assert.AreEqual(UiRoute.Loading, router.Current);
			CollectionAssert.AreEquivalent(new[] { MenuPauseOwner, LoadingPauseOwner }, clock.PauseOwners);

			Assert.IsTrue(router.Close(UiRoute.Loading));
			Assert.AreEqual(UiRoute.LeaveConfirm, router.Current);
			CollectionAssert.AreEqual(new[] { MenuPauseOwner }, clock.PauseOwners);
		}

		[Test]
		public void DisposeReleasesEveryPauseOwnedByTheConfirmationStack()
		{
			GameClock clock = new GameClock(new GameClockSettings());
			UiRouter router = new UiRouter(clock);

			Assert.IsTrue(router.Back());
			Assert.IsTrue(router.Open(UiRoute.LeaveConfirm));
			Assert.IsTrue(router.Open(UiRoute.Loading));
			router.Dispose();

			Assert.IsFalse(clock.IsPaused);
			Assert.IsFalse(router.Open(UiRoute.LeaveConfirm));
		}
	}
}
