using System.Collections.Generic;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Needs;
using NUnit.Framework;

namespace LifeSim.EditModeTests
{
	public sealed class RestBonusTests
	{
		[Test]
		public void BetterBed_RestoresMoreWithinTheLimit()
		{
			int basic = RestBonus.PercentOf(Item("bed_basic", 1, 0, "sleep"));
			int comfort = RestBonus.PercentOf(Item("bed_comfort", 2, 8, "sleep"));
			int best = RestBonus.PercentOf(Item("bed_best", 3, 20, "sleep"));

			Assert.That(basic, Is.Zero);
			Assert.That(comfort, Is.EqualTo(9));
			Assert.That(best, Is.EqualTo(RestBonus.MaximumPercent));
		}

		[Test]
		public void ItemWithoutRestAction_GivesNothing()
		{
			Assert.That(RestBonus.PercentOf(Item("chair_office", 3, 12, "work_remote")), Is.Zero);
		}

		[Test]
		public void Apply_RaisesOnlyRestoredEnergyAndFun()
		{
			IReadOnlyList<ActionEffect> effects = ActionEffectParser.Parse("energy:+80;fun:-10;hunger:+20;comfort:+2");

			IReadOnlyList<ActionEffect> improved = RestBonus.Apply(effects, 10);

			Assert.That((improved[0].Need, improved[0].Amount), Is.EqualTo((NeedKind.Energy, 88m)));
			Assert.That(improved[1].Amount, Is.EqualTo(-10m));
			Assert.That(improved[2].Amount, Is.EqualTo(20m));
			Assert.That(improved[3].Amount, Is.EqualTo(2m));
		}

		private static ItemDefinition Item(string id, int quality, int comfort, string actionId)
		{
			return new ItemDefinition(id, "bed", 100, quality, comfort, 1m, 2m, "floor", new[] { actionId }, EditionAvailability.AllEditions);
		}
	}
}
