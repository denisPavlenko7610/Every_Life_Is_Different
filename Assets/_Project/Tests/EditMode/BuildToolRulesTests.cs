using System.Collections.Generic;
using System.Linq;
using LifeSim.Editor.Content;
using LifeSim.Editor.Furniture;
using LifeSim.Editor.World;
using LifeSim.Gameplay.Housing;
using LifeSim.Infrastructure.Content;
using LifeSim.Presentation.Housing;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class BuildToolRulesTests
	{
		private HomePlan _plan;

		[SetUp]
		public void SetUp()
		{
			HomeEditor.TryEdit(new HomePlan(20, 20), HomeEdit.Room(2, 2, 8, 8), out _plan);
		}

		[Test]
		public void HomeEditor_TryEditRejectsNullSource()
		{
			Assert.Throws<System.ArgumentNullException>(() => HomeEditor.TryEdit(null, HomeEdit.Room(2, 2, 8, 8), out HomePlan _));
		}

		[Test]
		public void WallFollowsTheLongerAxisOfTheDrag()
		{
			Assert.AreEqual(HomeEdit.Wall(2, 10, 8, 10), Edit(BuildTool.Wall, new Vector2(1.1f, 5.05f), new Vector2(3.9f, 5.6f)));
			Assert.AreEqual(HomeEdit.Wall(2, 10, 2, 16), Edit(BuildTool.Wall, new Vector2(1.1f, 5.05f), new Vector2(1.4f, 7.9f)));
			Assert.IsNull(Edit(BuildTool.Wall, Vector2.one, Vector2.one));
			Assert.IsNull(Edit(BuildTool.Room, Vector2.one, new Vector2(4f, 1.1f)));
		}

		[Test]
		public void DoorSnapsToTheWallUnderThePointer()
		{
			Assert.AreEqual(HomeEdit.Door(new HomeEdge(4, 2, HomeAxis.X)), Edit(BuildTool.Door, Vector2.zero, new Vector2(2.6f, 1.1f)));
			Assert.AreEqual(HomeEdit.Window(new HomeEdge(8, 4, HomeAxis.Z)), Edit(BuildTool.Window, Vector2.zero, new Vector2(4.1f, 2.6f)));
		}

		[Test]
		public void DemolitionPicksTheOpeningOrTheWallOrTheArea()
		{
			HomeEditor.TryEdit(_plan, HomeEdit.Door(new HomeEdge(4, 2, HomeAxis.X)), out _plan);
			Vector2 door = new Vector2(2.3f, 1.05f);
			Vector2 wall = new Vector2(1.3f, 1.05f);

			Assert.AreEqual(HomeEdit.RemoveOpening(new HomeEdge(4, 2, HomeAxis.X)), Edit(BuildTool.Demolish, door, door));
			Assert.AreEqual(HomeEdit.Demolish(2, 2, 3, 2), Edit(BuildTool.Demolish, wall, wall));
			Assert.AreEqual(HomeEdit.Demolish(1, 1, 9, 9), Edit(BuildTool.Demolish, new Vector2(0.5f, 0.5f), new Vector2(4.5f, 4.5f)));
			Assert.IsNull(Edit(BuildTool.Demolish, new Vector2(8f, 8f), new Vector2(8f, 8f)));
		}

		[Test]
		public void YardToolsPaintCellsAndSnapToNodesAndFences()
		{
			HomeEditor.TryEdit(_plan, HomeEdit.FenceLine(2, 12, 12, 12, HomeFence.Picket), out _plan);

			Assert.AreEqual(HomeEdit.FenceLine(2, 10, 8, 10, HomeFence.Hedge), Edit(BuildTool.Fence, new Vector2(1.1f, 5.05f), new Vector2(3.9f, 5.6f)));
			Assert.AreEqual(HomeEdit.Gate(new HomeEdge(4, 12, HomeAxis.X)), Edit(BuildTool.Gate, Vector2.zero, new Vector2(2.6f, 6.1f)));
			Assert.AreEqual(HomeEdit.PaintGround(10, 2, 13, 5, HomeGround.Pool), Edit(BuildTool.Pool, new Vector2(5.1f, 1.1f), new Vector2(6.9f, 2.9f)));
			Assert.IsNull(Edit(BuildTool.Pool, Vector2.one, Vector2.one));
			Assert.AreEqual(HomeEdit.PaintGround(2, 2, 2, 2, HomeGround.Path), Edit(BuildTool.Path, new Vector2(1.1f, 1.1f), new Vector2(1.2f, 1.2f)));
			Assert.AreEqual(HomeEdit.PlantAt(14, 14, HomePlant.Pine), Edit(BuildTool.Plant, Vector2.zero, new Vector2(7.1f, 6.9f)));
		}

		[Test]
		public void DemolitionPicksThePlantTheGateThePathAndThePool()
		{
			HomeEditor.TryEdit(_plan, HomeEdit.FenceLine(2, 12, 12, 12, HomeFence.Picket), out _plan);
			HomeEditor.TryEdit(_plan, HomeEdit.Gate(new HomeEdge(4, 12, HomeAxis.X)), out _plan);
			HomeEditor.TryEdit(_plan, HomeEdit.PlantAt(15, 15, HomePlant.Bush), out _plan);
			HomeEditor.TryEdit(_plan, HomeEdit.PaintGround(12, 2, 16, 6, HomeGround.Pool), out _plan);
			HomeEditor.TryEdit(_plan, HomeEdit.PaintGround(2, 16, 5, 17, HomeGround.Path), out _plan);

			AssertClick(HomeEdit.RemoveOpening(new HomeEdge(5, 12, HomeAxis.X)), new Vector2(2.75f, 6.05f));
			AssertClick(HomeEdit.RemovePlant(15, 15), new Vector2(7.6f, 7.4f));
			AssertClick(HomeEdit.FillPool(14, 4), new Vector2(7.2f, 2.2f));
			AssertClick(HomeEdit.PaintGround(3, 16, 3, 16, HomeGround.Lawn), new Vector2(1.7f, 8.2f));
		}

		[Test]
		public void WallsBetweenRoomsAreInnerAndTheRestFaceOutdoors()
		{
			HomeEditor.TryEdit(_plan, HomeEdit.Wall(5, 2, 5, 8), out _plan);
			List<HomeWallRun> runs = HomeWallRuns.RunsOf(_plan, new HomeRooms(_plan));

			Assert.AreEqual(5, runs.Count);
			Assert.AreEqual(1, runs.Count(run => run.Kind == HomeWallKind.Inner));
			CollectionAssert.AreEquivalent(new[] { Vector3.back, Vector3.forward, Vector3.left, Vector3.right },
				runs.Where(run => run.Kind == HomeWallKind.Outer).Select(run => run.Outward));
			Assert.AreEqual(4, HomeWallRuns.CornersOf(runs).Count);
		}

		[Test]
		public void FinishGoesToTheSideOfTheWallUnderThePointer()
		{
			HomeWallFace inside = new HomeWallFace(new HomeEdge(4, 2, HomeAxis.X), HomeWallSide.High);

			Assert.AreEqual(HomeEdit.FinishWall(inside, HomeWallFinish.Tile), Edit(BuildTool.Finish, Vector2.zero, new Vector2(2.2f, 1.3f)));
			Assert.AreEqual(HomeEdit.FinishWall(inside.Opposite, HomeWallFinish.Tile), Edit(BuildTool.Finish, Vector2.zero, new Vector2(2.2f, 0.8f)));
			Assert.IsNull(Edit(BuildTool.Finish, Vector2.zero, new Vector2(8f, 8f)));
			Assert.AreEqual(inside, BuildToolRules.FaceAt(_plan, new Vector2(2.2f, 1.13f), Vector3.forward));
			Assert.AreEqual(inside.Opposite, BuildToolRules.FaceAt(_plan, new Vector2(2.2f, 0.89f), Vector3.back));
			Assert.IsNull(BuildToolRules.FaceAt(_plan, new Vector2(2.2f, 1f), Vector3.up));
			Assert.IsNull(BuildToolRules.FaceAt(_plan, new Vector2(7f, 7f), Vector3.right));
			Assert.AreEqual(HomeEdit.FinishRoom(inside, HomeWallFinish.Brick), BuildToolRules.FinishOn(inside,
				new BuildVariants(HomeFloor.Wood, HomeFence.Hedge, HomePlant.Pine, HomeWallFinish.Brick, true)));
		}

		[Test]
		public void CoversFollowTheFinishOfEachSide()
		{
			HomeEditor.TryEdit(_plan, HomeEdit.Wall(5, 2, 5, 8), out _plan);
			HomeEditor.TryEdit(_plan, HomeEdit.FinishRoom(new HomeWallFace(new HomeEdge(3, 2, HomeAxis.X), HomeWallSide.High), HomeWallFinish.Tile), out _plan);
			List<HomeWallRun> runs = HomeWallRuns.RunsOf(_plan, new HomeRooms(_plan));
			List<HomeWallCover> south = HomeWallRuns.CoversOf(_plan, runs.Single(run => run.Outward == Vector3.back));
			HomeWallCover partition = HomeWallRuns.CoversOf(_plan, runs.Single(run => run.Kind == HomeWallKind.Inner)).Single();

			CollectionAssert.AreEqual(new[] { (0, 3, HomeWallFinish.Tile), (3, 6, HomeWallFinish.None) }, south.Select(cover => (cover.From, cover.To, cover.Finish)));
			Assert.IsTrue(south.All(cover => cover.Outward == Vector3.forward));
			Assert.AreEqual(Vector3.left, partition.Outward);
			Assert.AreEqual(HomeWallFinish.Tile, partition.Finish);
		}

		[Test]
		public void GableTakesTheFinishOfTheWallUnderIt()
		{
			HomeEditor.TryEdit(_plan, HomeEdit.FinishRoom(new HomeWallFace(new HomeEdge(3, 2, HomeAxis.X), HomeWallSide.Low), HomeWallFinish.Brick), out _plan);
			IReadOnlyList<RoofLine> gables = new HomeRoofShape(_plan, new HomeRooms(_plan)).Gables;

			Assert.IsNotEmpty(gables);
			Assert.IsTrue(gables.All(gable => _plan.FinishOf(HomeWallRuns.FaceUnder(gable)) == HomeWallFinish.Brick));
		}

		[Test]
		public void StartingHomeIsAWholePlanWithTwoRoomsAndRealDoors()
		{
			HomePlan plan = HomeInteriorLayout.CreatePlan();
			HomeRooms rooms = new HomeRooms(plan);

			Assert.AreEqual(2, rooms.Count);
			Assert.AreEqual(2, plan.SortedOpenings().Count(opening => opening.Kind == HomeOpeningKind.Door));
			Assert.AreEqual(8, plan.SortedOpenings().Count(opening => opening.Kind == HomeOpeningKind.Window));

			Assert.AreEqual(1, plan.SortedOpenings().Count(opening => opening.Kind == HomeOpeningKind.Gate));
			Assert.AreEqual(16, plan.SortedPlants().Count);
			Assert.AreEqual(HomeYardConflict.None, HomeYardRules.FindConflict(plan));
			Assert.AreEqual(HomeGround.Path, plan.GroundAt(25, 0));

			foreach (Vector2Int cell in HomeInteriorLayout.House.allPositionsWithin)
			{
				Assert.IsTrue(rooms.IsIndoors(cell.x, cell.y));
				Assert.AreNotEqual(HomeFloor.None, plan.FloorAt(cell.x, cell.y));
			}
		}

		[Test]
		public void StartingKitchenHasOneGroupOnTheBackOfTheCounter()
		{
			HomePlan plan = HomeInteriorLayout.CreatePlan();
			HomeGoods goods = HomeCatalogueBuilder.Load().CreateGoods(GameDataDefinitionLoader.Load(AssetDatabase.LoadAssetAtPath<GameDataDefinitionsAsset>(GameDataDefinitionImporter.AssetPath)));
			HomeFurnishing[] group = plan.ItemsOn("counter_basic.2").ToArray();

			CollectionAssert.AreEqual(new[] { "cup_saucer", "kettle", "towel_stack" }, group.Select(item => item.Good));
			Assert.IsEmpty(plan.ItemsOn("counter_basic"));

			foreach (HomeFurnishing item in group)
			{
				HomePlan without = plan.Clone();
				without.RemoveItem(item.Id);
				Assert.AreEqual(HomeEditFailure.None, HomeSiteRules.Check(without, plan, HomeSurroundings.Empty, goods), item.Id);
			}
		}

		private void AssertClick(HomeEdit expected, Vector2 point)
		{
			Assert.AreEqual(expected, Edit(BuildTool.Demolish, point, point));
		}

		private HomeEdit? Edit(BuildTool tool, Vector2 from, Vector2 to)
		{
			return BuildToolRules.EditFor(tool, new BuildVariants(HomeFloor.Wood, HomeFence.Hedge, HomePlant.Pine, HomeWallFinish.Tile, false), _plan, from, to);
		}
	}
}
