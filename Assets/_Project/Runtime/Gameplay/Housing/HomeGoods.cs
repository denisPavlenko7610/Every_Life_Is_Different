using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Housing
{
	public sealed class HomeGoods
	{
		public static readonly HomeGoods Empty = new HomeGoods(new HomeGood[0]);

		private readonly Dictionary<string, HomeGood> _byId = new Dictionary<string, HomeGood>(StringComparer.Ordinal);
		private readonly List<HomeGood> _ordered = new List<HomeGood>();

		public HomeGoods(IEnumerable<HomeGood> goods)
		{
			if (goods == null)
			{
				throw new ArgumentNullException(nameof(goods));
			}

			foreach (HomeGood good in goods)
			{
				_byId.Add(good.Id, good);
				_ordered.Add(good);
			}
		}

		public IReadOnlyList<HomeGood> All => _ordered;

		public bool TryGet(string id, out HomeGood good)
		{
			good = null;

			return id != null && _byId.TryGetValue(id, out good);
		}

		public HomeFurnishing? SeatFor(HomePlan plan, HomeFurnishing item, string preferredSeatId = null)
		{
			if (!TryGet(item.Good, out HomeGood good) || good.SeatNeed.Kind == HomeSeatKind.None)
			{
				return null;
			}

			HomeRooms rooms = new HomeRooms(plan);
			int room = RoomOf(rooms, item);
			HomeFurnishing? best = null;
			float bestDistance = good.SeatNeed.Reach;

			foreach (HomeFurnishing candidate in plan.SortedItems())
			{
				if (!TryGet(candidate.Good, out HomeGood seat) || seat.Seat != good.SeatNeed.Kind || RoomOf(rooms, candidate) != room
					|| good.SeatNeed.FacesSeat && !(Faces(item, candidate) && Faces(candidate, item)))
				{
					continue;
				}

				float distance = Distance(item, candidate);

				if (distance <= good.SeatNeed.Reach && string.Equals(candidate.Id, preferredSeatId, StringComparison.Ordinal))
				{
					return candidate;
				}

				if (distance <= bestDistance)
				{
					best = candidate;
					bestDistance = distance;
				}
			}

			return best;
		}

		private static bool Faces(HomeFurnishing viewer, HomeFurnishing target)
		{
			HomePoint forward = HomeFurnishing.Turn(0f, 1f, viewer.Turns);
			HomePoint from = viewer.Position;
			HomePoint to = target.Position;
			float ahead = (to.X - from.X) * forward.X + (to.Z - from.Z) * forward.Z;
			float aside = Math.Abs((to.X - from.X) * forward.Z - (to.Z - from.Z) * forward.X);

			return ahead > 0f && aside <= ahead;
		}

		private static float Distance(HomeFurnishing first, HomeFurnishing second)
		{
			float x = first.Position.X - second.Position.X;
			float z = first.Position.Z - second.Position.Z;

			return (float)Math.Sqrt(x * x + z * z);
		}

		private static int RoomOf(HomeRooms rooms, HomeFurnishing item)
		{
			return rooms.RoomAt((int)Math.Floor(item.Position.X / HomePlan.CellSize), (int)Math.Floor(item.Position.Z / HomePlan.CellSize));
		}
	}
}
