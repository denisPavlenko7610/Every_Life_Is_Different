using System;
using LifeSim.Gameplay.World;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class WorldLayoutIdTests
	{
		[Test]
		public void AppendBuildsHierarchicalIdsAndRejectsDotsInLocalId()
		{
			Assert.That(WorldLayoutId.Append(null, "lot"), Is.EqualTo("lot"));
			Assert.That(WorldLayoutId.Append(string.Empty, "lot"), Is.EqualTo("lot"));
			Assert.That(WorldLayoutId.Append("city", "lot"), Is.EqualTo("city.lot"));
			Assert.Throws<ArgumentException>(() => WorldLayoutId.Append("city", "lot.unit"));
		}
	}
}