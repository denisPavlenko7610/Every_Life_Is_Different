using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Housing;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class HomePresentationRulesTests
	{
		private HomeGoodsAsset _asset;
		private readonly List<GameObject> _gameObjects = new List<GameObject>();

		[SetUp]
		public void SetUp()
		{
			_asset = ScriptableObject.CreateInstance<HomeGoodsAsset>();
		}

		[TearDown]
		public void TearDown()
		{
			foreach (GameObject gameObject in _gameObjects)
			{
				UnityEngine.Object.DestroyImmediate(gameObject);
			}

			_gameObjects.Clear();
			UnityEngine.Object.DestroyImmediate(_asset);
		}

		[Test]
		public void EntryOf_ReturnsMatchingEntryAndRejectsUnknownGood()
		{
			HomeGoodsAsset.Entry entry = new HomeGoodsAsset.Entry { Id = "chair", DefinitionId = "chair_basic" };
			_asset.Configure(new[] { entry }, null);

			Assert.That(_asset.EntryOf("chair"), Is.SameAs(entry));
			Assert.Throws<KeyNotFoundException>(() => _asset.EntryOf("missing"));
		}

		[Test]
		public void EntryHeight_UsesTheHighestPartAndSurfaceAreaRequiresPositiveDimensions()
		{
			HomeGoodsAsset.Entry entry = new HomeGoodsAsset.Entry
			{
				Parts = new[]
				{
					new HomeGoodsAsset.Part { Position = new Vector3(0f, 0.2f, 0f), Bounds = new Bounds(Vector3.zero, new Vector3(1f, 2f, 1f)) },
					new HomeGoodsAsset.Part { Position = new Vector3(0f, 1.5f, 0f), Bounds = new Bounds(Vector3.zero, new Vector3(1f, 0.5f, 1f)) }
				},
				Surface = new Rect(0.2f, 0.3f, 1.5f, 0.8f)
			};

			Assert.That(entry.Height, Is.EqualTo(1.75f).Within(0.0001f));
			Assert.That(entry.SurfaceArea.HasValue, Is.True);

			entry.Surface = new Rect(0f, 0f, 1f, 0f);

			Assert.That(entry.SurfaceArea.HasValue, Is.False);
		}

		[Test]
		public void PutOnSupports_ParentsSupportedFurnitureAndPreservesWorldPosition()
		{
			HomePlan plan = new HomePlan(2, 2);
			HomeFurnishing supportItem = new HomeFurnishing("table", "table", 0, 0, 0);
			HomeFurnishing supportedItem = new HomeFurnishing("lamp", "lamp", 0, 0, 0, supportItem.Id);
			plan.SetItem(supportItem);
			plan.SetItem(supportedItem);

			HomeFurniture support = CreateFurniture("table", supportItem, new Vector3(1f, 0f, 1f));
			HomeFurniture supported = CreateFurniture("lamp", supportedItem, new Vector3(2f, 1f, 2f));
			Dictionary<string, HomeFurniture> furniture = new Dictionary<string, HomeFurniture>
			{
				{ supportItem.Id, support },
				{ supportedItem.Id, supported }
			};
			Vector3 worldPosition = supported.transform.position;

			HomeFurnishings.PutOnSupports(plan, furniture);

			Assert.That(supported.transform.parent, Is.SameAs(support.transform));
			Assert.That(Vector3.Distance(supported.transform.position, worldPosition), Is.LessThan(0.0001f));
		}

		private HomeFurniture CreateFurniture(string name, HomeFurnishing item, Vector3 position)
		{
			GameObject gameObject = new GameObject(name);
			_gameObjects.Add(gameObject);
			HomeFurniture furniture = gameObject.AddComponent<HomeFurniture>();
			furniture.Place(item, position);

			return furniture;
		}
	}
}