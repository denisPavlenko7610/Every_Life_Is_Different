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
			bool isFlat = false, HomeSeatKind seat = HomeSeatKind.None, HomeSeatNeed seatNeed = default, HomeObstacle? surface = null,
			bool needsSurface = false, int restBonusPercent = 0)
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

			if (needsSurface && (surface.HasValue || approach.HasValue))
			{
				throw new ArgumentException("A good that stands on furniture has neither its own surface nor an approach.", nameof(needsSurface));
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
			Surface = surface;
			NeedsSurface = needsSurface;
			RestBonusPercent = restBonusPercent;
		}

		public string Id { get; }

		public HomeGoodCategory Category { get; }

		public long Price { get; }

		public int RestBonusPercent { get; }

		public HomeObstacle Footprint { get; }

		public HomePoint? Approach { get; }

		public bool NeedsRoof { get; }

		public bool IsFlat { get; }

		public HomeSeatKind Seat { get; }

		public HomeSeatNeed SeatNeed { get; }

		public HomeObstacle? Surface { get; }

		public bool NeedsSurface { get; }

		public HomeObstacle AreaOf(HomeFurnishing item)
		{
			return Placed(Footprint, item);
		}

		public HomeObstacle? SurfaceOf(HomeFurnishing item)
		{
			return Surface.HasValue ? Placed(Surface.Value, item) : (HomeObstacle?)null;
		}

		private static HomeObstacle Placed(HomeObstacle area, HomeFurnishing item)
		{
			HomePoint first = item.PointAt(area.MinX, area.MinZ);
			HomePoint second = item.PointAt(area.MaxX, area.MaxZ);

			return new HomeObstacle(HomeObstacleKind.Furniture, Math.Min(first.X, second.X), Math.Min(first.Z, second.Z),
				Math.Max(first.X, second.X), Math.Max(first.Z, second.Z));
		}
	}
}
