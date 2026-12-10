using System.Collections.Generic;
using LifeSim.Editor.Clothing;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class ClothingAssetsTests
	{
		private static IEnumerable<string> VerifiedIds()
		{
			return ClothingPrefabBuilder.VerifiedIds();
		}

		private static IEnumerable<string> ExcludedIds()
		{
			return ClothingPrefabBuilder.ExcludedIds();
		}

		[Test]
		public void QuaterniusLicenseFileIsPresent()
		{
			Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TextAsset>(ClothingPrefabBuilder.LicensePath));
		}

		[TestCaseSource(nameof(VerifiedIds))]
		public void PrefabHasSkinnedMeshCompatibleWithTheSharedRig(string id)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ClothingPrefabBuilder.PrefabPath(id));
			GameObject reference = AssetDatabase.LoadAssetAtPath<GameObject>(ClothingPrefabBuilder.RigReferenceModelPath);
			Assert.IsNotNull(prefab, id);
			Assert.IsNotNull(reference, id);
			SkinnedMeshRenderer[] renderers = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
			SkinnedMeshRenderer[] referenceRenderers = reference.GetComponentsInChildren<SkinnedMeshRenderer>(true);
			Assert.AreEqual(1, renderers.Length, id);
			Assert.AreEqual(1, referenceRenderers.Length, id);
			Assert.IsNotNull(renderers[0].sharedMesh, id);
			Assert.AreEqual(ClothingPrefabBuilder.ExpectedBoneCount, renderers[0].bones.Length, id);
			Assert.AreEqual(ClothingPrefabBuilder.ExpectedBoneCount, renderers[0].sharedMesh.bindposes.Length, id);
			Assert.AreEqual("Root", renderers[0].rootBone.name, id);

			for (int index = 0; index < ClothingPrefabBuilder.ExpectedBoneCount; index++)
			{
				Assert.AreEqual(referenceRenderers[0].bones[index].name, renderers[0].bones[index].name, id + "/bone/" + index);
			}
		}

		[TestCaseSource(nameof(VerifiedIds))]
		public void PrefabUsesIsolatedPaletteMaterialForColoredVariants(string id)
		{
			string colorHex = ClothingPrefabBuilder.ColorHexForId(id);

			if (string.IsNullOrEmpty(colorHex))
			{
				Assert.IsNull(AssetDatabase.LoadAssetAtPath<Material>(ClothingPrefabBuilder.VariantMaterialPath(id)), id);

				return;
			}

			Material material = AssetDatabase.LoadAssetAtPath<Material>(ClothingPrefabBuilder.VariantMaterialPath(id));
			Assert.IsNotNull(material, id);
			Assert.IsTrue(ColorUtility.TryParseHtmlString(colorHex, out Color expected), id);
			Color actual = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.GetColor("_Color");
			Assert.AreEqual(expected.r, actual.r, 0.001f, id);
			Assert.AreEqual(expected.g, actual.g, 0.001f, id);
			Assert.AreEqual(expected.b, actual.b, 0.001f, id);
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ClothingPrefabBuilder.PrefabPath(id));
			SkinnedMeshRenderer renderer = prefab.GetComponentInChildren<SkinnedMeshRenderer>(true);
			Assert.Contains(material, renderer.sharedMaterials, id);
		}

		[TestCaseSource(nameof(ExcludedIds))]
		public void UnmatchedGarmentHasNoVerifiedPrefab(string id)
		{
			Assert.IsNull(AssetDatabase.LoadAssetAtPath<GameObject>(ClothingPrefabBuilder.PrefabPath(id)), id);
		}

		[Test]
		public void BuildIsIdempotentAndPreservesPrefabGuids()
		{
			IReadOnlyList<string> ids = ClothingPrefabBuilder.VerifiedIds();
			string[] guids = new string[ids.Count];

			for (int index = 0; index < ids.Count; index++)
			{
				guids[index] = AssetDatabase.AssetPathToGUID(ClothingPrefabBuilder.PrefabPath(ids[index]));
			}

			ClothingPrefabBuilder.Build();

			for (int index = 0; index < ids.Count; index++)
			{
				Assert.AreEqual(guids[index], AssetDatabase.AssetPathToGUID(ClothingPrefabBuilder.PrefabPath(ids[index])));
			}
		}
	}
}