using LifeSim.Interaction.Domain;

namespace LifeSim.Interaction.Presentation
{
	public static class ActionMessages
	{
		public const string SlotOccupiedKey = "msg.slot_occupied";
		public const string ApproachTimeoutKey = "msg.approach_timeout";
		public const string UnreachableKey = "msg.unreachable";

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
				default:
					return null;
			}
		}
	}
}
