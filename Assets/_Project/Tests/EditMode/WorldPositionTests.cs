using LifeSim.Gameplay.Simulation;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class WorldPositionTests
	{
		[Test]
		public void RejectsNonFiniteCoordinates()
		{
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new WorldPosition(float.NaN, 0f, 0f));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new WorldPosition(0f, float.PositiveInfinity, 0f));
			Assert.Throws<System.ArgumentOutOfRangeException>(() => new WorldPosition(0f, 0f, float.NegativeInfinity));
		}

		[Test]
		public void DistanceRejectsOverflowAndReturnsFiniteDistance()
		{
			WorldPosition origin = new WorldPosition(0f, 0f, 0f);
			Assert.That(origin.DistanceTo(new WorldPosition(3f, 4f, 0f)), Is.EqualTo(5f));

			WorldPosition maximum = new WorldPosition(float.MaxValue, 0f, 0f);
			WorldPosition negativeMaximum = new WorldPosition(-float.MaxValue, 0f, 0f);
			Assert.Throws<System.ArgumentOutOfRangeException>(() => maximum.DistanceTo(negativeMaximum));
		}

		[Test]
		public void LerpClampsToEndpointsAndInterpolatesBetweenThem()
		{
			WorldPosition from = new WorldPosition(0f, 2f, 4f);
			WorldPosition to = new WorldPosition(10f, 12f, 14f);

			Assert.That(WorldPosition.Lerp(from, to, -1f), Is.EqualTo(from));
			Assert.That(WorldPosition.Lerp(from, to, 0.5f), Is.EqualTo(new WorldPosition(5f, 7f, 9f)));
			Assert.That(WorldPosition.Lerp(from, to, 2f), Is.EqualTo(to));
		}
	}
}