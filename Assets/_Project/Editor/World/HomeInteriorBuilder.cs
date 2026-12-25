using System;
using System.Collections.Generic;
using LifeSim.Editor.Content;
using LifeSim.Editor.Furniture;
using LifeSim.Gameplay.Housing;
using LifeSim.Infrastructure.Content;
using LifeSim.Presentation.Housing;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.World
{
	public static class HomeInteriorBuilder
	{
		public static void Furnish(Transform house, string idPrefix)
		{
			Transform root = new GameObject(HomeFurnishings.RootName).transform;
			root.SetParent(house, false);
			HomeGoodsAsset catalogue = HomeCatalogueBuilder.Load();
			HomeGoods goods = catalogue.CreateGoods(GameDataDefinitionLoader.Load(AssetDatabase.LoadAssetAtPath<GameDataDefinitionsAsset>(GameDataDefinitionImporter.AssetPath)));
			HomePlan plan = HomeInteriorLayout.CreatePlan();
			Dictionary<string, HomeFurniture> furniture = new Dictionary<string, HomeFurniture>(StringComparer.Ordinal);

			foreach (HomeFurnishing item in plan.SortedItems())
			{
				Vector3 position = new Vector3(HomeInteriorLayout.PlanOrigin.x + item.Position.X, catalogue.LevelOf(plan, item), HomeInteriorLayout.PlanOrigin.y + item.Position.Z);
				furniture.Add(item.Id, HomeFurniture.Create(root, item, catalogue.EntryOf(item.Good), position, idPrefix, Instantiate));
			}

			HomeFurnishings.PutOnSupports(plan, furniture);
			HomeFurnishings.LinkSeats(plan, goods, furniture, new HashSet<string>());
		}

		private static GameObject Instantiate(GameObject prefab, Transform parent)
		{
			return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
		}
	}
}
