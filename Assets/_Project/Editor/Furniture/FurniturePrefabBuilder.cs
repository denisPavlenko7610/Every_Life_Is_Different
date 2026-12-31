using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.Furniture
{
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	public static class FurniturePrefabBuilder
	{
		public const string MenuPath = "LifeSim/Furniture/Build Demo Household Prefabs";
		public const string OutputFolder = "Assets/_Project/Prefabs/Furniture";
		public const string ModelFolder = "Assets/ThirdPartyAssets/Packs/Kenney Furniture Kit/FBX/";
		public const float ImportScale = 0.2f;
		public const string AnchorPrefix = "Anchor_";
		public const string AnchorsName = "Anchors";
		public const string ModelName = "Model";

		private const string HouseInteriorModelFolder = "Assets/ThirdPartyAssets/Packs/Ultimate House Interior Pack - June 2020-20261207T115214Z-1-001/Ultimate House Interior Pack - June 2020/FBX/";
		private const string SushiEnvironmentModelFolder = "Assets/ThirdPartyAssets/Packs/Sushi Restaurant Kit - May 2023/Environment/FBX/";
		private const string SushiDecorationModelFolder = "Assets/ThirdPartyAssets/Packs/Sushi Restaurant Kit - May 2023/Decoration/FBX/";
		private const string Grab3DFoodFolder = "Assets/ThirdPartyAssets/Packs/Grab3D CC0 Food/";
		private const string Grab3DPropsFolder = "Assets/ThirdPartyAssets/Packs/Grab3D CC0 Props/";
		private const float QuaterniusInteriorScale = 0.5f;

		private const float ApproachDistance = 0.55f;
		private const float CupSlotDistance = 0.1f;
		private const float SeatHeight = 0.45f;
		private const float DiningTableStretch = 1.29f;
		private const float SofaStretch = 0.74f;
		private const float KenneyBedScale = 0.865f;
		private const float SeatPoseOffset = 0.3f;
		private const float ScreenHeightFraction = 0.55f;
		private const float CollapsedSize = 0.05f;

		private readonly struct PartSpec
		{
			public readonly string ModelPath;
			public readonly float ImportScale;
			public readonly Vector3 LocalScale;
			public readonly Vector3 Offset;
			public readonly bool FacesAway;

			public PartSpec(string model, Vector3 offset, float localScale = 1f)
			{
				ModelPath = ModelFolder + model + ".fbx";
				ImportScale = FurniturePrefabBuilder.ImportScale;
				LocalScale = Vector3.one * localScale;
				Offset = offset;
				FacesAway = true;
			}

			public PartSpec(string modelPath, float localScale, Vector3 offset, float stretch = 1f)
			{
				ModelPath = modelPath;
				ImportScale = 0f;
				LocalScale = new Vector3(localScale, localScale, localScale * stretch);
				Offset = offset;
				FacesAway = false;
			}
		}

		private readonly struct AnchorSpec
		{
			public readonly string Role;
			public readonly Func<Bounds, Pose> Place;

			public AnchorSpec(string role, Func<Bounds, Pose> place)
			{
				Role = role;
				Place = place;
			}
		}

		private readonly struct ItemSpec
		{
			public readonly string Id;
			public readonly PartSpec[] Parts;
			public readonly AnchorSpec[] Anchors;

			public ItemSpec(string id, PartSpec[] parts, AnchorSpec[] anchors)
			{
				Id = id;
				Parts = parts;
				Anchors = anchors;
			}
		}

		private static readonly Quaternion FacingBack = Quaternion.Euler(0f, 180f, 0f);

		private static readonly ItemSpec[] Items =
		{
			new ItemSpec(
				"computer_basic",
				new[]
				{
					new PartSpec("computerScreen", Vector3.zero),
					new PartSpec("computerKeyboard", new Vector3(0f, 0f, 0.3f)),
					new PartSpec("computerMouse", new Vector3(0.45f, 0f, 0.3f))
				},
				new[]
				{
					new AnchorSpec("device_access", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack))
				}),
			new ItemSpec(
				"tv_basic",
				new[] { new PartSpec("televisionModern", Vector3.zero) },
				new[]
				{
					new AnchorSpec("look_target", bounds => new Pose(new Vector3(0f, bounds.size.y * ScreenHeightFraction, bounds.max.z), Quaternion.identity))
				}),
			new ItemSpec(
				"desk_basic",
				new[] { new PartSpec("desk", Vector3.zero) },
				new[]
				{
					new AnchorSpec("surface_slot", bounds => new Pose(new Vector3(0f, bounds.max.y, 0f), Quaternion.identity))
				}),
			new ItemSpec(
				"chair_office",
				new[] { new PartSpec("chairDesk", Vector3.zero) },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(bounds.max.x + ApproachDistance, 0f, 0f), Quaternion.Euler(0f, -90f, 0f))),
					new AnchorSpec("seat_pose", bounds => new Pose(new Vector3(0f, SeatHeight - SeatPoseOffset, 0f), Quaternion.identity))
				}),
			new ItemSpec(
				"wardrobe_basic",
				new[] { new PartSpec("bookcaseClosedDoors", Vector3.zero) },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("storage_access", bounds => new Pose(new Vector3(0f, 1f, bounds.max.z), Quaternion.identity))
				}),
			new ItemSpec(
				"book_basic",
				new[] { new PartSpec("books", Vector3.zero) },
				new AnchorSpec[0]),
			new ItemSpec(
				"bed_basic",
				new[] { new PartSpec("bedSingle", Vector3.zero, KenneyBedScale) },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("lie_pose", bounds => new Pose(new Vector3(0f, bounds.max.y - SeatPoseOffset, 0f), Quaternion.identity))
				}),
			new ItemSpec(
				"bed_comfort",
				new[] { HousePart("Bed_Single") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("lie_pose", bounds => new Pose(new Vector3(0f, bounds.max.y - SeatPoseOffset, 0f), Quaternion.identity))
				}),
			new ItemSpec(
				"chair_padded",
				new[] { HousePart("Chair_2") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(bounds.max.x + ApproachDistance, 0f, 0f), Quaternion.Euler(0f, -90f, 0f))),
					new AnchorSpec("seat_pose", bounds => new Pose(new Vector3(0f, SeatHeight - SeatPoseOffset, 0f), Quaternion.identity))
				}),
			new ItemSpec(
				"armchair_basic",
				new[] { HousePart("Couch_Small2") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(bounds.max.x + ApproachDistance, 0f, 0f), Quaternion.Euler(0f, -90f, 0f))),
					new AnchorSpec("device_access_optional", bounds => new Pose(new Vector3(0f, bounds.center.y, bounds.max.z), FacingBack)),
					new AnchorSpec("seat_pose", bounds => new Pose(new Vector3(0f, SeatHeight - SeatPoseOffset, 0f), Quaternion.identity))
				}),
			new ItemSpec(
				"sofa_basic",
				new[] { HousePart("Couch_Small1", SofaStretch) },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("seat_pose", bounds => new Pose(new Vector3(0f, SeatHeight - SeatPoseOffset, 0f), Quaternion.identity))
				}),
			new ItemSpec(
				"fridge_basic",
				new[] { HousePart("Kitchen_Fridge") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("storage_access", bounds => new Pose(new Vector3(0f, bounds.center.y, bounds.max.z), FacingBack))
				}),
			new ItemSpec(
				"table_basic",
				new[] { HousePart("Table_RoundSmall", DiningTableStretch) },
				new[]
				{
					new AnchorSpec("surface_slot", bounds => new Pose(new Vector3(0f, bounds.max.y, 0f), Quaternion.identity))
				}),
			new ItemSpec(
				"table_coffee",
				new[] { HousePart("Table_RoundSmall2") },
				new[]
				{
					new AnchorSpec("surface_slot", bounds => new Pose(new Vector3(0f, bounds.max.y, 0f), Quaternion.identity))
				}),
			new ItemSpec(
				"nightstand",
				new[] { HousePart("NightStand_2") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("storage_access", bounds => new Pose(new Vector3(0f, bounds.center.y, bounds.max.z), FacingBack)),
					new AnchorSpec("surface_slot", bounds => new Pose(new Vector3(0f, bounds.max.y, 0f), Quaternion.identity))
				}),
			new ItemSpec(
				"dresser",
				new[] { HousePart("Drawer_1") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("storage_access", bounds => new Pose(new Vector3(0f, bounds.center.y, bounds.max.z), FacingBack))
				}),
			new ItemSpec(
				"bookshelf_basic",
				new[] { HousePart("Bookshelf") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("device_access_optional", bounds => new Pose(new Vector3(0f, bounds.center.y, bounds.max.z), FacingBack)),
					new AnchorSpec("storage_access", bounds => new Pose(new Vector3(0f, bounds.center.y, bounds.max.z), FacingBack))
				}),
			new ItemSpec(
				"shelf_wall",
				new[] { SushiEnvironmentPart("Wall_Shelves") },
				new[]
				{
					new AnchorSpec("surface_slot", bounds => new Pose(new Vector3(0f, bounds.max.y, 0f), Quaternion.identity))
				}),
			new ItemSpec(
				"counter_basic",
				new[] { HousePart("Kitchen_Cabinet1") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("surface_slot", bounds => new Pose(new Vector3(0f, bounds.max.y, 0f), Quaternion.identity)),
					new AnchorSpec("work_surface", bounds => new Pose(new Vector3(0f, bounds.max.y, bounds.max.z), FacingBack))
				}),
			new ItemSpec(
				"sink_kitchen",
				new[] { HousePart("Kitchen_Sink") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("hand_reach", bounds => new Pose(new Vector3(0f, bounds.max.y, bounds.max.z), FacingBack))
				}),
			new ItemSpec(
				"kettle",
				new[] { new PartSpec(KitchenwareModelBuilder.ModelPath(KitchenwareModelBuilder.Kettle), 1f, Vector3.zero) },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("cup_slot", bounds => new Pose(new Vector3(bounds.max.x + CupSlotDistance, 0f, 0f), Quaternion.identity)),
					new AnchorSpec("hand_reach", bounds => new Pose(new Vector3(0f, bounds.max.y * 0.6f, bounds.max.z), FacingBack))
				}),
			new ItemSpec("cup_saucer", new[] { new PartSpec(Grab3DFoodFolder + "tea-cup.fbx", 1f, Vector3.zero) }, new AnchorSpec[0]),
			new ItemSpec("towel_stack", new[] { new PartSpec(KitchenwareModelBuilder.ModelPath(KitchenwareModelBuilder.TowelStack), 1f, Vector3.zero) }, new AnchorSpec[0]),
			new ItemSpec(
				"shower_basic",
				new[] { HousePart("Bathroom_Shower1") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("wash_pose", bounds => new Pose(new Vector3(0f, bounds.max.y * 0.5f, bounds.center.z), Quaternion.identity))
				}),
			new ItemSpec(
				"toilet_basic",
				new[] { HousePart("Bathroom_Toilet") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("seat_pose", bounds => new Pose(new Vector3(0f, SeatHeight - SeatPoseOffset, bounds.center.z), FacingBack))
				}),
			new ItemSpec(
				"sink_bath",
				new[] { HousePart("Bathroom_Sink") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("hand_reach", bounds => new Pose(new Vector3(0f, bounds.max.y, bounds.max.z), FacingBack))
				}),
			new ItemSpec(
				"mirror_basic",
				new[] { HousePart("Bathroom_Mirror1") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack))
				}),
			new ItemSpec(
				"phone_basic",
				new[] { new PartSpec(Grab3DPropsFolder + "Smartphone/smartphone.fbx", 1f, Vector3.zero) },
				new[]
				{
					new AnchorSpec("device_access", bounds => new Pose(bounds.center, Quaternion.identity)),
					new AnchorSpec("device_access_optional", bounds => new Pose(bounds.center, Quaternion.identity))
				}),
			new ItemSpec(
				"lamp_basic",
				new[] { HousePart("Light_Desk") },
				new[]
				{
					new AnchorSpec("hand_reach_optional", bounds => new Pose(bounds.center, Quaternion.identity))
				}),
			new ItemSpec(
				"lamp_floor",
				new[] { HousePart("Light_Floor1") },
				new[]
				{
					new AnchorSpec("hand_reach_optional", bounds => new Pose(bounds.center, Quaternion.identity))
				}),
			new ItemSpec(
				"lamp_ceiling",
				new[] { HousePart("Light_Ceiling1") },
				new[]
				{
					new AnchorSpec("hand_reach_optional", bounds => new Pose(bounds.center, Quaternion.identity))
				}),
			new ItemSpec(
				"plant_large",
				new[] { HousePart("Houseplant_4") },
				new[]
				{
					new AnchorSpec("hand_reach", bounds => new Pose(new Vector3(0f, bounds.max.y * 0.5f, bounds.max.z), FacingBack))
				}),
			new ItemSpec("rug_small", new[] { HousePart("Carpet_1") }, new AnchorSpec[0]),
			new ItemSpec("painting", new[] { SushiDecorationPart("Decoration_Painting") }, new AnchorSpec[0]),
			new ItemSpec("clock_wall", new[] { new PartSpec(Grab3DPropsFolder + "Wall Clock/wall-clock.fbx", 1f, Vector3.zero) }, new AnchorSpec[0]),
			new ItemSpec("curtain", new[] { HousePart("Curtains_Double") }, new AnchorSpec[0]),
			new ItemSpec(
				"bin",
				new[] { HousePart("Trashcan_Cylindric") },
				new[]
				{
					new AnchorSpec("tool_grip_optional", bounds => new Pose(new Vector3(0f, bounds.max.y * 0.5f, bounds.max.z), FacingBack))
				}),
			new ItemSpec(
				"bench_public",
				new[] { SushiEnvironmentPart("Environment_Bench") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("seat_pose", bounds => new Pose(new Vector3(0f, SeatHeight - SeatPoseOffset, 0f), Quaternion.identity))
				}),
			new ItemSpec(
				"cafe_counter",
				new[] { SushiEnvironmentPart("Environment_Counter_Straight") },
				new[]
				{
					new AnchorSpec("customer_approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("staff_approach", bounds => new Pose(new Vector3(0f, 0f, bounds.min.z - ApproachDistance), Quaternion.identity))
				}),
			new ItemSpec(
				"shop_shelf",
				new[] { SushiEnvironmentPart("Wall_Shelves") },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("display_access", bounds => new Pose(new Vector3(0f, bounds.center.y, bounds.max.z), FacingBack))
				}),
			new ItemSpec(
				"cash_register",
				new[] { new PartSpec(Grab3DPropsFolder + "Cash Register/cash-register.fbx", 1f, Vector3.zero) },
				new[]
				{
					new AnchorSpec("approach", bounds => new Pose(new Vector3(0f, 0f, bounds.max.z + ApproachDistance), FacingBack)),
					new AnchorSpec("display_access", bounds => new Pose(new Vector3(0f, bounds.max.y, bounds.max.z), FacingBack)),
					new AnchorSpec("staff_approach", bounds => new Pose(new Vector3(0f, 0f, bounds.min.z - ApproachDistance), Quaternion.identity))
				})
		};

		private static PartSpec HousePart(string model, float stretch = 1f)
		{
			return new PartSpec(HouseInteriorModelFolder + model + ".fbx", QuaterniusInteriorScale, Vector3.zero, stretch);
		}

		private static PartSpec SushiEnvironmentPart(string model)
		{
			return new PartSpec(SushiEnvironmentModelFolder + model + ".fbx", QuaterniusInteriorScale, Vector3.zero);
		}

		private static PartSpec SushiDecorationPart(string model)
		{
			return new PartSpec(SushiDecorationModelFolder + model + ".fbx", QuaterniusInteriorScale, Vector3.zero);
		}

		public static string PrefabPath(string id)
		{
			return OutputFolder + "/" + id + ".prefab";
		}

		public static IReadOnlyList<string> ItemIds()
		{
			List<string> ids = new List<string>();

			foreach (ItemSpec item in Items)
			{
				ids.Add(item.Id);
			}

			return ids;
		}

		public static IReadOnlyList<string> AnchorRoles(string id)
		{
			List<string> roles = new List<string>();

			foreach (ItemSpec item in Items)
			{
				if (item.Id != id)
				{
					continue;
				}

				foreach (AnchorSpec anchor in item.Anchors)
				{
					roles.Add(anchor.Role);
				}
			}

			return roles;
		}

		[MenuItem(MenuPath)]
		public static void Build()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Debug.LogError("Furniture prefab build is not available in Play mode.");

				return;
			}

			EnsureFolder("Assets/_Project/Prefabs");
			EnsureFolder(OutputFolder);
			KitchenwareModelBuilder.Build();

			foreach (ItemSpec item in Items)
			{
				foreach (PartSpec part in item.Parts)
				{
					if (part.ImportScale > 0f)
					{
						ApplyImportScale(part.ModelPath, part.ImportScale);
					}
				}

				GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(item.Id));

				if (existing == null)
				{
					BuildPrefab(item);
				}
				else if (IsCollapsed(existing) || IsBackToFront(existing, item))
				{
					RestoreModel(item);
				}
			}

			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
		}

		private static void ApplyImportScale(string modelPath, float importScale)
		{
			ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;

			if (importer == null)
			{
				throw new InvalidOperationException("Model not found: " + modelPath);
			}

			if (Mathf.Approximately(importer.globalScale, importScale))
			{
				return;
			}

			importer.globalScale = importScale;
			importer.SaveAndReimport();
		}

		private static void BuildPrefab(ItemSpec item)
		{
			GameObject root = new GameObject(item.Id);

			try
			{
				GameObject model = new GameObject(ModelName);
				model.transform.SetParent(root.transform, false);

				foreach (PartSpec part in item.Parts)
				{
					PlacePart(InstantiatePart(model.transform, part), part);
				}

				Bounds local = CenterModel(model);
				GameObject anchors = new GameObject(AnchorsName);
				anchors.transform.SetParent(root.transform, false);

				foreach (AnchorSpec anchor in item.Anchors)
				{
					Pose pose = anchor.Place(local);
					GameObject marker = new GameObject(AnchorPrefix + anchor.Role);
					marker.transform.SetParent(anchors.transform, false);
					marker.transform.SetLocalPositionAndRotation(pose.position, pose.rotation);
				}

				PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(item.Id));
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}

		private static bool IsCollapsed(GameObject prefab)
		{
			Vector3 size = BoundsOf(prefab).size;

			return Mathf.Max(size.x, size.y, size.z) < CollapsedSize;
		}

		private static bool IsBackToFront(GameObject prefab, ItemSpec item)
		{
			Transform model = prefab.transform.Find(ModelName);

			for (int index = 0; index < item.Parts.Length; index++)
			{
				PartSpec part = item.Parts[index];

				if (!part.FacesAway || model == null || index >= model.childCount)
				{
					continue;
				}

				GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(part.ModelPath);

				if (Quaternion.Angle(model.GetChild(index).localRotation, asset.transform.localRotation) < 1f)
				{
					return true;
				}
			}

			return false;
		}

		private static void RestoreModel(ItemSpec item)
		{
			GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath(item.Id));

			try
			{
				Transform model = root.transform.Find(ModelName);
				Transform anchors = root.transform.Find(AnchorsName);

				if (model == null || anchors == null || model.childCount != item.Parts.Length)
				{
					throw new InvalidOperationException("Furniture prefab was changed by hand and will not be corrected: " + item.Id);
				}

				model.localPosition = Vector3.zero;

				for (int index = 0; index < item.Parts.Length; index++)
				{
					PlacePart(model.GetChild(index).gameObject, item.Parts[index]);
				}

				Bounds local = CenterModel(model.gameObject);

				foreach (AnchorSpec anchor in item.Anchors)
				{
					Pose pose = anchor.Place(local);
					anchors.Find(AnchorPrefix + anchor.Role).SetLocalPositionAndRotation(pose.position, pose.rotation);
				}

				PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(item.Id));
			}
			finally
			{
				PrefabUtility.UnloadPrefabContents(root);
			}
		}

		private static Bounds CenterModel(GameObject model)
		{
			Bounds bounds = BoundsOf(model);
			model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);

			return BoundsOf(model);
		}

		private static GameObject InstantiatePart(Transform parent, PartSpec part)
		{
			GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(part.ModelPath);

			if (asset == null)
			{
				throw new InvalidOperationException("Model not found: " + part.ModelPath);
			}

			return (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
		}

		private static void PlacePart(GameObject instance, PartSpec part)
		{
			GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(part.ModelPath);

			if (asset == null)
			{
				throw new InvalidOperationException("Model not found: " + part.ModelPath);
			}

			instance.transform.localScale = Vector3.Scale(asset.transform.localScale, part.LocalScale);
			instance.transform.localRotation = part.FacesAway ? FacingBack * asset.transform.localRotation : asset.transform.localRotation;
			instance.transform.localPosition = Vector3.zero;
			Bounds bounds = BoundsOf(instance);
			instance.transform.localPosition = new Vector3(part.Offset.x - bounds.center.x, part.Offset.y - bounds.min.y, part.Offset.z - bounds.center.z);
		}

		private static Bounds BoundsOf(GameObject target)
		{
			Renderer[] renderers = target.GetComponentsInChildren<Renderer>();

			if (renderers.Length == 0)
			{
				throw new InvalidOperationException("No renderers under " + target.name);
			}

			Bounds bounds = renderers[0].bounds;

			for (int index = 1; index < renderers.Length; index++)
			{
				bounds.Encapsulate(renderers[index].bounds);
			}

			return bounds;
		}

		private static void EnsureFolder(string path)
		{
			if (AssetDatabase.IsValidFolder(path))
			{
				return;
			}

			int split = path.LastIndexOf('/');
			AssetDatabase.CreateFolder(path.Substring(0, split), path.Substring(split + 1));
		}
	}
}
