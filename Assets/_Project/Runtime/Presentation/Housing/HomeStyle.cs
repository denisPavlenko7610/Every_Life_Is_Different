using System;
using LifeSim.Gameplay.Housing;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	[Serializable]
	public sealed class HomeStyle
	{
		public Material Siding;
		public Material Plaster;
		public Material Trim;
		public Material Foundation;
		public Material WindowGlass;
		public Material Shutter;
		public Material FlowerBox;
		public Material Leaves;
		public Material Petal;
		public Material OtherPetal;
		public Material FrontDoor;
		public Material InnerDoor;
		public Material DoorGlass;
		public Material Knob;
		public Material LampMetal;
		public Material LampGlow;
		public Material[] Finishes;
		public Material Roof;
		public Material Wood;
		public Material LightWood;
		public Material Tile;
		public Material Stone;
		public Material Lawn;
		public Material Path;
		public Material PoolTiles;
		public Material Coping;
		public Material Water;
		public Material Steel;
		public GameObject[] Plants;
		public Material PreviewAccepted;
		public Material PreviewRefused;
		public Material Grid;

		public GameObject Plant(HomePlant plant)
		{
			return Plants[(int)plant];
		}

		public Material Finish(HomeWallFinish finish)
		{
			return finish == HomeWallFinish.None
				? throw new ArgumentOutOfRangeException(nameof(finish), "A bare wall has no finish material.")
				: Finishes[(int)finish - 1];
		}

		public Material Floor(HomeFloor floor)
		{
			switch (floor)
			{
				case HomeFloor.Wood:
					return Wood;
				case HomeFloor.LightWood:
					return LightWood;
				case HomeFloor.Tile:
					return Tile;
				case HomeFloor.Stone:
					return Stone;
				default:
					throw new ArgumentOutOfRangeException(nameof(floor), "The floor has no material.");
			}
		}
	}
}
