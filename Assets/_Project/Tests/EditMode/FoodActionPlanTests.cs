using System;
using LifeSim.Gameplay.Actions;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class FoodActionPlanTests
	{
		[Test]
		public void ConstructorCreatesPlanAndCapturesEquipmentSnapshot()
		{
			string[] equipmentIds = { "counter.basic", "oven.basic" };
			FoodActionPlan plan = new FoodActionPlan(
				FoodActionKind.TakeFood,
				"take_food",
				"apple",
				string.Empty,
				"fridge.1",
				1,
				0,
				equipmentIds);

			equipmentIds[0] = "changed";

			Assert.That(plan.Kind, Is.EqualTo(FoodActionKind.TakeFood));
			Assert.That(plan.ActionId, Is.EqualTo("take_food"));
			Assert.That(plan.FoodId, Is.EqualTo("apple"));
			Assert.That(plan.StorageId, Is.EqualTo("fridge.1"));
			Assert.That(plan.DurationTicks, Is.EqualTo(1));
			Assert.That(plan.SkillLevel, Is.Zero);
			Assert.That(plan.EquipmentIds, Is.EqualTo(new[] { "counter.basic", "oven.basic" }));

			FoodActionPlanSnapshot snapshot = plan.CaptureSnapshot();
			snapshot.EquipmentIds[0] = "snapshot.changed";

			Assert.That(snapshot.Configured, Is.True);
			Assert.That(snapshot.ActionId, Is.EqualTo(plan.ActionId));
			Assert.That(snapshot.EquipmentIds, Is.EqualTo(new[] { "snapshot.changed", "oven.basic" }));
			Assert.That(plan.EquipmentIds[0], Is.EqualTo("counter.basic"));
		}

		[Test]
		public void ConstructorRejectsUnknownKind()
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => new FoodActionPlan(
				(FoodActionKind)int.MaxValue,
				"take_food",
				"apple",
				string.Empty,
				"fridge.1",
				1,
				0,
				new string[0]));
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void ConstructorRejectsEmptyActionId(string actionId)
		{
			Assert.Throws<ArgumentException>(() => CreateTakeFoodPlan(actionId: actionId));
		}

		[TestCase(0)]
		[TestCase(-1)]
		public void ConstructorRejectsNonPositiveDuration(int durationTicks)
		{
			Assert.Throws<ArgumentException>(() => CreateTakeFoodPlan(durationTicks: durationTicks));
		}

		[Test]
		public void ConstructorRejectsNegativeSkillLevel()
		{
			Assert.Throws<ArgumentException>(() => CreateTakeFoodPlan(skillLevel: -1));
		}

		[Test]
		public void ConstructorRejectsPurchaseRequestForNonPurchasePlan()
		{
			FoodPurchaseRequest request = new FoodPurchaseRequest("shop.1", "fridge.1", "bread", 1);

			Assert.Throws<ArgumentException>(() => CreateTakeFoodPlan(purchaseRequest: request));
		}

		[Test]
		public void ConstructorRequiresPurchaseRequestForPurchasePlan()
		{
			Assert.Throws<ArgumentNullException>(() => new FoodActionPlan(
				FoodActionKind.BuyFood,
				"buy_food",
				string.Empty,
				string.Empty,
				string.Empty,
				1,
				0,
				new string[0]));
		}

		private static FoodActionPlan CreateTakeFoodPlan(
			string actionId = "take_food",
			int durationTicks = 1,
			int skillLevel = 0,
			FoodPurchaseRequest purchaseRequest = null)
		{
			return new FoodActionPlan(
				FoodActionKind.TakeFood,
				actionId,
				"apple",
				string.Empty,
				"fridge.1",
				durationTicks,
				skillLevel,
				new string[0],
				purchaseRequest);
		}
	}
}