using System;
using LifeSim.Gameplay.Housing;
using UnityEngine;

namespace LifeSim.Editor.World
{
	public static class HomeInteriorLayout
	{
		private const int PlanWidth = 52;
		private const int PlanDepth = 72;
		private const int Left = 19;
		private const int Front = 10;
		private const int HouseWidth = 14;
		private const int HouseDepth = 12;
		private const int PartitionLine = 7;
		private const int BathroomLine = 9;
		private const int PassageStart = 5;

		private const int FenceLeft = 1;
		private const int FenceRight = PlanWidth - 1;
		private const int FenceFront = 1;
		private const int FenceChange = 16;
		private const int FenceRear = PlanDepth - 1;
		private const int SteppingStones = 7;

		private static readonly HomePlanting[] YardPlants =
		{
			new HomePlanting(7, 7, HomePlant.FreshTree),
			new HomePlanting(46, 7, HomePlant.BlossomTree),
			new HomePlanting(7, 64, HomePlant.DeepTree),
			new HomePlanting(45, 63, HomePlant.FreshTree),
			new HomePlanting(37, 66, HomePlant.Pine),
			new HomePlanting(48, 13, HomePlant.FlowerBush),
			new HomePlanting(48, 17, HomePlant.Bush),
			new HomePlanting(3, 13, HomePlant.Bush),
			new HomePlanting(4, 18, HomePlant.FlowerBush),
			new HomePlanting(11, 69, HomePlant.FlowerBush),
			new HomePlanting(14, 69, HomePlant.Bush),
			new HomePlanting(17, 69, HomePlant.Bush),
			new HomePlanting(20, 69, HomePlant.FlowerBush),
			new HomePlanting(23, 69, HomePlant.Bush),
			new HomePlanting(26, 69, HomePlant.Bush),
			new HomePlanting(29, 69, HomePlant.FlowerBush)
		};

		private static readonly (string Id, string Good, float X, float Z, int Turns)[] Items =
		{
			("sofa_basic", "sofa_basic", -2.3f, 0.75f, 0),
			("chair_padded", "chair_padded", 1.25f, 0.85f, 0),
			("chair_office", "chair_office", -0.6f, 4.6f, 0),
			("bed_basic", "bed_basic", -2.85f, 4.86f, 2),
			("fridge_basic", "fridge_basic", 3.05f, 0.46f, 3),
			("counter_basic", "counter_basic", 3.09f, 1.06f, 3),
			("sink_kitchen", "sink_kitchen", 3.09f, 1.57f, 3),
			("counter_basic.2", "counter_basic", 3.09f, 2.08f, 3),
			("shower_basic", "shower_basic", 2.85f, 5.36f, 2),
			("toilet_basic", "toilet_basic", 1.65f, 5.42f, 2),
			("sink_bath", "sink_bath", 1.33f, 3.95f, 1),
			("tv_basic", "tv_basic", -2.3f, 3.15f, 2),
			("bookshelf_basic", "bookshelf_basic", 0.74f, 4.15f, 3),
			("computer_basic", "computer_basic", -0.6f, 5.47f, 2),
			("table_basic", "table_basic", 1.25f, 1.62f, 0),
			("nightstand", "nightstand", -2.07f, 5.6f, 2)
		};

		private static readonly (string Id, string Good, float X, float Z, int Turns, string Support)[] Tableware =
		{
			("kettle", "kettle", 3.22f, 2.25f, 3, "counter_basic.2"),
			("cup_saucer", "cup_saucer", 3.2f, 2.09f, 3, "counter_basic.2"),
			("towel_stack", "towel_stack", 3.22f, 1.92f, 3, "counter_basic.2")
		};

		public static readonly Vector2 PlanOrigin = new Vector2(-13f, -5f);
		public static readonly Rect PlanArea = new Rect(PlanOrigin, new Vector2(PlanWidth, PlanDepth) * HomePlan.CellSize);
		public static readonly RectInt House = new RectInt(Left, Front, HouseWidth, HouseDepth);
		public static readonly RectInt Porch = new RectInt(Left + 4, Front - 4, 6, 4);

		public static HomePlan CreatePlan()
		{
			HomePlan plan = new HomePlan(PlanWidth, PlanDepth);
			plan = Build(plan, HomeEdit.Room(Left, Front, Left + HouseWidth, Front + HouseDepth));
			plan = Build(plan, HomeEdit.Wall(Left, Front + PartitionLine, Left + PassageStart, Front + PartitionLine));
			plan = Build(plan, HomeEdit.Wall(Left + BathroomLine, Front + PartitionLine, Left + HouseWidth, Front + PartitionLine));
			plan = Build(plan, HomeEdit.Wall(Left + BathroomLine, Front + PartitionLine, Left + BathroomLine, Front + HouseDepth));
			plan = Build(plan, HomeEdit.PaintFloor(Left + BathroomLine, Front + PartitionLine, Left + HouseWidth - 1, Front + HouseDepth - 1, HomeFloor.Tile));
			plan = Build(plan, HomeEdit.Door(new HomeEdge(Left + 6, Front, HomeAxis.X)));
			plan = Build(plan, HomeEdit.Door(new HomeEdge(Left + 11, Front + PartitionLine, HomeAxis.X)));

			foreach (int x in new[] { 2, 10 })
			{
				plan = Build(plan, HomeEdit.Window(new HomeEdge(Left + x, Front, HomeAxis.X)));
			}

			foreach (int x in new[] { 3, 10 })
			{
				plan = Build(plan, HomeEdit.Window(new HomeEdge(Left + x, Front + HouseDepth, HomeAxis.X)));
			}

			foreach (int x in new[] { 0, HouseWidth })
			{
				foreach (int z in new[] { 2, 8 })
				{
					plan = Build(plan, HomeEdit.Window(new HomeEdge(Left + x, Front + z, HomeAxis.Z)));
				}
			}

			plan = BuildYard(plan);

			foreach ((string id, string good, float x, float z, int turns) in Items)
			{
				plan.SetItem(new HomeFurnishing(id, good, Centimetres(x - PlanOrigin.x), Centimetres(z - PlanOrigin.y), turns));
			}

			foreach ((string id, string good, float x, float z, int turns, string support) in Tableware)
			{
				plan.SetItem(new HomeFurnishing(id, good, Centimetres(x - PlanOrigin.x), Centimetres(z - PlanOrigin.y), turns, support));
			}

			return plan;
		}

		private static int Centimetres(float metres)
		{
			return Mathf.RoundToInt(metres * 100f);
		}

		private static HomePlan BuildYard(HomePlan plan)
		{
			HomeEdit[] edits =
			{
				HomeEdit.FenceLine(FenceLeft, FenceFront, FenceRight, FenceFront, HomeFence.Picket),
				HomeEdit.FenceLine(FenceLeft, FenceFront, FenceLeft, FenceChange, HomeFence.Picket),
				HomeEdit.FenceLine(FenceRight, FenceFront, FenceRight, FenceChange, HomeFence.Picket),
				HomeEdit.FenceLine(FenceLeft, FenceChange, FenceLeft, FenceRear, HomeFence.Board),
				HomeEdit.FenceLine(FenceRight, FenceChange, FenceRight, FenceRear, HomeFence.Board),
				HomeEdit.FenceLine(FenceLeft, FenceRear, FenceRight, FenceRear, HomeFence.Board),
				HomeEdit.Gate(new HomeEdge(Left + 6, FenceFront, HomeAxis.X)),
				HomeEdit.PaintGround(Left + 5, 0, Left + 8, Front - 1, HomeGround.Path),
				HomeEdit.PaintGround(Left + 2, Front + HouseDepth, Left + 11, Front + HouseDepth + 10, HomeGround.Path)
			};

			foreach (HomeEdit edit in edits)
			{
				plan = Build(plan, edit);
			}

			for (int stone = 0; stone < SteppingStones; stone++)
			{
				int row = Front + 2 + stone * 2;
				plan = Build(plan, HomeEdit.PaintGround(Left + HouseWidth + 5, row, Left + HouseWidth + 6, row, HomeGround.Path));
			}

			foreach (HomePlanting planting in YardPlants)
			{
				plan = Build(plan, HomeEdit.PlantAt(planting.X, planting.Z, planting.Plant));
			}

			return plan;
		}

		private static HomePlan Build(HomePlan plan, HomeEdit edit)
		{
			HomeEditFailure failure = HomeEditor.TryEdit(plan, edit, out HomePlan result);

			if (failure != HomeEditFailure.None)
			{
				throw new InvalidOperationException("The authored home plan refuses " + edit.Kind + ": " + failure);
			}

			return result;
		}
	}
}
