using LifeSim.Gameplay.Housing;

namespace LifeSim.Presentation.Housing
{
	public readonly struct BuildVariants
	{
		public readonly HomeFloor Floor;
		public readonly HomeFence Fence;
		public readonly HomePlant Plant;
		public readonly HomeWallFinish Finish;
		public readonly bool WholeRoom;

		public BuildVariants(HomeFloor floor, HomeFence fence, HomePlant plant, HomeWallFinish finish, bool wholeRoom)
		{
			Floor = floor;
			Fence = fence;
			Plant = plant;
			Finish = finish;
			WholeRoom = wholeRoom;
		}
	}
}
