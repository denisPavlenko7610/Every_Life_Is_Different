using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;

namespace LifeSim.Presentation.UI.Interaction
{
	public static class ActionMessages
	{
		public const string SlotOccupiedKey = "msg.slot_occupied";
		public const string ApproachTimeoutKey = "msg.approach_timeout";
		public const string UnreachableKey = "msg.unreachable";
		public const string BusyHintKey = "hint.busy";
		public const string UnreachableHintKey = "hint.unreachable";
		public const string WithHintKey = "msg.with_hint";
		public const string ReasonArgument = "reason";
		public const string HintArgument = "hint";

		public static string KeyFor(ActionFailure failure)
		{
			switch (failure)
			{
				case ActionFailure.SlotOccupied:
					return SlotOccupiedKey;
				case ActionFailure.ApproachTimeout:
					return ApproachTimeoutKey;
				case ActionFailure.Unreachable:
					return UnreachableKey;
				case ActionFailure.Unavailable:
					return ActionAvailability.UnavailableReasonKey;
				case ActionFailure.TooTired:
					return ActionAvailability.TiredReasonKey;
				case ActionFailure.TooHungry:
					return ActionAvailability.HungryReasonKey;
				default:
					return null;
			}
		}

		public static string HintKeyFor(ActionFailure failure)
		{
			switch (failure)
			{
				case ActionFailure.SlotOccupied:
					return BusyHintKey;
				case ActionFailure.ApproachTimeout:
				case ActionFailure.Unreachable:
					return UnreachableHintKey;
				case ActionFailure.TooTired:
					return ActionAvailability.TiredHintKey;
				case ActionFailure.TooHungry:
					return ActionAvailability.HungryHintKey;
				default:
					return null;
			}
		}

		public static string Describe(TextService text, ActionFailure failure)
		{
			string reasonKey = KeyFor(failure);

			if (reasonKey == null)
			{
				return null;
			}

			return Compose(text, reasonKey, HintKeyFor(failure));
		}

		public static string Compose(TextService text, string reasonKey, string hintKey)
		{
			if (hintKey == null)
			{
				return text.Get(reasonKey);
			}

			TextArguments arguments = new TextArguments().Text(ReasonArgument, text.Get(reasonKey)).Text(HintArgument, text.Get(hintKey));

			return text.Format(WithHintKey, arguments);
		}
	}
}
