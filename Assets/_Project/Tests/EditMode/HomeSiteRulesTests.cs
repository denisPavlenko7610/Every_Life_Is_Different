using System;
using LifeSim.Gameplay.Housing;
using NUnit.Framework;

namespace LifeSim.EditModeTests
{
	public sealed class HomeSiteRulesTests
	{
		[Test]
		public void CheckRejectsNullPlansAndSurroundings()
		{
			HomePlan plan = new HomePlan(4, 4);
			HomeSurroundings surroundings = HomeSurroundings.Empty;

			Assert.Throws<ArgumentNullException>(() => HomeSiteRules.Check(null, plan, surroundings));
			Assert.Throws<ArgumentNullException>(() => HomeSiteRules.Check(plan, null, surroundings));
			Assert.Throws<ArgumentNullException>(() => HomeSiteRules.Check(plan, plan, null));
		}

		[Test]
		public void CheckAcceptsUnchangedPlan()
		{
			HomePlan plan = new HomePlan(4, 4);

			Assert.That(HomeSiteRules.Check(plan, plan.Clone(), HomeSurroundings.Empty), Is.EqualTo(HomeEditFailure.None));
		}
	}
}