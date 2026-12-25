using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Economy;
using LifeSim.Presentation.UI.Interaction;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class ActionAvailabilityTests
	{
		private static readonly Money Cost = Money.FromMinorUnits(1500);

		[Test]
		public void FreeReachableAffordableActionIsAvailable()
		{
			ActionAvailability result = ActionAvailability.Evaluate(true, true, true, Cost, Cost);

			Assert.That(result.IsAvailable, Is.True);
			Assert.That(result.ReasonKey, Is.Null);
			Assert.That(result.HintKey, Is.Null);
		}

		[Test]
		public void EachBlockerGivesItsReasonAndAWayOut()
		{
			ActionAvailability busy = ActionAvailability.Evaluate(true, false, true, Money.Zero, Cost);
			ActionAvailability unreachable = ActionAvailability.Evaluate(true, true, false, Money.Zero, Cost);
			ActionAvailability poor = ActionAvailability.Evaluate(true, true, true, Cost, Money.FromMinorUnits(1499));

			Assert.That((busy.IsAvailable, busy.ReasonKey, busy.HintKey), Is.EqualTo((false, ActionAvailability.BusyReasonKey, ActionAvailability.BusyHintKey)));
			Assert.That((unreachable.IsAvailable, unreachable.ReasonKey, unreachable.HintKey), Is.EqualTo((false, ActionAvailability.UnreachableReasonKey, ActionAvailability.UnreachableHintKey)));
			Assert.That((poor.IsAvailable, poor.ReasonKey, poor.HintKey), Is.EqualTo((false, ActionAvailability.MoneyReasonKey, ActionAvailability.MoneyHintKey)));
		}

		[Test]
		public void ReasonsAreReportedInPriorityOrder()
		{
			Assert.That(ActionAvailability.Evaluate(false, false, false, Cost, Money.Zero).ReasonKey, Is.EqualTo(ActionAvailability.UnavailableReasonKey));
			Assert.That(ActionAvailability.Evaluate(true, false, false, Cost, Money.Zero).ReasonKey, Is.EqualTo(ActionAvailability.BusyReasonKey));
			Assert.That(ActionAvailability.Evaluate(true, true, false, Cost, Money.Zero).ReasonKey, Is.EqualTo(ActionAvailability.UnreachableReasonKey));
		}

		[Test]
		public void ContentThatCannotStartIsReportedWithoutAHint()
		{
			ActionAvailability result = ActionAvailability.Evaluate(false, true, true, Money.Zero, Cost);

			Assert.That(result.IsAvailable, Is.False);
			Assert.That(result.ReasonKey, Is.EqualTo(ActionAvailability.UnavailableReasonKey));
			Assert.That(result.HintKey, Is.Null);
		}

		[Test]
		public void EveryExecutionFailureHasAReasonAndAHint()
		{
			foreach (ActionFailure failure in new[] { ActionFailure.SlotOccupied, ActionFailure.ApproachTimeout, ActionFailure.Unreachable, ActionFailure.TooTired, ActionFailure.TooHungry })
			{
				Assert.That(ActionMessages.KeyFor(failure), Is.Not.Null, failure.ToString());
				Assert.That(ActionMessages.HintKeyFor(failure), Is.Not.Null, failure.ToString());
			}

			Assert.That(ActionMessages.KeyFor(ActionFailure.None), Is.Null);
			Assert.That(ActionMessages.HintKeyFor(ActionFailure.None), Is.Null);
		}

		[Test]
		public void ServiceRefusalKeepsItsReasonAndAWayOut()
		{
			ActionAvailability tired = ActionAvailability.For(ActionFailure.TooTired);
			ActionAvailability hungry = ActionAvailability.For(ActionFailure.TooHungry);
			ActionAvailability other = ActionAvailability.For(ActionFailure.Unavailable);

			Assert.That(ActionAvailability.For(ActionFailure.None).IsAvailable, Is.True);
			Assert.That((tired.IsAvailable, tired.ReasonKey, tired.HintKey), Is.EqualTo((false, ActionAvailability.TiredReasonKey, ActionAvailability.TiredHintKey)));
			Assert.That((hungry.IsAvailable, hungry.ReasonKey, hungry.HintKey), Is.EqualTo((false, ActionAvailability.HungryReasonKey, ActionAvailability.HungryHintKey)));
			Assert.That((other.IsAvailable, other.ReasonKey, other.HintKey), Is.EqualTo((false, ActionAvailability.UnavailableReasonKey, (string)null)));
		}

		[Test]
		public void ComposedMessageContainsReasonAndHint()
		{
			TemplateCatalog catalog = new TemplateCatalog();
			catalog.Add("en", "r", "Reason.");
			catalog.Add("en", "h", "Hint.");
			catalog.Add("en", ActionMessages.WithHintKey, "{reason} {hint}");
			TextService text = new TextService(catalog, TextMode.Release, (locale, key, why) => { }, "en");

			Assert.That(ActionMessages.Compose(text, "r", "h"), Is.EqualTo("Reason. Hint."));
		}

		[Test]
		public void ComposedMessageWithoutAHintIsJustTheReason()
		{
			TemplateCatalog catalog = new TemplateCatalog();
			catalog.Add("en", "r", "Reason.");
			TextService text = new TextService(catalog, TextMode.Release, (locale, key, why) => { }, "en");

			Assert.That(ActionMessages.Compose(text, "r", null), Is.EqualTo("Reason."));
		}
	}
}
