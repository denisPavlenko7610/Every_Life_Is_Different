using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LifeSim.Editor.Interaction;
using LifeSim.Infrastructure.Content;
using Unity.AI.Navigation;
using LifeSim.Presentation.Cameras;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LifeSim.Editor.World
{
	public static class WillowbrookGrayboxBuilder
	{
		public const string ScenePath = "Assets/_Project/Scenes/Willowbrook.unity";
		public const string ManifestPath = "Assets/_Project/Content/World/town_willowbrook.asset";
		public const string GeneratedRoot = "__GeneratedByWillowbrookGrayboxBuilder";
		private const string AssetFolder = "Assets/_Project/Content/World/WillowbrookGraybox";
		private const float GroundSize = 320f;
		private const float RoadEnd = 128f;
		private const float RoadHalfWidth = 3.5f;
		private const float FrontSetback = 6f;
		private const float DoorWidth = 1.2f;
		private const float DoorHeight = 2.2f;
		private const float WallHeight = 3f;
		private const float WallThickness = 0.18f;

		[MenuItem("LifeSim/World/Create Willowbrook Graybox")]
		public static void Create()
		{
			if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
			{
				EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath));

				return;
			}

			if (File.Exists(ScenePath) || EditorApplication.isPlayingOrWillChangePlaymode
				|| !PersonNavMeshAgentType.TryFindId(out int agentType))
			{
				throw new InvalidOperationException("Willowbrook creation needs Edit Mode, an unused scene path, and the existing Person agent.");
			}

			CityLayoutAsset manifest = AssetDatabase.LoadAssetAtPath<CityLayoutAsset>(ManifestPath);
			CityLayoutData layout = manifest != null ? manifest.ReadLayout() : throw new InvalidOperationException("Export the Willowbrook manifest first.");
			IReadOnlyList<string> errors = CityLayoutAuthoring.Validate(layout);

			if (errors.Count > 0)
			{
				throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
			}

			if (!AssetDatabase.IsValidFolder(AssetFolder))
			{
				AssetDatabase.CreateFolder("Assets/_Project/Content/World", "WillowbrookGraybox");
			}

			Scene previous = SceneManager.GetActiveScene();
			Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
			SceneManager.SetActiveScene(scene);

			try
			{
				Build(layout, agentType);
				EnsureSaved(EditorSceneManager.SaveScene(scene, ScenePath));
			}
			catch
			{
				EditorSceneManager.CloseScene(scene, true);
				SceneManager.SetActiveScene(previous);
				throw;
			}
		}

		private static void Build(CityLayoutData layout, int agentType)
		{
			Transform root = Group(null, GeneratedRoot);
			Transform environment = Group(root, "Environment");
			Transform locations = Group(root, "Locations");
			Material grass = MaterialOf("Grass", 0xA2AD89);
			Material lawn = MaterialOf("Lots", 0xBCC3A0);
			Material road = MaterialOf("Asphalt", 0x737D7E);
			Material path = MaterialOf("Paving", 0xD8CBB1);
			Material paint = MaterialOf("Crossings", 0xF3EFE0);
			Material housing = MaterialOf("Housing", 0xDBC4A4);
			Material civic = MaterialOf("Civic", 0xAEC2BF);
			Material roof = MaterialOf("Roofs", 0x697E7A);
			Material foliage = MaterialOf("Foliage", 0x7C936F);
			Material soil = MaterialOf("Garden", 0x9E856A);

			Box(environment, "Ground", new Vector3(0f, -0.25f, 0f), new Vector3(GroundSize, 0.5f, GroundSize), grass);
			Transform walkable = Rect(environment, "Active bounds", layout.bounds, 0f, null);
			BoxCollider groundCollider = walkable.gameObject.AddComponent<BoxCollider>();
			groundCollider.center = new Vector3(0f, -0.5f, 0f);

			BuildRoads(layout, Group(environment, "Streets"), road, path, paint);
			BuildPerimeter(layout.bounds, Group(environment, "Perimeter"), path, roof);

			Dictionary<string, GameObject> volumes = new Dictionary<string, GameObject>
			{
				{ "a", VolumePrefab("A", 7f, 6f, false, housing, roof) },
				{ "b", VolumePrefab("B", 9f, 7f, false, housing, roof) },
				{ "c", VolumePrefab("C", 12f, 8f, false, housing, roof) },
				{ "d", VolumePrefab("D", 13f, 6f, true, housing, roof) }
			};
			GameObject publicVolume = VolumePrefab("Public", 12f, 9f, false, civic, roof);

			foreach (LayoutLot lot in layout.lots)
			{
				Transform lotRoot = Group(locations, layout.cityId + "." + lot.id);
				Rect(lotRoot, "Lot footprint", lot.bounds, 0.012f, lawn);

				if (volumes.TryGetValue(lot.kind, out GameObject prefab))
				{
					PlaceVolume(lot, lotRoot, prefab, path);
				}
				else if (lot.kind == "park" || lot.kind == "garden")
				{
					BuildOpenSpace(lot, lotRoot, path, foliage, soil);
				}
				else
				{
					PlaceVolume(lot, lotRoot, publicVolume, path);
				}
			}

			NavMeshSurface surface = root.gameObject.AddComponent<NavMeshSurface>();
			surface.agentTypeID = agentType;
			surface.collectObjects = CollectObjects.Children;
			surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
			surface.overrideVoxelSize = true;
			surface.voxelSize = 0.09f;
			string navPath = AssetFolder + "/Willowbrook_NavMesh.asset";

			if (AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath) != null || File.Exists(navPath))
			{
				throw new InvalidOperationException("Existing Willowbrook NavMesh asset requires reconciliation before creating the scene.");
			}

			surface.BuildNavMesh();

			if (surface.navMeshData == null)
			{
				throw new InvalidOperationException("Willowbrook bake did not produce navigation data.");
			}

			AssetDatabase.CreateAsset(surface.navMeshData, navPath);
			CreateReviewView(root);
			WillowbrookCameraSetup.Configure(root, layout.bounds);
			WillowbrookMapSetup.Configure(root);
		}

		private static void BuildRoads(CityLayoutData layout, Transform parent, Material asphalt, Material paving, Material markings)
		{
			foreach (LayoutRectangle road in layout.roads)
			{
				bool northSouth = road.maxZ - road.minZ > road.maxX - road.minX;
				float center = northSouth ? (road.minX + road.maxX) * 0.5f : (road.minZ + road.maxZ) * 0.5f;
				Quaternion heading = northSouth ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
				Transform street = Group(parent, (northSouth ? "X " : "Z ") + center);
				street.SetPositionAndRotation(northSouth ? new Vector3(center, 0f, 0f) : new Vector3(0f, 0f, center), heading);
				Tile(street, "Carriageway", 0f, 0f, 7f, RoadEnd * 2f, 0.022f, asphalt);
				List<float> intersections = layout.roads.Where(other => northSouth
					? other.maxX - other.minX > other.maxZ - other.minZ
					: other.maxZ - other.minZ > other.maxX - other.minX)
					.Select(other => northSouth ? (other.minZ + other.maxZ) * 0.5f : (other.minX + other.maxX) * 0.5f)
					.OrderBy(value => value).ToList();
				float start = -RoadEnd;
				float sidewalkStart = -RoadEnd;

				foreach (float crossing in intersections)
				{
					Sidewalks(street, sidewalkStart, crossing - RoadHalfWidth, paving);
					sidewalkStart = crossing + RoadHalfWidth;
					ExcludeAsphalt(street, start, crossing - 6f);
					ExcludeAsphalt(street, crossing - 3.5f, crossing + 3.5f);

					foreach (float crossingCenter in new[] { crossing - 4.75f, crossing + 4.75f })
					{
						for (int stripe = -3; stripe <= 3; stripe++)
						{
							Tile(street, "Crosswalk stripe", stripe, crossingCenter, 0.42f, 2f, 0.038f, markings);
						}
					}

					start = crossing + 6f;
				}

				Sidewalks(street, sidewalkStart, RoadEnd, paving);
				ExcludeAsphalt(street, start, RoadEnd);
			}
		}

		private static void Sidewalks(Transform street, float start, float end, Material paving)
		{
			Tile(street, "Sidewalk west", -4.75f, (start + end) * 0.5f, 2.5f, end - start, 0.026f, paving);
			Tile(street, "Sidewalk east", 4.75f, (start + end) * 0.5f, 2.5f, end - start, 0.026f, paving);
		}

		private static void ExcludeAsphalt(Transform street, float start, float end)
		{
			Transform area = Group(street, "Road exclusion");
			area.localPosition = new Vector3(0f, 0f, (start + end) * 0.5f);
			NavMeshModifierVolume modifier = area.gameObject.AddComponent<NavMeshModifierVolume>();
			modifier.area = NavMesh.GetAreaFromName("Not Walkable");
			modifier.size = new Vector3(RoadHalfWidth * 2f, 3f, end - start);
		}

		private static void BuildPerimeter(LayoutRectangle bounds, Transform parent, Material path, Material barrier)
		{
			float width = bounds.maxX - bounds.minX;
			float depth = bounds.maxZ - bounds.minZ;
			float centerX = (bounds.minX + bounds.maxX) * 0.5f;
			float centerZ = (bounds.minZ + bounds.maxZ) * 0.5f;

			foreach (float edge in new[] { bounds.minX, bounds.maxX })
			{
				Tile(parent, "Loop path", edge + Mathf.Sign(centerX - edge) * 2f, centerZ, 2f, depth - 2f, 0.045f, path);
				Box(parent, "Boundary rail", new Vector3(edge, 0.22f, centerZ), new Vector3(0.26f, 0.44f, depth), barrier, true);
			}

			foreach (float edge in new[] { bounds.minZ, bounds.maxZ })
			{
				Tile(parent, "Loop path", centerX, edge + Mathf.Sign(centerZ - edge) * 2f, width - 6f, 2f, 0.045f, path);
				Box(parent, "Boundary rail", new Vector3(centerX, 0.22f, edge), new Vector3(width, 0.44f, 0.26f), barrier, true);
			}
		}

		private static void PlaceVolume(LayoutLot lot, Transform parent, GameObject prefab, Material paving)
		{
			LayoutEntrance frontage = lot.entrances[0];
			Vector3 outward = Direction(frontage.side);
			float frontageCenter = lot.entrances.Average(entry => (float)entry.center);
			Vector3 front = EdgePoint(lot.bounds, frontage.side, frontageCenter) - outward * FrontSetback;
			GameObject volume = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
			volume.transform.SetPositionAndRotation(front, Quaternion.LookRotation(-outward));
			Transform doors = volume.transform.Find("Doors");

			for (int index = 0; index < lot.entrances.Length; index++)
			{
				LayoutEntrance entry = lot.entrances[index];
				Vector3 edge = EdgePoint(lot.bounds, entry.side, entry.center);
				Transform door = doors.Cast<Transform>().OrderBy(anchor => (anchor.position - edge).sqrMagnitude).First();
				Vector3 sidewalk = RoadPoint(entry) + outward * 1.25f;
				Vector3 entryPosition = door.position;
				Transform marker = Group(parent, entry.id);
				marker.SetPositionAndRotation(entryPosition, volume.transform.rotation);
				Group(marker, "Inside").position = entryPosition - outward * 0.8f;
				Group(marker, "Sidewalk").position = sidewalk;
				Connect(parent, "Entrance path", entryPosition, edge, entry.halfWidth * 2f, paving);
				Rect(parent, "Street connection", entry.Corridor(lot.bounds), 0.045f, paving);
			}
		}

		private static void BuildOpenSpace(LayoutLot lot, Transform parent, Material path, Material leaf, Material soil)
		{
			Vector3 center = new Vector3((lot.bounds.minX + lot.bounds.maxX) * 0.5f, 0f, (lot.bounds.minZ + lot.bounds.maxZ) * 0.5f);
			bool park = lot.kind == "park";
			Tile(parent, park ? "Tree square" : "Garden meeting space", center.x, center.z, park ? 12f : 8f, park ? 12f : 8f, 0.034f, path);

			foreach (LayoutEntrance entry in lot.entrances)
			{
				Vector3 outward = Direction(entry.side);
				Vector3 edge = EdgePoint(lot.bounds, entry.side, entry.center);
				Vector3 arrival = edge - outward;
				Transform marker = Group(parent, entry.id);
				marker.position = edge;
				Group(marker, "Inside").position = arrival;
				Group(marker, "Sidewalk").position = RoadPoint(entry) + outward * 1.25f;
				Connect(parent, "Public path", edge, center, 2f, path);
				Rect(parent, "Street connection", entry.Corridor(lot.bounds), 0.045f, path);
			}

			if (park)
			{
				Box(parent, "Tree trunk", center + new Vector3(0f, 2.3f, 0f), new Vector3(1.2f, 4.6f, 1.2f), soil, true);
				Box(parent, "Tree canopy", center + new Vector3(0f, 5.9f, 0f), new Vector3(8f, 4f, 8f), leaf);
			}
			else
			{
				for (int side = -1; side <= 1; side += 2)
				{
					for (int row = -1; row <= 1; row++)
					{
						Box(parent, "Planting bed", center + new Vector3(side * 7f, 0.15f, row * 4f), new Vector3(3f, 0.3f, 2f), soil);
					}
				}
			}
		}

		private static GameObject VolumePrefab(string kind, float width, float depth, bool duplex, Material walls, Material roof)
		{
			string path = AssetFolder + "/Volume_" + kind + ".prefab";
			GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);

			if (existing != null)
			{

				return existing;
			}

			Transform volume = Group(null, "Volume " + kind);

			try
			{
				Transform doors = Group(volume, "Doors");
				float[] offsets = duplex ? new[] { -3f, 3f } : new[] { 0f };
				float start = -width * 0.5f;

				foreach (float offset in offsets)
				{
					FrontWall(volume, start, offset - DoorWidth * 0.5f, walls);
					start = offset + DoorWidth * 0.5f;
					Box(volume, "Door lintel", new Vector3(offset, (WallHeight + DoorHeight) * 0.5f, 0f),
						new Vector3(DoorWidth, WallHeight - DoorHeight, WallThickness), walls, true);
					Group(doors, offset.ToString(System.Globalization.CultureInfo.InvariantCulture)).localPosition = new Vector3(offset, 0f, 0f);
				}

				FrontWall(volume, start, width * 0.5f, walls);
				Box(volume, "Rear wall", new Vector3(0f, WallHeight * 0.5f, depth), new Vector3(width, WallHeight, WallThickness), walls, true);

				foreach (float side in new[] { -0.5f, 0.5f })
				{
					Box(volume, "Side wall", new Vector3(width * side, WallHeight * 0.5f, depth * 0.5f),
						new Vector3(WallThickness, WallHeight, depth), walls, true);
				}

				if (duplex)
				{
					Box(volume, "Duplex partition", new Vector3(0f, WallHeight * 0.5f, depth * 0.5f),
						new Vector3(WallThickness, WallHeight, depth), walls, true);
				}

				Box(volume, "Roof", new Vector3(0f, WallHeight + 0.12f, depth * 0.5f),
					new Vector3(width + 0.45f, 0.24f, depth + 0.45f), roof);

				return PrefabUtility.SaveAsPrefabAsset(volume.gameObject, path)
					?? throw new InvalidOperationException("Could not save " + path);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(volume.gameObject);
			}
		}

		private static void FrontWall(Transform volume, float start, float end, Material walls)
		{
			Box(volume, "Front wall", new Vector3((start + end) * 0.5f, WallHeight * 0.5f, 0f),
				new Vector3(end - start, WallHeight, WallThickness), walls, true);
		}

		private static void CreateReviewView(Transform root)
		{
			Camera camera = Group(root, "Graybox Camera").gameObject.AddComponent<Camera>();
			camera.tag = "MainCamera";
			camera.fieldOfView = PrototypeCameraSettings.DefaultFieldOfView;
			camera.farClipPlane = 1200f;
			camera.clearFlags = CameraClearFlags.SolidColor;
			camera.backgroundColor = new Color32(185, 197, 198, 255);
			camera.transform.position = new Vector3(-265f, 386f, -279f);
			camera.transform.LookAt(Vector3.zero);
			Light sun = Group(root, "Sun").gameObject.AddComponent<Light>();
			sun.type = LightType.Directional;
			sun.intensity = 1.18f;
			sun.shadows = LightShadows.Soft;
			sun.transform.rotation = Quaternion.Euler(48f, -43f, 0f);
			RenderSettings.ambientMode = AmbientMode.Flat;
			RenderSettings.ambientLight = new Color32(160, 165, 164, 255);
		}

		private static Material MaterialOf(string name, int rgb)
		{
			string path = AssetFolder + "/" + name + ".mat";
			Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);

			if (existing != null)
			{

				return existing;
			}

			Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? throw new InvalidOperationException("URP Lit shader missing.");
			Material material = new Material(shader);
			material.color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
			material.SetFloat("_Smoothness", 0.05f);
			AssetDatabase.CreateAsset(material, path);

			return material;
		}

		private static Vector3 Direction(string side)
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

		private static Vector3 EdgePoint(LayoutRectangle rect, string side, float along)
		{

			return side switch
			{
				"n" => new Vector3(along, 0f, rect.maxZ),
				"s" => new Vector3(along, 0f, rect.minZ),
				"e" => new Vector3(rect.maxX, 0f, along),
				_ => new Vector3(rect.minX, 0f, along)
			};
		}

		private static Vector3 RoadPoint(LayoutEntrance entry)
		{

			return entry.side == "n" || entry.side == "s"
				? new Vector3(entry.center, 0f, entry.roadEdge)
				: new Vector3(entry.roadEdge, 0f, entry.center);
		}

		private static void Connect(Transform parent, string name, Vector3 from, Vector3 to, float width, Material material)
		{
			Transform link = Box(parent, name, Vector3.zero, new Vector3(width, 0.02f, Vector3.Distance(from, to)), material);
			link.SetPositionAndRotation((from + to) * 0.5f + Vector3.up * 0.035f, Quaternion.LookRotation(to - from));
		}

		private static Transform Rect(Transform parent, string name, LayoutRectangle rect, float surface, Material material)
		{

			return Tile(parent, name, (rect.minX + rect.maxX) * 0.5f, (rect.minZ + rect.maxZ) * 0.5f,
				rect.maxX - rect.minX, rect.maxZ - rect.minZ, surface, material);
		}

		private static Transform Tile(Transform parent, string name, float x, float z, float width, float depth, float surface, Material material)
		{

			return Box(parent, name, new Vector3(x, surface - 0.01f, z), new Vector3(width, 0.02f, depth), material);
		}

		private static Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid = false)
		{
			GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
			box.name = name;
			box.transform.SetParent(parent, false);
			box.transform.localPosition = position;
			box.transform.localScale = size;
			MeshRenderer renderer = box.GetComponent<MeshRenderer>();
			renderer.sharedMaterial = material;
			renderer.enabled = material != null;

			if (!solid)
			{
				UnityEngine.Object.DestroyImmediate(box.GetComponent<BoxCollider>());
			}

			return box.transform;
		}

		private static Transform Group(Transform parent, string name)
		{
			Transform group = new GameObject(name).transform;
			group.SetParent(parent, false);

			return group;
		}

		private static void EnsureSaved(bool saved)
		{
			if (!saved)
			{
				throw new IOException("Could not save the Willowbrook scene.");
			}
		}
	}
}

