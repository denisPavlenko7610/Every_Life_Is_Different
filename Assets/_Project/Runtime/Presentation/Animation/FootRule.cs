using UnityEngine;

namespace LifeSim.Presentation.Animation
{
	public readonly struct FootRule
	{
		public readonly float Floor;
		public readonly float Lowest;
		public readonly bool FollowsFloor;
		public readonly bool Plants;
		public readonly bool StaysPut;
		public readonly bool HasReach;
		public readonly Pose Seat;
		public readonly float Reach;

		private FootRule(float floor, float lowest, bool followsFloor, bool plants, bool staysPut, bool hasReach, Pose seat, float reach)
		{
			Floor = floor;
			Lowest = lowest;
			FollowsFloor = followsFloor;
			Plants = plants;
			StaysPut = staysPut;
			HasReach = hasReach;
			Seat = seat;
			Reach = reach;
		}

		public static FootRule Standing(float floor)
		{
			return new FootRule(floor, floor, true, true, false, false, default, 0f);
		}

		public static FootRule Lifted(float lowest)
		{
			return new FootRule(lowest, lowest, false, false, false, false, default, 0f);
		}

		public static FootRule Free()
		{
			return Lifted(float.NegativeInfinity);
		}

		public FootRule WithReach(Pose seat, float reach)
		{
			return new FootRule(Floor, Lowest, FollowsFloor, Plants, StaysPut, true, seat, reach);
		}

		public FootRule Sliding()
		{
			return new FootRule(Floor, Lowest, FollowsFloor, false, false, HasReach, Seat, Reach);
		}

		public FootRule Still()
		{
			return new FootRule(Floor, Lowest, FollowsFloor, Plants, true, HasReach, Seat, Reach);
		}
	}
}
