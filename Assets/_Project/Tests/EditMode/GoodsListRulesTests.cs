using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Housing;
using NUnit.Framework;

namespace LifeSim.EditModeTests
{
	public sealed class GoodsListRulesTests
	{
		private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
		{
			{ "sofa", "Green Sofa" },
			{ "chair", "Chair" },
			{ "cup", "Cup and saucer" }
		};

		private static readonly HomeGood[] Goods =
		{
			Good("sofa", HomeGoodCategory.Seating, 500),
			Good("chair", HomeGoodCategory.Seating, 100),
			Good("cup", HomeGoodCategory.Kitchen, 20)
		};

		[TestCase("en", "Sofa", "SOFA")]
		[TestCase("ru", "Диван", "  див ")]
		[TestCase("uk", "Ліжко", "ліж")]
		[TestCase("zh-CN", "沙发椅", "沙发")]
		[TestCase("es", "Sofá", "sofa")]
		[TestCase("pt-BR", "Sofá", "SOFÁ")]
		[TestCase("de", "Küchentisch", "kuchen")]
		[TestCase("fr", "Canapé", "canape")]
		[TestCase("ja", "ソファ", "そふぁ")]
		[TestCase("pl", "Łóżko", "łóż")]
		[TestCase("ko", "소파 의자", "의자")]
		[TestCase("tr", "İskemle", "iskemle")]
		[TestCase("zh-TW", "沙發椅", "沙發")]
		public void NameIsFoundInEveryLanguage(string language, string name, string query)
		{
			Assert.IsTrue(GoodsListRules.Matches(name, query, CultureInfo.GetCultureInfo(language)));
			Assert.IsFalse(GoodsListRules.Matches(name, "qqq", CultureInfo.GetCultureInfo(language)));
		}

		[Test]
		public void WithoutQueryOnlyTheCategoryIsListed()
		{
			CollectionAssert.AreEqual(new[] { "sofa", "chair" }, Arrange(HomeGoodCategory.Seating, " ", GoodsOrder.Catalogue));
		}

		[Test]
		public void QueryLooksThroughEveryCategory()
		{
			CollectionAssert.AreEqual(new[] { "chair", "cup" }, Arrange(HomeGoodCategory.Seating, "c", GoodsOrder.Catalogue));
		}

		[Test]
		public void PriceOrderGoesBothWays()
		{
			CollectionAssert.AreEqual(new[] { "chair", "sofa" }, Arrange(HomeGoodCategory.Seating, null, GoodsOrder.Cheapest));
			CollectionAssert.AreEqual(new[] { "sofa", "chair" }, Arrange(HomeGoodCategory.Seating, null, GoodsOrder.Dearest));
		}

		[Test]
		public void OrderCyclesBackToTheCatalogue()
		{
			Assert.AreEqual(GoodsOrder.Cheapest, GoodsListRules.Next(GoodsOrder.Catalogue));
			Assert.AreEqual(GoodsOrder.Dearest, GoodsListRules.Next(GoodsOrder.Cheapest));
			Assert.AreEqual(GoodsOrder.Catalogue, GoodsListRules.Next(GoodsOrder.Dearest));
		}

		private static string[] Arrange(HomeGoodCategory category, string query, GoodsOrder order)
		{
			return GoodsListRules.Arrange(Goods, category, query, order, good => Names[good.Id], CultureInfo.GetCultureInfo("en"))
				.Select(good => good.Id).ToArray();
		}

		private static HomeGood Good(string id, HomeGoodCategory category, long price)
		{
			HomeObstacle footprint = new HomeObstacle(HomeObstacleKind.Furniture, -50, -50, 50, 50);

			return new HomeGood(id, category, price, footprint, null, false, false, HomeSeatKind.None, default, null, false);
		}
	}
}
