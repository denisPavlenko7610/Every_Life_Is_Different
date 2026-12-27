using LifeSim.Gameplay.AI;
using NUnit.Framework;

namespace LifeSim.EditModeTests
{
	public sealed class NpcUtilitySnapshotValueTests
	{
		[Test]
		public void Encode_RoundsToNearestMicroUnitAwayFromZero()
		{
			Assert.That(NpcUtilitySnapshotValue.Encode(1.23456789m), Is.EqualTo(1234568L));
			Assert.That(NpcUtilitySnapshotValue.Encode(0.0000005m), Is.EqualTo(1L));
			Assert.That(NpcUtilitySnapshotValue.Encode(-0.0000005m), Is.EqualTo(-1L));
		}

		[Test]
		public void Encode_RepresentsLongBoundariesExactly()
		{
			Assert.That(NpcUtilitySnapshotValue.Encode(9223372036854.775807m), Is.EqualTo(long.MaxValue));
			Assert.That(NpcUtilitySnapshotValue.Encode(-9223372036854.775808m), Is.EqualTo(long.MinValue));
		}

		[Test]
		public void Decode_ConvertsOrdinaryAndLongBoundaryValues()
		{
			Assert.That(NpcUtilitySnapshotValue.Decode(1234567L), Is.EqualTo(1.234567m));
			Assert.That(NpcUtilitySnapshotValue.Decode(long.MaxValue), Is.EqualTo(9223372036854.775807m));
			Assert.That(NpcUtilitySnapshotValue.Decode(long.MinValue), Is.EqualTo(-9223372036854.775808m));
		}
	}
}