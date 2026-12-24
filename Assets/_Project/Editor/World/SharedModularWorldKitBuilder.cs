using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LifeSim.Editor.World
{
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	public static class SharedModularWorldKitBuilder
	{
		public const string MenuPath = "LifeSim/World/Build Shared Modular World Kit";
		public const string OutputFolder = "Assets/_Project/Prefabs/WorldKit";
		public const string HouseKitPath = HousesFolder + "/HouseKit_Standard.prefab";
		public const string GeneratedLabel = "LifeSim.WorldKit.Generated";

		private const string ModulesFolder = OutputFolder + "/Modules";
		private const string HousesFolder = OutputFolder + "/Houses";
		private const string MaterialsFolder = "Assets/_Project/Art/Materials/WorldKit";
		private const string MeshesFolder = "Assets/_Project/Art/WorldKit/Meshes";
		private const string DowntownFolder = "Assets/ThirdPartyAssets/Packs/Downtown City MegaKit[Standard]/Exports/FBX (Unity)/";
		private const string DowntownLicense = "Assets/ThirdPartyAssets/Packs/Downtown City MegaKit[Standard]/License_Standard.txt";
		private const string NatureFolder = "Assets/ThirdPartyAssets/Packs/Stylized Nature MegaKit[Standard]/FBX (Unity)/";
		private const string NatureLicense = "Assets/ThirdPartyAssets/Packs/Stylized Nature MegaKit[Standard]/License_Standard.txt";
		private const string LegacySushiEnvironmentFolder = "Assets/ThirdPartyAssets/Packs/Sushi Restaurant Kit - May 2023/Environment/FBX/";
		private const string LegacySushiDecorationFolder = "Assets/ThirdPartyAssets/Packs/Sushi Restaurant Kit - May 2023/Decoration/FBX/";
		private const string LegacySushiLicense = "Assets/ThirdPartyAssets/Packs/Sushi Restaurant Kit - May 2023/License.txt";
		private const string HouseInteriorFolder = "Assets/ThirdPartyAssets/Packs/Ultimate House Interior Pack - June 2020-20261207T115214Z-1-001/Ultimate House Interior Pack - June 2020/FBX/";
		private const string HouseInteriorLicense = "Assets/ThirdPartyAssets/Packs/Ultimate House Interior Pack - June 2020-20261207T115214Z-1-001/Ultimate House Interior Pack - June 2020/License.txt";
		private const string VolumeAPrefabPath = "Assets/_Project/Content/World/WillowbrookGraybox/Volume_A.prefab";
		private const string FacadeWarmMaterial = "M_WorldKit_Facade_Warm";
		private const string FacadeSageMaterial = "M_WorldKit_Facade_Sage";
		private const string FacadeTerracottaMaterial = "M_WorldKit_Facade_Terracotta";
		private const string FacadeBlueMaterial = "M_WorldKit_Facade_Blue";
		private const string WoodMaterial = "M_WorldKit_Wood";
		private const string MetalMaterial = "M_WorldKit_Metal";
		private const string GrassLawnMaterial = "M_WorldKit_Grass_Lawn";
		private const string GrassAccentMaterial = "M_WorldKit_Grass_Accent";
		private const string RoadMaterial = "M_WorldKit_Road";
		private const string IntersectionRoadMaterial = "M_WorldKit_Intersection_Road";
		private const string SidewalkMaterial = "M_WorldKit_Sidewalk";
		private const string SidewalkCornerFlatMaterial = "M_WorldKit_Sidewalk_Corner_Flat";
		private const string SidewalkCornerRoundMaterial = "M_WorldKit_Sidewalk_Corner_Round";
		private const string RoofModularMaterial = "M_WorldKit_Roof_Modular";
		private const string RoofModularSmallMaterial = "M_WorldKit_Roof_Modular_2x2";
		private const string RoofSlateMaterial = "M_WorldKit_Roof_Slate";
		private const string RoofSlateCornerMaterial = "M_WorldKit_Roof_Slate_Corner";
		private const string RoofSlateWindowMaterial = "M_WorldKit_Roof_Slate_Window";
		private const string RoofTerracottaMaterial = "M_WorldKit_Roof_Terracotta";
		private const float RoadSourceSize = 6f;
		private const float RoadWidth = 7f;
		private const float RoadSegmentLength = 6f;
		private const float SidewalkWidth = 2.5f;
		private const float IntersectionSourceSize = 24.67f;
		private const float IntersectionScale = RoadWidth / IntersectionSourceSize;
		private const float LegacyIntersectionScale = RoadSourceSize / IntersectionSourceSize;
		private const string ShowcasesFolder = OutputFolder + "/Showcases";
		public const string ConnectionPreviewPath = OutputFolder + "/Showcases/ConnectionPreview.prefab";
		public const string ManifestPath = OutputFolder + "/worldkit_manifest.csv";
		private const string ConnectionPreviewLayoutLabel = "worldkit-preview-layout:road7-sidewalk2_5";
		private const float HouseWidth = 7f;
		private const float HouseDepth = 6f;
		private const float HouseWallHeight = 3f;
		private const float DoorWidth = 1.2f;
		private const float DoorHeight = 2.2f;
		private const float DoorPanelSourceHeight = 0.04187835f;
		private const float DoorPanelScale = DoorHeight / DoorPanelSourceHeight;
		private const float WoodFloorSourceWidth = 0.04f;
		private const float WoodFloorSourceThickness = 0.00605147f;
		private const float WoodFloorScale = 4f / WoodFloorSourceWidth;

		private sealed class ModuleSpec
		{
			public readonly string Id;
			public readonly string Category;
			public readonly string SourcePath;
			public readonly string LicensePath;
			public readonly bool HasCollider;
			public readonly string MaterialId;
			public readonly string MaterialSlotName;
			public readonly Vector3 ModelScale;
			public readonly Vector3 ModelRotationEuler;

			public ModuleSpec(string id, string category, string sourcePath, string licensePath, float scale, bool hasCollider,
				string materialId = null, string materialSlotName = null)
			{
				Id = id;
				Category = category;
				SourcePath = sourcePath;
				LicensePath = licensePath;
				HasCollider = hasCollider;
				MaterialId = materialId;
				MaterialSlotName = materialSlotName;
				ModelScale = Vector3.one * scale;
				ModelRotationEuler = Vector3.zero;
			}

			public ModuleSpec(string id, string category, string sourcePath, string licensePath, Vector3 modelScale, Vector3 modelRotationEuler,
				bool hasCollider, string materialId = null, string materialSlotName = null)
			{
				Id = id;
				Category = category;
				SourcePath = sourcePath;
				LicensePath = licensePath;
				HasCollider = hasCollider;
				MaterialId = materialId;
				MaterialSlotName = materialSlotName;
				ModelScale = modelScale;
				ModelRotationEuler = modelRotationEuler;
			}
		}

		private sealed class MaterialSpec
		{
			public readonly string Id;
			public readonly string ColorHex;
			public readonly string SourcePath;
			public readonly string SourceMaterialName;

			public MaterialSpec(string id, string colorHex, string sourcePath = null, string sourceMaterialName = null)
			{
				Id = id;
				ColorHex = colorHex;
				SourcePath = sourcePath;
				SourceMaterialName = sourceMaterialName;
			}
		}

		private static readonly MaterialSpec[] MaterialSpecs =
		{
			new MaterialSpec(FacadeWarmMaterial, "#E7DDCF", DowntownFolder + "Brick_Plain_1.fbx", "MI_RedBrick"),
			new MaterialSpec(FacadeSageMaterial, "#8EAA88", DowntownFolder + "Brick_Plain_3_noWear.fbx", "MI_RedBrick"),
			new MaterialSpec(FacadeTerracottaMaterial, "#A97661", DowntownFolder + "Brick_Plain_3_noWear.fbx", "MI_RedBrick"),
			new MaterialSpec(FacadeBlueMaterial, "#92B3C6", DowntownFolder + "Brick_Inset_Window.fbx", "MI_RedBrick_Pale"),
			new MaterialSpec(GrassLawnMaterial, "#91AB77", NatureFolder + "Grass_Common_Short.fbx", "Grass"),
			new MaterialSpec(GrassAccentMaterial, "#A3B58C", NatureFolder + "Grass_Common_Short.fbx", "Grass"),
			new MaterialSpec(RoadMaterial, "#7B8086", DowntownFolder + "Street_Asphalt_6x6.fbx", "MI_Asphalt"),
			new MaterialSpec(IntersectionRoadMaterial, "#7B8086", DowntownFolder + "Street_4WayIntersection.fbx", "MI_Asphalt"),
			new MaterialSpec(SidewalkMaterial, "#D1C9BB", DowntownFolder + "Sidewalk_Straight_3m.fbx", "MI_Trim_MetalConcrete"),
			new MaterialSpec(SidewalkCornerFlatMaterial, "#D1C9BB", DowntownFolder + "Sidewalk_Corner_Flat_3m.fbx", "MI_Trim_MetalConcrete"),
			new MaterialSpec(SidewalkCornerRoundMaterial, "#D1C9BB", DowntownFolder + "Sidewalk_Corner_Round_3m.fbx", "MI_Trim_MetalConcrete"),
			new MaterialSpec(RoofModularSmallMaterial, "#637482", DowntownFolder + "Roof_2x2.fbx", "MI_Asphalt"),
			new MaterialSpec(RoofModularMaterial, "#637482", DowntownFolder + "Roof_4x4.fbx", "MI_Asphalt"),
			new MaterialSpec(RoofSlateMaterial, "#637482", DowntownFolder + "Roof_Slate_Center.fbx", "MI_Roof_Slate"),
			new MaterialSpec(RoofSlateCornerMaterial, "#637482", DowntownFolder + "Roof_Slate_Corner.fbx", "MI_Roof_Slate"),
			new MaterialSpec(RoofSlateWindowMaterial, "#637482", DowntownFolder + "Roof_Slate_Window_1.fbx", "MI_Roof_Slate"),
			new MaterialSpec(RoofTerracottaMaterial, "#A97661", DowntownFolder + "Roof_Slate_Center.fbx", "MI_Roof_Slate"),
			new MaterialSpec(WoodMaterial, "#BA9174"),
			new MaterialSpec(MetalMaterial, "#536172")
		};

		private static readonly ModuleSpec[] Modules =
		{
			new ModuleSpec("facade_warm_brick", "facade", DowntownFolder + "Brick_Plain_1.fbx", DowntownLicense, 1f, true, FacadeWarmMaterial, "MI_RedBrick"),
			new ModuleSpec("facade_sage_brick", "facade", DowntownFolder + "Brick_Plain_3_noWear.fbx", DowntownLicense, 1f, true, FacadeSageMaterial, "MI_RedBrick"),
			new ModuleSpec("facade_terracotta_brick", "facade", DowntownFolder + "Brick_Plain_3_noWear.fbx", DowntownLicense, 1f, true, FacadeTerracottaMaterial, "MI_RedBrick"),
			new ModuleSpec("facade_blue_inset", "facade", DowntownFolder + "Brick_Inset_Window.fbx", DowntownLicense, 1f, true, FacadeBlueMaterial, "MI_RedBrick_Pale"),
			new ModuleSpec("wall_brick_plain", "wall", DowntownFolder + "Brick_Plain_3_noWear.fbx", DowntownLicense, 1f, true),
			new ModuleSpec("wall_corner_left", "corner", DowntownFolder + "Brick_90Angle_L.fbx", DowntownLicense, 1f, true),
			new ModuleSpec("wall_corner_right", "corner", DowntownFolder + "Brick_90Angle_R.fbx", DowntownLicense, 1f, true),
			new ModuleSpec("window_square_single", "window", DowntownFolder + "Brick_Window_Square_Single.fbx", DowntownLicense, 1f, true),
			new ModuleSpec("window_curved_double", "window", DowntownFolder + "Brick_Window_CurvedDouble.fbx", DowntownLicense, 1f, true),
			new ModuleSpec("door_frame_wooden", "door", DowntownFolder + "DoorFrame_Wooden.fbx", DowntownLicense, 1f, true),
			new ModuleSpec("door_panel_wooden", "door", HouseInteriorFolder + "Door_1.fbx", HouseInteriorLicense, DoorPanelScale, true),
			new ModuleSpec("floor_modular_2x2", "floor", DowntownFolder + "Floor_2x2.fbx", DowntownLicense, 1f, true),
			new ModuleSpec("floor_modular_4x4", "floor", DowntownFolder + "Floor_4x4.fbx", DowntownLicense, 1f, true),
			new ModuleSpec("roof_modular_2x2", "roof", DowntownFolder + "Roof_2x2.fbx", DowntownLicense, 1f, true, RoofModularSmallMaterial, "MI_Asphalt"),
			new ModuleSpec("roof_modular_4x4", "roof", DowntownFolder + "Roof_4x4.fbx", DowntownLicense, 1f, true, RoofModularMaterial, "MI_Asphalt"),
			new ModuleSpec("roof_slate_center", "roof", DowntownFolder + "Roof_Slate_Center.fbx", DowntownLicense, 1f, true, RoofSlateMaterial, "MI_Roof_Slate"),
			new ModuleSpec("roof_slate_corner", "roof", DowntownFolder + "Roof_Slate_Corner.fbx", DowntownLicense, 1f, true, RoofSlateCornerMaterial, "MI_Roof_Slate"),
			new ModuleSpec("roof_slate_center_terracotta", "roof", DowntownFolder + "Roof_Slate_Center.fbx", DowntownLicense, 1f, true, RoofTerracottaMaterial, "MI_Roof_Slate"),
			new ModuleSpec("roof_slate_inner_corner", "roof", DowntownFolder + "Roof_Slate_InnerCorner.fbx", DowntownLicense, 1f, true),
			new ModuleSpec("roof_slate_window", "roof", DowntownFolder + "Roof_Slate_Window_1.fbx", DowntownLicense, 1f, true, RoofSlateWindowMaterial, "MI_Roof_Slate"),
			new ModuleSpec("road_asphalt_6x6", "road", DowntownFolder + "Street_Asphalt_6x6.fbx", DowntownLicense, 1f, true, RoadMaterial, "MI_Asphalt"),
			new ModuleSpec("road_asphalt_7x6", "road", DowntownFolder + "Street_Asphalt_6x6.fbx", DowntownLicense,
				new Vector3(RoadWidth / RoadSourceSize, 1f, 1f), Vector3.zero, true, RoadMaterial, "MI_Asphalt"),
			new ModuleSpec("street_intersection_4way", "road", DowntownFolder + "Street_4WayIntersection.fbx", DowntownLicense, IntersectionScale, true, IntersectionRoadMaterial, "MI_Asphalt"),
			new ModuleSpec("sidewalk_straight_3m", "sidewalk", DowntownFolder + "Sidewalk_Straight_3m.fbx", DowntownLicense, 1f, true, SidewalkMaterial, "MI_Trim_MetalConcrete"),
			new ModuleSpec("sidewalk_corner_flat_3m", "sidewalk", DowntownFolder + "Sidewalk_Corner_Flat_3m.fbx", DowntownLicense, 1f, true, SidewalkCornerFlatMaterial, "MI_Trim_MetalConcrete"),
			new ModuleSpec("sidewalk_corner_round_3m", "sidewalk", DowntownFolder + "Sidewalk_Corner_Round_3m.fbx", DowntownLicense, 1f, true, SidewalkCornerRoundMaterial, "MI_Trim_MetalConcrete"),
			new ModuleSpec("grass_common_short", "vegetation", NatureFolder + "Grass_Common_Short.fbx", NatureLicense, 1f, false, GrassLawnMaterial, "Grass"),
			new ModuleSpec("grass_common_short_light", "vegetation", NatureFolder + "Grass_Common_Short.fbx", NatureLicense, 1f, false, GrassAccentMaterial, "Grass"),
			new ModuleSpec("tree_common_1", "vegetation", NatureFolder + "CommonTree_1.fbx", NatureLicense, 1f, false),
			new ModuleSpec("tree_common_2", "vegetation", NatureFolder + "CommonTree_2.fbx", NatureLicense, 1f, false),
			new ModuleSpec("bush_common_flowers", "vegetation", NatureFolder + "Bush_Common_Flowers.fbx", NatureLicense, 1f, false),
			new ModuleSpec("flower_cluster_3", "flower", NatureFolder + "Flower_3_Group.fbx", NatureLicense, 1f, false),
			new ModuleSpec("flower_cluster_4", "flower", NatureFolder + "Flower_4_Group.fbx", NatureLicense, 1f, false),
		};

		private static readonly string[] OwnedModuleIds =
		{
			"fence_panel_2_4m",
			"gate_panel_1_4m",
			"streetlamp_simple",
			"lawn_tile_4x4",
			"lawn_tile_4x4_light",
			"flower_bed_2x1",
			"floor_wood",
			"porch_light",
			"bench_public"
		};

		[MenuItem(MenuPath, false, 320)]
		public static void Build()
		{
			List<string> errors = ValidateSourcesInternal();
			ValidateOutputPaths(errors);

			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				errors.Add("World kit generation is only available in Edit Mode.");
			}

			if (errors.Count > 0)
			{
				throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
			}

			EnsureFolder(ModulesFolder);
			EnsureFolder(HousesFolder);
			EnsureFolder(MaterialsFolder);
			EnsureFolder(MeshesFolder);
			EnsureFolder(ShowcasesFolder);

			foreach (MaterialSpec spec in MaterialSpecs)
			{
				EnsureMaterial(spec);
			}

			foreach (ModuleSpec spec in Modules)
			{
				BuildModule(spec);
			}

			BuildOwnedModule("fence_panel_2_4m", "fence", "FencePanel_2_4m", () => BuildFenceMesh("FencePanel_2_4m", false), WoodMaterial, Vector3.zero);
			BuildOwnedModule("gate_panel_1_4m", "gate", "GatePanel_1_4m", () => BuildFenceMesh("GatePanel_1_4m", true), WoodMaterial, new Vector3(-0.7f, 0f, 0f));
			BuildOwnedModule("streetlamp_simple", "light", "Streetlamp_Simple", BuildStreetlampMesh, MetalMaterial, Vector3.zero, true);
			BuildOwnedModule("lawn_tile_4x4", "lawn", "LawnTile_4x4", BuildLawnMesh, GrassLawnMaterial, Vector3.zero);
			BuildOwnedModule("lawn_tile_4x4_light", "lawn", "LawnTile_4x4", BuildLawnMesh, GrassAccentMaterial, Vector3.zero);
			BuildOwnedModule("floor_wood", "floor", "FloorWood_4x4", BuildWoodFloorMesh, WoodMaterial, Vector3.zero);
			BuildOwnedModule("porch_light", "light", "PorchLight_Simple", BuildPorchLightMesh, MetalMaterial, Vector3.zero);
			BuildOwnedModule("bench_public", "bench", "Bench_Public_Simple", BuildBenchMesh, WoodMaterial, Vector3.zero);
			BuildOwnedFlowerBed();
			BuildHouseKit();
			BuildConnectionPreview();
			BuildManifest();

			AssetDatabase.SaveAssets();
		}

		[MenuItem(MenuPath, true)]
		private static bool CanBuild()
		{
			return !EditorApplication.isPlayingOrWillChangePlaymode;
		}

		public static IReadOnlyList<string> ModuleIds()
		{
			List<string> ids = new List<string>();

			foreach (ModuleSpec spec in Modules)
			{
				ids.Add(spec.Id);
			}

			ids.AddRange(OwnedModuleIds);

			return ids;
		}

		public static IReadOnlyList<string> SourceAssetPaths()
		{
			List<string> paths = new List<string>();

			foreach (ModuleSpec spec in Modules)
			{
				paths.Add(spec.SourcePath);
			}

			return paths;
		}

		public static IReadOnlyList<string> LicensePaths()
		{
			List<string> paths = new List<string>();

			foreach (ModuleSpec spec in Modules)
			{
				if (!paths.Contains(spec.LicensePath))
				{
					paths.Add(spec.LicensePath);
				}
			}

			return paths;
		}

		public static IReadOnlyList<string> ValidateSources()
		{
			return ValidateSourcesInternal();
		}

		public static string ModulePrefabPath(string id)
		{
			return ModulesFolder + "/" + id + ".prefab";
		}

		public static string ModuleSourcePath(string id)
		{
			ModuleSpec spec = FindModuleSpec(id);

			return spec == null ? null : spec.SourcePath;
		}

		public static string ModuleMaterialSlotName(string id)
		{
			ModuleSpec spec = FindModuleSpec(id);

			return spec == null ? null : spec.MaterialSlotName;
		}

		public static string ModulePaletteMaterialPath(string id)
		{
			ModuleSpec spec = FindModuleSpec(id);

			return spec == null || string.IsNullOrEmpty(spec.MaterialId) ? null : MaterialPath(spec.MaterialId);
		}


		private static List<string> ValidateSourcesInternal()
		{
			List<string> errors = new List<string>();
			HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);

			foreach (ModuleSpec spec in Modules)
			{
				if (!ids.Add(spec.Id))
				{
					errors.Add("Duplicate world kit module ID: " + spec.Id);
				}

				GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(spec.SourcePath);

				if (source == null)
				{
					errors.Add("Source model is missing: " + spec.SourcePath);
				}
				else
				{
					Renderer[] renderers = source.GetComponentsInChildren<Renderer>(true);

					if (renderers.Length == 0 || source.GetComponentsInChildren<MeshFilter>(true).Length == 0)
					{
						errors.Add("Source model has no static mesh renderers: " + spec.SourcePath);
					}
					else
					{
						foreach (Renderer renderer in renderers)
						{
							foreach (Material material in renderer.sharedMaterials)
							{
								if (material == null)
								{
									errors.Add("Source model has a missing material: " + spec.SourcePath);
								}
							}
						}

						if (!string.IsNullOrEmpty(spec.MaterialId))
						{
							Material slotMaterial = FindSourceMaterial(source, spec.MaterialSlotName);
							MaterialSpec materialSpec = FindMaterialSpec(spec.MaterialId);

							if (slotMaterial == null || materialSpec == null)
							{
								errors.Add("Palette material slot is missing: " + spec.Id + "/" + spec.MaterialSlotName);
							}
							else
							{
								GameObject paletteSource = AssetDatabase.LoadAssetAtPath<GameObject>(materialSpec.SourcePath);
								Material paletteSourceMaterial = FindSourceMaterial(paletteSource, materialSpec.SourceMaterialName);

								if (paletteSourceMaterial == null
									|| AssetDatabase.GetAssetPath(slotMaterial) != AssetDatabase.GetAssetPath(paletteSourceMaterial))
								{
									errors.Add("Palette variant does not use this module's original material asset: " + spec.Id);
								}
							}
						}
					}

					if (spec.Id == "street_intersection_4way")
					{
						Bounds bounds = MeasureSourceBounds(source, Vector3.one);

						if (Mathf.Abs(bounds.size.x - IntersectionSourceSize) > 0.05f
							|| Mathf.Abs(bounds.size.z - IntersectionSourceSize) > 0.05f)
						{
							errors.Add("Intersection source bounds differ from the audited scale: " + spec.SourcePath);
						}
					}

					if (spec.Id == "road_asphalt_6x6")
					{
						Bounds bounds = MeasureSourceBounds(source, Vector3.one);

						if (Mathf.Abs(bounds.size.x - RoadSourceSize) > 0.05f
							|| Mathf.Abs(bounds.size.z - RoadSourceSize) > 0.05f)
						{
							errors.Add("Road source bounds differ from the 6m snap grid: " + spec.SourcePath);
						}
					}

					if (spec.Id == "door_panel_wooden")
					{
						Bounds bounds = MeasureSourceBounds(source, Vector3.one);

						if (Mathf.Abs(bounds.size.y - DoorPanelSourceHeight) > 0.001f)
						{
							errors.Add(string.Format(CultureInfo.InvariantCulture,
							"Door panel source height differs from the measured {0:0.######}m: {1} (actual {2:0.######}m)",
							DoorPanelSourceHeight, spec.SourcePath, bounds.size.y));
						}
					}

					if (spec.Id == "floor_wood")
					{
						Bounds bounds = MeasureSourceBounds(source, Vector3.one);

						if (Mathf.Abs(bounds.size.x - WoodFloorSourceWidth) > 0.001f
							|| Mathf.Abs(bounds.size.y - WoodFloorSourceThickness) > 0.001f
							|| Mathf.Abs(bounds.size.z - WoodFloorSourceWidth) > 0.001f)
						{
							errors.Add(string.Format(CultureInfo.InvariantCulture,
							"Wood floor source bounds differ from measured {0:0.######} x {1:0.######} x {0:0.######}m: {2} (actual {3:0.######} x {4:0.######} x {5:0.######}m)",
							WoodFloorSourceWidth, WoodFloorSourceThickness, spec.SourcePath, bounds.size.x, bounds.size.y, bounds.size.z));
						}
					}
				}

				if (AssetDatabase.LoadAssetAtPath<TextAsset>(spec.LicensePath) == null)
				{
					errors.Add("License evidence is missing: " + spec.LicensePath);
				}

				ModelImporter importer = AssetImporter.GetAtPath(spec.SourcePath) as ModelImporter;

				if (importer != null && !Mathf.Approximately(importer.globalScale, 1f))
				{
					errors.Add("Source import scale is not the audited default 1: " + spec.SourcePath);
				}
			}

			foreach (string id in OwnedModuleIds)
			{
				if (!ids.Add(id))
				{
					errors.Add("Duplicate world kit module ID: " + id);
				}
			}

			foreach (MaterialSpec spec in MaterialSpecs)
			{
				if (string.IsNullOrEmpty(spec.SourcePath))
				{
					continue;
				}

				GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(spec.SourcePath);
				Material sourceMaterial = FindSourceMaterial(source, spec.SourceMaterialName);

				if (sourceMaterial == null)
				{
					errors.Add("Palette source material is missing: " + spec.SourcePath + " / " + spec.SourceMaterialName);
				}
				else if (!sourceMaterial.HasProperty("_BaseColor") && !sourceMaterial.HasProperty("_Color"))
				{
					errors.Add("Palette source material has no color property: " + spec.SourceMaterialName);
				}
			}

			GameObject volume = AssetDatabase.LoadAssetAtPath<GameObject>(VolumeAPrefabPath);

			if (volume == null)
			{
				errors.Add("The existing Willowbrook A graybox prefab is required: " + VolumeAPrefabPath);
			}

			return errors;
		}

		private static void ValidateOutputPaths(List<string> errors)
		{
			List<string> paths = new List<string>();

			foreach (string id in ModuleIds())
			{
				paths.Add(ModulePrefabPath(id));
			}

			paths.Add(HouseKitPath);

			foreach (MaterialSpec spec in MaterialSpecs)
			{
				paths.Add(MaterialPath(spec.Id));
			}

			paths.Add(ConnectionPreviewPath);
			paths.Add(MeshPath("FencePanel_2_4m"));
			paths.Add(MeshPath("GatePanel_1_4m"));
			paths.Add(MeshPath("LawnTile_4x4"));
			paths.Add(MeshPath("FlowerBed_2x1"));
			paths.Add(MeshPath("FloorWood_4x4"));
			paths.Add(MeshPath("PorchLight_Simple"));
			paths.Add(MeshPath("Bench_Public_Simple"));
			paths.Add(MeshPath("Streetlamp_Simple"));
			paths.Add(ManifestPath);

			foreach (string path in paths)
			{
				UnityEngine.Object existing = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
				bool fileExists = File.Exists(AbsoluteAssetPath(path)) || File.Exists(AbsoluteAssetPath(path) + ".meta");

				if ((existing != null && !HasGeneratedLabel(existing)) || (existing == null && fileExists))
				{
					errors.Add("Output path already contains a non-generated asset and will not be overwritten: " + path);
				}
			}
		}

		private static void BuildModule(ModuleSpec spec)
		{
			string path = ModulePrefabPath(spec.Id);
			GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);

			if (existing != null)
			{
				UpdateGeneratedModule(spec);

				return;
			}

			GameObject root = new GameObject(spec.Id);

			try
			{
				Transform visual = CreateGroup(root.transform, "Visual");
				GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(spec.SourcePath);
				GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source, visual);
				model.name = "Model";
				model.transform.localScale = spec.ModelScale;
				model.transform.localRotation = DesiredModelRotation(spec, source);
				model.transform.localPosition = Vector3.zero;

				if (!string.IsNullOrEmpty(spec.MaterialId))
				{
					ApplyMaterial(model, AssetDatabase.LoadAssetAtPath<Material>(MaterialPath(spec.MaterialId)), spec.MaterialSlotName);
				}

				Bounds originalBounds = BoundsOf(model);
				visual.localPosition = new Vector3(-originalBounds.center.x, -originalBounds.min.y, -originalBounds.center.z);
				Transform colliderGeometry = CreateGroup(root.transform, "ColliderGeometry");

				if (spec.HasCollider)
				{
					CopyMeshColliders(model.transform, visual, colliderGeometry);
				}

				CreateCommonGroups(root.transform, spec.Category == "door");
				GameObject prefab = SavePrefab(root, path, spec.Id, spec.Category, spec.SourcePath, spec.LicensePath, spec.ModelScale);
				LogBounds(spec.Id, prefab);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}

		private static void UpdateGeneratedModule(ModuleSpec spec)
		{
			string path = ModulePrefabPath(spec.Id);
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

			if (prefab == null || !HasGeneratedLabel(prefab))
			{
				throw new InvalidOperationException("Existing WorldKit prefab is not a verified builder output: " + path);
			}

			GameObject contents = PrefabUtility.LoadPrefabContents(path);

			try
			{
				Transform modelTransform = contents.transform.Find("Visual/Model");
				GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(spec.SourcePath);

				if (modelTransform == null || source == null)
				{
					throw new InvalidOperationException("Generated WorldKit prefab no longer matches its source: " + path);
				}

				bool changed = UpdateGeneratedModuleScale(spec, contents.transform, modelTransform, source);

				if (!string.IsNullOrEmpty(spec.MaterialId))
				{
					Renderer[] targetRenderers = modelTransform.GetComponentsInChildren<Renderer>(true);
					Renderer[] sourceRenderers = source.GetComponentsInChildren<Renderer>(true);
					Material variant = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath(spec.MaterialId));

					if (targetRenderers.Length != sourceRenderers.Length || variant == null)
					{
						throw new InvalidOperationException("Generated WorldKit renderer/material layout changed: " + path);
					}

					bool legacyOverride = true;

					foreach (Renderer renderer in targetRenderers)
					{
						foreach (Material material in renderer.sharedMaterials)
						{
							if (material != variant)
							{
								legacyOverride = false;
							}
						}
					}

					bool assigned = false;

					for (int rendererIndex = 0; rendererIndex < targetRenderers.Length; rendererIndex++)
					{
						Material[] currentMaterials = targetRenderers[rendererIndex].sharedMaterials;
						Material[] sourceMaterials = sourceRenderers[rendererIndex].sharedMaterials;

						if (currentMaterials.Length != sourceMaterials.Length)
						{
							throw new InvalidOperationException("Generated WorldKit material slots changed: " + path);
						}

						Material[] correctedMaterials = new Material[currentMaterials.Length];

						for (int materialIndex = 0; materialIndex < currentMaterials.Length; materialIndex++)
						{
							if (sourceMaterials[materialIndex] == null)
							{
								throw new InvalidOperationException("Generated WorldKit source material is missing: " + path);
							}

							if (sourceMaterials[materialIndex].name == spec.MaterialSlotName)
							{
								assigned = true;
								correctedMaterials[materialIndex] = variant;
							}
							else if (legacyOverride)
							{
								correctedMaterials[materialIndex] = sourceMaterials[materialIndex];
							}
							else if (currentMaterials[materialIndex] == sourceMaterials[materialIndex])
							{
								correctedMaterials[materialIndex] = sourceMaterials[materialIndex];
							}
							else
							{
								throw new InvalidOperationException("A non-palette material was changed in the generated prefab; refusing to overwrite: " + path);
							}
						}

						if (!MaterialArraysMatch(currentMaterials, correctedMaterials))
						{
							changed = true;
							targetRenderers[rendererIndex].sharedMaterials = correctedMaterials;
						}
					}

					if (!assigned)
					{
						throw new InvalidOperationException("Palette material slot disappeared from generated prefab: " + path);
					}
				}

				if (changed)
				{
					string[] labels = UpdateScaleLabel(AssetDatabase.GetLabels(prefab), spec.ModelScale);
					GameObject updated = PrefabUtility.SaveAsPrefabAsset(contents, path);

					if (updated == null)
					{
						throw new InvalidOperationException("Could not update generated WorldKit material slots: " + path);
					}

					AssetDatabase.SetLabels(updated, labels);
				}
			}
			finally
			{
				PrefabUtility.UnloadPrefabContents(contents);
			}
		}

		private static bool UpdateGeneratedModuleScale(ModuleSpec spec, Transform root, Transform model, GameObject source)
		{
			Vector3 desiredScale = spec.ModelScale;
			Quaternion desiredRotation = DesiredModelRotation(spec, source);

			if (Vector3.Distance(model.localScale, desiredScale) < 0.0001f
				&& Quaternion.Angle(model.localRotation, desiredRotation) < 0.01f)
			{
				return false;
			}

			Vector3 legacyScale = LegacyModelScale(spec.Id, desiredScale);
			Quaternion legacyRotation = LegacyModelRotation(spec, source);
			Bounds originalBounds = MeasureSourceBounds(source, legacyScale, legacyRotation);
			Vector3 legacyVisualPosition = NormalizedVisualPosition(originalBounds, Vector3.one);
			Transform visual = root.Find("Visual");
			string actualVisualPosition = visual == null ? "missing" : FormatVector(visual.localPosition);
			string actualVisualScale = visual == null ? "missing" : FormatVector(visual.localScale);
			Vector3 legacyXCenteredPosition = new Vector3(-originalBounds.center.x, 0f, 0f);
			bool recognizedLegacyPivot = visual != null
				&& (Vector3.Distance(visual.localPosition, legacyVisualPosition) < 0.002f
					|| Vector3.Distance(visual.localPosition, legacyXCenteredPosition) < 0.002f);
			string actualModelPosition = FormatVector(model.localPosition);
			string actualModelRotation = FormatVector(model.localEulerAngles);

			if (!recognizedLegacyPivot
				|| Vector3.Distance(model.localScale, legacyScale) >= 0.0001f
				|| Quaternion.Angle(model.localRotation, legacyRotation) >= 0.01f
				|| Vector3.Distance(model.localPosition, Vector3.zero) >= 0.0001f)
			{
				throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture,
					"Generated WorldKit scale differs from its catalog and is not a recognized legacy output: {0}; expected scale {1}, actual {2}, model position {3}, model rotation {4}, expected visual position {5}, actual {6}, visual scale {7}, source bounds {8}",
					spec.Id, FormatVector(legacyScale), FormatVector(model.localScale), actualModelPosition, actualModelRotation,
					FormatVector(legacyVisualPosition), actualVisualPosition, actualVisualScale, FormatVector(originalBounds.size)));
			}

			visual.localPosition = Vector3.zero;
			model.localScale = desiredScale;
			model.localRotation = desiredRotation;
			Bounds scaledBounds = BoundsOf(model.gameObject);
			visual.localPosition = NormalizedVisualPosition(scaledBounds, Vector3.one);

			Transform colliderVisual = root.Find("ColliderGeometry/VisualTransform");
			Transform collisionModel = colliderVisual == null ? null : colliderVisual.Find("Model");

			if (colliderVisual == null || collisionModel == null)
			{
				throw new InvalidOperationException("Generated WorldKit collider geometry is missing: " + spec.Id);
			}

			CopyTransform(visual, colliderVisual);
			CopyTransform(model, collisionModel);

			return true;
		}

		private static Vector3 LegacyModelScale(string id, Vector3 desiredScale)
		{
			if (id == "street_intersection_4way")
			{
				return Vector3.one * LegacyIntersectionScale;
			}

			return desiredScale;
		}

		private static Quaternion LegacyModelRotation(ModuleSpec spec, GameObject source)
		{
			return DesiredModelRotation(spec, source);
		}

		private static Quaternion DesiredModelRotation(ModuleSpec spec, GameObject source)
		{
			return Quaternion.Euler(spec.ModelRotationEuler) * source.transform.localRotation;
		}

		private static Vector3 NormalizedVisualPosition(Bounds bounds, Vector3 scale)
		{
			return new Vector3(-bounds.center.x * scale.x, -bounds.min.y * scale.y, -bounds.center.z * scale.z);
		}

		private static string FormatVector(Vector3 value)
		{
			return string.Format(CultureInfo.InvariantCulture, "{0:0.######}, {1:0.######}, {2:0.######}", value.x, value.y, value.z);
		}

		private static void BuildOwnedModule(string id, string category, string meshName, Func<Mesh> createMesh, string materialId, Vector3 hingePosition, bool poleBasePivot = false)
		{
			string path = ModulePrefabPath(id);
			GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);

			if (existing != null)
			{
				if (!HasGeneratedLabel(existing))
				{
					throw new InvalidOperationException("Owned WorldKit module is not a verified builder output and will not be overwritten: " + path);
				}

				if (HasLabel(existing, "source:" + MeshPath(meshName)))
				{
					return;
				}

				if (IsRecognizedLegacyOwnedMeshModule(existing, id, category, meshName))
				{
					return;
				}

				if (!IsRecognizedLegacySushiModule(existing, id))
				{
					throw new InvalidOperationException("Owned WorldKit module has an unrecognized source and will not be overwritten: " + path);
				}
			}

			Mesh mesh = LoadOrCreateOwnedMesh(meshName, createMesh());

			GameObject root = new GameObject(id);

			try
			{
				Transform visual = CreateGroup(root.transform, "Visual");
				GameObject model = new GameObject("Model");
				model.transform.SetParent(visual, false);
				model.AddComponent<MeshFilter>().sharedMesh = mesh;
				model.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath(materialId));
				Bounds bounds = BoundsOf(model);
				visual.localPosition = poleBasePivot
					? Vector3.zero
					: new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);

				Transform colliderGeometry = CreateGroup(root.transform, "ColliderGeometry");
				GameObject collision = new GameObject("ModelCollision");
				collision.transform.SetParent(colliderGeometry, false);
				MeshFilter collisionFilter = collision.AddComponent<MeshFilter>();
				collisionFilter.sharedMesh = mesh;
				MeshCollider meshCollider = collision.AddComponent<MeshCollider>();
				meshCollider.sharedMesh = mesh;

				Transform markers = CreateGroup(root.transform, "Markers");
				CreateMarker(markers, "Pivot", Vector3.zero);
				CreateMarker(markers, "Forward", Vector3.forward);

				if (id == "gate_panel_1_4m")
				{
					CreateMarker(markers, "Hinge", hingePosition);
					CreateMarker(markers, "SwingClearance", hingePosition + new Vector3(0f, 0f, -1.1f));
				}

				Transform anchors = CreateGroup(root.transform, "InteractionAnchors");
				CreateMarker(anchors, "Approach", new Vector3(0f, 0f, -0.6f));
				GameObject prefab = SavePrefab(root, path, id, category, MeshPath(meshName), "Project-owned", Vector3.one);
				LogBounds(id, prefab, poleBasePivot ? "pole-base" : "bottom-center");
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}

		private static bool IsRecognizedLegacyOwnedMeshModule(GameObject prefab, string id, string category, string meshName)
		{
			if (!HasLabel(prefab, "category:" + category)
				|| !HasLabel(prefab, "license:Project-owned")
				|| !HasLabel(prefab, "source:LifeSim original mesh")
				|| !HasLabel(prefab, "worldkit:" + id))
			{
				return false;
			}

			Mesh sourceMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath(meshName));

			if (sourceMesh == null || !HasGeneratedLabel(sourceMesh) || !HasLabel(sourceMesh, "source:project-owned"))
			{
				return false;
			}

			GameObject contents = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));

			try
			{
				MeshFilter[] meshFilters = contents.GetComponentsInChildren<MeshFilter>(true);
				MeshCollider[] meshColliders = contents.GetComponentsInChildren<MeshCollider>(true);

				if (meshFilters.Length != 2 || meshColliders.Length != 1)
				{
					return false;
				}

				foreach (MeshFilter meshFilter in meshFilters)
				{
					if (meshFilter.sharedMesh != sourceMesh)
					{
						return false;
					}
				}

				return meshColliders[0].sharedMesh == sourceMesh;
			}
			finally
			{
				PrefabUtility.UnloadPrefabContents(contents);
			}
		}

		private static bool IsRecognizedLegacySushiModule(GameObject prefab, string id)
		{
			string sourcePath = LegacySushiSourcePath(id);

			if (string.IsNullOrEmpty(sourcePath)
				|| !HasLabel(prefab, "worldkit:" + id)
				|| !HasLabel(prefab, "source:" + sourcePath)
				|| !HasLabel(prefab, "license:" + LegacySushiLicense))
			{
				return false;
			}

			GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
			Vector3 legacyModelScale = LegacySushiModelScale(id);

			if (source == null)
			{
				return false;
			}

			GameObject contents = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));

			try
			{
				Transform visual = contents.transform.Find("Visual");
				Transform model = contents.transform.Find("Visual/Model");

				if (contents.transform.childCount != 3 || visual == null || model == null || visual.childCount != 1
					|| PrefabUtility.GetCorrespondingObjectFromSource<GameObject>(model.gameObject) != source
					|| Vector3.Distance(model.localScale, legacyModelScale) >= 0.0001f
					|| Quaternion.Angle(model.localRotation, source.transform.localRotation) >= 0.01f
					|| Vector3.Distance(model.localPosition, Vector3.zero) >= 0.0001f)
				{
					return false;
				}

				Renderer[] existingRenderers = model.GetComponentsInChildren<Renderer>(true);
				Renderer[] sourceRenderers = source.GetComponentsInChildren<Renderer>(true);

				if (existingRenderers.Length != sourceRenderers.Length)
				{
					return false;
				}

				for (int rendererIndex = 0; rendererIndex < existingRenderers.Length; rendererIndex++)
				{
					if (!MaterialArraysMatch(existingRenderers[rendererIndex].sharedMaterials, sourceRenderers[rendererIndex].sharedMaterials))
					{
						return false;
					}
				}

				Bounds oldBounds = MeasureSourceBounds(source, legacyModelScale, source.transform.localRotation);
				Vector3 fullPivot = NormalizedVisualPosition(oldBounds, Vector3.one);
				Vector3 xCenteredPivot = new Vector3(-oldBounds.center.x, 0f, 0f);

				return Vector3.Distance(visual.localPosition, fullPivot) < 0.002f
					|| Vector3.Distance(visual.localPosition, xCenteredPivot) < 0.002f;
			}
			finally
			{
				PrefabUtility.UnloadPrefabContents(contents);
			}
		}

		private static string LegacySushiSourcePath(string id)
		{
			if (id == "floor_wood")
			{
				return LegacySushiEnvironmentFolder + "Floor_Wood.fbx";
			}

			if (id == "porch_light")
			{
				return LegacySushiDecorationFolder + "Decoration_Light.fbx";
			}

			if (id == "bench_public")
			{
				return LegacySushiEnvironmentFolder + "Environment_Bench.fbx";
			}

			return null;
		}

		private static Vector3 LegacySushiModelScale(string id)
		{
			if (id == "floor_wood")
			{
				return new Vector3(100f, 100f, 10f);
			}

			return Vector3.one * 0.5f;
		}

		private static void BuildOwnedFlowerBed()
		{
			const string id = "flower_bed_2x1";
			string path = ModulePrefabPath(id);

			if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
			{
				return;
			}

			Mesh bedFrameMesh = LoadOrCreateOwnedMesh("FlowerBed_2x1", BuildFlowerBedMesh());
			GameObject root = new GameObject(id);

			try
			{
				Transform visual = CreateGroup(root.transform, "Visual");
				GameObject frame = new GameObject("BedFrame");
				frame.transform.SetParent(visual, false);
				frame.AddComponent<MeshFilter>().sharedMesh = bedFrameMesh;
				frame.AddComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath(WoodMaterial));

				GameObject flowerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModulePrefabPath("flower_cluster_4"));
				GameObject flowers = (GameObject)PrefabUtility.InstantiatePrefab(flowerPrefab, visual);
				flowers.name = "FlowerCluster";
				Bounds flowerBounds = BoundsOf(flowers);
				float flowerScale = Mathf.Min(1.7f / flowerBounds.size.x, 0.7f / flowerBounds.size.z, 0.75f / flowerBounds.size.y);
				flowers.transform.localScale = Vector3.one * flowerScale;
				flowers.transform.localPosition = new Vector3(0f, 0.24f, 0f);

				Bounds bounds = BoundsOf(root);
				visual.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
				Transform colliderGeometry = CreateGroup(root.transform, "ColliderGeometry");
				Transform colliderVisual = CreateGroup(colliderGeometry, "VisualTransform");
				CopyTransform(visual, colliderVisual);
				GameObject frameCollision = new GameObject("BedFrameCollision");
				frameCollision.transform.SetParent(colliderVisual, false);
				frameCollision.AddComponent<MeshFilter>().sharedMesh = bedFrameMesh;
				frameCollision.AddComponent<MeshCollider>().sharedMesh = bedFrameMesh;

				Transform markers = CreateGroup(root.transform, "Markers");
				CreateMarker(markers, "Pivot", Vector3.zero);
				CreateMarker(markers, "Forward", Vector3.forward);
				Transform anchors = CreateGroup(root.transform, "InteractionAnchors");
				CreateMarker(anchors, "Approach", new Vector3(0f, 0f, -0.75f));
				GameObject prefab = SavePrefab(root, path, id, "flower-bed",
					"LifeSim original planter mesh + " + NatureFolder + "Flower_4_Group.fbx",
					"Project-owned planter; flower cluster: " + NatureLicense, Vector3.one);
				LogBounds(id, prefab);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}

		private static void BuildHouseKit()
		{
			if (AssetDatabase.LoadAssetAtPath<GameObject>(HouseKitPath) != null)
			{
				return;
			}

			GameObject root = new GameObject("HouseKit_Standard");

			try
			{
				Transform shell = CreateGroup(root.transform, "Shell");
				Transform walls = CreateGroup(shell, "WallGroups");
				Transform floor = CreateGroup(shell, "Floor");
				Transform roof = CreateGroup(shell, "Roof");
				Transform colliderGeometry = CreateGroup(root.transform, "ColliderGeometry");
				Transform markers = CreateGroup(root.transform, "Markers");
				Transform furnishing = CreateGroup(root.transform, "Furnishing");
				Transform yard = CreateGroup(root.transform, "Yard");
				Transform interactionAnchors = CreateGroup(root.transform, "InteractionAnchors");
				GameObject volume = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VolumeAPrefabPath));
				volume.transform.SetParent(shell, false);
				PrefabUtility.UnpackPrefabInstance(volume, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
				CopyAndRemoveVolumeColliders(volume.transform, colliderGeometry);
				Transform[] volumeChildren = new Transform[volume.transform.childCount];

				for (int index = 0; index < volumeChildren.Length; index++)
				{
					volumeChildren[index] = volume.transform.GetChild(index);
				}

				foreach (Transform child in volumeChildren)
				{
					if (child.name == "Roof")
					{
						UnityEngine.Object.DestroyImmediate(child.gameObject);
					}
					else if (child.name == "Doors")
					{
						child.SetParent(markers, false);
					}
					else
					{
						child.SetParent(walls, false);
					}
				}

				UnityEngine.Object.DestroyImmediate(volume);
				AddModuleInstance("floor_modular_4x4", floor, new Vector3(0f, 0.02f, HouseDepth * 0.5f), HouseWidth, HouseDepth);
				AddModuleInstance("roof_modular_4x4", roof, new Vector3(0f, HouseWallHeight + 0.12f, HouseDepth * 0.5f), HouseWidth + 0.45f, HouseDepth + 0.45f);
				AddDoorFrame(walls);
				CreateMarker(markers, "ForwardIntoHome", Vector3.forward);
				CreateMarker(yard, "LotOwnedYardAttachment", new Vector3(0f, 0f, -2f));
				CreateMarker(furnishing, "FurnishingOrigin", new Vector3(0f, 0f, 0.6f));
				CreateMarker(interactionAnchors, "Entrance", Vector3.zero);
				CreateMarker(interactionAnchors, "Inside", new Vector3(0f, 0f, 0.8f));
				CreateMarker(interactionAnchors, "Exit", new Vector3(0f, 0f, -0.6f));
				GameObject prefab = SavePrefab(root, HouseKitPath, "HouseKit_Standard", "house-kit", VolumeAPrefabPath, "Project-owned graybox source");
				LogBounds("HouseKit_Standard", prefab, "door-threshold");
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}

		private static void BuildConnectionPreview()
		{
			GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(ConnectionPreviewPath);

			if (existing != null)
			{
				if (!HasGeneratedLabel(existing))
				{
					throw new InvalidOperationException("Connection preview is not a verified builder output and will not be overwritten.");
				}

				if (HasLabel(existing, ConnectionPreviewLayoutLabel))
				{
					return;
				}

				GameObject contents = PrefabUtility.LoadPrefabContents(ConnectionPreviewPath);

				try
				{
					if (!MatchesLegacyConnectionPreview(contents.transform))
					{
						throw new InvalidOperationException("Connection preview contains changes outside the recognized legacy layout; it will not be overwritten.");
					}

					ApplyConnectionPreviewLayout(contents.transform);
					GameObject updated = PrefabUtility.SaveAsPrefabAsset(contents, ConnectionPreviewPath);

					if (updated == null)
					{
						throw new InvalidOperationException("Could not update the generated connection preview.");
					}

					AssetDatabase.SetLabels(updated, AddConnectionPreviewLayoutLabel(AssetDatabase.GetLabels(existing)));
					LogBounds("ConnectionPreview", updated, "showcase-origin");
				}
				finally
				{
					PrefabUtility.UnloadPrefabContents(contents);
				}

				return;
			}

			GameObject root = new GameObject("ConnectionPreview");

			try
			{
				CreateConnectionPreviewLayout(root.transform);
				ApplyConnectionPreviewLayout(root.transform);

				GameObject prefab = SavePrefab(root, ConnectionPreviewPath, "ConnectionPreview", "showcase",
					"WorldKit prefab instances", "Project-owned composition of individually licensed modules");
				AssetDatabase.SetLabels(prefab, AddConnectionPreviewLayoutLabel(AssetDatabase.GetLabels(prefab)));
				LogBounds("ConnectionPreview", prefab, "showcase-origin");
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}

		private static void CreateConnectionPreviewLayout(Transform root)
		{
			Transform roadRun = CreateGroup(root, "RoadRun");
			AddPreviewModule("road_asphalt_6x6", "Road_A", roadRun, Vector3.zero, Quaternion.identity, Vector3.one);
			AddPreviewModule("road_asphalt_6x6", "Road_B", roadRun, new Vector3(0f, 0f, RoadSegmentLength), Quaternion.identity, Vector3.one);

			for (int roadIndex = 0; roadIndex < 2; roadIndex++)
			{
				for (int side = -1; side <= 1; side += 2)
				{
					for (int segment = 0; segment < 2; segment++)
					{
						string name = string.Format(CultureInfo.InvariantCulture, "Sidewalk_{0}_{1}_{2}", side < 0 ? "Left" : "Right", roadIndex, segment);
						AddPreviewModule("sidewalk_straight_3m", name, roadRun, Vector3.zero, Quaternion.identity, Vector3.one);
					}
				}
			}

			Transform fourWay = CreateGroup(root, "FourWay");
			fourWay.localPosition = new Vector3(24f, 0f, 0f);
			AddPreviewModule("street_intersection_4way", "Intersection", fourWay, Vector3.zero, Quaternion.identity, Vector3.one);
			AddPreviewModule("road_asphalt_6x6", "Road_North", fourWay, Vector3.zero, Quaternion.identity, Vector3.one);
			AddPreviewModule("road_asphalt_6x6", "Road_South", fourWay, Vector3.zero, Quaternion.identity, Vector3.one);
			AddPreviewModule("road_asphalt_6x6", "Road_East", fourWay, Vector3.zero, Quaternion.identity, Vector3.one);
			AddPreviewModule("road_asphalt_6x6", "Road_West", fourWay, Vector3.zero, Quaternion.identity, Vector3.one);

			Transform rotationCheck = CreateGroup(root, "RotationCheck");
			rotationCheck.localPosition = new Vector3(48f, 0f, 0f);
			AddPreviewModule("road_asphalt_6x6", "RotatedRoad", rotationCheck, Vector3.zero, Quaternion.identity, Vector3.one);
		}

		private static void ApplyConnectionPreviewLayout(Transform root)
		{
			GameObject roadPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModulePrefabPath("road_asphalt_6x6"));
			GameObject sidewalkPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModulePrefabPath("sidewalk_straight_3m"));
			GameObject intersectionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModulePrefabPath("street_intersection_4way"));
			Bounds roadBounds = MeasurePrefabBounds(roadPrefab);
			Bounds sidewalkBounds = MeasurePrefabBounds(sidewalkPrefab);
			Bounds intersectionBounds = MeasurePrefabBounds(intersectionPrefab);
			float roadScaleX = RoadWidth / roadBounds.size.x;
			Vector3 roadScale = new Vector3(roadScaleX, 1f, 1f);
			float sidewalkScaleX = SidewalkWidth / sidewalkBounds.size.x;
			float sidewalkSegmentLength = RoadSegmentLength * 0.5f;
			float sidewalkScaleZ = sidewalkSegmentLength / sidewalkBounds.size.z;
			float sidewalkOffset = RoadWidth * 0.5f + SidewalkWidth * 0.5f;
			Transform roadRun = root.Find("RoadRun");

			SetPreviewTransform(roadRun.Find("Road_A"), Vector3.zero, Quaternion.identity, roadScale);
			SetPreviewTransform(roadRun.Find("Road_B"), new Vector3(0f, 0f, RoadSegmentLength), Quaternion.identity, roadScale);

			for (int roadIndex = 0; roadIndex < 2; roadIndex++)
			{
				for (int side = -1; side <= 1; side += 2)
				{
					for (int segment = 0; segment < 2; segment++)
					{
						float z = roadIndex * RoadSegmentLength - RoadSegmentLength * 0.5f
							+ sidewalkSegmentLength * 0.5f + segment * sidewalkSegmentLength;
						string name = string.Format(CultureInfo.InvariantCulture, "Sidewalk_{0}_{1}_{2}", side < 0 ? "Left" : "Right", roadIndex, segment);
						SetPreviewTransform(roadRun.Find(name), new Vector3(side * sidewalkOffset, 0f, z), Quaternion.identity,
							new Vector3(sidewalkScaleX, 1f, sidewalkScaleZ));
					}
				}
			}

			Transform fourWay = root.Find("FourWay");
			float northOffset = intersectionBounds.size.z * 0.5f + RoadSegmentLength * 0.5f;
			float eastOffset = intersectionBounds.size.x * 0.5f + RoadSegmentLength * 0.5f;
			SetPreviewTransform(fourWay.Find("Intersection"), Vector3.zero, Quaternion.identity, Vector3.one);
			SetPreviewTransform(fourWay.Find("Road_North"), new Vector3(0f, 0f, northOffset), Quaternion.identity, roadScale);
			SetPreviewTransform(fourWay.Find("Road_South"), new Vector3(0f, 0f, -northOffset), Quaternion.identity, roadScale);
			SetPreviewTransform(fourWay.Find("Road_East"), new Vector3(eastOffset, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), roadScale);
			SetPreviewTransform(fourWay.Find("Road_West"), new Vector3(-eastOffset, 0f, 0f), Quaternion.Euler(0f, 270f, 0f), roadScale);

			Transform rotationCheck = root.Find("RotationCheck");
			SetPreviewTransform(rotationCheck.Find("RotatedRoad"), Vector3.zero, Quaternion.Euler(0f, 90f, 0f), roadScale);
		}

		private static bool MatchesLegacyConnectionPreview(Transform root)
		{
			Transform roadRun = root.Find("RoadRun");
			Transform fourWay = root.Find("FourWay");
			Transform rotationCheck = root.Find("RotationCheck");

			if (root.childCount != 3 || roadRun == null || fourWay == null || rotationCheck == null
				|| roadRun.childCount != 10 || fourWay.childCount != 5 || rotationCheck.childCount != 1)
			{
				return false;
			}

			GameObject roadPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModulePrefabPath("road_asphalt_6x6"));
			GameObject sidewalkPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModulePrefabPath("sidewalk_straight_3m"));
			Bounds roadBounds = MeasurePrefabBounds(roadPrefab);
			Bounds sidewalkBounds = MeasurePrefabBounds(sidewalkPrefab);
			float sidewalkSegmentLength = roadBounds.size.z * 0.5f;
			float sidewalkScaleZ = sidewalkSegmentLength / sidewalkBounds.size.z;
			float sidewalkOffset = roadBounds.size.x * 0.5f + sidewalkBounds.size.x * 0.5f;

			if (!HasSourceModule(roadRun.Find("Road_A"), "road_asphalt_6x6")
				|| !HasSourceModule(roadRun.Find("Road_B"), "road_asphalt_6x6")
				|| !MatchesPreviewTransform(roadRun.Find("Road_A"), Vector3.zero, Quaternion.identity, Vector3.one)
				|| !MatchesPreviewTransform(roadRun.Find("Road_B"), new Vector3(0f, 0f, roadBounds.size.z), Quaternion.identity, Vector3.one))
			{
				return false;
			}

			for (int roadIndex = 0; roadIndex < 2; roadIndex++)
			{
				for (int side = -1; side <= 1; side += 2)
				{
					for (int segment = 0; segment < 2; segment++)
					{
						float z = roadIndex * roadBounds.size.z - roadBounds.size.z * 0.5f
							+ sidewalkSegmentLength * 0.5f + segment * sidewalkSegmentLength;
						string name = string.Format(CultureInfo.InvariantCulture, "Sidewalk_{0}_{1}_{2}", side < 0 ? "Left" : "Right", roadIndex, segment);
						Transform instance = roadRun.Find(name);

						if (!HasSourceModule(instance, "sidewalk_straight_3m")
							|| !MatchesPreviewTransform(instance, new Vector3(side * sidewalkOffset, 0f, z), Quaternion.identity,
								new Vector3(1f, 1f, sidewalkScaleZ)))
						{
							return false;
						}
					}
				}
			}

			if (!HasSourceModule(fourWay.Find("Intersection"), "street_intersection_4way")
				|| !MatchesPreviewTransform(fourWay, new Vector3(24f, 0f, 0f), Quaternion.identity, Vector3.one)
				|| !MatchesPreviewTransform(fourWay.Find("Intersection"), Vector3.zero, Quaternion.identity, Vector3.one))
			{
				return false;
			}

			string[] roadNames = { "Road_North", "Road_South", "Road_East", "Road_West" };

			foreach (string name in roadNames)
			{
				if (!HasSourceModule(fourWay.Find(name), "road_asphalt_6x6"))
				{
					return false;
				}
			}

			float oldRoadOffset = roadBounds.size.z;

			if (!MatchesPreviewTransform(fourWay.Find("Road_North"), new Vector3(0f, 0f, oldRoadOffset), Quaternion.identity, Vector3.one)
				|| !MatchesPreviewTransform(fourWay.Find("Road_South"), new Vector3(0f, 0f, -oldRoadOffset), Quaternion.identity, Vector3.one)
				|| !MatchesPreviewTransform(fourWay.Find("Road_East"), new Vector3(oldRoadOffset, 0f, 0f), Quaternion.identity, Vector3.one)
				|| !MatchesPreviewTransform(fourWay.Find("Road_West"), new Vector3(-oldRoadOffset, 0f, 0f), Quaternion.identity, Vector3.one))
			{
				return false;
			}

			Transform rotatedRoad = rotationCheck.Find("RotatedRoad");

			return HasSourceModule(rotatedRoad, "road_asphalt_6x6")
				&& MatchesPreviewTransform(rotationCheck, new Vector3(48f, 0f, 0f), Quaternion.identity, Vector3.one)
				&& MatchesPreviewTransform(rotatedRoad, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), Vector3.one);
		}

		private static bool HasSourceModule(Transform instance, string id)
		{
			if (instance == null)
			{
				return false;
			}

			GameObject source = PrefabUtility.GetCorrespondingObjectFromSource<GameObject>(instance.gameObject);

			return source == AssetDatabase.LoadAssetAtPath<GameObject>(ModulePrefabPath(id));
		}

		private static bool MatchesPreviewTransform(Transform target, Vector3 position, Quaternion rotation, Vector3 scale)
		{
			return target != null
				&& Vector3.Distance(target.localPosition, position) < 0.001f
				&& Quaternion.Angle(target.localRotation, rotation) < 0.01f
				&& Vector3.Distance(target.localScale, scale) < 0.001f;
		}

		private static void SetPreviewTransform(Transform target, Vector3 position, Quaternion rotation, Vector3 scale)
		{
			if (target == null)
			{
				throw new InvalidOperationException("A required ConnectionPreview instance is missing.");
			}

			target.localPosition = position;
			target.localRotation = rotation;
			target.localScale = scale;
		}

		private static string[] AddConnectionPreviewLayoutLabel(string[] labels)
		{
			List<string> updated = new List<string>(labels);

			if (!updated.Contains(ConnectionPreviewLayoutLabel))
			{
				updated.Add(ConnectionPreviewLayoutLabel);
			}

			return updated.ToArray();
		}

		private static GameObject AddPreviewModule(string id, string name, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModulePrefabPath(id));

			if (prefab == null)
			{
				throw new InvalidOperationException("Connection preview module is missing: " + id);
			}

			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
			instance.name = name;
			instance.transform.localPosition = position;
			instance.transform.localRotation = rotation;
			instance.transform.localScale = scale;

			return instance;
		}

		private static void BuildManifest()
		{
			string contents = BuildManifestContents();
			TextAsset existing = AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath);

			if (existing != null)
			{
				if (!HasGeneratedLabel(existing))
				{
					throw new InvalidOperationException("WorldKit manifest is not a verified builder output and will not be overwritten.");
				}

				string[] labels = AssetDatabase.GetLabels(existing);
				string recordedHash = LabelValue(labels, "worldkit-manifest-content:");

				if (recordedHash != ManifestContentHash(existing.text))
				{
					throw new InvalidOperationException("WorldKit manifest was edited outside the builder and will not be overwritten.");
				}

				if (NormalizeLineEndings(existing.text) == NormalizeLineEndings(contents))
				{
					return;
				}
			}

			File.WriteAllText(AbsoluteAssetPath(ManifestPath), contents, new UTF8Encoding(false));
			AssetDatabase.ImportAsset(ManifestPath, ImportAssetOptions.ForceSynchronousImport);
			TextAsset manifest = AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath);

			if (manifest == null)
			{
				throw new InvalidOperationException("Could not import generated WorldKit manifest.");
			}

			AssetDatabase.SetLabels(manifest, new[]
			{
				GeneratedLabel,
				"worldkit-manifest:v1",
				"worldkit-manifest-content:" + ManifestContentHash(manifest.text)
			});
		}

		private static string BuildManifestContents()
		{
			StringBuilder builder = new StringBuilder();
			builder.AppendLine(CsvRow("id", "outputPath", "category", "sourceAssetPath", "licensePath", "measuredSizeMeters",
				"rootScale", "modelScale", "modelRotationEuler", "colliderPolicy", "paletteMaterialPath", "paletteMaterialSlot"));

			foreach (ModuleSpec spec in Modules)
			{
				GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModulePrefabPath(spec.Id));
				Bounds bounds = MeasurePrefabBounds(prefab);
				string palettePath = string.IsNullOrEmpty(spec.MaterialId) ? string.Empty : MaterialPath(spec.MaterialId);
				GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(spec.SourcePath);
				AppendManifestRow(builder, spec.Id, ModulePrefabPath(spec.Id), spec.Category, spec.SourcePath, spec.LicensePath,
					bounds, 1f, FormatVector(spec.ModelScale),
					FormatVector(DesiredModelRotation(spec, source).eulerAngles), spec.HasCollider ? "MeshCollider" : "none", palettePath, spec.MaterialSlotName);
			}

			foreach (string id in OwnedModuleIds)
			{
				string category;
				string sourcePath;
				string licensePath;
				string materialId;
				bool hasCollider;
				OwnedModuleMetadata(id, out category, out sourcePath, out licensePath, out materialId, out hasCollider);
				GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModulePrefabPath(id));
				Bounds bounds = MeasurePrefabBounds(prefab);
				string palettePath = string.IsNullOrEmpty(materialId) ? string.Empty : MaterialPath(materialId);
				AppendManifestRow(builder, id, ModulePrefabPath(id), category, sourcePath, licensePath,
					bounds, 1f, "1, 1, 1", "0, 0, 0", hasCollider ? "MeshCollider" : "none", palettePath, string.Empty);
			}

			GameObject house = AssetDatabase.LoadAssetAtPath<GameObject>(HouseKitPath);
			AppendManifestRow(builder, "HouseKit_Standard", HouseKitPath, "house-kit", VolumeAPrefabPath,
				"Project-owned composition; source module licenses listed above", MeasurePrefabBounds(house), 1f, "composed",
				"composed", "separate ColliderGeometry group", string.Empty, string.Empty);

			GameObject preview = AssetDatabase.LoadAssetAtPath<GameObject>(ConnectionPreviewPath);
			AppendManifestRow(builder, "ConnectionPreview", ConnectionPreviewPath, "showcase", "WorldKit prefab instances",
				"Per referenced module; see module rows", MeasurePrefabBounds(preview), 1f, "composed",
				"composed", "nested module colliders", string.Empty, string.Empty);

			return builder.ToString();
		}

		private static void OwnedModuleMetadata(string id, out string category, out string sourcePath, out string licensePath, out string materialId, out bool hasCollider)
		{
			category = string.Empty;
			sourcePath = "LifeSim original low-poly mesh";
			licensePath = "Project-owned";
			materialId = string.Empty;
			hasCollider = true;

			if (id == "fence_panel_2_4m")
			{
				category = "fence";
				sourcePath = MeshPath("FencePanel_2_4m");
				materialId = WoodMaterial;
			}
			else if (id == "gate_panel_1_4m")
			{
				category = "gate";
				sourcePath = MeshPath("GatePanel_1_4m");
				materialId = WoodMaterial;
			}
			else if (id == "streetlamp_simple")
			{
				category = "light";
				sourcePath = MeshPath("Streetlamp_Simple");
				materialId = MetalMaterial;
			}
			else if (id == "lawn_tile_4x4")
			{
				category = "lawn";
				sourcePath = MeshPath("LawnTile_4x4");
				materialId = GrassLawnMaterial;
			}
			else if (id == "lawn_tile_4x4_light")
			{
				category = "lawn";
				sourcePath = MeshPath("LawnTile_4x4");
				materialId = GrassAccentMaterial;
			}
			else if (id == "flower_bed_2x1")
			{
				category = "flower-bed";
				sourcePath = MeshPath("FlowerBed_2x1") + " + " + NatureFolder + "Flower_4_Group.fbx";
				licensePath = "Project-owned planter mesh; flower cluster: " + NatureLicense;
				materialId = WoodMaterial;
			}
			else if (id == "floor_wood")
			{
				category = "floor";
				sourcePath = MeshPath("FloorWood_4x4");
				materialId = WoodMaterial;
			}
			else if (id == "porch_light")
			{
				category = "light";
				sourcePath = MeshPath("PorchLight_Simple");
				materialId = MetalMaterial;
			}
			else if (id == "bench_public")
			{
				category = "bench";
				sourcePath = MeshPath("Bench_Public_Simple");
				materialId = WoodMaterial;
			}
			else
			{
				throw new InvalidOperationException("WorldKit module has no manifest metadata: " + id);
			}
		}

		private static void AppendManifestRow(StringBuilder builder, string id, string outputPath, string category, string sourcePath,
			string licensePath, Bounds bounds, float rootScale, string modelScale, string modelRotationEuler, string colliderPolicy,
			string paletteMaterialPath, string paletteMaterialSlot)
		{
			string measuredSize = string.Format(CultureInfo.InvariantCulture, "{0:0.###} x {1:0.###} x {2:0.###}", bounds.size.x, bounds.size.y, bounds.size.z);
			string formattedRootScale = string.Format(CultureInfo.InvariantCulture, "{0:0.###}, {0:0.###}, {0:0.###}", rootScale);
			builder.AppendLine(CsvRow(id, outputPath, category, sourcePath, licensePath, measuredSize, formattedRootScale,
				modelScale, modelRotationEuler, colliderPolicy, paletteMaterialPath, paletteMaterialSlot));
		}

		private static string CsvRow(params string[] fields)
		{
			StringBuilder row = new StringBuilder();

			for (int index = 0; index < fields.Length; index++)
			{
				if (index > 0)
				{
					row.Append(',');
				}

				string field = fields[index] ?? string.Empty;
				row.Append('"').Append(field.Replace("\"", "\"\"")).Append('"');
			}

			return row.ToString();
		}

		private static string ManifestContentHash(string contents)
		{
			using (SHA256 algorithm = SHA256.Create())
			{
				byte[] hash = algorithm.ComputeHash(Encoding.UTF8.GetBytes(NormalizeLineEndings(contents)));

				return BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
			}
		}

		private static string NormalizeLineEndings(string contents)
		{
			return contents.Replace("\r\n", "\n").Replace('\r', '\n');
		}

		private static string LabelValue(string[] labels, string prefix)
		{
			foreach (string label in labels)
			{
				if (label.StartsWith(prefix, StringComparison.Ordinal))
				{
					return label.Substring(prefix.Length);
				}
			}

			return string.Empty;
		}

		private static void AddModuleInstance(string id, Transform parent, Vector3 position, float width, float depth)
		{
			GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModulePrefabPath(id));
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
			Bounds bounds = BoundsOf(instance);

			if (bounds.size.x <= 0f || bounds.size.z <= 0f)
			{
				throw new InvalidOperationException("Module has no usable horizontal bounds: " + id);
			}

			instance.transform.localScale = new Vector3(width / bounds.size.x, 1f, depth / bounds.size.z);
			instance.transform.localPosition = position;
		}

		private static void AddDoorFrame(Transform parent)
		{
			GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModulePrefabPath("door_frame_wooden"));
			GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
			Bounds bounds = BoundsOf(instance);

			if (bounds.size.x <= 0f || bounds.size.y <= 0f)
			{
				throw new InvalidOperationException("Door frame has no usable bounds.");
			}

			instance.transform.localScale = new Vector3(DoorWidth / bounds.size.x, DoorHeight / bounds.size.y, 1f);
			instance.transform.localPosition = Vector3.zero;
		}

		private static void CopyAndRemoveVolumeColliders(Transform sourceRoot, Transform targetRoot)
		{
			Collider[] colliders = sourceRoot.GetComponentsInChildren<Collider>(true);

			foreach (Collider source in colliders)
			{
				Transform destinationTransform = MirrorTransformPath(sourceRoot, source.transform, targetRoot);
				destinationTransform.gameObject.layer = source.gameObject.layer;
				CopyCollider(source, destinationTransform.gameObject);
				UnityEngine.Object.DestroyImmediate(source);
			}
		}

		private static Transform MirrorTransformPath(Transform sourceRoot, Transform source, Transform targetRoot)
		{
			List<Transform> path = new List<Transform>();
			Transform current = source;

			while (current != sourceRoot && current != null)
			{
				path.Add(current);
				current = current.parent;
			}

			if (current != sourceRoot)
			{
				throw new InvalidOperationException("Collider source is outside the house shell.");
			}

			Transform parent = targetRoot;

			for (int index = path.Count - 1; index >= 0; index--)
			{
				Transform sourceNode = path[index];
				Transform destination = CreateGroup(parent, sourceNode.name + "_Collision");
				CopyTransform(sourceNode, destination);
				parent = destination;
			}

			return parent;
		}

		private static void CopyCollider(Collider source, GameObject target)
		{
			if (source is BoxCollider sourceBox)
			{
				BoxCollider targetBox = target.AddComponent<BoxCollider>();
				targetBox.center = sourceBox.center;
				targetBox.size = sourceBox.size;
				targetBox.isTrigger = sourceBox.isTrigger;
				targetBox.sharedMaterial = sourceBox.sharedMaterial;
				targetBox.contactOffset = sourceBox.contactOffset;
				targetBox.enabled = sourceBox.enabled;

				return;
			}

			if (source is MeshCollider sourceMesh)
			{
				MeshCollider targetMesh = target.AddComponent<MeshCollider>();
				targetMesh.sharedMesh = sourceMesh.sharedMesh;
				targetMesh.convex = sourceMesh.convex;
				targetMesh.cookingOptions = sourceMesh.cookingOptions;
				targetMesh.isTrigger = sourceMesh.isTrigger;
				targetMesh.sharedMaterial = sourceMesh.sharedMaterial;
				targetMesh.contactOffset = sourceMesh.contactOffset;
				targetMesh.enabled = sourceMesh.enabled;

				return;
			}

			throw new InvalidOperationException("Unsupported collider type in the standard shell: " + source.GetType().Name);
		}

		private static void CopyMeshColliders(Transform sourceRoot, Transform sourceVisual, Transform colliderRoot)
		{
			Transform colliderVisual = CreateGroup(colliderRoot, "VisualTransform");
			CopyTransform(sourceVisual, colliderVisual);
			Transform collisionModel = CreateGroup(colliderVisual, "Model");
			CopyTransform(sourceRoot, collisionModel);
			CopyMeshCollidersRecursive(sourceRoot, collisionModel);
		}

		private static void CopyMeshCollidersRecursive(Transform source, Transform target)
		{
			MeshFilter filter = source.GetComponent<MeshFilter>();

			if (filter != null && filter.sharedMesh != null)
			{
				MeshCollider meshCollider = target.gameObject.AddComponent<MeshCollider>();
				meshCollider.sharedMesh = filter.sharedMesh;
			}

			for (int index = 0; index < source.childCount; index++)
			{
				Transform sourceChild = source.GetChild(index);
				Transform targetChild = CreateGroup(target, sourceChild.name);
				CopyTransform(sourceChild, targetChild);
				CopyMeshCollidersRecursive(sourceChild, targetChild);
			}
		}

		private static void CopyTransform(Transform source, Transform target)
		{
			target.localPosition = source.localPosition;
			target.localRotation = source.localRotation;
			target.localScale = source.localScale;
		}

		private static Mesh BuildFenceMesh(string name, bool gate)
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();

			if (gate)
			{
				AddBox(vertices, triangles, new Vector3(-0.8f, 0.6f, 0f), new Vector3(0.12f, 1.2f, 0.12f));
				AddBox(vertices, triangles, new Vector3(0.8f, 0.6f, 0f), new Vector3(0.12f, 1.2f, 0.12f));
				AddBox(vertices, triangles, new Vector3(0f, 0.12f, 0f), new Vector3(1.5f, 0.12f, 0.08f));
				AddBox(vertices, triangles, new Vector3(0f, 1.08f, 0f), new Vector3(1.5f, 0.12f, 0.08f));

				for (int index = 0; index < 5; index++)
				{
					float x = -0.56f + index * 0.28f;
					AddBox(vertices, triangles, new Vector3(x, 0.6f, 0f), new Vector3(0.08f, 0.84f, 0.07f));
				}
			}
			else
			{
				AddBox(vertices, triangles, new Vector3(-1.15f, 0.55f, 0f), new Vector3(0.12f, 1.1f, 0.12f));
				AddBox(vertices, triangles, new Vector3(1.15f, 0.55f, 0f), new Vector3(0.12f, 1.1f, 0.12f));
				AddBox(vertices, triangles, new Vector3(0f, 0.3f, 0f), new Vector3(2.3f, 0.12f, 0.08f));
				AddBox(vertices, triangles, new Vector3(0f, 0.8f, 0f), new Vector3(2.3f, 0.12f, 0.08f));

				for (int index = 0; index < 7; index++)
				{
					float x = -0.9f + index * 0.3f;
					AddBox(vertices, triangles, new Vector3(x, 0.55f, 0f), new Vector3(0.08f, 0.78f, 0.07f));
				}
			}

			return CreateMesh(name, vertices, triangles);
		}

		private static Mesh BuildStreetlampMesh()
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			AddBox(vertices, triangles, new Vector3(0f, 0.12f, 0f), new Vector3(0.34f, 0.24f, 0.34f));
			AddBox(vertices, triangles, new Vector3(0f, 1.8f, 0f), new Vector3(0.1f, 3.6f, 0.1f));
			AddBox(vertices, triangles, new Vector3(0.28f, 3.42f, 0f), new Vector3(0.68f, 0.08f, 0.08f));
			AddBox(vertices, triangles, new Vector3(0.66f, 3.25f, 0f), new Vector3(0.42f, 0.24f, 0.3f));

			return CreateMesh("Streetlamp_Simple", vertices, triangles);
		}

		private static Mesh BuildLawnMesh()
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			AddBox(vertices, triangles, new Vector3(0f, 0.01f, 0f), new Vector3(4f, 0.02f, 4f));

			return CreateMesh("LawnTile_4x4", vertices, triangles);
		}

		private static Mesh BuildFlowerBedMesh()
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			AddBox(vertices, triangles, new Vector3(0f, 0.13f, -0.46f), new Vector3(2f, 0.26f, 0.08f));
			AddBox(vertices, triangles, new Vector3(0f, 0.13f, 0.46f), new Vector3(2f, 0.26f, 0.08f));
			AddBox(vertices, triangles, new Vector3(-0.96f, 0.13f, 0f), new Vector3(0.08f, 0.26f, 0.84f));
			AddBox(vertices, triangles, new Vector3(0.96f, 0.13f, 0f), new Vector3(0.08f, 0.26f, 0.84f));

			return CreateMesh("FlowerBed_2x1", vertices, triangles);
		}

		private static Mesh BuildWoodFloorMesh()
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();

			for (int index = 0; index < 4; index++)
			{
				float x = -1.5f + index;
				AddBox(vertices, triangles, new Vector3(x, 0.03f, 0f), new Vector3(0.995f, 0.06f, 4f));
			}

			return CreateMesh("FloorWood_4x4", vertices, triangles);
		}

		private static Mesh BuildPorchLightMesh()
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			AddBox(vertices, triangles, new Vector3(0f, 0.1f, 0f), new Vector3(0.08f, 0.2f, 0.08f));
			AddBox(vertices, triangles, new Vector3(0f, 0.2f, 0.045f), new Vector3(0.18f, 0.28f, 0.07f));
			AddBox(vertices, triangles, new Vector3(0f, 0.2f, 0.12f), new Vector3(0.12f, 0.18f, 0.12f));
			AddBox(vertices, triangles, new Vector3(0f, 0.35f, 0.12f), new Vector3(0.22f, 0.06f, 0.18f));

			return CreateMesh("PorchLight_Simple", vertices, triangles);
		}

		private static Mesh BuildBenchMesh()
		{
			List<Vector3> vertices = new List<Vector3>();
			List<int> triangles = new List<int>();
			AddBox(vertices, triangles, new Vector3(0f, 0.52f, 0f), new Vector3(2.2f, 0.12f, 0.5f));
			AddBox(vertices, triangles, new Vector3(0f, 1.02f, -0.2f), new Vector3(2.2f, 0.72f, 0.1f));
			AddBox(vertices, triangles, new Vector3(-0.88f, 0.24f, 0f), new Vector3(0.12f, 0.48f, 0.12f));
			AddBox(vertices, triangles, new Vector3(0.88f, 0.24f, 0f), new Vector3(0.12f, 0.48f, 0.12f));
			AddBox(vertices, triangles, new Vector3(0f, 0.3f, 0f), new Vector3(1.9f, 0.1f, 0.1f));

			return CreateMesh("Bench_Public_Simple", vertices, triangles);
		}

		private static void AddBox(List<Vector3> vertices, List<int> triangles, Vector3 center, Vector3 size)
		{
			float halfX = size.x * 0.5f;
			float halfY = size.y * 0.5f;
			float halfZ = size.z * 0.5f;
			float minX = center.x - halfX;
			float maxX = center.x + halfX;
			float minY = center.y - halfY;
			float maxY = center.y + halfY;
			float minZ = center.z - halfZ;
			float maxZ = center.z + halfZ;

			AddFace(vertices, triangles, new Vector3(minX, minY, maxZ), new Vector3(maxX, minY, maxZ), new Vector3(maxX, maxY, maxZ), new Vector3(minX, maxY, maxZ));
			AddFace(vertices, triangles, new Vector3(maxX, minY, minZ), new Vector3(minX, minY, minZ), new Vector3(minX, maxY, minZ), new Vector3(maxX, maxY, minZ));
			AddFace(vertices, triangles, new Vector3(maxX, minY, maxZ), new Vector3(maxX, minY, minZ), new Vector3(maxX, maxY, minZ), new Vector3(maxX, maxY, maxZ));
			AddFace(vertices, triangles, new Vector3(minX, minY, minZ), new Vector3(minX, minY, maxZ), new Vector3(minX, maxY, maxZ), new Vector3(minX, maxY, minZ));
			AddFace(vertices, triangles, new Vector3(minX, maxY, maxZ), new Vector3(maxX, maxY, maxZ), new Vector3(maxX, maxY, minZ), new Vector3(minX, maxY, minZ));
			AddFace(vertices, triangles, new Vector3(minX, minY, minZ), new Vector3(maxX, minY, minZ), new Vector3(maxX, minY, maxZ), new Vector3(minX, minY, maxZ));
		}

		private static void AddFace(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
		{
			int start = vertices.Count;
			vertices.Add(a);
			vertices.Add(b);
			vertices.Add(c);
			vertices.Add(d);
			triangles.Add(start);
			triangles.Add(start + 1);
			triangles.Add(start + 2);
			triangles.Add(start);
			triangles.Add(start + 2);
			triangles.Add(start + 3);
		}

		private static Mesh CreateMesh(string name, List<Vector3> vertices, List<int> triangles)
		{
			Mesh mesh = new Mesh();
			mesh.name = name;
			mesh.SetVertices(vertices);
			mesh.SetTriangles(triangles, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();

			return mesh;
		}

		private static Material EnsureMaterial(MaterialSpec spec)
		{
			string path = MaterialPath(spec.Id);
			Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
			GameObject sourcePrefab = string.IsNullOrEmpty(spec.SourcePath)
				? null
				: AssetDatabase.LoadAssetAtPath<GameObject>(spec.SourcePath);
			Material sourceMaterial = FindSourceMaterial(sourcePrefab, spec.SourceMaterialName);

			if (!ColorUtility.TryParseHtmlString(spec.ColorHex, out Color color))
			{
				throw new InvalidOperationException("Invalid WorldKit palette color: " + spec.Id);
			}

			if (existing != null)
			{
				if (sourceMaterial != null)
				{
					if (!HasLabel(existing, SourceMaterialLabel(spec)))
					{
						if (!IsLegacyFlatMaterial(existing, color))
						{
							throw new InvalidOperationException("Existing WorldKit material is not a verified palette variant and will not be overwritten: " + path);
						}

						existing.CopyPropertiesFromMaterial(sourceMaterial);
						SetMaterialColor(existing, color);
						EditorUtility.SetDirty(existing);
						AssetDatabase.SetLabels(existing, MaterialLabels(spec));
					}

					ValidateMaterialVariant(existing, sourceMaterial, color, path);
				}

				return existing;
			}

			Shader shader = sourceMaterial == null ? Shader.Find("Universal Render Pipeline/Lit") : null;

			if (sourceMaterial == null && shader == null)
			{
				throw new InvalidOperationException("Cannot create WorldKit material: " + spec.Id);
			}

			Material material = sourceMaterial == null ? new Material(shader) : new Material(sourceMaterial);
			material.name = spec.Id;
			SetMaterialColor(material, color);

			AssetDatabase.CreateAsset(material, path);
			AssetDatabase.SetLabels(material, MaterialLabels(spec));

			return material;
		}

		private static Material FindSourceMaterial(GameObject source, string materialName)
		{
			if (source == null || string.IsNullOrEmpty(materialName))
			{
				return null;
			}

			Renderer[] renderers = source.GetComponentsInChildren<Renderer>(true);

			foreach (Renderer renderer in renderers)
			{
				foreach (Material material in renderer.sharedMaterials)
				{
					if (material != null && material.name == materialName)
					{
						return material;
					}
				}
			}

			return null;
		}

		private static MaterialSpec FindMaterialSpec(string id)
		{
			foreach (MaterialSpec spec in MaterialSpecs)
			{
				if (spec.Id == id)
				{
					return spec;
				}
			}

			return null;
		}

		private static ModuleSpec FindModuleSpec(string id)
		{
			foreach (ModuleSpec spec in Modules)
			{
				if (spec.Id == id)
				{
					return spec;
				}
			}

			return null;
		}

		private static string SourceMaterialLabel(MaterialSpec spec)
		{
			return "source-material:" + spec.SourcePath + "#" + spec.SourceMaterialName;
		}

		private static string[] MaterialLabels(MaterialSpec spec)
		{
			List<string> labels = new List<string>
			{
				GeneratedLabel,
				"palette:" + spec.ColorHex
			};

			if (!string.IsNullOrEmpty(spec.SourcePath))
			{
				labels.Add(SourceMaterialLabel(spec));
			}

			return labels.ToArray();
		}

		private static void SetMaterialColor(Material material, Color color)
		{
			bool hasColorProperty = false;

			if (material.HasProperty("_BaseColor"))
			{
				material.SetColor("_BaseColor", color);
				hasColorProperty = true;
			}

			if (material.HasProperty("_Color"))
			{
				material.SetColor("_Color", color);
				hasColorProperty = true;
			}

			if (!hasColorProperty)
			{
				throw new InvalidOperationException("WorldKit source material has no tint property: " + material.name);
			}
		}

		private static void ValidateMaterialVariant(Material material, Material source, Color expectedColor, string path)
		{
			bool baseMapMatches = !source.HasProperty("_BaseMap")
				|| material.GetTexture("_BaseMap") == source.GetTexture("_BaseMap");
			bool mainTextureMatches = !source.HasProperty("_MainTex")
				|| material.GetTexture("_MainTex") == source.GetTexture("_MainTex");

			if (material.shader != source.shader || !baseMapMatches || !mainTextureMatches
				|| (!material.HasProperty("_BaseColor") && !material.HasProperty("_Color")))
			{
				throw new InvalidOperationException("WorldKit material variant differs from its source shader or texture: " + path);
			}

			Color actualColor = material.HasProperty("_BaseColor")
				? material.GetColor("_BaseColor")
				: material.GetColor("_Color");

			if (!ColorsMatch(actualColor, expectedColor))
			{
				throw new InvalidOperationException("WorldKit material variant color differs from its palette: " + path);
			}
		}

		private static bool IsLegacyFlatMaterial(Material material, Color expectedColor)
		{
			if (material.shader == null || material.shader.name != "Universal Render Pipeline/Lit"
				|| material.mainTexture != null
				|| (!material.HasProperty("_BaseColor") && !material.HasProperty("_Color")))
			{
				return false;
			}

			Color actualColor = material.HasProperty("_BaseColor")
				? material.GetColor("_BaseColor")
				: material.GetColor("_Color");

			return ColorsMatch(actualColor, expectedColor);
		}

		private static bool ColorsMatch(Color first, Color second)
		{
			return Mathf.Abs(first.r - second.r) < 0.001f
				&& Mathf.Abs(first.g - second.g) < 0.001f
				&& Mathf.Abs(first.b - second.b) < 0.001f
				&& Mathf.Abs(first.a - second.a) < 0.001f;
		}

		private static bool MaterialArraysMatch(Material[] first, Material[] second)
		{
			if (first.Length != second.Length)
			{
				return false;
			}

			for (int index = 0; index < first.Length; index++)
			{
				if (first[index] != second[index])
				{
					return false;
				}
			}

			return true;
		}

		private static Mesh LoadOrCreateOwnedMesh(string name, Mesh mesh)
		{
			string path = MeshPath(name);
			Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);

			if (existing != null)
			{
				UnityEngine.Object.DestroyImmediate(mesh);

				return existing;
			}

			AssetDatabase.CreateAsset(mesh, path);
			AssetDatabase.SetLabels(mesh, new[] { GeneratedLabel, "source:project-owned" });

			return mesh;
		}

		private static void ApplyMaterial(GameObject target, Material material, string slotName)
		{
			if (material == null || string.IsNullOrEmpty(slotName))
			{
				throw new InvalidOperationException("WorldKit palette material or source slot is missing.");
			}

			Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
			bool assigned = false;

			foreach (Renderer renderer in renderers)
			{
				Material[] materials = renderer.sharedMaterials;

				for (int index = 0; index < materials.Length; index++)
				{
					if (materials[index] != null && materials[index].name == slotName)
					{
						materials[index] = material;
						assigned = true;
					}
				}

				renderer.sharedMaterials = materials;
			}

			if (!assigned)
			{
				throw new InvalidOperationException("WorldKit source material slot was not found: " + target.name + "/" + slotName);
			}
		}

		private static void CreateCommonGroups(Transform root, bool doorModule)
		{
			Transform markers = CreateGroup(root, "Markers");
			CreateMarker(markers, "Pivot", Vector3.zero);
			CreateMarker(markers, "Forward", Vector3.forward);

			if (doorModule)
			{
				Transform anchors = CreateGroup(root, "InteractionAnchors");
				CreateMarker(anchors, "Approach", new Vector3(0f, 0f, -0.6f));
				CreateMarker(anchors, "Inside", new Vector3(0f, 0f, 0.6f));
			}
		}

		private static Transform CreateGroup(Transform parent, string name)
		{
			Transform group = new GameObject(name).transform;
			group.SetParent(parent, false);

			return group;
		}

		private static Transform CreateMarker(Transform parent, string name, Vector3 position)
		{
			Transform marker = CreateGroup(parent, name);
			marker.localPosition = position;

			return marker;
		}

		private static GameObject SavePrefab(GameObject root, string path, string id, string category, string sourcePath, string licensePath, Vector3? modelScale = null)
		{
			GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);

			if (prefab == null)
			{
				throw new InvalidOperationException("Could not save WorldKit prefab: " + path);
			}

			List<string> labels = new List<string>
			{
				GeneratedLabel,
				"worldkit:" + id,
				"category:" + category,
				"source:" + sourcePath,
				"license:" + licensePath
			};

			if (modelScale.HasValue)
			{
				labels.Add("model-scale:" + FormatVector(modelScale.Value));
			}

			AssetDatabase.SetLabels(prefab, labels.ToArray());

			return prefab;
		}

		private static string[] UpdateScaleLabel(string[] labels, Vector3 modelScale)
		{
			List<string> updatedLabels = new List<string>();

			foreach (string label in labels)
			{
				if (!label.StartsWith("scale:", StringComparison.Ordinal)
					&& !label.StartsWith("model-scale:", StringComparison.Ordinal))
				{
					updatedLabels.Add(label);
				}
			}

			updatedLabels.Add("model-scale:" + FormatVector(modelScale));

			return updatedLabels.ToArray();
		}

		private static void LogBounds(string id, GameObject prefab, string pivotDescription = "bottom-center")
		{
			Bounds bounds = MeasurePrefabBounds(prefab);
			int colliderCount = prefab.GetComponentsInChildren<Collider>(true).Length;
			string message = string.Format(CultureInfo.InvariantCulture,
				"WorldKit {0}: size=({1:F3},{2:F3},{3:F3})m pivot={4} colliders={5}",
				id, bounds.size.x, bounds.size.y, bounds.size.z, pivotDescription, colliderCount);
			Debug.Log(message, prefab);
		}

		private static Bounds MeasurePrefabBounds(GameObject prefab)
		{
			return MeasureSourceBounds(prefab, Vector3.one);
		}

		private static Bounds MeasureSourceBounds(GameObject source, Vector3 scale)
		{
			return MeasureSourceBounds(source, scale, source.transform.localRotation);
		}

		private static Bounds MeasureSourceBounds(GameObject source, Vector3 scale, Quaternion rotation)
		{
			Scene previewScene = EditorSceneManager.NewPreviewScene();

			try
			{
				GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source, previewScene);

				if (instance == null)
				{
					throw new InvalidOperationException("Could not instantiate model for bounds measurement: " + source.name);
				}

				instance.transform.SetPositionAndRotation(Vector3.zero, rotation);
				instance.transform.localScale = scale;

				return BoundsOf(instance);
			}
			finally
			{
				EditorSceneManager.ClosePreviewScene(previewScene);
			}
		}

		private static Bounds BoundsOf(GameObject target)
		{
			Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);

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

		private static bool HasGeneratedLabel(UnityEngine.Object asset)
		{
			return HasLabel(asset, GeneratedLabel);
		}

		private static bool HasLabel(UnityEngine.Object asset, string expectedLabel)
		{
			string[] labels = AssetDatabase.GetLabels(asset);

			foreach (string label in labels)
			{
				if (label == expectedLabel)
				{
					return true;
				}
			}

			return false;
		}

		private static string MaterialPath(string id)
		{
			return MaterialsFolder + "/" + id + ".mat";
		}

		private static string MeshPath(string name)
		{
			return MeshesFolder + "/" + name + ".asset";
		}

		private static string AbsoluteAssetPath(string path)
		{
			string projectRoot = Directory.GetParent(UnityEngine.Application.dataPath).FullName;

			return Path.Combine(projectRoot, path.Replace('/', Path.DirectorySeparatorChar));
		}

		private static void EnsureFolder(string path)
		{
			if (AssetDatabase.IsValidFolder(path))
			{
				return;
			}

			int split = path.LastIndexOf('/');
			string parent = path.Substring(0, split);

			if (!AssetDatabase.IsValidFolder(parent))
			{
				EnsureFolder(parent);
			}

			AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
		}
	}
}