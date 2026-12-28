using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Housing
{
	public static class HomeEditor
	{
		private const string BoughtMark = ".b";

		public static HomeEditFailure TryEdit(HomePlan source, HomeEdit edit, out HomePlan result)
		{
			return TryEdit(source, edit, 0, out result);
		}

		public static HomeEditFailure TryEdit(HomePlan source, HomeEdit edit, long serial, out HomePlan result)
		{
			if (source == null)
			{
				throw new ArgumentNullException(nameof(source));
			}

			result = null;
			HomePlan draft = source.Clone();
			HomeEditFailure failure = Change(draft, edit, serial);

			if (failure != HomeEditFailure.None)
			{
				return failure;
			}

			if (!draft.OpeningsAreClear())
			{
				return HomeEditFailure.OpeningInTheWay;
			}

			if (!CompleteFloors(draft, edit))
			{
				return HomeEditFailure.FloorNeeded;
			}

			HomeYardRules.Settle(draft);
			failure = FailureOf(HomeYardRules.FindConflict(draft), edit.Kind);

			if (failure != HomeEditFailure.None)
			{
				return failure;
			}

			if (draft.HasSameContent(source))
			{
				return HomeEditFailure.NothingToChange;
			}

			result = draft;

			return HomeEditFailure.None;
		}

		private static HomeEditFailure FailureOf(HomeYardConflict conflict, HomeEditKind kind)
		{
			switch (conflict)
			{
				case HomeYardConflict.PoolCovered:
					return kind == HomeEditKind.Ground ? HomeEditFailure.NeedsYard : HomeEditFailure.PoolInTheWay;
				case HomeYardConflict.PlantCovered:
					return kind == HomeEditKind.Plant ? HomeEditFailure.NeedsYard : HomeEditFailure.ObjectInTheWay;
				case HomeYardConflict.PoolTooNarrow:
					return HomeEditFailure.PoolTooNarrow;
				default:
					return HomeEditFailure.None;
			}
		}

		private static HomeEditFailure Change(HomePlan draft, HomeEdit edit, long serial)
		{
			switch (edit.Kind)
			{
				case HomeEditKind.Wall:
					return AddWalls(draft, edit.FromX, edit.FromZ, edit.ToX, edit.ToZ);
				case HomeEditKind.Room:
					return AddRoom(draft, edit);
				case HomeEditKind.Door:
					return AddOpening(draft, new HomeEdge(edit.FromX, edit.FromZ, edit.Axis), HomeOpeningKind.Door);
				case HomeEditKind.Window:
					return AddOpening(draft, new HomeEdge(edit.FromX, edit.FromZ, edit.Axis), HomeOpeningKind.Window);
				case HomeEditKind.Floor:
					return PaintFloor(draft, edit);
				case HomeEditKind.Demolish:
					return Demolish(draft, edit);
				case HomeEditKind.RemoveOpening:
					return draft.RemoveOpening(new HomeEdge(edit.FromX, edit.FromZ, edit.Axis)) ? HomeEditFailure.None : HomeEditFailure.NothingToChange;
				case HomeEditKind.Fence:
					return AddFences(draft, edit);
				case HomeEditKind.Gate:
					return AddGate(draft, new HomeEdge(edit.FromX, edit.FromZ, edit.Axis));
				case HomeEditKind.Ground:
					return PaintGround(draft, edit);
				case HomeEditKind.FillPool:
					return FillPool(draft, edit.FromX, edit.FromZ);
				case HomeEditKind.Plant:
					return AddPlant(draft, edit);
				case HomeEditKind.RemovePlant:
					return draft.RemovePlant(edit.FromX, edit.FromZ) ? HomeEditFailure.None : HomeEditFailure.NothingToChange;
				case HomeEditKind.PlaceItem:
					draft.SetItem(new HomeFurnishing(edit.Item + BoughtMark + serial, edit.Item, edit.FromX, edit.FromZ, edit.Turns, edit.Support));

					return HomeEditFailure.None;
				case HomeEditKind.MoveItem:
					return MoveItem(draft, edit);
				case HomeEditKind.SellItem:
					return SellItem(draft, edit.Item);
				case HomeEditKind.WallFinish:
					return Finish(draft, HomeWallFaces.OfWall(draft, edit.Face), edit.Finish);
				case HomeEditKind.RoomFinish:
					return Finish(draft, HomeWallFaces.OfRoom(draft, edit.Face), edit.Finish);
				default:
					throw new ArgumentOutOfRangeException(nameof(edit), "Unknown home edit.");
			}
		}

		private static HomeEditFailure MoveItem(HomePlan draft, HomeEdit edit)
		{
			if (!draft.TryGetItem(edit.Item, out HomeFurnishing item))
			{
				return HomeEditFailure.NothingToChange;
			}

			HomeFurnishing moved = new HomeFurnishing(item.Id, item.Good, edit.FromX, edit.FromZ, edit.Turns, edit.Support, item.Light);
			draft.SetItem(moved);

			foreach (HomeFurnishing carried in draft.ItemsOn(item.Id))
			{
				draft.SetItem(carried.CarriedBy(item, moved));
			}

			return HomeEditFailure.None;
		}

		private static HomeEditFailure Finish(HomePlan draft, List<HomeWallFace> faces, HomeWallFinish finish)
		{
			foreach (HomeWallFace face in faces)
			{
				draft.SetFinish(face, finish);
			}

			return faces.Count > 0 ? HomeEditFailure.None : HomeEditFailure.NothingToChange;
		}

		private static HomeEditFailure SellItem(HomePlan draft, string itemId)
		{
			foreach (HomeFurnishing carried in draft.ItemsOn(itemId))
			{
				draft.RemoveItem(carried.Id);
			}

			return draft.RemoveItem(itemId) ? HomeEditFailure.None : HomeEditFailure.NothingToChange;
		}

		private static HomeEditFailure AddWalls(HomePlan draft, int fromX, int fromZ, int toX, int toZ)
		{
			HomeEdge first = new HomeEdge(fromX, fromZ, fromX == toX ? HomeAxis.Z : HomeAxis.X);
			int length = toX - fromX + toZ - fromZ;

			if (length == 0)
			{
				return HomeEditFailure.NothingToChange;
			}

			if (!draft.ContainsEdge(first) || !draft.ContainsEdge(first.Step(length - 1)))
			{
				return HomeEditFailure.OutsideLot;
			}

			for (int index = 0; index < length; index++)
			{
				draft.AddWall(first.Step(index));
			}

			return HomeEditFailure.None;
		}

		private static HomeEditFailure AddRoom(HomePlan draft, HomeEdit edit)
		{
			if (edit.FromX == edit.ToX || edit.FromZ == edit.ToZ)
			{
				return HomeEditFailure.NothingToChange;
			}

			if (!draft.ContainsCell(edit.FromX, edit.FromZ) || !draft.ContainsCell(edit.ToX - 1, edit.ToZ - 1))
			{
				return HomeEditFailure.OutsideLot;
			}

			AddWalls(draft, edit.FromX, edit.FromZ, edit.ToX, edit.FromZ);
			AddWalls(draft, edit.FromX, edit.ToZ, edit.ToX, edit.ToZ);
			AddWalls(draft, edit.FromX, edit.FromZ, edit.FromX, edit.ToZ);
			AddWalls(draft, edit.ToX, edit.FromZ, edit.ToX, edit.ToZ);

			return HomeEditFailure.None;
		}

		private static HomeEditFailure AddOpening(HomePlan draft, HomeEdge start, HomeOpeningKind kind)
		{
			HomeEdge last = start.Step(HomeOpening.EdgeCount - 1);

			if (!draft.ContainsEdge(start) || !draft.ContainsEdge(last))
			{
				return HomeEditFailure.OutsideLot;
			}

			bool touchesWall = draft.HasWall(start) || draft.HasWall(last) || draft.HasWall(start.Step(-1)) || draft.HasWall(last.Step(1));

			if (!touchesWall)
			{
				return HomeEditFailure.NeedsWall;
			}

			for (int index = 0; index < HomeOpening.EdgeCount; index++)
			{
				draft.AddWall(start.Step(index));
			}

			return draft.AddOpening(new HomeOpening(start, kind)) ? HomeEditFailure.None : HomeEditFailure.OpeningInTheWay;
		}

		private static HomeEditFailure PaintFloor(HomePlan draft, HomeEdit edit)
		{
			if (!draft.ContainsCell(edit.FromX, edit.FromZ) || !draft.ContainsCell(edit.ToX, edit.ToZ))
			{
				return HomeEditFailure.OutsideLot;
			}

			for (int z = edit.FromZ; z <= edit.ToZ; z++)
			{
				for (int x = edit.FromX; x <= edit.ToX; x++)
				{
					draft.SetFloor(x, z, edit.Floor);
				}
			}

			return HomeEditFailure.None;
		}

		private static HomeEditFailure Demolish(HomePlan draft, HomeEdit edit)
		{
			bool removed = false;

			for (int z = edit.FromZ; z <= edit.ToZ; z++)
			{
				for (int x = edit.FromX; x <= edit.ToX; x++)
				{
					removed |= x < edit.ToX && RemoveBarrier(draft, new HomeEdge(x, z, HomeAxis.X));
					removed |= z < edit.ToZ && RemoveBarrier(draft, new HomeEdge(x, z, HomeAxis.Z));
					removed |= draft.RemovePlant(x, z);

					if (x < edit.ToX && z < edit.ToZ && draft.GroundAt(x, z) != HomeGround.Lawn)
					{
						draft.SetGround(x, z, HomeGround.Lawn);
						removed = true;
					}
				}
			}

			return removed ? HomeEditFailure.None : HomeEditFailure.NothingToChange;
		}

		private static bool RemoveBarrier(HomePlan draft, HomeEdge edge)
		{
			return draft.RemoveWall(edge) || draft.RemoveFence(edge);
		}

		private static HomeEditFailure AddFences(HomePlan draft, HomeEdit edit)
		{
			HomeEdge first = new HomeEdge(edit.FromX, edit.FromZ, edit.Axis);
			int length = edit.ToX - edit.FromX + edit.ToZ - edit.FromZ;

			if (length == 0)
			{
				return HomeEditFailure.NothingToChange;
			}

			if (!draft.ContainsEdge(first) || !draft.ContainsEdge(first.Step(length - 1)))
			{
				return HomeEditFailure.OutsideLot;
			}

			for (int index = 0; index < length; index++)
			{
				if (!draft.HasWall(first.Step(index)))
				{
					draft.SetFence(first.Step(index), edit.Fence);
				}
			}

			return HomeEditFailure.None;
		}

		private static HomeEditFailure AddGate(HomePlan draft, HomeEdge start)
		{
			HomeEdge last = start.Step(HomeOpening.EdgeCount - 1);

			if (!draft.ContainsEdge(start) || !draft.ContainsEdge(last))
			{
				return HomeEditFailure.OutsideLot;
			}

			bool touchesFence = draft.TryGetFence(start, out HomeFence fence) || draft.TryGetFence(last, out fence)
				|| draft.TryGetFence(start.Step(-1), out fence) || draft.TryGetFence(last.Step(1), out fence);

			if (!touchesFence || draft.HasWall(start) || draft.HasWall(last))
			{
				return HomeEditFailure.NeedsFence;
			}

			foreach (HomeEdge edge in new[] { start, last })
			{
				if (!draft.TryGetFence(edge, out HomeFence _))
				{
					draft.SetFence(edge, fence);
				}
			}

			return draft.AddOpening(new HomeOpening(start, HomeOpeningKind.Gate)) ? HomeEditFailure.None : HomeEditFailure.OpeningInTheWay;
		}

		private static HomeEditFailure PaintGround(HomePlan draft, HomeEdit edit)
		{
			if (!draft.ContainsCell(edit.FromX, edit.FromZ) || !draft.ContainsCell(edit.ToX, edit.ToZ))
			{
				return HomeEditFailure.OutsideLot;
			}

			for (int z = edit.FromZ; z <= edit.ToZ; z++)
			{
				for (int x = edit.FromX; x <= edit.ToX; x++)
				{
					bool isSkipped = edit.Ground == HomeGround.Path && (draft.FloorAt(x, z) != HomeFloor.None || draft.GroundAt(x, z) == HomeGround.Pool);

					if (!isSkipped)
					{
						draft.SetGround(x, z, edit.Ground);
					}
				}
			}

			return HomeEditFailure.None;
		}

		private static HomeEditFailure FillPool(HomePlan draft, int cellX, int cellZ)
		{
			if (draft.GroundAt(cellX, cellZ) != HomeGround.Pool)
			{
				return HomeEditFailure.NothingToChange;
			}

			Stack<(int x, int z)> open = new Stack<(int x, int z)>();
			open.Push((cellX, cellZ));

			while (open.Count > 0)
			{
				(int x, int z) = open.Pop();

				if (draft.GroundAt(x, z) != HomeGround.Pool)
				{
					continue;
				}

				draft.SetGround(x, z, HomeGround.Lawn);
				open.Push((x - 1, z));
				open.Push((x + 1, z));
				open.Push((x, z - 1));
				open.Push((x, z + 1));
			}

			return HomeEditFailure.None;
		}

		private static HomeEditFailure AddPlant(HomePlan draft, HomeEdit edit)
		{
			if (!draft.ContainsNode(edit.FromX, edit.FromZ))
			{
				return HomeEditFailure.OutsideLot;
			}

			draft.SetPlant(edit.FromX, edit.FromZ, edit.Plant);

			return HomeEditFailure.None;
		}

		private static bool CompleteFloors(HomePlan draft, HomeEdit edit)
		{
			HomeRooms rooms = new HomeRooms(draft);

			for (int z = 0; z < draft.Depth; z++)
			{
				for (int x = 0; x < draft.Width; x++)
				{
					if (!rooms.IsIndoors(x, z) || draft.FloorAt(x, z) != HomeFloor.None)
					{
						continue;
					}

					if (edit.Kind == HomeEditKind.Floor)
					{
						return false;
					}

					draft.SetFloor(x, z, HomeFloor.Wood);
				}
			}

			return true;
		}
	}
}
