using System;

namespace LifeSim.Gameplay.Housing
{
	public enum HomeEditKind
	{
		Wall,
		Room,
		Door,
		Window,
		Floor,
		Demolish,
		RemoveOpening,
		Fence,
		Gate,
		Ground,
		FillPool,
		Plant,
		RemovePlant,
		PlaceItem,
		MoveItem,
		SellItem,
		WallFinish,
		RoomFinish
	}

	public enum HomeEditFailure
	{
		None,
		OutsideLot,
		NothingToChange,
		ObjectInTheWay,
		PersonInTheWay,
		PathBlocked,
		NeedsWall,
		OpeningInTheWay,
		FloorNeeded,
		NotEnoughMoney,
		NeedsYard,
		NeedsFence,
		PoolInTheWay,
		PoolTooNarrow,
		NeedsRoof,
		NeedsAccess,
		InUse,
		NeedsSurface
	}

	public readonly struct HomeEdit : IEquatable<HomeEdit>
	{
		private readonly int _variant;

		private HomeEdit(HomeEditKind kind, int fromX, int fromZ, int toX, int toZ, HomeAxis axis, int variant, string item = null,
			string support = null, HomeWallSide side = HomeWallSide.Low)
		{
			Kind = kind;
			Side = side;
			Item = item;
			Support = support;
			FromX = fromX;
			FromZ = fromZ;
			ToX = toX;
			ToZ = toZ;
			Axis = axis;
			_variant = variant;
		}

		public HomeEditKind Kind { get; }

		public string Item { get; }

		public string Support { get; }

		public HomeWallSide Side { get; }

		public int Turns => _variant;

		public int FromX { get; }

		public int FromZ { get; }

		public int ToX { get; }

		public int ToZ { get; }

		public HomeAxis Axis { get; }

		public HomeFloor Floor => Kind == HomeEditKind.Floor || Kind == HomeEditKind.Room ? (HomeFloor)_variant : HomeFloor.None;

		public HomeFence Fence => (HomeFence)_variant;

		public HomeGround Ground => Kind == HomeEditKind.Ground ? (HomeGround)_variant : HomeGround.Lawn;

		public HomePlant Plant => (HomePlant)_variant;

		public HomeWallFinish Finish => Kind == HomeEditKind.WallFinish || Kind == HomeEditKind.RoomFinish ? (HomeWallFinish)_variant : HomeWallFinish.None;

		public HomeWallFace Face => new HomeWallFace(new HomeEdge(FromX, FromZ, Axis), Side);

		public static HomeEdit Wall(int fromX, int fromZ, int toX, int toZ)
		{
			return Line(HomeEditKind.Wall, fromX, fromZ, toX, toZ, 0);
		}

		public static HomeEdit Demolish(int fromX, int fromZ, int toX, int toZ)
		{
			return Area(HomeEditKind.Demolish, fromX, fromZ, toX, toZ, 0);
		}

		public static HomeEdit Room(int fromX, int fromZ, int toX, int toZ)
		{
			return Area(HomeEditKind.Room, fromX, fromZ, toX, toZ, (int)HomeFloor.Wood);
		}

		public static HomeEdit PaintFloor(int fromX, int fromZ, int toX, int toZ, HomeFloor floor)
		{
			return Area(HomeEditKind.Floor, fromX, fromZ, toX, toZ, (int)floor);
		}

		public static HomeEdit Door(HomeEdge start)
		{
			return new HomeEdit(HomeEditKind.Door, start.X, start.Z, start.X, start.Z, start.Axis, 0);
		}

		public static HomeEdit Window(HomeEdge start)
		{
			return new HomeEdit(HomeEditKind.Window, start.X, start.Z, start.X, start.Z, start.Axis, 0);
		}

		public static HomeEdit RemoveOpening(HomeEdge edge)
		{
			return new HomeEdit(HomeEditKind.RemoveOpening, edge.X, edge.Z, edge.X, edge.Z, edge.Axis, 0);
		}

		public static HomeEdit FenceLine(int fromX, int fromZ, int toX, int toZ, HomeFence fence)
		{
			return Line(HomeEditKind.Fence, fromX, fromZ, toX, toZ, (int)fence);
		}

		public static HomeEdit Gate(HomeEdge start)
		{
			return new HomeEdit(HomeEditKind.Gate, start.X, start.Z, start.X, start.Z, start.Axis, 0);
		}

		public static HomeEdit PaintGround(int fromX, int fromZ, int toX, int toZ, HomeGround ground)
		{
			return Area(HomeEditKind.Ground, fromX, fromZ, toX, toZ, (int)ground);
		}

		public static HomeEdit FillPool(int cellX, int cellZ)
		{
			return Area(HomeEditKind.FillPool, cellX, cellZ, cellX, cellZ, 0);
		}

		public static HomeEdit PlantAt(int nodeX, int nodeZ, HomePlant plant)
		{
			return Area(HomeEditKind.Plant, nodeX, nodeZ, nodeX, nodeZ, (int)plant);
		}

		public static HomeEdit RemovePlant(int nodeX, int nodeZ)
		{
			return Area(HomeEditKind.RemovePlant, nodeX, nodeZ, nodeX, nodeZ, 0);
		}

		public static HomeEdit PlaceItem(string good, int x, int z, int turns, string support = null)
		{
			return new HomeEdit(HomeEditKind.PlaceItem, x, z, x, z, HomeAxis.X, turns, good, support);
		}

		public static HomeEdit MoveItem(string itemId, int x, int z, int turns, string support = null)
		{
			return new HomeEdit(HomeEditKind.MoveItem, x, z, x, z, HomeAxis.X, turns, itemId, support);
		}

		public static HomeEdit SellItem(string itemId)
		{
			return new HomeEdit(HomeEditKind.SellItem, 0, 0, 0, 0, HomeAxis.X, 0, itemId);
		}

		public static HomeEdit FinishWall(HomeWallFace face, HomeWallFinish finish)
		{
			return OnFace(HomeEditKind.WallFinish, face, finish);
		}

		public static HomeEdit FinishRoom(HomeWallFace face, HomeWallFinish finish)
		{
			return OnFace(HomeEditKind.RoomFinish, face, finish);
		}

		public bool Equals(HomeEdit other)
		{
			return Kind == other.Kind && FromX == other.FromX && FromZ == other.FromZ && ToX == other.ToX && ToZ == other.ToZ
				&& Axis == other.Axis && Side == other.Side && _variant == other._variant && string.Equals(Item, other.Item, StringComparison.Ordinal)
				&& string.Equals(Support, other.Support, StringComparison.Ordinal);
		}

		public override bool Equals(object obj)
		{
			return obj is HomeEdit other && Equals(other);
		}

		public override int GetHashCode()
		{
			return HashCode.Combine(Kind, FromX, FromZ, ToX, ToZ, Axis, HashCode.Combine(_variant, Item, Support, Side));
		}

		private static HomeEdit OnFace(HomeEditKind kind, HomeWallFace face, HomeWallFinish finish)
		{
			HomeEdge edge = face.Edge;

			return new HomeEdit(kind, edge.X, edge.Z, edge.X, edge.Z, edge.Axis, (int)finish, side: face.Side);
		}

		private static HomeEdit Line(HomeEditKind kind, int fromX, int fromZ, int toX, int toZ, int variant)
		{
			if (fromX != toX && fromZ != toZ)
			{
				throw new ArgumentException("A line must follow one grid axis.");
			}

			return new HomeEdit(kind, Math.Min(fromX, toX), Math.Min(fromZ, toZ), Math.Max(fromX, toX), Math.Max(fromZ, toZ),
				fromX == toX ? HomeAxis.Z : HomeAxis.X, variant);
		}

		private static HomeEdit Area(HomeEditKind kind, int fromX, int fromZ, int toX, int toZ, int variant)
		{
			return new HomeEdit(kind, Math.Min(fromX, toX), Math.Min(fromZ, toZ), Math.Max(fromX, toX), Math.Max(fromZ, toZ), HomeAxis.X, variant);
		}
	}
}
