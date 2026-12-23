using System;
using LifeSim.Gameplay.AI;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class NpcUtilityWeightsTests
	{
		[Test]
		public void Constructor_RejectsAllZeroWeights()
		{
			ArgumentException exception = Assert.Throws<ArgumentException>(() =>
				new NpcUtilityWeights(0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m, 0m));

			Assert.That(exception.Message, Is.EqualTo("At least one utility weight must be positive."));
		}
	}
}