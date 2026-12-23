using LifeSim.Gameplay.Housing;

namespace LifeSim.Presentation.Housing
{
	public readonly struct BuildVariants
	{
		public readonly HomeFloor Floor;
		public readonly HomeFence Fence;
		public readonly HomePlant Plant;

		public BuildVariants(HomeFloor floor, HomeFence fence, HomePlant plant)
		{
			Floor = floor;
			Fence = fence;
			Plant = plant;
		}
	}
}
