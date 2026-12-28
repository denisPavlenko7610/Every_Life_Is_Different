using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Interaction;
using UnityEngine;

namespace LifeSim.Presentation.Housing
{
	public sealed class HomeGoodsAsset : ScriptableObject
	{
		[SerializeField] private Entry[] _entries;
		[SerializeField] private ActionDefinitionAsset _swim;

		public IReadOnlyList<Entry> Entries => _entries;

		public ActionDefinitionAsset Swim => _swim;

		public void Configure(Entry[] entries, ActionDefinitionAsset swim)
		{
			_entries = entries;
			_swim = swim;
		}

		public Entry EntryOf(string goodId)
		{
			return Array.Find(_entries, entry => entry.Id == goodId)
				?? throw new KeyNotFoundException("The home catalogue has no good '" + goodId + "'; run LifeSim/Furniture/Build Home Catalogue.");
		}

		public float LevelOf(HomePlan plan, HomeFurnishing item)
		{
			return plan.TryGetItem(item.Support, out HomeFurnishing support) ? EntryOf(support.Good).SurfaceHeight : 0f;
		}

		public HomeGoods CreateGoods(GameDataCatalog catalog)
		{
			List<HomeGood> goods = new List<HomeGood>();

			foreach (Entry entry in _entries)
			{
				long price = 0;
				int restBonusPercent = 0;

				foreach (Part part in entry.Parts)
				{
					if (!catalog.TryGetItem(part.DefinitionId, out ItemDefinition definition))
					{
						throw new InvalidOperationException("The catalogue part '" + part.DefinitionId + "' has no definition.");
					}

					price += definition.PriceMinorUnits;
					restBonusPercent = Math.Max(restBonusPercent, RestBonus.PercentOf(definition));
				}

				HomeObstacle footprint = new HomeObstacle(HomeObstacleKind.Furniture, entry.Footprint.xMin, entry.Footprint.yMin, entry.Footprint.xMax, entry.Footprint.yMax);
				HomePoint? approach = entry.KeepsAccess ? new HomePoint(entry.Approach.x, entry.Approach.y) : (HomePoint?)null;
				goods.Add(new HomeGood(entry.Id, entry.Category, price, footprint, approach, entry.NeedsRoof, entry.IsFlat, entry.Seat,
					new HomeSeatNeed(entry.SeatNeed, entry.SeatReach, entry.FacesSeat), entry.SurfaceArea, entry.NeedsSurface,
					restBonusPercent));
			}

			return new HomeGoods(goods);
		}

		[Serializable]
		public sealed class Entry
		{
			public string Id;
			public string DefinitionId;
			public HomeGoodCategory Category;
			public Part[] Parts;
			public ActionDefinitionAsset[] Actions;
			public Rect Footprint;
			public bool KeepsAccess;
			public Vector2 Approach;
			public float ApproachYaw;
			public float PoseHeight;
			public float PoseForward;
			public bool NeedsRoof;
			public bool IsFlat;
			public HomeSeatKind Seat;
			public HomeSeatKind SeatNeed;
			public float SeatReach;
			public bool FacesSeat;
			public Rect Surface;
			public float SurfaceHeight;
			public bool NeedsSurface;
			public Texture2D Icon;

			public float Height
			{
				get
				{
					float height = 0f;

					foreach (Part part in Parts)
					{
						height = Mathf.Max(height, part.Position.y + part.Bounds.max.y);
					}

					return height;
				}
			}

			public HomeObstacle? SurfaceArea => Surface.width > 0f && Surface.height > 0f
				? new HomeObstacle(HomeObstacleKind.Furniture, Surface.xMin, Surface.yMin, Surface.xMax, Surface.yMax)
				: (HomeObstacle?)null;

			public bool IsLamp => Actions != null && Array.Exists(Actions, action => action.Id == ActionCommand.ToggleLightActionId);

			public bool IsInteractive => Actions != null && Actions.Length > 0;

			public string NameKey => ContentTextKeys.Name("item", DefinitionId);

			public string DescriptionKey => ContentTextKeys.Field("item", DefinitionId, ContentTextKeys.DescriptionField);
		}

		[Serializable]
		public sealed class Part
		{
			public GameObject Prefab;
			public string DefinitionId;
			public Vector3 Position;
			public Bounds Bounds;
		}
	}
}
