using System.Collections.Generic;
using LifeSim.Editor.Furniture;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class FurnitureAssetsTests
	{
		private const float MinItemSizeMeters = 0.1f;
		private const float MaxItemWidthMeters = 2.05f;
		private const float MaxItemHeightMeters = 2.65f;
		private const float GroundToleranceMeters = 0.01f;
		private const string License = "Assets/ThirdPartyAssets/Packs/Kenney Furniture Kit/License.txt";

		private static IEnumerable<string> ItemIds()
		{
			return FurniturePrefabBuilder.ItemIds();
		}

		[Test]
		public void LicenseFileIsPresent()
		{
			Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TextAsset>(License));
		}

		[TestCaseSource(nameof(ItemIds))]
		public void PrefabHasRenderersAtHumanScaleStandingOnGround(string id)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FurniturePrefabBuilder.PrefabPath(id));
			Assert.IsNotNull(prefab, id);
			Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>();
			Assert.Greater(renderers.Length, 0, id);
			Bounds bounds = renderers[0].bounds;

			foreach (Renderer renderer in renderers)
			{
				bounds.Encapsulate(renderer.bounds);

				foreach (Material material in renderer.sharedMaterials)
				{
					Assert.IsNotNull(material, id);
					Assert.AreNotEqual("Hidden/InternalErrorShader", material.shader.name, id);
				}
			}

			Assert.AreEqual(0f, bounds.min.y, GroundToleranceMeters, id);
			Assert.Greater(Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z), MinItemSizeMeters, id);
			Assert.Less(bounds.size.x, MaxItemWidthMeters, id);
			Assert.Less(bounds.size.z, MaxItemWidthMeters, id);
			Assert.Less(bounds.size.y, MaxItemHeightMeters, id);
		}

		[TestCaseSource(nameof(ItemIds))]
		public void PrefabHasEveryDeclaredAnchor(string id)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FurniturePrefabBuilder.PrefabPath(id));
			Transform anchors = prefab.transform.Find(FurniturePrefabBuilder.AnchorsName);
			Assert.IsNotNull(anchors, id);

			foreach (string role in FurniturePrefabBuilder.AnchorRoles(id))
			{
				Assert.IsNotNull(anchors.Find(FurniturePrefabBuilder.AnchorPrefix + role), id + "/" + role);
			}
		}

		[Test]
		public void BuildIsIdempotentAndKeepsPrefabGuids()
		{
			string[] ids = { "desk_basic", "bed_comfort", "cash_register" };
			string[] guids = new string[ids.Length];

			for (int index = 0; index < ids.Length; index++)
			{
				guids[index] = AssetDatabase.AssetPathToGUID(FurniturePrefabBuilder.PrefabPath(ids[index]));
			}

			FurniturePrefabBuilder.Build();

			for (int index = 0; index < ids.Length; index++)
			{
				Assert.AreEqual(guids[index], AssetDatabase.AssetPathToGUID(FurniturePrefabBuilder.PrefabPath(ids[index])));
			}
		}
	}
}
