using System;

namespace LifeSim.Gameplay.Needs
{
	public static class NeedKinds
	{
		public const int Count = 5;

		public static string ParameterName(NeedKind need)
		{
			switch (need)
			{
				case NeedKind.Hunger:
					return "hunger";
				case NeedKind.Energy:
					return "energy";
				case NeedKind.Hygiene:
					return "hygiene";
				case NeedKind.Social:
					return "social";
				case NeedKind.Fun:
					return "fun";
				default:
					throw new ArgumentOutOfRangeException(nameof(need), "Unknown need.");
			}
		}

		public static int Index(NeedKind need)
		{
			ParameterName(need);

			return (int)need;
		}
	}
}
