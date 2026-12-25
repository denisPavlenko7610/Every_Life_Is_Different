using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LifeSim.Gameplay.Housing;

namespace LifeSim.Presentation.Housing
{
	public enum GoodsOrder
	{
		Catalogue,
		Cheapest,
		Dearest
	}

	public static class GoodsListRules
	{
		private const CompareOptions SearchOptions =
			CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth;

		public static GoodsOrder Next(GoodsOrder order)
		{
			return order == GoodsOrder.Dearest ? GoodsOrder.Catalogue : order + 1;
		}

		public static bool Matches(string name, string query, CultureInfo culture)
		{
			return string.IsNullOrWhiteSpace(query) || culture.CompareInfo.IndexOf(name, query.Trim(), SearchOptions) >= 0;
		}

		public static List<HomeGood> Arrange(IEnumerable<HomeGood> goods, HomeGoodCategory category, string query, GoodsOrder order,
			Func<HomeGood, string> nameOf, CultureInfo culture)
		{
			bool isSearching = !string.IsNullOrWhiteSpace(query);
			IEnumerable<HomeGood> shown = goods.Where(good => isSearching ? Matches(nameOf(good), query, culture) : good.Category == category);

			switch (order)
			{
				case GoodsOrder.Cheapest:
					return shown.OrderBy(good => good.Price).ToList();
				case GoodsOrder.Dearest:
					return shown.OrderByDescending(good => good.Price).ToList();
				default:
					return shown.ToList();
			}
		}
	}
}
