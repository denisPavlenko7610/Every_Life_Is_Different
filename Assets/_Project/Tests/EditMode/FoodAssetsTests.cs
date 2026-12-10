using System.Collections.Generic;
using LifeSim.Editor.Food;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class FoodAssetsTests
	{
		private const float MaxFoodSizeMeters = 1.5f;
		private const float GroundToleranceMeters = 0.01f;

		private static IEnumerable<string> FoodIds()
		{
			return FoodPrefabBuilder.FoodIds();
		}

		private static IEnumerable<string> ExcludedIds()
		{
			return FoodPrefabBuilder.ExcludedIds();
		}

		[Test]
		public void Grab3DLicenseFileIsPresent()
		{
			Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TextAsset>(FoodPrefabBuilder.LicensePath));
		}

		[Test]
		public void KenneyFoodLicenseFileIsPresent()
		{
			Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TextAsset>(FoodPrefabBuilder.KenneyLicensePath));
		}

		[TestCaseSource(nameof(FoodIds))]
		public void PrefabHasRenderersAtHumanScaleStandingOnGround(string id)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FoodPrefabBuilder.PrefabPath(id));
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
					Assert.IsNotNull(material.shader, id);
					Assert.AreNotEqual("Hidden/InternalErrorShader", material.shader.name, id);
				}
			}

			Assert.AreEqual(0f, bounds.min.y, GroundToleranceMeters, id);
			Assert.Less(bounds.size.x, MaxFoodSizeMeters, id);
			Assert.Less(bounds.size.y, MaxFoodSizeMeters, id);
			Assert.Less(bounds.size.z, MaxFoodSizeMeters, id);
		}

		[TestCaseSource(nameof(FoodIds))]
		public void PrefabHasEveryDeclaredAnchor(string id)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FoodPrefabBuilder.PrefabPath(id));
			Transform anchors = prefab.transform.Find(FoodPrefabBuilder.AnchorsName);
			Assert.IsNotNull(anchors, id);

			foreach (string role in FoodPrefabBuilder.AnchorRoles())
			{
				Assert.IsNotNull(anchors.Find(FoodPrefabBuilder.AnchorPrefix + role), id + "/" + role);
			}
		}

		[TestCaseSource(nameof(ExcludedIds))]
		public void ExcludedFoodHasNoGeneratedPrefab(string id)
		{
			Assert.IsNull(AssetDatabase.LoadAssetAtPath<GameObject>(FoodPrefabBuilder.PrefabPath(id)), id);
		}

		[Test]
		public void BuildIsIdempotentAndKeepsPrefabGuid()
		{
			string[] ids = { "milk", "sandwich" };
			string[] guids = new string[ids.Length];

			for (int index = 0; index < ids.Length; index++)
			{
				guids[index] = AssetDatabase.AssetPathToGUID(FoodPrefabBuilder.PrefabPath(ids[index]));
			}

			FoodPrefabBuilder.Build();

			for (int index = 0; index < ids.Length; index++)
			{
				Assert.AreEqual(guids[index], AssetDatabase.AssetPathToGUID(FoodPrefabBuilder.PrefabPath(ids[index])));
			}
		}
	}
}