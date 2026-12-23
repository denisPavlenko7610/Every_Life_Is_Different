using System;
using LifeSim.Gameplay.Housing;
using NUnit.Framework;

namespace LifeSim.EditModeTests
{
	public sealed class HomeYardRulesTests
	{
		[Test]
		public void SettleRejectsNullAndNormalizesPathUnderFloor()
		{
			Assert.Throws<ArgumentNullException>(() => HomeYardRules.Settle(null));

			HomePlan plan = new HomePlan(4, 4);
			plan.SetFloor(1, 1, HomeFloor.Wood);
			plan.SetGround(1, 1, HomeGround.Path);

			HomeYardRules.Settle(plan);

			Assert.That(plan.GroundAt(1, 1), Is.EqualTo(HomeGround.Lawn));
		}

		[Test]
		public void FindConflictRejectsNullAndReportsPoolAndPlantConflicts()
		{
			Assert.Throws<ArgumentNullException>(() => HomeYardRules.FindConflict(null));
			Assert.That(HomeYardRules.FindConflict(new HomePlan(4, 4)), Is.EqualTo(HomeYardConflict.None));

			HomePlan narrowPool = new HomePlan(4, 4);
			for (int z = 1; z <= 2; z++)
			{
				for (int x = 1; x <= 2; x++)
				{
					narrowPool.SetGround(x, z, HomeGround.Pool);
				}
			}

			Assert.That(HomeYardRules.FindConflict(narrowPool), Is.EqualTo(HomeYardConflict.PoolTooNarrow));

			HomePlan coveredPool = new HomePlan(4, 4);
			coveredPool.SetGround(1, 1, HomeGround.Pool);
			coveredPool.AddWall(new HomeEdge(1, 1, HomeAxis.X));
			Assert.That(HomeYardRules.FindConflict(coveredPool), Is.EqualTo(HomeYardConflict.PoolCovered));

			HomePlan coveredPlant = new HomePlan(4, 4);
			coveredPlant.SetPlant(2, 2, HomePlant.Pine);
			coveredPlant.SetFloor(1, 1, HomeFloor.Wood);
			Assert.That(HomeYardRules.FindConflict(coveredPlant), Is.EqualTo(HomeYardConflict.PlantCovered));
		}
	}
}