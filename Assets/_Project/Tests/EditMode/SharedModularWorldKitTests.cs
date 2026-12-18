using System.Collections.Generic;
using LifeSim.Editor.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LifeSim.Tests
{
	public sealed class SharedModularWorldKitTests
	{
		[Test]
		public void SourceModelsAndLicenseEvidenceArePresent()
		{
			CollectionAssert.IsEmpty(SharedModularWorldKitBuilder.ValidateSources());

			foreach (string licensePath in SharedModularWorldKitBuilder.LicensePaths())
			{
				Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TextAsset>(licensePath), licensePath);
			}
		}

		[Test]
		public void GeneratedModulesHaveNormalizedRootsAndSeparateColliderGeometry()
		{
			IReadOnlyList<string> ids = SharedModularWorldKitBuilder.ModuleIds();
			CollectionAssert.AllItemsAreUnique(ids);

			foreach (string id in ids)
			{
				GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SharedModularWorldKitBuilder.ModulePrefabPath(id));
				Assert.IsNotNull(prefab, id);
				Assert.AreEqual(Vector3.one, prefab.transform.localScale, id);
				Assert.IsNotNull(prefab.transform.Find("Visual"), id);
				Assert.IsNotNull(prefab.transform.Find("ColliderGeometry"), id);
				Assert.AreEqual(Vector3.zero, prefab.transform.Find("Markers/Pivot").localPosition, id);
				Assert.IsNotNull(prefab.transform.Find("Markers/Forward"), id);
				CollectionAssert.Contains(AssetDatabase.GetLabels(prefab), SharedModularWorldKitBuilder.GeneratedLabel, id);

				Bounds bounds = RendererBounds(prefab);

				if (id != "streetlamp_simple")
				{
					Assert.That(Mathf.Abs(bounds.center.x), Is.LessThan(0.02f), id + " pivot x");
					Assert.That(Mathf.Abs(bounds.center.z), Is.LessThan(0.02f), id + " pivot z");
				}

				Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(-0.02f), id + " pivot y");

				Collider[] colliders = prefab.GetComponentsInChildren<Collider>(true);
				bool isVegetation = id.StartsWith("tree_") || id.StartsWith("bush_") || id.StartsWith("grass_") || id.StartsWith("flower_cluster_");
				Assert.AreEqual(isVegetation ? 0 : 1, colliders.Length == 0 ? 0 : 1, id + " collider policy");

				foreach (Collider collider in colliders)
				{
					bool hasColliderGeometryAncestor = false;

					for (Transform current = collider.transform; current != null; current = current.parent)
					{
						if (current.name == "ColliderGeometry")
						{
							hasColliderGeometryAncestor = true;
							break;
						}
					}

					Assert.IsTrue(hasColliderGeometryAncestor, collider.name);
				}
			}
		}

		[Test]
		public void DoorPanelAndWoodFloorUseTheirMeasuredMetricScales()
		{
			GameObject doorPanel = AssetDatabase.LoadAssetAtPath<GameObject>(SharedModularWorldKitBuilder.ModulePrefabPath("door_panel_wooden"));
			GameObject woodFloor = AssetDatabase.LoadAssetAtPath<GameObject>(SharedModularWorldKitBuilder.ModulePrefabPath("floor_wood"));
			Assert.IsNotNull(doorPanel);
			Assert.IsNotNull(woodFloor);

			Bounds doorBounds = RendererBounds(doorPanel);
			Bounds floorBounds = RendererBounds(woodFloor);
			Assert.That(doorBounds.size.y, Is.EqualTo(2.2f).Within(0.01f));
			Assert.That(doorBounds.size.x, Is.InRange(0.8f, 1.1f));
			Assert.That(floorBounds.size.x, Is.EqualTo(4f).Within(0.02f));
			Assert.That(floorBounds.size.z, Is.EqualTo(4f).Within(0.02f));
			Assert.That(floorBounds.size.y, Is.EqualTo(0.06f).Within(0.01f));
			Quaternion actualRotation = woodFloor.transform.Find("Visual/Model").localRotation;
			Assert.That(Quaternion.Angle(Quaternion.identity, actualRotation), Is.LessThan(0.01f));
		}

		[Test]
		public void PaletteVariantsPreserveSourceTexturesAndReplaceOnlyTheirNamedSlot()
		{
			foreach (string id in SharedModularWorldKitBuilder.ModuleIds())
			{
				string palettePath = SharedModularWorldKitBuilder.ModulePaletteMaterialPath(id);

				if (string.IsNullOrEmpty(palettePath))
				{
					continue;
				}

				GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SharedModularWorldKitBuilder.ModulePrefabPath(id));
				GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SharedModularWorldKitBuilder.ModuleSourcePath(id));
				Material palette = AssetDatabase.LoadAssetAtPath<Material>(palettePath);
				Assert.IsNotNull(prefab, id);
				Assert.IsNotNull(source, id);
				Assert.IsNotNull(palette, id);

				Renderer[] targetRenderers = prefab.transform.Find("Visual/Model").GetComponentsInChildren<Renderer>(true);
				Renderer[] sourceRenderers = source.GetComponentsInChildren<Renderer>(true);
				Assert.AreEqual(sourceRenderers.Length, targetRenderers.Length, id);
				bool assignedPalette = false;

				for (int rendererIndex = 0; rendererIndex < targetRenderers.Length; rendererIndex++)
				{
					Material[] targetMaterials = targetRenderers[rendererIndex].sharedMaterials;
					Material[] sourceMaterials = sourceRenderers[rendererIndex].sharedMaterials;
					Assert.AreEqual(sourceMaterials.Length, targetMaterials.Length, id);

					for (int materialIndex = 0; materialIndex < sourceMaterials.Length; materialIndex++)
					{
						if (sourceMaterials[materialIndex].name == SharedModularWorldKitBuilder.ModuleMaterialSlotName(id))
						{
							Assert.AreSame(palette, targetMaterials[materialIndex], id);
							Assert.AreSame(sourceMaterials[materialIndex].shader, targetMaterials[materialIndex].shader, id);

							if (sourceMaterials[materialIndex].HasProperty("_BaseMap"))
							{
								Assert.AreSame(sourceMaterials[materialIndex].GetTexture("_BaseMap"), targetMaterials[materialIndex].GetTexture("_BaseMap"), id);
							}

							if (sourceMaterials[materialIndex].HasProperty("_MainTex"))
							{
								Assert.AreSame(sourceMaterials[materialIndex].GetTexture("_MainTex"), targetMaterials[materialIndex].GetTexture("_MainTex"), id);
							}

							assignedPalette = true;
						}
						else
						{
							Assert.AreSame(sourceMaterials[materialIndex], targetMaterials[materialIndex], id);
						}
					}
				}

				Assert.IsTrue(assignedPalette, id);
			}
		}

		[Test]
		public void RequiredFacadeVariantsMatchTheLevelDesignPalette()
		{
			string[] ids = { "facade_warm_brick", "facade_terracotta_brick", "facade_blue_inset" };
			string[] colors = { "#E7DDCF", "#A97661", "#92B3C6" };

			for (int index = 0; index < ids.Length; index++)
			{
				Material material = AssetDatabase.LoadAssetAtPath<Material>(SharedModularWorldKitBuilder.ModulePaletteMaterialPath(ids[index]));
				Assert.IsNotNull(material, ids[index]);
				Assert.IsTrue(ColorUtility.TryParseHtmlString(colors[index], out Color expected), ids[index]);
				Color actual = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.GetColor("_Color");
				Assert.That(Vector4.Distance(actual, expected), Is.LessThan(0.002f), ids[index]);
			}
		}

		[Test]
		public void VegetationModulesHaveNoBlockingColliders()
		{
			string[] ids = { "grass_common_short", "grass_common_short_light", "tree_common_1", "tree_common_2", "bush_common_flowers", "flower_cluster_3", "flower_cluster_4" };

			foreach (string id in ids)
			{
				GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SharedModularWorldKitBuilder.ModulePrefabPath(id));
				Assert.IsNotNull(prefab, id);
				Assert.IsEmpty(prefab.GetComponentsInChildren<Collider>(true), id);
			}
		}

		[Test]
		public void StandardHouseKitUsesDoorFacingPositiveZAndKeepsCollisionSeparate()
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SharedModularWorldKitBuilder.HouseKitPath);
			Assert.IsNotNull(prefab);
			Assert.IsNotNull(prefab.transform.Find("Shell/WallGroups"));
			Assert.IsNotNull(prefab.transform.Find("Shell/Floor"));
			Assert.IsNotNull(prefab.transform.Find("Shell/Roof"));
			Assert.IsNotNull(prefab.transform.Find("Furnishing"));
			Assert.IsNotNull(prefab.transform.Find("Yard/LotOwnedYardAttachment"));
			Assert.IsNotNull(prefab.transform.Find("ColliderGeometry"));

			Transform entrance = prefab.transform.Find("InteractionAnchors/Entrance");
			Transform inside = prefab.transform.Find("InteractionAnchors/Inside");
			Assert.IsNotNull(entrance);
			Assert.IsNotNull(inside);
			Assert.Greater(inside.localPosition.z, entrance.localPosition.z);

			Collider[] colliders = prefab.GetComponentsInChildren<Collider>(true);
			Assert.IsNotEmpty(colliders);

			foreach (Collider collider in colliders)
			{
				bool hasColliderGeometryAncestor = false;

				for (Transform current = collider.transform; current != null; current = current.parent)
				{
					if (current.name == "ColliderGeometry")
					{
						hasColliderGeometryAncestor = true;
						break;
					}
				}

				Assert.IsTrue(hasColliderGeometryAncestor, collider.name);
			}

			Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);

			foreach (Renderer renderer in renderers)
			{
				Assert.IsNull(renderer.GetComponent<Collider>(), renderer.name);
			}
		}

		[Test]
		public void ConnectionPreviewModulesMeetAtEdgesAndSupportQuarterTurns()
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SharedModularWorldKitBuilder.ConnectionPreviewPath);
			Assert.IsNotNull(prefab);
			Scene previewScene = EditorSceneManager.NewPreviewScene();
			GameObject preview = (GameObject)PrefabUtility.InstantiatePrefab(prefab, previewScene);

			try
			{
				Bounds firstRoad = RendererBounds(preview.transform.Find("RoadRun/Road_A").gameObject);
				Bounds secondRoad = RendererBounds(preview.transform.Find("RoadRun/Road_B").gameObject);
				Assert.That(Mathf.Abs(firstRoad.max.z - secondRoad.min.z), Is.LessThan(0.02f));
				Assert.That(firstRoad.size.x, Is.EqualTo(7f).Within(0.02f));
				Assert.That(firstRoad.size.z, Is.EqualTo(6f).Within(0.02f));

				Bounds firstSidewalk = RendererBounds(preview.transform.Find("RoadRun/Sidewalk_Left_0_0").gameObject);
				Bounds secondSidewalk = RendererBounds(preview.transform.Find("RoadRun/Sidewalk_Left_0_1").gameObject);
				Assert.That(Mathf.Abs(firstSidewalk.max.z - secondSidewalk.min.z), Is.LessThan(0.02f));
				Assert.That(Mathf.Abs(firstRoad.min.x - firstSidewalk.max.x), Is.LessThan(0.02f));
				Assert.That(firstSidewalk.size.x, Is.EqualTo(2.5f).Within(0.02f));

				Bounds rightSidewalk = RendererBounds(preview.transform.Find("RoadRun/Sidewalk_Right_0_0").gameObject);
				Assert.That(Mathf.Abs(rightSidewalk.max.x - firstSidewalk.min.x), Is.EqualTo(12f).Within(0.02f));

				Bounds intersection = RendererBounds(preview.transform.Find("FourWay/Intersection").gameObject);
				Bounds northRoad = RendererBounds(preview.transform.Find("FourWay/Road_North").gameObject);
				Bounds eastRoad = RendererBounds(preview.transform.Find("FourWay/Road_East").gameObject);
				Assert.That(Mathf.Abs(intersection.max.z - northRoad.min.z), Is.LessThan(0.02f));
				Assert.That(Mathf.Abs(intersection.max.x - eastRoad.min.x), Is.LessThan(0.02f));

				Transform rotatedRoad = preview.transform.Find("RotationCheck/RotatedRoad");
				Assert.That(Quaternion.Angle(Quaternion.Euler(0f, 90f, 0f), rotatedRoad.localRotation), Is.LessThan(0.01f));
				Bounds rotatedBounds = RendererBounds(rotatedRoad.gameObject);
				Assert.That(Mathf.Abs(rotatedBounds.size.x - firstRoad.size.z), Is.LessThan(0.02f));
			}
			finally
			{
				EditorSceneManager.ClosePreviewScene(previewScene);
			}
		}

		[Test]
		public void RebuildPreservesGeneratedPrefabGuids()
		{
			IReadOnlyList<string> ids = SharedModularWorldKitBuilder.ModuleIds();
			string[] guids = new string[ids.Count];

			for (int index = 0; index < ids.Count; index++)
			{
				guids[index] = AssetDatabase.AssetPathToGUID(SharedModularWorldKitBuilder.ModulePrefabPath(ids[index]));
				Assert.IsNotEmpty(guids[index], ids[index]);
			}

			string houseGuid = AssetDatabase.AssetPathToGUID(SharedModularWorldKitBuilder.HouseKitPath);
			string previewGuid = AssetDatabase.AssetPathToGUID(SharedModularWorldKitBuilder.ConnectionPreviewPath);
			SharedModularWorldKitBuilder.Build();

			for (int index = 0; index < ids.Count; index++)
			{
				Assert.AreEqual(guids[index], AssetDatabase.AssetPathToGUID(SharedModularWorldKitBuilder.ModulePrefabPath(ids[index])), ids[index]);
			}

			Assert.AreEqual(houseGuid, AssetDatabase.AssetPathToGUID(SharedModularWorldKitBuilder.HouseKitPath));
			Assert.AreEqual(previewGuid, AssetDatabase.AssetPathToGUID(SharedModularWorldKitBuilder.ConnectionPreviewPath));
		}

		[Test]
		public void FlowerBedReusesAFlowerPrefabAndManifestRecordsSourcesAndMeasuredPaths()
		{
			GameObject flowerBed = AssetDatabase.LoadAssetAtPath<GameObject>(SharedModularWorldKitBuilder.ModulePrefabPath("flower_bed_2x1"));
			Assert.IsNotNull(flowerBed);
			Transform flowers = flowerBed.transform.Find("Visual/FlowerCluster");
			Assert.IsNotNull(flowers);
			Assert.IsNotNull(PrefabUtility.GetCorrespondingObjectFromSource<GameObject>(flowers.gameObject));

			TextAsset manifest = AssetDatabase.LoadAssetAtPath<TextAsset>(SharedModularWorldKitBuilder.ManifestPath);
			Assert.IsNotNull(manifest);
			StringAssert.Contains("\"id\",\"outputPath\",\"category\"", manifest.text);
			StringAssert.Contains("\"HouseKit_Standard\",\"" + SharedModularWorldKitBuilder.HouseKitPath + "\"", manifest.text);
			StringAssert.Contains("\"ConnectionPreview\",\"" + SharedModularWorldKitBuilder.ConnectionPreviewPath + "\"", manifest.text);

			foreach (string id in SharedModularWorldKitBuilder.ModuleIds())
			{
				StringAssert.Contains("\"" + id + "\",\"" + SharedModularWorldKitBuilder.ModulePrefabPath(id) + "\"", manifest.text, id);
			}

			foreach (string licensePath in SharedModularWorldKitBuilder.LicensePaths())
			{
				StringAssert.Contains(licensePath, manifest.text);
			}
		}

		[Test]
		public void GeneratedRegistryDoesNotShipUnapprovedSushiPackWrappers()
		{
			foreach (string sourcePath in SharedModularWorldKitBuilder.SourceAssetPaths())
			{
				StringAssert.DoesNotContain("Sushi Restaurant Kit", sourcePath);
			}

			TextAsset manifest = AssetDatabase.LoadAssetAtPath<TextAsset>(SharedModularWorldKitBuilder.ManifestPath);
			Assert.IsNotNull(manifest);
			StringAssert.DoesNotContain("Sushi Restaurant Kit", manifest.text);
			StringAssert.Contains(SharedModularWorldKitBuilder.ModulePrefabPath("floor_wood"), manifest.text);
			StringAssert.Contains(SharedModularWorldKitBuilder.ModulePrefabPath("bench_public"), manifest.text);
			StringAssert.Contains(SharedModularWorldKitBuilder.ModulePrefabPath("porch_light"), manifest.text);
		}

		private static Bounds RendererBounds(GameObject target)
		{
			if (EditorUtility.IsPersistent(target))
			{
				Scene previewScene = EditorSceneManager.NewPreviewScene();
				GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(target, previewScene);

				try
				{
					return RendererBoundsInHierarchy(instance);
				}
				finally
				{
					EditorSceneManager.ClosePreviewScene(previewScene);
				}
			}

			return RendererBoundsInHierarchy(target);
		}

		private static Bounds RendererBoundsInHierarchy(GameObject target)
		{
			Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
			Assert.IsNotEmpty(renderers, target.name);
			Bounds bounds = renderers[0].bounds;

			for (int index = 1; index < renderers.Length; index++)
			{
				bounds.Encapsulate(renderers[index].bounds);
			}

			return bounds;
		}
	}
}