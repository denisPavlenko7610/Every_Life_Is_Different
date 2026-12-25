using LifeSim.Gameplay.Economy;

namespace LifeSim.Gameplay.Actions
{
	public readonly struct ActionAvailability
	{
		public const string UnavailableReasonKey = "error.action_unavailable";
		public const string BusyReasonKey = "error.busy";
		public const string BusyHintKey = "hint.busy";
		public const string UnreachableReasonKey = "error.unreachable";
		public const string UnreachableHintKey = "hint.unreachable";
		public const string MoneyReasonKey = "error.money";
		public const string MoneyHintKey = "hint.money";
		public const string TiredReasonKey = "error.too_tired";
		public const string TiredHintKey = "hint.too_tired";
		public const string HungryReasonKey = "error.too_hungry";
		public const string HungryHintKey = "hint.too_hungry";

		public ActionAvailability(string reasonKey, string hintKey)
		{
			ReasonKey = reasonKey;
			HintKey = hintKey;
		}

		public bool IsAvailable => ReasonKey == null;

		public string ReasonKey { get; }

		public string HintKey { get; }

		public static ActionAvailability Available => default;

		public static ActionAvailability For(ActionFailure failure)
		{
			switch (failure)
			{
				case ActionFailure.None:
					return Available;
				case ActionFailure.TooTired:
					return new ActionAvailability(TiredReasonKey, TiredHintKey);
				case ActionFailure.TooHungry:
					return new ActionAvailability(HungryReasonKey, HungryHintKey);
				default:
					return new ActionAvailability(UnavailableReasonKey, null);
			}
		}

		public static ActionAvailability Evaluate(bool isContentAvailable, bool isSlotFree, bool isReachable, Money cost, Money balance)
		{
			if (!isContentAvailable)
			{
				return new ActionAvailability(UnavailableReasonKey, null);
			}

			if (!isSlotFree)
			{
				return new ActionAvailability(BusyReasonKey, BusyHintKey);
			}

			if (!isReachable)
			{
				return new ActionAvailability(UnreachableReasonKey, UnreachableHintKey);
			}

			if (cost > balance)
			{
				return new ActionAvailability(MoneyReasonKey, MoneyHintKey);
			}

			return Available;
		}
	}
}
