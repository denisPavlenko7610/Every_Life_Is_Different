using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.UI.Common;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class UiRouterTests
	{
		[Test]
		public void EscapeClosesOnlyTheTopRouteAndLoadingConsumesEscape()
		{
			GameClock clock = new GameClock(new GameClockSettings());
			using UiRouter router = new UiRouter(clock);

			Assert.IsTrue(router.Open(UiRoute.Context));
			Assert.IsTrue(router.Open(UiRoute.Modal));
			Assert.IsFalse(router.AllowsWorldClick);
			Assert.IsFalse(router.AllowsCamera);
			Assert.IsFalse(clock.IsPaused);
			Assert.IsTrue(router.Back());
			Assert.AreEqual(UiRoute.Context, router.Current);
			Assert.IsTrue(router.Back());
			Assert.AreEqual(UiRoute.Live, router.Current);
			Assert.IsTrue(router.Open(UiRoute.Loading));
			Assert.IsFalse(router.Back());
			Assert.AreEqual(UiRoute.Loading, router.Current);
			Assert.IsTrue(clock.IsPaused);
		}

		[Test]
		public void BuildAndPauseOwnOnlyTheirPauseAndDisposalClearsTheOldStack()
		{
			GameClock clock = new GameClock(new GameClockSettings());
			clock.RequestPause("manual");
			clock.SetSpeed(GameSpeed.Fast);
			using UiRouter router = new UiRouter(clock);
			Assert.IsTrue(router.AllowsCamera);

			Assert.IsTrue(router.Open(UiRoute.Map));
			Assert.IsTrue(router.AllowsCamera);
			Assert.IsFalse(router.AllowsWorldClick);
			Assert.IsTrue(router.Back());
			Assert.IsTrue(router.Open(UiRoute.Build));
			Assert.IsTrue(router.Open(UiRoute.Pause));
			Assert.IsTrue(router.Back());
			Assert.AreEqual(UiRoute.Build, router.Current);
			Assert.IsTrue(clock.IsPausedBy("ui.build"));
			Assert.IsTrue(router.Back());
			Assert.IsTrue(clock.IsPausedBy("manual"));
			Assert.AreEqual(GameSpeed.Fast, clock.Speed);

			Assert.IsTrue(router.Back());
			router.Dispose();

			CollectionAssert.AreEqual(new[] { "manual" }, clock.PauseOwners);
			Assert.IsFalse(router.Open(UiRoute.Pause));
		}
	}
}
