using System;
using LifeSim.Gameplay.Simulation;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class TravelRouteTests
	{
		private static readonly WorldPosition Origin = new WorldPosition(0f, 0f, 0f);
		private static readonly WorldPosition Corner = new WorldPosition(3f, 0f, 0f);
		private static readonly WorldPosition Destination = new WorldPosition(3f, 4f, 0f);

		[Test]
		public void DurationAndPositionUseTheFullNavMeshPolylineAndBaseSpeed()
		{
			TravelRoute route = new TravelRoute(new[] { Origin, Corner, Destination }, 2f);

			Assert.That(route.Distance, Is.EqualTo(7f).Within(0.001f));
			Assert.That(route.DurationTicks, Is.EqualTo(4));
			Assert.That(route.PositionAtTick(1).X, Is.EqualTo(2f).Within(0.001f));
			Assert.That(route.PositionAtTick(2).X, Is.EqualTo(3f).Within(0.001f));
			Assert.That(route.PositionAtTick(2).Y, Is.EqualTo(1f).Within(0.001f));
			Assert.That(route.PositionAtTick(4), Is.EqualTo(Destination));
		}

		[Test]
		public void ZeroLengthRouteCompletesWithoutAdvancingGameTime()
		{
			TravelRoute route = new TravelRoute(new[] { Origin, Origin }, 1f);

			Assert.That(route.DurationTicks, Is.Zero);
			Assert.That(route.PositionAtTick(0), Is.EqualTo(Origin));
		}

		[Test]
		public void ConstructorRejectsInvalidSpeedAndEmptyRoute()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new TravelRoute(new[] { Origin }, 0f));
			Assert.Throws<ArgumentOutOfRangeException>(() => new TravelRoute(new[] { Origin }, float.NaN));
			Assert.Throws<ArgumentException>(() => new TravelRoute(Array.Empty<WorldPosition>(), 1f));
		}

		[Test]
		public void PositionAtTickRejectsNegativeTick()
		{
			TravelRoute route = new TravelRoute(new[]
			{
				Origin,
				new WorldPosition(10f, 0f, 0f)
			}, 1f);

			Assert.Throws<ArgumentOutOfRangeException>(() => route.PositionAtTick(-1));
		}

		[Test]
		public void SnapshotPreservesRouteAndTravelProgressPosition()
		{
			TravelRoute route = new TravelRoute(new[] { Origin, Corner, Destination }, 2f);
			TravelRouteSnapshot snapshot = route.CaptureSnapshot();

			Assert.That(TravelRoute.TryRestoreSnapshot(snapshot, out TravelRoute restored), Is.True);
			Assert.That(restored.DurationTicks, Is.EqualTo(route.DurationTicks));
			Assert.That(restored.PositionAtTick(3), Is.EqualTo(route.PositionAtTick(3)));
		}
	}
}