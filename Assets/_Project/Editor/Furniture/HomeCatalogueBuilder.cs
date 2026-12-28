using System;
using System.Collections.Generic;
using System.IO;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Housing;
using LifeSim.Presentation.Housing;
using LifeSim.Presentation.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LifeSim.Editor.Furniture
{
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	public static class HomeCatalogueBuilder
	{
		public const string MenuPath = "LifeSim/Furniture/Build Home Catalogue";
		public const string AssetPath = "Assets/_Project/Content/Housing/HomeGoods.asset";

		private const string ContentFolder = "Assets/_Project/Content";
		private const string HousingFolder = ContentFolder + "/Housing";
		private const string IconFolder = HousingFolder + "/Icons";
		private const string ActionFolder = ContentFolder + "/Definitions/Actions/Action_";
		private const string SwimAction = "Swim";
		private const string SwimActionId = "swim";
		private const string LampAction = "ToggleLight";
		private const string LampPose = "interact";
		private const int IconSize = 192;
		private const int IconSamples = 4;
		private const float IconFieldOfView = 20f;
		private const float IconMargin = 1.08f;
		private const float DresserTop = 0.68f;
		private const float DeskTop = 0.77f;
		private const float FrontApproach = 180f;
		private const float SideApproach = 90f;

		private static readonly PartSpec[] Bookshelf =
		{
			new PartSpec("bookshelf_basic", Vector3.zero),
			new PartSpec("book_basic", new Vector3(0.35f, 0.65f, 0f)),
			new PartSpec("book_basic", new Vector3(0f, 0.65f, 0f)),
			new PartSpec("book_basic", new Vector3(0.2f, 0.96f, 0f)),
			new PartSpec("book_basic", new Vector3(-0.3f, 0.96f, 0f)),
			new PartSpec("book_basic", new Vector3(0.3f, 1.27f, 0f)),
			new PartSpec("book_basic", new Vector3(-0.05f, 1.27f, 0f)),
			new PartSpec("book_basic", new Vector3(-0.2f, 1.59f, 0f))
		};

		private static readonly Rect RoundTable = Rect.MinMaxRect(-0.33f, -0.33f, 0.33f, 0.33f);

		private static readonly GoodSpec[] Goods =
		{
			new GoodSpec("sofa_basic", HomeGoodCategory.Seating, "Sit", "Relax", "Eat") { Approach = new Vector2(0f, 0.9f), Yaw = FrontApproach, Pose = 0.09f, PoseForward = 0.27f, Seat = HomeSeatKind.Lounge },
			new GoodSpec("armchair_basic", HomeGoodCategory.Seating, "Sit", "Relax", "Eat") { Approach = new Vector2(0f, 0.9f), Yaw = FrontApproach, Pose = 0.01f, PoseForward = 0.2f, Seat = HomeSeatKind.Lounge },
			new GoodSpec("chair_padded", HomeGoodCategory.Seating, "Sit", "Eat", "Relax") { Approach = new Vector2(-0.65f, 0f), Yaw = SideApproach, Pose = -0.02f, PoseForward = 0.05f, Seat = HomeSeatKind.Chair },
			new GoodSpec("chair_office", HomeGoodCategory.Seating, "Sit") { Approach = new Vector2(0.8f, 0f), Yaw = -SideApproach, Pose = -0.02f, PoseForward = 0.05f, Seat = HomeSeatKind.Chair },
			new GoodSpec("bed_basic", HomeGoodCategory.Bedroom, "Sleep", "Nap")
			{
				Approach = new Vector2(-0.95f, 0.36f), Yaw = SideApproach, Pose = 0.43f, NeedsRoof = true
			},
			new GoodSpec("bed_comfort", HomeGoodCategory.Bedroom, "Sleep", "Nap") { Approach = new Vector2(-0.95f, 0.36f), Yaw = SideApproach, Pose = 0.43f, NeedsRoof = true },
			new GoodSpec("nightstand", HomeGoodCategory.Bedroom) { Surface = Rect.MinMaxRect(-0.23f, -0.23f, 0.23f, 0.23f) },
			new GoodSpec("dresser", HomeGoodCategory.Bedroom) { Surface = Rect.MinMaxRect(-0.68f, -0.26f, 0.68f, 0.26f) },
			new GoodSpec("fridge_basic", HomeGoodCategory.Kitchen, "TakeFood", "StoreFood") { Approach = new Vector2(0f, 0.7f), Yaw = FrontApproach, NeedsRoof = true },
			new GoodSpec("counter_basic", HomeGoodCategory.Kitchen, "PrepareFood")
			{
				Approach = new Vector2(0f, 0.64f), Yaw = FrontApproach, NeedsRoof = true, Surface = Rect.MinMaxRect(-0.25f, -0.26f, 0.25f, 0f)
			},
			new GoodSpec("sink_kitchen", HomeGoodCategory.Kitchen, "WashDishes") { Approach = new Vector2(0f, 0.64f), Yaw = FrontApproach, NeedsRoof = true },
			new GoodSpec("table_basic", HomeGoodCategory.Kitchen) { Surface = RoundTable },
			new GoodSpec("kettle", HomeGoodCategory.Kitchen) { NeedsSurface = true },
			new GoodSpec("cup_saucer", HomeGoodCategory.Kitchen) { NeedsSurface = true },
			new GoodSpec("towel_stack", HomeGoodCategory.Kitchen) { NeedsSurface = true },
			new GoodSpec("shower_basic", HomeGoodCategory.Bathroom, "Shower") { Approach = new Vector2(0f, 0.86f), Yaw = FrontApproach, NeedsRoof = true },
			new GoodSpec("toilet_basic", HomeGoodCategory.Bathroom, "UseToilet") { Approach = new Vector2(0f, 0.82f), Yaw = FrontApproach, NeedsRoof = true },
			new GoodSpec("sink_bath", HomeGoodCategory.Bathroom, "WashHands") { Approach = new Vector2(0f, 0.62f), Yaw = FrontApproach, NeedsRoof = true },
			new GoodSpec("tv_basic", HomeGoodCategory.Fun, "WatchTV")
			{
				Parts = new[] { new PartSpec("dresser", Vector3.zero), new PartSpec("tv_basic", Vector3.up * DresserTop) },
				Approach = new Vector2(0f, 0.7f), Yaw = FrontApproach, NeedsRoof = true, SeatNeed = HomeSeatKind.Lounge, SeatReach = 5f, FacesSeat = true
			},
			new GoodSpec("computer_basic", HomeGoodCategory.Fun, "PlayGame")
			{
				Parts = new[] { new PartSpec("desk_basic", Vector3.zero), new PartSpec("computer_basic", new Vector3(0f, DeskTop, -0.03f)) },
				Approach = new Vector2(0f, 0.7f), Yaw = FrontApproach, NeedsRoof = true, SeatNeed = HomeSeatKind.Chair, SeatReach = 1.3f, FacesSeat = true
			},
			new GoodSpec("bookshelf_basic", HomeGoodCategory.Fun, "Read")
			{
				Parts = Bookshelf, Approach = new Vector2(0f, 0.6f), Yaw = FrontApproach, NeedsRoof = true, SeatNeed = HomeSeatKind.Lounge, SeatReach = 6f
			},
			new GoodSpec("table_coffee", HomeGoodCategory.Decor) { Surface = RoundTable },
			new GoodSpec("lamp_floor", HomeGoodCategory.Decor, LampAction) { Approach = new Vector2(0f, 0.6f), Yaw = FrontApproach, NeedsRoof = true },
			new GoodSpec("plant_large", HomeGoodCategory.Decor),
			new GoodSpec("rug_small", HomeGoodCategory.Decor) { IsFlat = true }
		};

		[MenuItem(MenuPath)]
		public static void Build()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Debug.LogError("The home catalogue cannot be built in Play mode.");

				return;
			}

			EnsureFolder(HousingFolder);
			EnsureFolder(IconFolder);
			HomeGoodsAsset asset = AssetDatabase.LoadAssetAtPath<HomeGoodsAsset>(AssetPath);

			if (asset == null)
			{
				asset = ScriptableObject.CreateInstance<HomeGoodsAsset>();
				AssetDatabase.CreateAsset(asset, AssetPath);
			}

			EnsureAction(LampAction, ActionCommand.ToggleLightActionId, LampPose);
			List<HomeGoodsAsset.Entry> entries = new List<HomeGoodsAsset.Entry>();

			foreach (GoodSpec spec in Goods)
			{
				HomeGoodsAsset.Entry entry = EntryOf(spec);
				entry.Icon = IconOf(entry);
				entries.Add(entry);
			}

			asset.Configure(entries.ToArray(), EnsureAction(SwimAction, SwimActionId, string.Empty));
			EditorUtility.SetDirty(asset);
			AssetDatabase.SaveAssets();
		}

		public static HomeGoodsAsset Load()
		{
			HomeGoodsAsset asset = AssetDatabase.LoadAssetAtPath<HomeGoodsAsset>(AssetPath);

			return asset != null ? asset : throw new InvalidOperationException("The home catalogue is missing; run " + MenuPath + ".");
		}

		private static HomeGoodsAsset.Entry EntryOf(GoodSpec spec)
		{
			HomeGoodsAsset.Part[] parts = Array.ConvertAll(spec.Parts, PartOf);
			Bounds whole = BoundsOf(parts);

			return new HomeGoodsAsset.Entry
			{
				Id = spec.Id,
				DefinitionId = spec.Id,
				Category = spec.Category,
				Parts = parts,
				Actions = Array.ConvertAll(spec.Actions, ActionOf),
				Footprint = Rect.MinMaxRect(whole.min.x, whole.min.z, whole.max.x, whole.max.z),
				KeepsAccess = spec.Actions.Length > 0 && spec.SeatNeed == HomeSeatKind.None,
				Approach = spec.Approach,
				ApproachYaw = spec.Yaw,
				PoseHeight = spec.Pose,
				PoseForward = spec.PoseForward,
				NeedsRoof = spec.NeedsRoof,
				IsFlat = spec.IsFlat,
				Seat = spec.Seat,
				SeatNeed = spec.SeatNeed,
				SeatReach = spec.SeatReach,
				FacesSeat = spec.FacesSeat,
				Surface = spec.Surface,
				SurfaceHeight = spec.Surface.width > 0f ? whole.max.y : 0f,
				NeedsSurface = spec.NeedsSurface
			};
		}

		private static HomeGoodsAsset.Part PartOf(PartSpec spec)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FurniturePrefabBuilder.PrefabPath(spec.Prefab));

			if (prefab == null)
			{
				throw new InvalidOperationException("Furniture prefab is missing: " + spec.Prefab + "; run " + FurniturePrefabBuilder.MenuPath + ".");
			}

			Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
			Bounds bounds = renderers[0].bounds;

			foreach (Renderer renderer in renderers)
			{
				bounds.Encapsulate(renderer.bounds);
			}

			return new HomeGoodsAsset.Part { Prefab = prefab, DefinitionId = spec.DefinitionId, Position = spec.Position, Bounds = bounds };
		}

		private static Bounds BoundsOf(HomeGoodsAsset.Part[] parts)
		{
			Bounds whole = new Bounds(parts[0].Position + parts[0].Bounds.center, parts[0].Bounds.size);

			foreach (HomeGoodsAsset.Part part in parts)
			{
				whole.Encapsulate(new Bounds(part.Position + part.Bounds.center, part.Bounds.size));
			}

			return whole;
		}

		private static ActionDefinitionAsset ActionOf(string name)
		{
			ActionDefinitionAsset action = AssetDatabase.LoadAssetAtPath<ActionDefinitionAsset>(ActionFolder + name + ".asset");

			return action != null ? action : throw new InvalidOperationException("Action asset is missing: " + name);
		}

		private static ActionDefinitionAsset EnsureAction(string name, string id, string poseKey)
		{
			string path = ActionFolder + name + ".asset";
			ActionDefinitionAsset action = AssetDatabase.LoadAssetAtPath<ActionDefinitionAsset>(path);

			if (action != null)
			{
				return action;
			}

			action = ScriptableObject.CreateInstance<ActionDefinitionAsset>();
			SerializedObject serialized = new SerializedObject(action);
			serialized.FindProperty("_id").stringValue = id;
			serialized.FindProperty("_poseKey").stringValue = poseKey;
			serialized.ApplyModifiedPropertiesWithoutUndo();
			AssetDatabase.CreateAsset(action, path);

			return action;
		}

		private static Texture2D IconOf(HomeGoodsAsset.Entry entry)
		{
			string path = IconFolder + "/" + entry.Id + ".png";

			if (!File.Exists(path))
			{
				File.WriteAllBytes(path, RenderIcon(entry));
				AssetDatabase.ImportAsset(path);
				TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
				importer.alphaIsTransparency = true;
				importer.mipmapEnabled = false;
				importer.npotScale = TextureImporterNPOTScale.None;
				importer.SaveAndReimport();
			}

			return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
		}

		private static byte[] RenderIcon(HomeGoodsAsset.Entry entry)
		{
			Scene studio = EditorSceneManager.NewPreviewScene();
			RenderTexture target = new RenderTexture(IconSize * IconSamples, IconSize * IconSamples, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
			RenderTexture previous = RenderTexture.active;

			try
			{
				foreach (HomeGoodsAsset.Part part in entry.Parts)
				{
					GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(part.Prefab, studio);
					instance.transform.SetPositionAndRotation(part.Position, Quaternion.identity);
				}

				AddLight(studio, Quaternion.Euler(45f, 170f, 0f), 0.85f);
				AddLight(studio, Quaternion.Euler(20f, 270f, 0f), 0.25f);
				Bounds bounds = BoundsOf(entry.Parts);
				float radius = bounds.extents.magnitude * IconMargin;
				float distance = radius / Mathf.Sin(IconFieldOfView * 0.5f * Mathf.Deg2Rad);
				Quaternion view = Quaternion.Euler(22f, 205f, 0f);
				GameObject holder = new GameObject("Camera");
				SceneManager.MoveGameObjectToScene(holder, studio);
				Camera camera = holder.AddComponent<Camera>();
				camera.scene = studio;
				camera.cameraType = CameraType.Preview;
				camera.allowHDR = false;
				camera.fieldOfView = IconFieldOfView;
				camera.transform.SetPositionAndRotation(bounds.center - view * Vector3.forward * distance, view);
				camera.nearClipPlane = 0.1f;
				camera.farClipPlane = distance + radius * 2f;
				camera.clearFlags = CameraClearFlags.SolidColor;
				camera.backgroundColor = Color.clear;
				camera.targetTexture = target;
				camera.Render();
				camera.targetTexture = null;
				RenderTexture.active = target;
				Texture2D large = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
				large.ReadPixels(new Rect(0f, 0f, target.width, target.height), 0, 0);
				Texture2D image = Reduced(large);
				byte[] bytes = image.EncodeToPNG();
				UnityEngine.Object.DestroyImmediate(large);
				UnityEngine.Object.DestroyImmediate(image);

				return bytes;
			}
			finally
			{
				RenderTexture.active = previous;
				EditorSceneManager.ClosePreviewScene(studio);
				UnityEngine.Object.DestroyImmediate(target);
			}
		}

		private static Texture2D Reduced(Texture2D large)
		{
			Texture2D image = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);

			for (int y = 0; y < IconSize; y++)
			{
				for (int x = 0; x < IconSize; x++)
				{
					Color sum = Color.clear;

					foreach (Color sample in large.GetPixels(x * IconSamples, y * IconSamples, IconSamples, IconSamples))
					{
						sum += new Color(sample.r * sample.a, sample.g * sample.a, sample.b * sample.a, sample.a);
					}

					float alpha = sum.a / (IconSamples * IconSamples);
					image.SetPixel(x, y, sum.a > 0f ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, alpha) : Color.clear);
				}
			}

			return image;
		}

		private static void AddLight(Scene studio, Quaternion rotation, float intensity)
		{
			GameObject holder = new GameObject("Light");
			SceneManager.MoveGameObjectToScene(holder, studio);
			holder.transform.rotation = rotation;
			Light light = holder.AddComponent<Light>();
			light.type = LightType.Directional;
			light.intensity = intensity;
		}

		private static void EnsureFolder(string path)
		{
			if (!AssetDatabase.IsValidFolder(path))
			{
				int split = path.LastIndexOf('/');
				AssetDatabase.CreateFolder(path.Substring(0, split), path.Substring(split + 1));
			}
		}

		private readonly struct PartSpec
		{
			public readonly string Prefab;
			public readonly string DefinitionId;
			public readonly Vector3 Position;

			public PartSpec(string prefab, Vector3 position, string definitionId = null)
			{
				Prefab = prefab;
				DefinitionId = definitionId ?? prefab;
				Position = position;
			}
		}

		private sealed class GoodSpec
		{
			public readonly string Id;
			public readonly HomeGoodCategory Category;
			public readonly string[] Actions;
			public PartSpec[] Parts;
			public Vector2 Approach;
			public float Yaw;
			public float Pose;
			public float PoseForward;
			public bool NeedsRoof;
			public bool IsFlat;
			public HomeSeatKind Seat;
			public HomeSeatKind SeatNeed;
			public float SeatReach;
			public bool FacesSeat;
			public Rect Surface;
			public bool NeedsSurface;

			public GoodSpec(string id, HomeGoodCategory category, params string[] actions)
			{
				Id = id;
				Category = category;
				Actions = actions;
				Parts = new[] { new PartSpec(id, Vector3.zero) };
			}
		}
	}
}
