using System;

namespace LifeSim.Gameplay.Housing
{
	public enum HomeGoodCategory
	{
		Seating,
		Bedroom,
		Kitchen,
		Bathroom,
		Fun,
		Decor
	}

	public enum HomeSeatKind
	{
		None,
		Chair,
		Lounge
	}

	public readonly struct HomeSeatNeed
	{
		public HomeSeatNeed(HomeSeatKind kind, float reach, bool facesSeat)
		{
			Kind = kind;
			Reach = reach;
			FacesSeat = facesSeat;
		}

		public HomeSeatKind Kind { get; }

		public float Reach { get; }

		public bool FacesSeat { get; }
	}

	public sealed class HomeGood
	{
		public HomeGood(string id, HomeGoodCategory category, long price, HomeObstacle footprint, HomePoint? approach = null, bool needsRoof = false,
			bool isFlat = false, HomeSeatKind seat = HomeSeatKind.None, HomeSeatNeed seatNeed = default)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				throw new ArgumentException("A good needs an id.", nameof(id));
			}

			if (price <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(price), "A good needs a price.");
			}

			if (footprint.MaxX <= footprint.MinX || footprint.MaxZ <= footprint.MinZ)
			{
				throw new ArgumentException("A good needs a footprint.", nameof(footprint));
			}

			Id = id;
			Category = category;
			Price = price;
			Footprint = footprint;
			Approach = approach;
			NeedsRoof = needsRoof;
			IsFlat = isFlat;
			Seat = seat;
			SeatNeed = seatNeed;
		}

		public string Id { get; }

		public HomeGoodCategory Category { get; }

		public long Price { get; }

		public HomeObstacle Footprint { get; }

		public HomePoint? Approach { get; }

		public bool NeedsRoof { get; }

		public bool IsFlat { get; }

		public HomeSeatKind Seat { get; }

		public HomeSeatNeed SeatNeed { get; }

		public HomeObstacle AreaOf(HomeFurnishing item)
		{
			HomePoint first = item.PointAt(Footprint.MinX, Footprint.MinZ);
			HomePoint second = item.PointAt(Footprint.MaxX, Footprint.MaxZ);

			return new HomeObstacle(HomeObstacleKind.Furniture, Math.Min(first.X, second.X), Math.Min(first.Z, second.Z),
				Math.Max(first.X, second.X), Math.Max(first.Z, second.Z));
		}
	}
}
