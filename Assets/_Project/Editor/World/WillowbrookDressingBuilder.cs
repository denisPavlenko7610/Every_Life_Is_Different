using System;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Application.Actions;
using LifeSim.Infrastructure.Content;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Housing;
using LifeSim.Presentation.Interaction;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LifeSim.Editor.World
{
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	public static class WillowbrookDressingBuilder
	{
		public const string DressingRoot = "__GeneratedByWillowbrookDressingBuilder";
		public const string AssetFolder = "Assets/_Project/Content/World/WillowbrookDressing";

		private const string BuyFoodActionAssetPath = "Assets/_Project/Content/Definitions/Actions/Action_BuyFood.asset";
		private const string SourceProfile = "Assets/_Project/Settings/Rendering/VisualPrototype_VolumeProfile.asset";
		private const string ProfilePath = "Assets/_Project/Settings/Rendering/Willowbrook_VolumeProfile.asset";
		private const float RoadHalfWidth = 3.5f;
		private const float SidewalkEdge = 6f;
		private const float VergeCenter = 7f;
		private const float CityEdge = 116f;
		private const float RoadReach = 330f;
		private const float TerrainReach = 760f;
		private const float TerrainCell = 10f;
		private const float HouseSetback = 6f;
		private const float TownGround = 120f;
		private const float WaterLevel = -0.12f;
		private const float LawnLevel = 0.012f;
		private const float RoadLevel = 0.024f;
		private const float PathLevel = 0.04f;
		private const float MarkingLevel = 0.036f;
		private const float DefaultShadowDistance = 120f;

		private static readonly float[] RoadCenters = { -44f, 44f };

		private static readonly TownHouseDesign[] Designs =
		{
			new TownHouseDesign { Name = "House_h01", Furnished = true, Width = 7f, Depth = 6f, Siding = 0xF2E3C2, Gable = 0xFFFFFF, Roof = 0x6C8296, Door = 0xE2574C, Shutter = 0x5E8CA8, RoofStyle = TownRoofStyle.SideGable, Porch = TownPorchStyle.Portico, Chimney = true, FlowerBoxes = true },
			new TownHouseDesign { Name = "House_h02", Furnished = true, Width = 7f, Depth = 6f, Siding = 0x9CC3D6, Gable = 0xF4F1E8, Roof = 0x5A6470, Door = 0xF2B84B, Shutter = 0x4F6F86, RoofStyle = TownRoofStyle.SideGable, Porch = TownPorchStyle.Portico, Chimney = true },
			new TownHouseDesign { Name = "House_h03", Width = 9f, Depth = 7f, Siding = 0xF6F2E9, Gable = 0xDCE6E4, Roof = 0xB5654A, Door = 0x3F8F8A, Shutter = 0x4F9A93, RoofStyle = TownRoofStyle.CrossGable, Porch = TownPorchStyle.Portico, FlowerBoxes = true },
			new TownHouseDesign { Name = "House_h04", Width = 13f, Depth = 6f, Doors = new[] { -3f, 3f }, Siding = 0xEDB98C, Gable = 0xFBEBD6, Roof = 0x7C5B4A, Door = 0x3E6E8E, RoofStyle = TownRoofStyle.CrossGable, Porch = TownPorchStyle.Portico, Chimney = true },
			new TownHouseDesign { Name = "House_h05", Width = 12f, Depth = 8f, Siding = 0xB6CDA4, Gable = 0xF4F1E8, Roof = 0x5F6E60, Door = 0xC94F44, Shutter = 0x54735A, RoofStyle = TownRoofStyle.CrossGable, Porch = TownPorchStyle.Veranda, Chimney = true },
			new TownHouseDesign { Name = "House_h06", Width = 7f, Depth = 6f, Siding = 0xF0C7B4, Gable = 0xFFF6EE, Roof = 0x8A5A4C, Door = 0x54838F, RoofStyle = TownRoofStyle.Hip, Porch = TownPorchStyle.Stoop, FlowerBoxes = true },
			new TownHouseDesign { Name = "House_h07", Width = 12f, Depth = 8f, Siding = 0xF7E2A2, Gable = 0xFFFFFF, Roof = 0x66798C, Door = 0x3F7F6C, Shutter = 0x66889C, RoofStyle = TownRoofStyle.Hip, Porch = TownPorchStyle.Veranda, Chimney = true },
			new TownHouseDesign { Name = "House_h08", Width = 9f, Depth = 7f, Siding = 0xC9D7DC, Gable = 0x9DB6C2, Roof = 0xA8604A, Door = 0xF0A347, RoofStyle = TownRoofStyle.SideGable, Porch = TownPorchStyle.Veranda, FlowerBoxes = true },
			new TownHouseDesign { Name = "House_h09", Width = 7f, Depth = 6f, Siding = 0xA9D0BF, Gable = 0xF7FBF6, Roof = 0x6A5A55, Door = 0xE9775A, Shutter = 0xF4F1E8, RoofStyle = TownRoofStyle.CrossGable, Porch = TownPorchStyle.Stoop, Chimney = true },
			new TownHouseDesign { Name = "House_h10", Width = 13f, Depth = 6f, Doors = new[] { -3f, 3f }, Siding = 0xD9E3EA, Gable = 0x8FB1C6, Roof = 0x55677A, Door = 0xD9584C, RoofStyle = TownRoofStyle.Hip, Porch = TownPorchStyle.Portico },
			new TownHouseDesign { Name = "House_h11", Width = 12f, Depth = 8f, Siding = 0xE49B84, Gable = 0xFBEADB, Roof = 0x5D5752, Door = 0xF7E7C1, Shutter = 0x6D4B44, RoofStyle = TownRoofStyle.CrossGable, Porch = TownPorchStyle.Portico, Chimney = true, FlowerBoxes = true },
			new TownHouseDesign { Name = "House_h12", Width = 9f, Depth = 7f, Siding = 0xCFC4E0, Gable = 0xF8F4FC, Roof = 0x6B6F86, Door = 0x7B5FA6, RoofStyle = TownRoofStyle.CrossGable, Porch = TownPorchStyle.Veranda },
			new TownHouseDesign { Name = "Neighbor_1", Width = 10f, Depth = 8f, Floors = 2, Siding = 0xF1E6D2, Gable = 0xFFFFFF, Roof = 0x5F7283, Door = 0xC94F44, Shutter = 0x4F6F86, RoofStyle = TownRoofStyle.CrossGable, Porch = TownPorchStyle.Veranda, Chimney = true },
			new TownHouseDesign { Name = "Neighbor_2", Width = 9f, Depth = 8f, Floors = 2, Siding = 0xA9C4B4, Gable = 0xF4F1E8, Roof = 0x8A5A4C, Door = 0xF2B84B, RoofStyle = TownRoofStyle.Hip, Porch = TownPorchStyle.Portico },
			new TownHouseDesign { Name = "Neighbor_3", Width = 11f, Depth = 8f, Siding = 0xE6B79A, Gable = 0xFFF3E6, Roof = 0x5D5752, Door = 0x3F7F8C, RoofStyle = TownRoofStyle.SideGable, Porch = TownPorchStyle.Veranda, Chimney = true }
		};

		private static readonly TownShopDesign[] Shops =
		{
			new TownShopDesign { Name = "Shop_cafe", Wall = 0xC77F62, Accent = 0x2F8F83, Brick = true, Awning = true, Sign = "cup" },
			new TownShopDesign { Name = "Shop_market", Wall = 0xF3EAD6, Accent = 0xDE5A48, Awning = true, Sign = "bag" },
			new TownShopDesign { Name = "Shop_office", Wall = 0xBFD0DA, Accent = 0x3C6C93, Sign = "case" }
		};

		[MenuItem("LifeSim/World/Dress Willowbrook")]
		public static void DressActiveScene()
		{
			if (!EditorUtility.DisplayDialog("Dress Willowbrook", "The generated town dressing and its NavMesh will be rebuilt. Manual changes inside " + DressingRoot + " are lost.", "Rebuild", "Cancel"))
			{
				return;
			}

			Build();
		}

		public static void Build()
		{
			Scene scene = SceneManager.GetActiveScene();

			if (scene.path != WillowbrookGrayboxBuilder.ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
			{
				throw new InvalidOperationException("Open the saved Willowbrook scene in Edit Mode.");
			}

			GameObject town = Array.Find(scene.GetRootGameObjects(), candidate => candidate.name == WillowbrookGrayboxBuilder.GeneratedRoot);
			NavMeshSurface surface = town == null ? null : town.GetComponent<NavMeshSurface>();

			if (surface == null || surface.navMeshData == null)
			{
				throw new InvalidOperationException("The generated Willowbrook root or its NavMesh is missing.");
			}

			CityLayoutData layout = AssetDatabase.LoadAssetAtPath<CityLayoutAsset>(WillowbrookGrayboxBuilder.ManifestPath).ReadLayout();
			EnsureFolders();
			TownMaterialLibrary materials = new TownMaterialLibrary(AssetFolder);
			TownPropLibrary props = new TownPropLibrary(AssetFolder, materials);
			TownBuildingModels models = new TownBuildingModels(materials);

			foreach (TownHouseDesign design in Designs)
			{
				props.SaveBuilding(design.Name, models.House(design));
			}

			foreach (TownShopDesign design in Shops)
			{
				props.SaveBuilding(design.Name, models.Shop(design));
			}

			Transform previous = town.transform.Find(DressingRoot);

			if (previous != null)
			{
				UnityEngine.Object.DestroyImmediate(previous.gameObject);
			}

			HideGraybox(town.transform);
			ReleaseHomeVolume(town.transform, layout);
			Transform root = Group(town.transform, DressingRoot);
			WillowbrookDressing dressing = new WillowbrookDressing(layout, root, materials, props);
			dressing.Compose();
			ConfigureLight(town.transform, root);
			ConfigureCamera(town.transform);
			RebuildNavMesh(surface);
			AssetDatabase.SaveAssets();
			EditorSceneManager.MarkSceneDirty(scene);

			if (!EditorSceneManager.SaveScene(scene))
			{
				throw new InvalidOperationException("Willowbrook could not be saved.");
			}
		}

		private static void EnsureFolders()
		{
			EnsureFolder("Assets/_Project/Content/World", "WillowbrookDressing");

			foreach (string child in new[] { "Materials", "Meshes", "Prefabs", "Textures" })
			{
				EnsureFolder(AssetFolder, child);
			}
		}

		private static void EnsureFolder(string parent, string name)
		{
			if (!AssetDatabase.IsValidFolder(parent + "/" + name))
			{
				AssetDatabase.CreateFolder(parent, name);
			}
		}

		private static void HideGraybox(Transform town)
		{
			foreach (string group in new[] { "Environment", "Locations" })
			{
				foreach (MeshRenderer renderer in town.Find(group).GetComponentsInChildren<MeshRenderer>(true))
				{
					renderer.enabled = false;
				}
			}
		}

		private static void ReleaseHomeVolume(Transform town, CityLayoutData layout)
		{
			foreach (LayoutLot lot in layout.lots)
			{
				if (!Designs.Any(design => design.Furnished && design.Name == "House_" + lot.id))
				{
					continue;
				}

				Transform volume = town.Find("Locations/" + layout.cityId + "." + lot.id).Cast<Transform>().Single(child => child.Find("Doors") != null);

				foreach (Collider collider in volume.GetComponentsInChildren<Collider>(true))
				{
					collider.enabled = false;
				}
			}
		}

		private static void ConfigureLight(Transform town, Transform root)
		{
			Light sun = town.Find("Sun").GetComponent<Light>();
			sun.color = new Color(1f, 0.94f, 0.82f);
			sun.intensity = 2f;
			sun.shadowStrength = 0.88f;
			sun.transform.rotation = Quaternion.Euler(46f, -20f, 0f);
			RenderSettings.sun = sun;
			RenderSettings.ambientMode = AmbientMode.Trilight;
			RenderSettings.ambientSkyColor = new Color(0.66f, 0.77f, 0.94f);
			RenderSettings.ambientEquatorColor = new Color(0.66f, 0.68f, 0.66f);
			RenderSettings.ambientGroundColor = new Color(0.46f, 0.47f, 0.36f);
			RenderSettings.fog = false;

			if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath) == null)
			{
				AssetDatabase.CopyAsset(SourceProfile, ProfilePath);
			}

			VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);

			if (profile.TryGet(out ShadowsVolumeOverride shadows))
			{
				shadows.maxShadowDistance.Override(DefaultShadowDistance);
				shadows.cascadeCount.overrideState = false;
				shadows.cascadeSplit0.Override(0.1f);
				shadows.cascadeSplit1.Override(0.25f);
				shadows.cascadeSplit2.Override(0.5f);
				shadows.lastCascadeBorder.Override(0.1f);
			}

			if (profile.TryGet(out ExposureVolume exposure))
			{
				exposure.fixedExposure.Override(-0.6f);
			}

			if (profile.TryGet(out ColorAdjustments color))
			{
				color.contrast.Override(10f);
				color.saturation.Override(12f);
			}

			if (profile.TryGet(out Vignette vignette))
			{
				vignette.intensity.Override(0.14f);
				vignette.smoothness.Override(0.5f);
			}

			if (profile.TryGet(out Bloom bloom))
			{
				bloom.threshold.Override(1f);
				bloom.intensity.Override(0.15f);
				bloom.scatter.Override(0.6f);
			}

			EditorUtility.SetDirty(profile);

			foreach (VolumeComponent component in profile.components)
			{
				EditorUtility.SetDirty(component);
			}

			Volume volume = Group(root, "Town Volume").gameObject.AddComponent<Volume>();
			volume.isGlobal = true;
			volume.sharedProfile = profile;
		}

		private static void ConfigureCamera(Transform town)
		{
			PrototypeCameraController rig = town.GetComponentInChildren<PrototypeCameraController>(true);
			Camera camera = rig.GetComponentInChildren<Camera>(true);
			PrototypeCameraSettings settings = rig.Settings;
			float distance = PrototypeCameraRules.Distance(settings.HomeViewSize, settings.FieldOfView);
			camera.orthographic = false;
			camera.fieldOfView = settings.FieldOfView;
			camera.nearClipPlane = PrototypeCameraRules.NearClip(distance, settings.NearClipPlane);
			camera.farClipPlane = distance + settings.FarClipMargin;
			camera.transform.SetLocalPositionAndRotation(Vector3.back * distance, Quaternion.identity);
			camera.backgroundColor = new Color32(173, 208, 232, 255);
			UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
			data.renderPostProcessing = true;
			data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
			data.antialiasingQuality = AntialiasingQuality.High;
			EditorUtility.SetDirty(camera);
			EditorUtility.SetDirty(data);
		}

		private static void RebuildNavMesh(NavMeshSurface surface)
		{
			NavMeshData stored = surface.navMeshData;
			surface.BuildNavMesh();
			NavMeshData baked = surface.navMeshData;

			if (baked == null)
			{
				throw new InvalidOperationException("Willowbrook bake did not produce navigation data.");
			}

			if (baked != stored)
			{
				string name = stored.name;
				EditorUtility.CopySerialized(baked, stored);
				stored.name = name;
				surface.RemoveData();
				surface.navMeshData = stored;
				surface.AddData();
				EditorUtility.SetDirty(stored);
				EditorUtility.SetDirty(surface);
			}
		}

		private static Transform Group(Transform parent, string name)
		{
			Transform group = new GameObject(name).transform;
			group.SetParent(parent, false);

			return group;
		}

		private sealed class WillowbrookDressing
		{
			private readonly CityLayoutData _layout;
			private readonly Transform _root;
			private readonly TownMaterialLibrary _materials;
			private readonly TownPropLibrary _props;
			private readonly Material _lawn;
			private readonly Material _yard;
			private readonly Material _paving;
			private readonly Material _walk;
			private readonly Material _soil;
			private readonly Material _water;
			private readonly Material _hedge;
			private readonly List<Rect> _lotHoles = new List<Rect>();
			private readonly List<Rect> _townHoles = new List<Rect>();

			public WillowbrookDressing(CityLayoutData layout, Transform root, TownMaterialLibrary materials, TownPropLibrary props)
			{
				_layout = layout;
				_root = root;
				_materials = materials;
				_props = props;
				_lawn = materials.Lawn(0x9ABA74);
				_yard = materials.Lawn(0xA7C681);
				_paving = materials.Paving(0xDDD5C6);
				_walk = materials.Paving(0xE8D6B8);
				_soil = materials.Plain(0x7A5A43, 0.02f);
				_water = materials.Water(0x3FB9D6, 0.42f);
				_hedge = materials.Hedge(0x6FA84C);
			}

			public void Compose()
			{
				ComposeStreets();
				ComposePerimeter();
				ComposeOutskirts();
				Transform lots = Group(_root, "Lots");

				for (int index = 0; index < _layout.lots.Length; index++)
				{
					ComposeLot(_layout.lots[index], index, lots);
				}

				ComposeTerrain();
			}

			private void ComposeTerrain()
			{
				int cells = Mathf.RoundToInt(TerrainReach * 2f / TerrainCell);
				int stride = cells + 1;
				Vector3[] vertices = new Vector3[stride * stride];
				Vector2[] uvs = new Vector2[vertices.Length];
				List<int> triangles = new List<int>(cells * cells * 6);

				for (int z = 0; z < stride; z++)
				{
					for (int x = 0; x < stride; x++)
					{
						Vector3 point = new Vector3(x * TerrainCell - TerrainReach, 0f, z * TerrainCell - TerrainReach);
						point.y = HillHeight(point.x, point.z);
						int corner = z * stride + x;
						vertices[corner] = point;
						uvs[corner] = new Vector2(point.x, point.z);

						bool insideTown = Mathf.Abs(point.x + TerrainCell * 0.5f) < TownGround && Mathf.Abs(point.z + TerrainCell * 0.5f) < TownGround;

						if (x < cells && z < cells && !insideTown)
						{
							triangles.AddRange(new[] { corner, corner + stride, corner + 1, corner + 1, corner + stride, corner + stride + 1 });
						}
					}
				}

				string path = AssetFolder + "/Meshes/Terrain.asset";
				Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);

				if (mesh == null)
				{
					mesh = new Mesh { name = "Terrain" };
					AssetDatabase.CreateAsset(mesh, path);
				}

				mesh.Clear();
				mesh.vertices = vertices;
				mesh.uv = uvs;
				mesh.SetTriangles(triangles, 0);
				mesh.RecalculateNormals();
				mesh.RecalculateBounds();
				EditorUtility.SetDirty(mesh);
				GameObject terrain = Group(_root, "Terrain").gameObject;
				terrain.AddComponent<MeshFilter>().sharedMesh = mesh;
				terrain.AddComponent<MeshRenderer>().sharedMaterial = _lawn;
				MeshSketch town = new MeshSketch();
				Pierced(town, _lawn, Rect.MinMaxRect(-TownGround, -TownGround, TownGround, TownGround), 0f, _townHoles);
				_props.Part(terrain.transform, "Town ground", "TownGround", town);
			}

			private static float HillHeight(float x, float z)
			{
				float distance = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
				float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(170f, 380f, distance));
				float road = Mathf.Min(DistanceToRoad(x), DistanceToRoad(z));
				float corridor = distance > RoadReach ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(38f, 80f, road));
				float wave = Mathf.PerlinNoise(x * 0.011f + 40f, z * 0.011f + 40f);

				return rise * corridor * (4f + wave * 24f);
			}

			private static float DistanceToRoad(float along)
			{
				return RoadCenters.Min(center => Mathf.Abs(along - center));
			}

			private void ComposeStreets()
			{
				Transform streets = Group(_root, "Streets");
				MeshSketch sketch = new MeshSketch();
				Material asphalt = _materials.Asphalt(0x7E858C);
				Material curb = _materials.Plain(0xE5DFD3);
				Material marking = _materials.Plain(0xF6F2E4);
				Material drain = _materials.Plain(0x4D565C, 0.3f);
				float[] breaks = { -CityEdge, RoadCenters[0], RoadCenters[1], CityEdge };

				foreach (bool northSouth in new[] { true, false })
				{
					foreach (float center in RoadCenters)
					{
						Quaternion heading = northSouth ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
						Vector3 origin = northSouth ? new Vector3(center, 0f, 0f) : new Vector3(0f, 0f, center);
						sketch.Space = Matrix4x4.TRS(origin, heading, Vector3.one);
						Transform fittings = Group(streets, (northSouth ? "X " : "Z ") + center);
						fittings.SetPositionAndRotation(origin, heading);
						List<(float from, float to)> stretches = new List<(float from, float to)>
						{
							(-RoadReach, RoadCenters[0] - RoadHalfWidth),
							(RoadCenters[0] + RoadHalfWidth, RoadCenters[1] - RoadHalfWidth),
							(RoadCenters[1] + RoadHalfWidth, RoadReach)
						};

						foreach ((float from, float to) in stretches)
						{
							Flat(sketch, asphalt, -RoadHalfWidth, RoadHalfWidth, from, to, RoadLevel);
							bool startsAtCrossing = from > -RoadReach;
							bool endsAtCrossing = to < RoadReach;
							float curbFrom = startsAtCrossing ? from + 2.5f : from;
							float curbTo = endsAtCrossing ? to - 2.5f : to;

							foreach (float side in new[] { -1f, 1f })
							{
								Flat(sketch, _paving, side * RoadHalfWidth, side * SidewalkEdge, from, to, PathLevel);
								sketch.Box(curb, new Vector3(side * (RoadHalfWidth + 0.02f), 0.06f, (curbFrom + curbTo) * 0.5f), new Vector3(0.2f, 0.13f, curbTo - curbFrom));
							}

							for (float dash = curbFrom + 3f; dash < curbTo - 3f; dash += 4f)
							{
								Flat(sketch, marking, -0.07f, 0.07f, dash, dash + 1.8f, MarkingLevel);
							}

							if (startsAtCrossing)
							{
								Crosswalk(sketch, marking, from + 1.25f);
								Flat(sketch, marking, 0.2f, RoadHalfWidth - 0.2f, from + 2.9f, from + 3.25f, MarkingLevel);
								sketch.Box(drain, new Vector3(RoadHalfWidth - 0.35f, RoadLevel + 0.004f, from + 5f), new Vector3(0.4f, 0.02f, 0.8f));
							}

							if (endsAtCrossing)
							{
								Crosswalk(sketch, marking, to - 1.25f);
								Flat(sketch, marking, 0.2f - RoadHalfWidth, -0.2f, to - 3.25f, to - 2.9f, MarkingLevel);
							}
						}

						if (northSouth)
						{
							foreach (float crossing in RoadCenters)
							{
								Flat(sketch, asphalt, -RoadHalfWidth, RoadHalfWidth, crossing - RoadHalfWidth, crossing + RoadHalfWidth, RoadLevel);
							}
						}

						foreach (float edge in new[] { breaks[0] + 2f, breaks[3] - 2f })
						{
							Crosswalk(sketch, marking, edge);
						}

						PlantStreet(fittings, northSouth);
					}
				}

				_props.Part(streets, "Surface", "Streets", sketch);
			}

			private void PlantStreet(Transform street, bool northSouth)
			{
				string[] kinds = { "TreeFresh", "TreeDeep", "TreeFresh", "TreeBlossom" };
				int planted = 0;

				for (float along = -CityEdge + 8f; along < CityEdge - 6f; along += 6f)
				{
					bool lamp = planted % 4 == 3;
					planted++;

					foreach (float side in new[] { -1f, 1f })
					{
						Vector3 position = street.TransformPoint(new Vector3(side * (lamp ? 6.3f : VergeCenter), 0f, along));

						if (RoadCenters.Any(center => Mathf.Abs(along - center) < 9f) || BlocksEntrance(position, lamp ? 1.6f : 5f))
						{
							continue;
						}

						if (lamp)
						{
							Place("StreetLamp", street, position, 0f, 1f);
						}
						else if (planted % 2 == 1)
						{
							Place(kinds[Pick(position, kinds.Length)], street, position, Spin(position), 0.95f + Fraction(position, 5) * 0.25f);
						}
					}
				}
			}

			private bool BlocksEntrance(Vector3 position, float clearance)
			{
				foreach (LayoutLot lot in _layout.lots)
				{
					foreach (LayoutEntrance entry in lot.entrances)
					{
						LayoutRectangle corridor = entry.Corridor(lot.bounds);

						if (position.x > corridor.minX - clearance && position.x < corridor.maxX + clearance
							&& position.z > corridor.minZ - clearance && position.z < corridor.maxZ + clearance)
						{
							return true;
						}
					}
				}

				return false;
			}

			private void ComposePerimeter()
			{
				Transform perimeter = Group(_root, "Perimeter");
				MeshSketch sketch = new MeshSketch();
				string[] trees = { "TreeDeep", "TreeFresh", "Pine", "TreeTall", "PineWide", "TreeLime" };

				for (int side = 0; side < 4; side++)
				{
					Quaternion heading = Quaternion.Euler(0f, side * 90f, 0f);
					sketch.Space = Matrix4x4.Rotate(heading);
					List<(float from, float to)> stretches = new List<(float from, float to)>
					{
						(-CityEdge, RoadCenters[0] - SidewalkEdge),
						(RoadCenters[0] + SidewalkEdge, RoadCenters[1] - SidewalkEdge),
						(RoadCenters[1] + SidewalkEdge, CityEdge)
					};

					foreach ((float from, float to) in stretches)
					{
						Flat(sketch, _walk, from + 1f, to - (to >= CityEdge ? 3f : 0f), CityEdge - 3f, CityEdge - 1f, PathLevel);
						sketch.Box(_hedge, new Vector3((from + to) * 0.5f, 0.6f, CityEdge + 0.1f), new Vector3(to - from, 1.2f, 0.9f));
					}

					foreach (float road in RoadCenters)
					{
						for (int post = -4; post <= 4; post++)
						{
							Vector3 position = heading * new Vector3(road + post * 1.4f, 0f, CityEdge);
							Place("Bollard", perimeter, position, 0f, 1f);
						}
					}

					for (float along = -CityEdge; along < CityEdge; along += 7.5f)
					{
						Vector3 position = heading * new Vector3(along + Fraction(new Vector3(along, 0f, side), 3) * 4f, 0f, CityEdge + 4f + Fraction(new Vector3(along, 0f, side), 7) * 5f);

						if (Mathf.Min(DistanceToRoad(position.x), DistanceToRoad(position.z)) > 11f)
						{
							Place(trees[Pick(position, trees.Length)], perimeter, position, Spin(position), 1.1f + Fraction(position, 5) * 0.5f);
						}
					}
				}

				_props.Part(perimeter, "Border", "Perimeter", sketch);
			}

			private void ComposeOutskirts()
			{
				Transform outskirts = Group(_root, "Outskirts");
				string[] houses = { "Neighbor_1", "House_h08", "Neighbor_2", "Neighbor_3", "House_h03", "Neighbor_1", "House_h11", "Neighbor_2" };
				int next = 0;

				for (int direction = 0; direction < 4; direction++)
				{
					Quaternion heading = Quaternion.Euler(0f, direction * 90f, 0f);

					foreach (float road in RoadCenters)
					{
						foreach (float side in new[] { -1f, 1f })
						{
							for (int plot = 0; plot < 5; plot++)
							{
								Vector3 position = heading * new Vector3(road + side * 14f, 0f, 142f + plot * 25f);
								Quaternion rotation = heading * Quaternion.Euler(0f, side * 90f, 0f);
								GameObject house = Place(houses[next % houses.Length], outskirts, position, 0f, 1f);
								house.transform.rotation = rotation;
								StripBlockers(house);
								next += 3;
								Vector3 beside = position + heading * new Vector3(side * 2f, 0f, 11f);
								StripBlockers(Place(next % 2 == 0 ? "TreeFresh" : "TreeDeep", outskirts, beside, Spin(beside), 1.2f));
							}
						}
					}
				}

				System.Random random = new System.Random(4127);
				int planted = 0;

				while (planted < 620)
				{
					Vector3 position = new Vector3((float)random.NextDouble() * 760f - 380f, 0f, (float)random.NextDouble() * 760f - 380f);
					float distance = Mathf.Max(Mathf.Abs(position.x), Mathf.Abs(position.z));
					float road = Mathf.Min(DistanceToRoad(position.x), DistanceToRoad(position.z));
					float density = Mathf.PerlinNoise(position.x * 0.02f + 7f, position.z * 0.02f + 7f);

					if (distance < 130f || road < 30f || density < 0.42f)
					{
						continue;
					}

					position.y = HillHeight(position.x, position.z) - 0.1f;
					string kind = distance > 165f ? "DistantTree" : planted % 3 == 0 ? "PineWide" : "TreeDeep";
					StripBlockers(Place(kind, outskirts, position, Spin(position), 1.1f + (float)random.NextDouble() * 0.9f));
					planted++;
				}
			}

			private void ComposeLot(LayoutLot lot, int index, Transform parent)
			{
				LayoutEntrance frontage = lot.entrances[0];
				Vector3 outward = Outward(frontage.side);
				Quaternion rotation = Quaternion.LookRotation(-outward);
				Vector3 center = new Vector3((lot.bounds.minX + lot.bounds.maxX) * 0.5f, 0f, (lot.bounds.minZ + lot.bounds.maxZ) * 0.5f);
				bool alongX = frontage.side == "n" || frontage.side == "s";
				float width = alongX ? lot.bounds.maxX - lot.bounds.minX : lot.bounds.maxZ - lot.bounds.minZ;
				float depth = alongX ? lot.bounds.maxZ - lot.bounds.minZ : lot.bounds.maxX - lot.bounds.minX;
				Transform root = Group(parent, lot.id);
				root.SetPositionAndRotation(center + outward * (depth * 0.5f), rotation);
				MeshSketch ground = new MeshSketch();
				_lotHoles.Clear();
				Rect yard = Rect.MinMaxRect(-width * 0.5f, 0f, width * 0.5f, depth);

				if (lot.kind == "park")
				{
					root.SetPositionAndRotation(center, Quaternion.identity);
					yard.y -= depth * 0.5f;
					ComposePark(root, ground, width);
				}
				else
				{
					if (lot.kind == "garden")
					{
						ComposeGarden(root, ground, width, depth, LocalAlong(root, lot, frontage));
					}
					else
					{
						ComposeBuildingLot(lot, index, root, ground, width, depth);
					}
				}

				Pierced(ground, _yard, yard, LawnLevel, _lotHoles);
				_props.Part(root, "Ground", "Lot_" + lot.id, ground);
			}

			private void ComposeBuildingLot(LayoutLot lot, int index, Transform root, MeshSketch ground, float width, float depth)
			{
				List<float> doors = lot.entrances.Select(entry => LocalAlong(root, lot, entry)).ToList();
				float house = doors.Average();

				TownHouseDesign design = Designs.FirstOrDefault(candidate => candidate.Name == "House_" + lot.id);
				bool isBuiltByPlayer = design != null && design.Furnished;

				foreach (float door in doors)
				{
					Flat(ground, _walk, door - 1f, door + 1f, -2f, isBuiltByPlayer ? HouseSetback + HomeInteriorLayout.PlanArea.yMin : HouseSetback, PathLevel);
				}

				if (design == null)
				{
					GameObject shop = Place("Shop_" + lot.id, root, root.TransformPoint(new Vector3(house, 0f, HouseSetback)), 0f, 1f);
					shop.transform.localRotation = Quaternion.identity;
					ComposeShopYard(lot, root, ground, width, depth, house);

					return;
				}

				GameObject home = Place(design.Name, root, root.TransformPoint(new Vector3(house, 0f, HouseSetback)), 0f, 1f);
				home.transform.localRotation = Quaternion.identity;

				if (design.Furnished)
				{
					string idPrefix = _layout.cityId + "." + lot.id + ".";
					HomeBuilding building = home.GetComponent<HomeBuilding>();
					building.Assign(idPrefix + lot.dwellings.Single().id);
					PrefabUtility.RecordPrefabInstancePropertyModifications(building);
					HomeInteriorBuilder.Furnish(home.transform, idPrefix);
				}

				if (isBuiltByPlayer)
				{
					Rect plan = HomeInteriorLayout.PlanArea;
					plan.position += new Vector2(house, HouseSetback);
					Dig(root, plan);
					FurnishPlayerYard(design, index, root, ground, width, depth, house, doors);

					return;
				}

				ComposeHomeYard(design, index, root, ground, width, depth, house, doors);
			}

			private void FurnishPlayerYard(TownHouseDesign design, int index, Transform root, MeshSketch ground, float width, float depth, float house, List<float> doors)
			{
				float half = width * 0.5f;
				float patio = HouseSetback + design.Depth + 3f;
				Local("Mailbox", root, doors[0] + 1.6f, -0.6f, 180f, 1f);
				Local("Bins", root, house + design.Width * 0.5f + 1.2f, HouseSetback + 1.6f, 90f, 1f);
				FlowerBorder(root, ground, house, HouseSetback - 0.65f, design.Width, doors, index);
				SideBorder(root, ground, house - design.Width * 0.5f - 0.75f, HouseSetback + 0.6f, design.Depth - 1.2f, index);
				Local("PatioRed", root, house, patio, 0f, 1f);
				Local("Grill", root, house + 1.9f, patio - 2f, 180f, 1f);
				Local("RaisedBed", root, -half + 4.4f, patio + 7.5f, 0f, 1f);
				Local("RaisedBed", root, -half + 4.4f, patio + 10.9f, 0f, 1f);
				Local("Bench", root, half - 4f, patio + 7.5f, -90f, 1f);
				ScatterGrass(root, half - 0.9f, depth - 1f, index, 46);
			}

			private void ComposeHomeYard(TownHouseDesign design, int index, Transform root, MeshSketch ground, float width, float depth, float house, List<float> doors)
			{
				float half = width * 0.5f;
				string frontFence = index % 3 == 0 ? "PicketFence" : index % 3 == 1 ? "HedgeSegment" : null;

				if (frontFence != null)
				{
					FenceRow(root, frontFence, new Vector3(-half + 0.4f, 0f, 0.4f), new Vector3(half - 0.4f, 0f, 0.4f), doors);
				}

				string backFence = index % 2 == 0 ? "BoardFence" : "HedgeSegment";
				FenceRow(root, backFence, new Vector3(-half + 0.4f, 0f, HouseSetback + 3f), new Vector3(-half + 0.4f, 0f, depth - 0.4f), null);
				FenceRow(root, backFence, new Vector3(half - 0.4f, 0f, HouseSetback + 3f), new Vector3(half - 0.4f, 0f, depth - 0.4f), null);
				FenceRow(root, backFence, new Vector3(-half + 0.4f, 0f, depth - 0.4f), new Vector3(half - 0.4f, 0f, depth - 0.4f), null);

				if (frontFence != null)
				{
					FenceRow(root, frontFence, new Vector3(-half + 0.4f, 0f, 0.4f), new Vector3(-half + 0.4f, 0f, HouseSetback + 3f), null);
					FenceRow(root, frontFence, new Vector3(half - 0.4f, 0f, 0.4f), new Vector3(half - 0.4f, 0f, HouseSetback + 3f), null);
				}

				Local("Mailbox", root, doors[0] + 1.6f, -0.6f, 180f, 1f);
				Local("Bins", root, house + design.Width * 0.5f + 1.2f, HouseSetback + 1.6f, 90f, 1f);
				float porch = design.Porch == TownPorchStyle.Veranda ? TownBuildingModels.PorchDepth : 0f;
				FlowerBorder(root, ground, house, HouseSetback - porch - 0.65f, design.Width, doors, index);
				SideBorder(root, ground, house - design.Width * 0.5f - 0.75f, HouseSetback + 0.6f, design.Depth - 1.2f, index);
				string[] frontTrees = { "TreeFresh", "TreeBlossom", "TreeDeep", "TreeLime" };
				Local(frontTrees[index % frontTrees.Length], root, -half + 3.4f, 3.6f, index * 47f, 1.05f);

				if (design.Width < 9f)
				{
					Local(frontTrees[(index + 2) % frontTrees.Length], root, half - 3.2f, 3.4f, index * 83f, 0.92f);
				}

				for (int shrub = 0; shrub < 9; shrub++)
				{
					string kind = (shrub + index) % 3 == 0 ? "BushFlowers" : (shrub + index) % 3 == 1 ? "Bush" : "BushFresh";
					float along = Mathf.Lerp(-half + 5.5f, half - 9f, shrub / 8f);
					Local(kind, root, along, depth - 1.5f, shrub * 77f, 0.7f + shrub % 3 * 0.18f);
				}

				for (int stone = 0; stone < 6; stone++)
				{
					float along = HouseSetback + 1.2f + stone * (design.Depth + 0.6f) / 5f;
					Flat(ground, _walk, house + design.Width * 0.5f + 2.4f, house + design.Width * 0.5f + 3.2f, along, along + 0.8f, PathLevel);
				}

				Local("BushFlowers", root, half - 1.7f, HouseSetback + 1.5f, 30f, 0.8f);
				Local("BushFresh", root, half - 1.7f, HouseSetback + 3.1f, 110f, 0.95f);
				Local("Bush", root, -half + 1.7f, HouseSetback + 2f, 200f, 0.85f);
				Local("BushFlowers", root, -half + 1.8f, HouseSetback + 3.7f, 260f, 0.75f);
				Local("TreeDeep", root, -half + 3.5f, depth - 4f, index * 31f, 1.45f);
				Local(index % 2 == 0 ? "TreeTall" : "TreeFresh", root, half - 3.6f, depth - 4.4f, index * 71f, 1.3f);
				Local("Pine", root, half - 7.6f, depth - 3f, index * 59f, 1.05f);
				float patio = HouseSetback + design.Depth + 3f;
				Flat(ground, _paving, house - 2.6f, house + 2.6f, patio - 2.8f, patio + 2.4f, PathLevel);
				string[] patios = { "PatioRed", "PatioTeal", "PatioYellow" };
				Local(patios[index % patios.Length], root, house, patio, index * 20f, 1f);
				Local("Grill", root, house + 1.9f, patio - 2f, 180f, 1f);
				float yard = Mathf.Min(depth - 10f, patio + 7.5f);

				switch (index % 4)
				{
					case 0:
						Local("RaisedBed", root, -half + 4.4f, yard, 0f, 1f);
						Local("RaisedBed", root, -half + 4.4f, yard + 3.4f, 0f, 1f);
						Local("Bench", root, half - 4f, yard, -90f, 1f);
						break;
					case 1:
						Pergola(root, ground, half - 6f, yard + 1f);
						Local("RaisedBed", root, -half + 5f, yard + 1.5f, 90f, 1f);
						break;
					default:
						Pool(root, ground, 0f, yard + 1.6f, 8f, 4.2f, index);
						Local("Lounger", root, -5.6f, yard + 0.6f, -90f, 1f);
						Local("Lounger", root, -5.6f, yard + 2.4f, -90f, 1f);
						break;
				}

				if (depth > 45f)
				{
					Pergola(root, ground, -half + 7f, depth - 14f);
					Local("RaisedBed", root, 2f, depth - 12f, 0f, 1f);
					Local("RaisedBed", root, 6.5f, depth - 12f, 0f, 1f);
					Local("TreeBlossom", root, 0f, depth - 6f, 20f, 1.3f);
					Local("TreeLime", root, half - 5f, depth - 17f, 70f, 1.3f);
					Local("TreeFresh", root, -half + 5f, depth - 22f, 170f, 1.35f);
				}

				ScatterGrass(root, half - 0.9f, depth - 1f, index, 46);
			}

			private void ComposeShopYard(LayoutLot lot, Transform root, MeshSketch ground, float width, float depth, float house)
			{
				float half = width * 0.5f;
				Flat(ground, _paving, -half + 1f, house - 1f, 0f, HouseSetback, PathLevel);
				Flat(ground, _paving, house + 1f, half - 1f, 0f, HouseSetback, PathLevel);
				Local("Planter", root, house - 1.9f, HouseSetback - 2.4f, 90f, 1f);
				Local("Planter", root, house + 1.9f, HouseSetback - 2.4f, 90f, 1f);
				Local("TreeFresh", root, -half + 2.4f, 2f, 20f, 0.95f);
				Local("TreeFresh", root, half - 2.4f, 2f, 140f, 0.95f);
				Local("Bench", root, house - 4.6f, 1.2f, 180f, 1f);
				Local("Bins", root, half - 3f, HouseSetback + 7f, 90f, 1f);

				if (lot.kind == "cafe" || lot.id == "cafe")
				{
					Flat(ground, _materials.Planks(0xB98E68), -half + 1f, house - 6.6f, HouseSetback, HouseSetback + 9f, PathLevel);
					Local("PatioTeal", root, -half + 4f, HouseSetback + 2f, 15f, 1f);
					Local("PatioYellow", root, -half + 4f, HouseSetback + 6f, 35f, 1f);
					Local("PatioTeal", root, house + 4.6f, 2.6f, 0f, 1f);
					FenceRow(root, "HedgeSegment", new Vector3(-half + 0.6f, 0f, 0.5f), new Vector3(-half + 0.6f, 0f, HouseSetback + 10f), null);
				}
				else if (lot.id == "market")
				{
					GameObject groceryStand = Local("MarketStand", root, house - 3.4f, HouseSetback - 1.1f, 0f, 1f);
					ConfigureGroceryPoint(groceryStand);
					Local("MarketStand", root, house + 3.4f, HouseSetback - 1.1f, 0f, 1f);
					Local("NoticeBoard", root, half - 4.5f, 3.6f, 0f, 1f);
				}
				else
				{
					Local("Planter", root, house - 4.4f, HouseSetback - 3.2f, 0f, 1f);
					Local("Planter", root, house + 4.4f, HouseSetback - 3.2f, 0f, 1f);
				}

				FenceRow(root, "HedgeSegment", new Vector3(-half + 0.6f, 0f, depth - 0.6f), new Vector3(half - 0.6f, 0f, depth - 0.6f), null);
				FenceRow(root, "HedgeSegment", new Vector3(half - 0.6f, 0f, HouseSetback + 10f), new Vector3(half - 0.6f, 0f, depth - 0.6f), null);
				FenceRow(root, "HedgeSegment", new Vector3(-half + 0.6f, 0f, HouseSetback + 10f), new Vector3(-half + 0.6f, 0f, depth - 0.6f), null);
				float court = HouseSetback + 14f;
				Flat(ground, _paving, -5f, 5f, court - 3f, court + 4f, PathLevel);
				Local("PicnicTable", root, -2.4f, court, 0f, 1f);
				Local("PicnicTable", root, 2.4f, court + 1.4f, 0f, 1f);
				string[] kinds = { "TreeDeep", "TreeFresh", "TreeLime", "TreeTall", "TreeBlossom" };

				for (float back = court + 7f; back < depth - 3f; back += 6.5f)
				{
					foreach (float side in new[] { -0.72f, -0.05f, 0.68f })
					{
						Vector3 spot = root.TransformPoint(new Vector3(side * half, 0f, back));
						Local(kinds[Pick(spot, kinds.Length)], root, side * half + Fraction(spot, 3) * 2f, back, Spin(spot), 1.1f + Fraction(spot, 5) * 0.4f);
					}
				}

				ScatterGrass(root, half - 1f, depth - 1f, Pick(root.position, 90), 36, court + 5f);
			}

			private static void ConfigureGroceryPoint(GameObject stand)
			{
				ActionDefinitionAsset buyFood = AssetDatabase.LoadAssetAtPath<ActionDefinitionAsset>(BuyFoodActionAssetPath);

				if (buyFood == null)
				{
					throw new InvalidOperationException("Missing buy_food action asset at " + BuyFoodActionAssetPath + ".");
				}

				Transform approach = new GameObject("GroceryApproach").transform;
				approach.SetParent(stand.transform, false);
				approach.localPosition = new Vector3(0f, 0f, -1.5f);
				Transform anchor = new GameObject("GroceryPerformAnchor").transform;
				anchor.SetParent(stand.transform, false);
				anchor.localPosition = new Vector3(0f, 0f, -0.75f);
				InteractionPoint point = stand.GetComponent<InteractionPoint>();

				if (point == null)
				{
					point = stand.AddComponent<InteractionPoint>();
				}

				point.Configure(KitchenMenu.GroceryCounterTargetId, "counter_basic", KitchenMenu.GroceryCounterSlotId, approach, anchor, new[] { buyFood });
			}

			private void ComposePark(Transform root, MeshSketch ground, float size)
			{
				const float ringInner = 12.4f;
				const float ringOuter = 15f;
				float half = size * 0.5f;
				ground.Disc(_walk, new Vector3(0f, PathLevel, 0f), 0f, 7f, 48);
				ground.Disc(_walk, new Vector3(0f, PathLevel, 0f), ringInner, ringOuter, 64);
				ground.Disc(_materials.Plain(0xC9B492), new Vector3(0f, PathLevel + 0.004f, 0f), 6.5f, 6.8f, 48);
				ground.Cylinder(_materials.Brick(0xB7ADA0), Vector3.zero, 2.3f, 2.3f, 0.45f, 24);
				ground.Disc(_materials.Hedge(0x7DB653), new Vector3(0f, 0.47f, 0f), 0f, 2.1f, 24);
				Transform shade = Place("TreeGrand", root, root.position, 40f, 0.62f).transform;
				shade.localPosition = new Vector3(0f, 0.3f, 0f);
				Obstacle(root, "Tree planter", Vector3.zero, new Vector3(4.2f, 2f, 4.2f), 45f);

				for (int arm = 0; arm < 4; arm++)
				{
					Quaternion heading = Quaternion.Euler(0f, arm * 90f, 0f);
					ground.Space = Matrix4x4.Rotate(heading);
					Flat(ground, _walk, -1.5f, 1.5f, 6.8f, ringInner + 0.1f, PathLevel - 0.004f);
					Flat(ground, _walk, -1.5f, 1.5f, ringOuter - 0.1f, half + 4f, PathLevel - 0.004f);
					ground.Space = Matrix4x4.identity;

					foreach (float side in new[] { -1f, 1f })
					{
						for (int step = 0; step < 4; step++)
						{
							Vector3 border = heading * new Vector3(side * 2.2f, 0f, 17.5f + step * 4f);
							Local(step % 2 == 0 ? "FlowersPink" : "FlowersYellow", root, border.x, border.z, step * 60f, 0.42f);
							Local("GroundViolet", root, border.x + 0.7f, border.z + 0.6f, step * 40f, 0.8f);
						}

						Vector3 lamp = heading * new Vector3(side * 2.3f, 0f, 16.2f);
						Local("StreetLamp", root, lamp.x, lamp.z, 0f, 0.9f);
						Vector3 corner = heading * new Vector3(side * 17.5f, 0f, half - 0.6f);
						Vector3 reach = heading * new Vector3(side * 14f, 0f, 0f);
						FenceRow(root, "HedgeSegment", corner - reach, corner + reach, null);
					}

					Quaternion diagonal = Quaternion.Euler(0f, arm * 90f + 45f, 0f);

					foreach (float turn in new[] { -14f, 14f })
					{
						Quaternion facing = diagonal * Quaternion.Euler(0f, turn, 0f);
						Vector3 bench = facing * new Vector3(0f, 0f, ringInner - 0.7f);
						Local("Bench", root, bench.x, bench.z, facing.eulerAngles.y + 180f, 1f);
						Vector3 inner = facing * new Vector3(0f, 0f, 8.2f);
						Bed(root, ground, inner, facing.eulerAngles.y, 2.6f, arm);
					}
				}

				Pond(root, ground, new Vector3(22f, 0f, 21f));
				Local("Gazebo", root, -21f, -20f, 45f, 1f);
				Local("NoticeBoard", root, 4.5f, -31f, 180f, 1f);
				Local("PicnicTable", root, 19f, -18f, 20f, 1f);
				Local("PicnicTable", root, 24f, -21f, -35f, 1f);
				Local("PicnicTable", root, 18f, -24f, 70f, 1f);
				Pergola(root, ground, -21f, 21f);
				Local("Bench", root, -21f, 21.9f, 0f, 1f);
				string[] kinds = { "TreeFresh", "TreeDeep", "TreeLime", "TreeBlossom", "TreeTall" };
				System.Random random = new System.Random(911);
				List<Vector3> placed = new List<Vector3> { new Vector3(22f, 0f, 21f), new Vector3(-21f, 0f, -20f), new Vector3(-21f, 0f, 21f), new Vector3(20f, 0f, -21f) };
				int landmarks = placed.Count;

				for (int attempt = 0; attempt < 900 && placed.Count < landmarks + 34; attempt++)
				{
					Vector3 spot = new Vector3((float)random.NextDouble() * 62f - 31f, 0f, (float)random.NextDouble() * 62f - 31f);
					bool crowded = placed.Where((other, order) => (other - spot).magnitude < (order < landmarks ? 9.5f : 4.6f)).Any();

					if (crowded || spot.magnitude < ringOuter + 2.2f || Mathf.Abs(spot.x) < 4.5f || Mathf.Abs(spot.z) < 4.5f)
					{
						continue;
					}

					placed.Add(spot);
					Local(kinds[random.Next(kinds.Length)], root, spot.x, spot.z, random.Next(360), 1f + (float)random.NextDouble() * 0.5f);

					if (placed.Count % 2 == 0)
					{
						Local(placed.Count % 4 == 0 ? "BushFlowers" : "BushFresh", root, spot.x + 1.5f, spot.z + 1.1f, random.Next(360), 0.8f);
					}
				}

				for (int tuft = 0; tuft < 150; tuft++)
				{
					Vector3 spot = new Vector3((float)random.NextDouble() * 64f - 32f, 0f, (float)random.NextDouble() * 64f - 32f);

					if (spot.magnitude > ringOuter + 0.6f && Mathf.Abs(spot.x) > 2f && Mathf.Abs(spot.z) > 2f && (spot - placed[0]).magnitude > 8f)
					{
						Local("GrassTuft", root, spot.x, spot.z, random.Next(360), 0.3f + (float)random.NextDouble() * 0.2f);
					}
				}
			}

			private void ComposeGarden(Transform root, MeshSketch ground, float width, float depth, float door)
			{
				float half = width * 0.5f;
				float middle = depth * 0.5f;
				Flat(ground, _walk, door - 1f, door + 1f, -2f, middle - 4f, PathLevel);
				Flat(ground, _walk, -4f, 4f, middle - 4f, middle + 4f, PathLevel);
				Flat(ground, _walk, -half + 3f, -4f, middle - 0.7f, middle + 0.7f, PathLevel);
				Flat(ground, _walk, 4f, half - 3f, middle - 0.7f, middle + 0.7f, PathLevel);
				Local("PatioYellow", root, -2.2f, middle + 2f, 0f, 1f);
				Local("Bench", root, 2.6f, middle + 3.3f, 0f, 1f);
				Local("Bench", root, 3.4f, middle - 1.9f, 90f, 1f);
				Local("Greenhouse", root, 0f, depth - 6f, 0f, 1.2f);

				foreach (float side in new[] { -1f, 1f })
				{
					foreach (float row in new[] { -10f, -6.6f, -3.2f, 3.2f, 6.6f })
					{
						Local("RaisedBed", root, side * 8f, middle + row, 0f, 1f);
					}

					Local("TreeBlossom", root, side * (half - 3f), depth - 5f, side * 40f, 1.15f);
					Local("TreeLime", root, side * (half - 3f), 3.6f, side * 90f, 1f);
					FenceRow(root, "PicketFence", new Vector3(side * (half - 0.4f), 0f, 0.4f), new Vector3(side * (half - 0.4f), 0f, depth - 0.4f), null);
				}

				FenceRow(root, "PicketFence", new Vector3(-half + 0.4f, 0f, 0.4f), new Vector3(half - 0.4f, 0f, 0.4f), new List<float> { door });
				FenceRow(root, "PicketFence", new Vector3(-half + 0.4f, 0f, depth - 0.4f), new Vector3(half - 0.4f, 0f, depth - 0.4f), null);
				Local("NoticeBoard", root, door + 3f, 2.4f, 0f, 1f);
				FlowerBorder(root, ground, 0f, 1.3f, width - 9f, new List<float> { door, door + 3f }, 5);
				ScatterGrass(root, half - 1f, depth - 1f, 77, 40);
			}

			private void FenceRow(Transform root, string panel, Vector3 from, Vector3 to, List<float> gates)
			{
				Vector3 span = to - from;
				int count = Mathf.Max(1, Mathf.RoundToInt(span.magnitude / TownPropLibrary.FencePanelLength));
				Vector3 step = span / count;
				float angle = Mathf.Atan2(-step.z, step.x) * Mathf.Rad2Deg;

				for (int index = 0; index < count; index++)
				{
					Vector3 center = from + step * (index + 0.5f);

					if (gates != null && gates.Any(gate => Mathf.Abs(gate - center.x) < 1.95f))
					{
						continue;
					}

					GameObject instance = Local(panel, root, center.x, center.z, angle, 1f);
					instance.transform.localScale = new Vector3(step.magnitude / TownPropLibrary.FencePanelLength, 1f, 1f);
				}
			}

			private void FlowerBorder(Transform root, MeshSketch ground, float center, float line, float width, List<float> doors, int seed)
			{
				int count = Mathf.FloorToInt(width / 0.95f);

				for (int index = 0; index < count; index++)
				{
					float x = center + ((index + 0.5f) / count - 0.5f) * width;

					if (doors.Any(door => Mathf.Abs(door - x) < 1.95f))
					{
						continue;
					}

					Soil(root, ground, x, line, width / count + 0.01f, 0.95f);
					int kind = (index * 3 + seed) % 5;
					string plant = kind == 0 ? "Bush" : kind == 1 ? "FlowersPink" : kind == 2 ? "BushFlowers" : kind == 3 ? "FlowersYellow" : "GroundViolet";
					Local(plant, root, x, line, index * 77f, kind == 0 || kind == 2 ? 0.5f : kind == 4 ? 0.8f : 0.4f);
				}
			}

			private void Soil(Transform root, MeshSketch ground, float x, float z, float width, float depth)
			{
				if (root.GetComponentInChildren<HomeBuilding>() == null)
				{
					ground.Box(_soil, new Vector3(x, 0.035f, z), new Vector3(width, 0.07f, depth));

					return;
				}

				GameObject patch = Local("SoilPatch", root, x, z, 0f, 1f);
				patch.transform.localScale = new Vector3(width, 1f, depth);
			}

			private void SideBorder(Transform root, MeshSketch ground, float x, float from, float length, int seed)
			{
				int count = Mathf.CeilToInt((length - 0.5f) / 1.15f);

				for (int index = 0; index < count; index++)
				{
					float along = 0.5f + index * 1.15f;
					Soil(root, ground, x, from + (index + 0.5f) * length / count, 1f, length / count + 0.01f);
					Local((Mathf.RoundToInt(along) + seed) % 2 == 0 ? "BushFresh" : "BushFlowers", root, x, from + along, along * 90f, 0.56f);
				}
			}

			private void Bed(Transform root, MeshSketch ground, Vector3 center, float angle, float width, int seed)
			{
				Quaternion rotation = Quaternion.Euler(0f, angle, 0f);
				ground.Space = Matrix4x4.TRS(center, rotation, Vector3.one);
				ground.Box(_soil, new Vector3(0f, 0.04f, 0f), new Vector3(width, 0.08f, 1.1f));
				ground.Space = Matrix4x4.identity;

				for (int index = 0; index < 5; index++)
				{
					Vector3 spot = center + rotation * new Vector3((index / 4f - 0.5f) * (width - 0.4f), 0f, index % 2 == 0 ? 0.2f : -0.2f);
					Local((index + seed) % 2 == 0 ? "FlowersPink" : "FlowersYellow", root, spot.x, spot.z, index * 71f, 0.4f);
				}
			}

			private void Pool(Transform root, MeshSketch ground, float x, float z, float width, float length, int index)
			{
				const float coping = 0.45f;
				const float shallow = -1.05f;
				const float deep = -1.9f;
				Material rim = _materials.Plain(0xF1EBDD);
				Material tiles = _materials.PoolTiles(0xBDEBF2);
				Material steel = _materials.Plain(0xD5DADC, 0.8f);
				float left = x - width * 0.5f;
				float right = x + width * 0.5f;
				float near = z - length * 0.5f;
				float far = z + length * 0.5f;
				float slopeStart = left + width * 0.36f;
				float slopeEnd = left + width * 0.66f;
				Rect basin = Rect.MinMaxRect(left, near, right, far);
				Dig(root, basin);
				Pierced(ground, _paving, Rect.MinMaxRect(left - 1.6f, near - 1.2f, right + 1.2f, far + 1.2f), PathLevel, new List<Rect> { basin });
				ground.Face(tiles, Vector3.forward, new Vector3(left, 0f, near), new Vector3(right, 0f, near), new Vector3(right, deep, near), new Vector3(left, deep, near));
				ground.Face(tiles, Vector3.back, new Vector3(left, 0f, far), new Vector3(right, 0f, far), new Vector3(right, deep, far), new Vector3(left, deep, far));
				ground.Face(tiles, Vector3.right, new Vector3(left, 0f, near), new Vector3(left, 0f, far), new Vector3(left, deep, far), new Vector3(left, deep, near));
				ground.Face(tiles, Vector3.left, new Vector3(right, 0f, near), new Vector3(right, 0f, far), new Vector3(right, deep, far), new Vector3(right, deep, near));
				Flat(ground, tiles, left, slopeStart, near, far, shallow);
				ground.Face(tiles, Vector3.up, new Vector3(slopeStart, shallow, near), new Vector3(slopeStart, shallow, far), new Vector3(slopeEnd, deep, far), new Vector3(slopeEnd, deep, near));
				Flat(ground, tiles, slopeEnd, right, near, far, deep);

				for (int step = 0; step < 3; step++)
				{
					float top = -0.3f - step * 0.25f;
					ground.Box(tiles, new Vector3(left + 0.2f + step * 0.38f, (top + shallow) * 0.5f, z), new Vector3(0.4f, top - shallow, 2f));
				}

				foreach (float side in new[] { -1f, 1f })
				{
					ground.Box(rim, new Vector3(x, 0.05f, z + side * (length + coping) * 0.5f), new Vector3(width + coping * 2f, 0.1f, coping));
					ground.Box(rim, new Vector3(x + side * (width + coping) * 0.5f, 0.05f, z), new Vector3(coping, 0.1f, length));
					float rail = z + side * 0.28f;
					ground.Beam(steel, new Vector3(right - 0.12f, -1.2f, rail), new Vector3(right - 0.12f, 0.82f, rail), 0.05f, 0.05f);
					ground.Beam(steel, new Vector3(right - 0.14f, 0.82f, rail), new Vector3(right + 0.4f, 0.82f, rail), 0.05f, 0.05f);
					ground.Beam(steel, new Vector3(right + 0.38f, 0.08f, rail), new Vector3(right + 0.38f, 0.82f, rail), 0.05f, 0.05f);
				}

				for (int rung = 0; rung < 4; rung++)
				{
					ground.Box(steel, new Vector3(right - 0.12f, -0.25f - rung * 0.28f, z), new Vector3(0.09f, 0.04f, 0.56f));
				}

				MeshSketch water = new MeshSketch();
				Flat(water, _water, left, right, near, far, WaterLevel);
				WaterSurface(root, "Pool_" + index, water);
				Restrict(root, "Pool", new Vector3(x, 0f, z), new Vector3(width + 0.4f, 2f, length + 0.4f));
			}

			private void Pond(Transform root, MeshSketch ground, Vector3 center)
			{
				const int segments = 48;
				const float half = 8f;
				Material sand = _materials.Plain(0xCDBE9C, 0.05f);
				Material bed = _materials.Plain(0x6F8F78, 0.05f);
				float[] reaches = { 1f, 0.9f, 0.62f, 0.3f };
				float[] levels = { LawnLevel, -0.28f, -0.8f, -1.15f };
				Dig(root, Rect.MinMaxRect(center.x - half, center.z - half, center.x + half, center.z + half));

				for (int segment = 0; segment < segments; segment++)
				{
					Vector3 from = Direction(segment, segments);
					Vector3 to = Direction(segment + 1, segments);
					Vector3 shoreFrom = center + from * PondRadius(from);
					Vector3 shoreTo = center + to * PondRadius(to);
					Vector3 lift = Vector3.up * LawnLevel;
					ground.Face(_yard, Vector3.up, shoreFrom + lift, shoreTo + lift, center + SquareEdge(to, half) + lift, center + SquareEdge(from, half) + lift);

					for (int ring = 0; ring < reaches.Length - 1; ring++)
					{
						Vector3 outerFrom = center + from * (PondRadius(from) * reaches[ring]) + Vector3.up * levels[ring];
						Vector3 outerTo = center + to * (PondRadius(to) * reaches[ring]) + Vector3.up * levels[ring];
						Vector3 innerFrom = center + from * (PondRadius(from) * reaches[ring + 1]) + Vector3.up * levels[ring + 1];
						Vector3 innerTo = center + to * (PondRadius(to) * reaches[ring + 1]) + Vector3.up * levels[ring + 1];
						ground.Face(ring == 0 ? sand : bed, Vector3.up, outerFrom, outerTo, innerTo, innerFrom);
					}
				}

				float bottom = reaches[reaches.Length - 1];
				Vector3 depth = Vector3.up * levels[levels.Length - 1];
				MeshSketch water = new MeshSketch();

				for (int segment = 0; segment < segments; segment++)
				{
					Vector3 from = Direction(segment, segments) * PondRadius(Direction(segment, segments));
					Vector3 to = Direction(segment + 1, segments) * PondRadius(Direction(segment + 1, segments));
					ground.Face(bed, Vector3.up, center + depth, center + from * bottom + depth, center + to * bottom + depth);
					water.Face(_water, Vector3.up, center + Vector3.up * WaterLevel, center + from * 0.96f + Vector3.up * WaterLevel, center + to * 0.96f + Vector3.up * WaterLevel);
				}

				WaterSurface(root, "Pond", water);

				for (int index = 0; index < 17; index++)
				{
					Vector3 direction = Direction(index, 17);
					Vector3 spot = center + direction * (PondRadius(direction) + 0.35f);
					string kind = index % 4 == 0 ? "RockFlat" : index % 4 == 1 ? "GrassTuft" : index % 4 == 2 ? "Rock" : "GroundViolet";
					Local(kind, root, spot.x, spot.z, index * 67f, index % 2 == 0 ? 0.3f : 0.75f);
				}

				Restrict(root, "Pond", center, new Vector3(14.6f, 2f, 10.6f), 30f);
			}

			private static float PondRadius(Vector3 direction)
			{
				Vector3 local = Quaternion.Euler(0f, -30f, 0f) * direction;
				float x = local.x / 7f;
				float z = local.z / 5f;

				return 1f / Mathf.Sqrt(x * x + z * z);
			}

			private static Vector3 Direction(int index, int segments)
			{
				float angle = index * Mathf.PI * 2f / segments;

				return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
			}

			private static Vector3 SquareEdge(Vector3 direction, float half)
			{
				return direction * (half / Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.z)));
			}

			private void WaterSurface(Transform root, string name, MeshSketch sketch)
			{
				GameObject water = _props.Part(root, "Water", "Water_" + name, sketch);
				Mesh mesh = water.GetComponent<MeshFilter>().sharedMesh;
				mesh.RecalculateTangents();
				EditorUtility.SetDirty(mesh);
				water.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
			}

			private void Dig(Transform root, Rect hole)
			{
				_lotHoles.Add(hole);
				Vector3 first = root.TransformPoint(new Vector3(hole.xMin, 0f, hole.yMin));
				Vector3 second = root.TransformPoint(new Vector3(hole.xMax, 0f, hole.yMax));
				_townHoles.Add(Rect.MinMaxRect(Mathf.Min(first.x, second.x), Mathf.Min(first.z, second.z), Mathf.Max(first.x, second.x), Mathf.Max(first.z, second.z)));
			}

			private static void Pierced(MeshSketch sketch, Material material, Rect area, float level, List<Rect> holes)
			{
				List<float> columns = holes.SelectMany(hole => new[] { hole.xMin, hole.xMax }).Append(area.xMin).Append(area.xMax).Distinct().OrderBy(value => value).ToList();
				List<float> rows = holes.SelectMany(hole => new[] { hole.yMin, hole.yMax }).Append(area.yMin).Append(area.yMax).Distinct().OrderBy(value => value).ToList();

				for (int column = 0; column + 1 < columns.Count; column++)
				{
					for (int row = 0; row + 1 < rows.Count; row++)
					{
						Vector2 middle = new Vector2((columns[column] + columns[column + 1]) * 0.5f, (rows[row] + rows[row + 1]) * 0.5f);

						if (!holes.Any(hole => hole.Contains(middle)))
						{
							Flat(sketch, material, columns[column], columns[column + 1], rows[row], rows[row + 1], level);
						}
					}
				}
			}

			private void Pergola(Transform root, MeshSketch ground, float x, float z)
			{
				Flat(ground, _paving, x - 2.5f, x + 2.5f, z - 2f, z + 2f, PathLevel);
				Local("Pergola", root, x, z, 0f, 1f);
			}

			private void ScatterGrass(Transform root, float half, float depth, int seed, int count, float from = 0.8f)
			{
				System.Random random = new System.Random(seed * 131 + 17);

				for (int index = 0; index < count; index++)
				{
					bool nearFence = index % 3 != 0;
					float side = random.Next(2) == 0 ? -1f : 1f;
					float x = nearFence ? side * (half - (float)random.NextDouble() * 1.6f) : ((float)random.NextDouble() * 2f - 1f) * half;
					float z = nearFence ? from + (float)random.NextDouble() * (depth - from) : depth - (float)random.NextDouble() * 3f;
					Local("GrassTuft", root, x, z, random.Next(360), 0.26f + (float)random.NextDouble() * 0.2f);
				}
			}

			private GameObject Local(string prefab, Transform root, float x, float z, float angle, float scale)
			{
				GameObject instance = Place(prefab, root, root.TransformPoint(new Vector3(x, 0f, z)), 0f, scale);
				instance.transform.localRotation = Quaternion.Euler(0f, angle, 0f);

				return instance;
			}

			private GameObject Place(string prefab, Transform parent, Vector3 position, float angle, float scale)
			{
				GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(_props[prefab], parent);
				instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, angle, 0f));
				instance.transform.localScale = Vector3.one * scale;

				return instance;
			}

			private static void StripBlockers(GameObject instance)
			{
				foreach (Collider collider in instance.GetComponentsInChildren<Collider>())
				{
					collider.enabled = false;
				}
			}

			private static void Obstacle(Transform parent, string name, Vector3 position, Vector3 size, float angle)
			{
				Transform holder = Group(parent, name);
				holder.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, angle, 0f));
				BoxCollider box = holder.gameObject.AddComponent<BoxCollider>();
				box.center = Vector3.up * (size.y * 0.5f);
				box.size = size;
			}

			private static void Restrict(Transform parent, string name, Vector3 position, Vector3 size, float angle = 0f)
			{
				Transform holder = Group(parent, name + " exclusion");
				holder.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, angle, 0f));
				NavMeshModifierVolume volume = holder.gameObject.AddComponent<NavMeshModifierVolume>();
				volume.area = NavMesh.GetAreaFromName("Not Walkable");
				volume.size = size;
				volume.center = Vector3.zero;
			}

			private static void Flat(MeshSketch sketch, Material material, float x0, float x1, float z0, float z1, float level)
			{
				sketch.Face(material, Vector3.up, new Vector3(x0, level, z0), new Vector3(x0, level, z1), new Vector3(x1, level, z1), new Vector3(x1, level, z0));
			}

			private static void Crosswalk(MeshSketch sketch, Material marking, float center)
			{
				for (int stripe = -3; stripe <= 3; stripe++)
				{
					Flat(sketch, marking, stripe * 0.95f - 0.24f, stripe * 0.95f + 0.24f, center - 1f, center + 1f, MarkingLevel);
				}
			}

			private static float LocalAlong(Transform root, LayoutLot lot, LayoutEntrance entry)
			{
				Vector3 world = entry.side == "n" || entry.side == "s"
					? new Vector3(entry.center, 0f, entry.side == "n" ? lot.bounds.maxZ : lot.bounds.minZ)
					: new Vector3(entry.side == "e" ? lot.bounds.maxX : lot.bounds.minX, 0f, entry.center);

				return root.InverseTransformPoint(world).x;
			}

			private static Vector3 Outward(string side)
			{
				return side switch
				{
					"n" => Vector3.forward,
					"s" => Vector3.back,
					"e" => Vector3.right,
					"w" => Vector3.left,
					_ => throw new ArgumentException("Unknown entrance side.", nameof(side))
				};
			}

			private static float Fraction(Vector3 position, int salt)
			{
				unchecked
				{
					uint value = (uint)(Mathf.RoundToInt(position.x * 10f) * 374761393 + Mathf.RoundToInt(position.z * 10f) * 668265263 + salt * 1274126177);
					value = (value ^ (value >> 13)) * 1274126177u;
					value ^= value >> 16;

					return (value & 0xFFFF) / 65536f;
				}
			}

			private static int Pick(Vector3 position, int count)
			{
				return Mathf.FloorToInt(Fraction(position, 1) * count);
			}

			private static float Spin(Vector3 position)
			{
				return Fraction(position, 2) * 360f;
			}
		}
	}
}
