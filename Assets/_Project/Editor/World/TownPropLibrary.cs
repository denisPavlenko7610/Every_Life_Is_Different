using System;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Presentation.Housing;
using LifeSim.Presentation.Interaction;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.World
{
	public sealed class TownPropLibrary
	{
		private const float DoorWidth = 1.2f;
		public const float FencePanelLength = 2f;

		private const string NatureFolder = "Assets/ThirdPartyAssets/Packs/Stylized Nature MegaKit[Standard]/FBX (Unity)/";
		private const int White = 0xF4F1E8;
		private const int DarkMetal = 0x3F474C;
		private const int WarmWood = 0xB98E68;

		private static readonly string[] PlantPrefabs = { "TreeFresh", "TreeDeep", "TreeBlossom", "Pine", "Bush", "BushFlowers" };

		private readonly string _folder;
		private readonly TownMaterialLibrary _library;
		private readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();

		public TownPropLibrary(string folder, TownMaterialLibrary library)
		{
			_folder = folder;
			_library = library;
			BuildFurniture();
			BuildNature();
		}

		public GameObject this[string name] => _prefabs[name];

		public Mesh SaveMesh(string name, MeshSketch sketch)
		{
			string path = _folder + "/Meshes/" + name + ".asset";
			Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);

			if (mesh == null)
			{
				mesh = new Mesh { name = name };
				AssetDatabase.CreateAsset(mesh, path);
			}

			sketch.WriteTo(mesh);
			EditorUtility.SetDirty(mesh);

			return mesh;
		}

		public GameObject Part(Transform parent, string name, string meshName, MeshSketch sketch)
		{
			GameObject part = new GameObject(name);
			part.transform.SetParent(parent, false);
			part.AddComponent<MeshFilter>().sharedMesh = SaveMesh(meshName, sketch);
			MeshRenderer renderer = part.AddComponent<MeshRenderer>();
			Material[] materials = new Material[sketch.Materials.Count];

			for (int index = 0; index < materials.Length; index++)
			{
				materials[index] = sketch.Materials[index];
			}

			renderer.sharedMaterials = materials;

			return part;
		}

		public GameObject SaveBuilding(string name, TownBuildingModel model)
		{
			return SavePrefab(name, root =>
			{
				if (!model.Body.IsEmpty)
				{
					Part(root, "Body", name + "_Body", model.Body);
				}

				if (!model.Roof.IsEmpty)
				{
					Part(root, "Roof", name + "_Roof", model.Roof);
				}

				for (int index = 0; index < model.Doors.Count; index++)
				{
					AddDoor(root, name + "_Door" + index, model.Doors[index].hinge, model.Doors[index].leaf);
				}

				if (model.Home == null)
				{
					AddBlockers(root, model.Blockers);
				}
				else
				{
					AddHome(root, name, model);
				}
			});
		}

		private void AddHome(Transform root, string name, TownBuildingModel model)
		{
			TownHomeModel home = model.Home;
			GameObject porch = new GameObject("Porch");
			porch.transform.SetParent(root, false);
			Part(porch.transform, "Base", name + "_PorchBase", home.PorchBase);
			Renderer porchRoof = Part(porch.transform, "Roof", name + "_PorchRoof", home.PorchRoof).GetComponent<Renderer>();
			AddBlockers(porch.transform, model.Blockers);
			root.gameObject.AddComponent<HouseCutaway>();
			HomeBuilding building = root.gameObject.AddComponent<HomeBuilding>();
			home.Style.Plants = Array.ConvertAll(PlantPrefabs, plant => _prefabs[plant]);
			building.Configure(home.Origin, home.Plan, home.Style, porchRoof, porch, home.PorchArea);
			int doors = 0;

			foreach (MeshFilter part in building.Structure.GetComponentsInChildren<MeshFilter>())
			{
				if (AssetDatabase.Contains(part.sharedMesh))
				{
					continue;
				}

				string meshName = part.transform.parent == building.Structure ? part.name : "Door" + doors++;
				part.sharedMesh = SaveMesh(name + "_Home" + meshName, part.sharedMesh);
			}
		}

		private Mesh SaveMesh(string name, Mesh source)
		{
			string path = _folder + "/Meshes/" + name + ".asset";
			Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
			source.name = name;

			if (mesh == null)
			{
				AssetDatabase.CreateAsset(source, path);

				return source;
			}

			EditorUtility.CopySerialized(source, mesh);
			UnityEngine.Object.DestroyImmediate(source);

			return mesh;
		}

		private void AddDoor(Transform root, string name, Vector3 position, MeshSketch leaf)
		{
			GameObject door = new GameObject("Door");
			door.transform.SetParent(root, false);
			door.transform.SetLocalPositionAndRotation(position, Quaternion.LookRotation(Vector3.back));
			GameObject hinge = Part(door.transform, "Leaf", name, leaf);
			ProximityDoor.Attach(door, hinge.transform, DoorWidth);
		}

		private GameObject SavePrefab(string name, Action<Transform> compose)
		{
			GameObject root = new GameObject(name);

			try
			{
				compose(root.transform);
				GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, _folder + "/Prefabs/" + name + ".prefab")
					?? throw new InvalidOperationException("Could not save " + name);
				_prefabs.Add(name, prefab);

				return prefab;
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(root);
			}
		}

		private void Prop(string name, Action<MeshSketch> draw, params Bounds[] blockers)
		{
			SavePrefab(name, root =>
			{
				MeshSketch sketch = new MeshSketch();
				draw(sketch);
				Part(root, "Model", name, sketch);
				AddBlockers(root, blockers);
			});
		}

		private static void AddBlockers(Transform root, IReadOnlyList<Bounds> blockers)
		{
			if (blockers.Count == 0)
			{
				return;
			}

			GameObject holder = new GameObject("Blockers");
			holder.transform.SetParent(root, false);

			foreach (Bounds blocker in blockers)
			{
				BoxCollider box = holder.AddComponent<BoxCollider>();
				box.center = blocker.center;
				box.size = blocker.size;
			}
		}

		private static Bounds Block(float x, float z, float width, float height, float depth)
		{
			return new Bounds(new Vector3(x, height * 0.5f, z), new Vector3(width, height, depth));
		}

		private void BuildFurniture()
		{
			Material white = _library.Plain(White);
			Material metal = _library.Plain(DarkMetal, 0.35f);
			Material wood = _library.Planks(WarmWood);
			Material darkWood = _library.Planks(0x8F6A4B);
			Material hedge = _library.Hedge(0x6FA84C);
			Material soil = _library.Plain(0x7A5A43, 0.02f);
			Material stone = _library.Brick(0xB7ADA0);
			Material lampGlow = _library.Glow(0xFFE2A8, 1.4f);

			Prop("PicketFence", sketch =>
			{
				sketch.Box(white, new Vector3(-1f, 0.5f, 0f), new Vector3(0.12f, 1f, 0.12f));
				sketch.Box(white, new Vector3(-1f, 1.04f, 0f), new Vector3(0.17f, 0.08f, 0.17f));
				sketch.Box(white, new Vector3(0f, 0.3f, 0f), new Vector3(2f, 0.08f, 0.05f));
				sketch.Box(white, new Vector3(0f, 0.68f, 0f), new Vector3(2f, 0.08f, 0.05f));

				for (int picket = 0; picket < 9; picket++)
				{
					sketch.Box(white, new Vector3(-0.8f + picket * 0.2f, 0.47f, 0.035f), new Vector3(0.1f, 0.82f, 0.03f));
				}
			}, Block(0f, 0f, 2f, 1f, 0.12f));
			Prop("BoardFence", sketch =>
			{
				sketch.Box(wood, new Vector3(-1f, 0.82f, 0f), new Vector3(0.14f, 1.64f, 0.14f));
				sketch.Box(wood, new Vector3(0f, 0.78f, 0f), new Vector3(1.9f, 1.36f, 0.06f));
				sketch.Box(darkWood, new Vector3(0f, 1.5f, 0f), new Vector3(2f, 0.08f, 0.16f));
			}, Block(0f, 0f, 2f, 1.6f, 0.14f));
			Prop("HedgeSegment", sketch =>
			{
				sketch.Box(hedge, new Vector3(0f, 0.42f, 0f), new Vector3(2.02f, 0.84f, 0.62f));
				sketch.Slab(hedge, new Vector3(-0.99f, 0.95f, -0.22f), new Vector3(0.99f, 0.95f, -0.22f), new Vector3(0.99f, 0.95f, 0.22f), new Vector3(-0.99f, 0.95f, 0.22f), 0.14f);
			}, Block(0f, 0f, 2f, 0.95f, 0.62f));
			Prop("Mailbox", sketch =>
			{
				sketch.Box(white, new Vector3(0f, 0.5f, 0f), new Vector3(0.1f, 1f, 0.1f));
				sketch.Box(_library.Plain(0x4F86B5, 0.4f), new Vector3(0f, 1.12f, 0f), new Vector3(0.26f, 0.26f, 0.5f));
				sketch.Box(_library.Plain(0xD9483B), new Vector3(0.16f, 1.2f, 0.08f), new Vector3(0.03f, 0.26f, 0.06f));
			}, Block(0f, 0f, 0.26f, 1.2f, 0.4f));
			Prop("StreetLamp", sketch =>
			{
				sketch.Cylinder(metal, Vector3.zero, 0.17f, 0.12f, 0.5f, 10);
				sketch.Cylinder(metal, Vector3.up * 0.5f, 0.06f, 0.05f, 3.2f, 8);
				sketch.Cylinder(metal, Vector3.up * 3.7f, 0.08f, 0.2f, 0.12f, 8);
				sketch.Cylinder(lampGlow, Vector3.up * 3.82f, 0.15f, 0.21f, 0.44f, 8);
				sketch.Cylinder(metal, Vector3.up * 4.26f, 0.28f, 0.04f, 0.24f, 8);
			}, Block(0f, 0f, 0.3f, 2.5f, 0.3f));
			Prop("Bench", sketch =>
			{
				for (int slat = 0; slat < 4; slat++)
				{
					sketch.Box(wood, new Vector3(0f, 0.45f, -0.18f + slat * 0.13f), new Vector3(1.8f, 0.05f, 0.1f));
				}

				for (int slat = 0; slat < 3; slat++)
				{
					sketch.Box(wood, new Vector3(0f, 0.6f + slat * 0.14f, 0.29f + slat * 0.03f), new Vector3(1.8f, 0.1f, 0.04f));
				}

				foreach (float side in new[] { -0.75f, 0.75f })
				{
					sketch.Box(metal, new Vector3(side, 0.21f, -0.12f), new Vector3(0.07f, 0.42f, 0.07f));
					sketch.Box(metal, new Vector3(side, 0.47f, 0.27f), new Vector3(0.07f, 0.94f, 0.07f));
					sketch.Box(metal, new Vector3(side, 0.4f, 0.07f), new Vector3(0.07f, 0.06f, 0.45f));
				}
			}, Block(0f, 0.05f, 1.8f, 0.9f, 0.55f));
			Prop("SoilPatch", sketch => sketch.Box(soil, new Vector3(0f, 0.035f, 0f), new Vector3(1f, 0.07f, 1f)));
			PatioSet("PatioRed", 0xE06A55);
			PatioSet("PatioTeal", 0x3FA7A0);
			PatioSet("PatioYellow", 0xF0BD4F);
			Prop("PicnicTable", sketch =>
			{
				sketch.Box(wood, new Vector3(0f, 0.74f, 0f), new Vector3(1.9f, 0.07f, 0.8f));

				foreach (float side in new[] { -0.72f, 0.72f })
				{
					sketch.Box(wood, new Vector3(0f, 0.45f, side), new Vector3(1.9f, 0.06f, 0.28f));
					sketch.Box(darkWood, new Vector3(side, 0.36f, 0f), new Vector3(0.09f, 0.72f, 0.5f));
					sketch.Box(darkWood, new Vector3(side, 0.38f, 0f), new Vector3(0.09f, 0.08f, 1.6f));
				}
			}, Block(0f, 0f, 1.9f, 0.8f, 1.75f));
			Prop("Grill", sketch =>
			{
				sketch.Box(metal, new Vector3(0f, 0.4f, 0f), new Vector3(0.8f, 0.7f, 0.5f));
				sketch.Box(_library.Plain(0xC8453A, 0.5f), new Vector3(0f, 0.92f, 0f), new Vector3(0.84f, 0.34f, 0.54f));
				sketch.Box(wood, new Vector3(0.66f, 0.76f, 0f), new Vector3(0.46f, 0.05f, 0.44f));
			}, Block(0.1f, 0f, 1.2f, 1.1f, 0.55f));
			Prop("Bins", sketch =>
			{
				foreach (float side in new[] { -0.36f, 0.36f })
				{
					Material body = _library.Plain(side < 0f ? 0x4C8C5A : 0x5B6C78, 0.25f);
					sketch.Box(body, new Vector3(side, 0.5f, 0f), new Vector3(0.58f, 0.9f, 0.62f));
					sketch.Box(metal, new Vector3(side, 0.98f, 0f), new Vector3(0.62f, 0.08f, 0.68f));
				}
			}, Block(0f, 0f, 1.35f, 1f, 0.7f));
			Prop("Lounger", sketch =>
			{
				sketch.Box(white, new Vector3(0f, 0.28f, -0.25f), new Vector3(0.66f, 0.08f, 1.3f));
				sketch.Box(_library.Plain(0x55B2CC), new Vector3(0f, 0.36f, -0.25f), new Vector3(0.6f, 0.09f, 1.26f));
				sketch.Beam(_library.Plain(0x55B2CC), new Vector3(0f, 0.36f, 0.38f), new Vector3(0f, 0.82f, 0.85f), 0.6f, 0.1f);

				foreach (float side in new[] { -0.27f, 0.27f })
				{
					sketch.Box(white, new Vector3(side, 0.13f, -0.8f), new Vector3(0.06f, 0.26f, 0.06f));
					sketch.Box(white, new Vector3(side, 0.13f, 0.4f), new Vector3(0.06f, 0.26f, 0.06f));
				}
			}, Block(0f, 0f, 0.7f, 0.6f, 1.9f));
			Prop("RaisedBed", sketch =>
			{
				sketch.Box(darkWood, new Vector3(0f, 0.18f, -0.96f), new Vector3(3f, 0.36f, 0.08f));
				sketch.Box(darkWood, new Vector3(0f, 0.18f, 0.96f), new Vector3(3f, 0.36f, 0.08f));
				sketch.Box(darkWood, new Vector3(-1.46f, 0.18f, 0f), new Vector3(0.08f, 0.36f, 2f));
				sketch.Box(darkWood, new Vector3(1.46f, 0.18f, 0f), new Vector3(0.08f, 0.36f, 2f));
				sketch.Box(soil, new Vector3(0f, 0.15f, 0f), new Vector3(2.88f, 0.3f, 1.88f));
				Material[] crops = { _library.Hedge(0x7DB653), _library.Hedge(0x9CC95A), _library.Plain(0xD9483B), _library.Plain(0xF08C3A) };

				for (int row = 0; row < 3; row++)
				{
					for (int plant = 0; plant < 7; plant++)
					{
						Vector3 position = new Vector3(-1.2f + plant * 0.4f, 0.38f, -0.6f + row * 0.6f);
						sketch.Ellipsoid(crops[row % 2], position, new Vector3(0.17f, 0.19f, 0.17f), 5, 7);

						if ((plant + row) % 2 == 0)
						{
							sketch.Ellipsoid(crops[2 + row % 2], position + new Vector3(0.09f, 0.12f, -0.09f), Vector3.one * 0.065f, 4, 6);
						}
					}
				}
			}, Block(0f, 0f, 3f, 0.5f, 2f));
			Prop("Planter", sketch =>
			{
				sketch.Box(_library.Plain(0xD9D2C4), new Vector3(0f, 0.25f, 0f), new Vector3(1.3f, 0.5f, 0.55f));
				sketch.Box(soil, new Vector3(0f, 0.5f, 0f), new Vector3(1.18f, 0.03f, 0.43f));

				for (int plant = 0; plant < 5; plant++)
				{
					Vector3 position = new Vector3(-0.46f + plant * 0.23f, 0.6f, plant % 2 == 0 ? 0.05f : -0.05f);
					sketch.Ellipsoid(hedge, position, new Vector3(0.18f, 0.17f, 0.2f), 5, 7);
					sketch.Ellipsoid(_library.Plain(plant % 2 == 0 ? 0xE8657F : 0xF7D25C), position + new Vector3(0f, 0.16f, -0.05f), Vector3.one * 0.075f, 4, 6);
				}
			}, Block(0f, 0f, 1.3f, 0.7f, 0.55f));
			Prop("Gazebo", sketch =>
			{
				const int sides = 6;
				const float radius = 3f;
				sketch.Cylinder(wood, Vector3.zero, radius + 0.25f, radius + 0.25f, 0.06f, sides);

				for (int side = 0; side < sides; side++)
				{
					float angle = side * Mathf.PI * 2f / sides;
					Vector3 corner = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
					float nextAngle = (side + 1) * Mathf.PI * 2f / sides;
					Vector3 next = new Vector3(Mathf.Cos(nextAngle), 0f, Mathf.Sin(nextAngle)) * radius;
					sketch.Box(white, corner + Vector3.up * 1.3f, new Vector3(0.16f, 2.6f, 0.16f));
					sketch.Beam(white, corner + Vector3.up * 2.55f, next + Vector3.up * 2.55f, 0.12f, 0.22f);

					if (side % 3 != 1)
					{
						sketch.Beam(white, corner + Vector3.up * 0.85f, next + Vector3.up * 0.85f, 0.08f, 0.08f);
						sketch.Beam(white, corner + Vector3.up * 0.5f, next + Vector3.up * 0.5f, 0.05f, 0.05f);
						sketch.Beam(wood, corner * 0.86f + Vector3.up * 0.45f, next * 0.86f + Vector3.up * 0.45f, 0.4f, 0.06f);
					}
				}

				sketch.Cylinder(_library.Shingles(0x4F7F8C), Vector3.up * 2.62f, radius + 0.5f, 0.15f, 1.7f, sides);
				sketch.Ellipsoid(white, Vector3.up * 4.4f, Vector3.one * 0.18f, 6, 8);
			}, Block(-3f, 0f, 0.3f, 2.5f, 0.3f), Block(3f, 0f, 0.3f, 2.5f, 0.3f), Block(1.5f, 2.6f, 0.3f, 2.5f, 0.3f), Block(-1.5f, 2.6f, 0.3f, 2.5f, 0.3f), Block(1.5f, -2.6f, 0.3f, 2.5f, 0.3f), Block(-1.5f, -2.6f, 0.3f, 2.5f, 0.3f));
			Prop("Pergola", sketch =>
			{
				foreach (float x in new[] { -1.9f, 1.9f })
				{
					foreach (float z in new[] { -1.4f, 1.4f })
					{
						sketch.Box(white, new Vector3(x, 1.25f, z), new Vector3(0.18f, 2.5f, 0.18f));
					}
				}

				foreach (float z in new[] { -1.4f, 1.4f })
				{
					sketch.Box(white, new Vector3(0f, 2.55f, z), new Vector3(4.6f, 0.18f, 0.12f));
				}

				for (int beam = 0; beam < 9; beam++)
				{
					sketch.Box(white, new Vector3(-2f + beam * 0.5f, 2.7f, 0f), new Vector3(0.09f, 0.14f, 3.6f));
				}

				for (int vine = 0; vine < 9; vine++)
				{
					sketch.Ellipsoid(hedge, new Vector3(-2f + vine * 0.5f, 2.78f + 0.06f * (vine % 2), 1.1f - 0.3f * (vine % 3)), new Vector3(0.42f, 0.17f, 0.5f), 5, 8);
				}
			}, Block(-1.9f, -1.4f, 0.2f, 2.5f, 0.2f), Block(1.9f, -1.4f, 0.2f, 2.5f, 0.2f), Block(-1.9f, 1.4f, 0.2f, 2.5f, 0.2f), Block(1.9f, 1.4f, 0.2f, 2.5f, 0.2f));
			Prop("Greenhouse", sketch =>
			{
				Material glass = _library.Plain(0xBFE0DD, 0.9f);
				sketch.Box(stone, new Vector3(0f, 0.25f, 0f), new Vector3(4.2f, 0.5f, 3f));
				sketch.Box(glass, new Vector3(0f, 1.25f, 0f), new Vector3(4f, 1.6f, 2.8f));

				foreach (float side in new[] { -1f, 1f })
				{
					sketch.Slab(glass, new Vector3(-2.05f, 2.05f, side * 1.45f), new Vector3(2.05f, 2.05f, side * 1.45f), new Vector3(2.05f, 3f, 0f), new Vector3(-2.05f, 3f, 0f), 0.05f);
					sketch.Face(glass, Vector3.right * side, new Vector3(side * 2f, 2.05f, -1.4f), new Vector3(side * 2f, 2.05f, 1.4f), new Vector3(side * 2f, 2.97f, 0f));

					for (int bar = 0; bar < 5; bar++)
					{
						float x = -2f + bar;
						sketch.Box(white, new Vector3(x, 1.27f, side * 1.42f), new Vector3(0.07f, 1.6f, 0.06f));
						sketch.Beam(white, new Vector3(x, 2.07f, side * 1.45f), new Vector3(x, 3.02f, 0f), 0.07f, 0.07f);
					}

					sketch.Box(white, new Vector3(0f, 2.05f, side * 1.42f), new Vector3(4.15f, 0.1f, 0.1f));
				}

				sketch.Box(white, new Vector3(0f, 3.02f, 0f), new Vector3(4.2f, 0.1f, 0.12f));
			}, Block(0f, 0f, 4.2f, 2.4f, 3f));
			Prop("MarketStand", sketch =>
			{
				sketch.Box(darkWood, new Vector3(0f, 0.4f, 0f), new Vector3(2f, 0.8f, 0.8f));
				int[] goods = { 0xD9483B, 0xF0A13A, 0x8CBF4A, 0xF2D34F };

				for (int bin = 0; bin < goods.Length; bin++)
				{
					float x = -0.74f + bin * 0.49f;
					sketch.Box(wood, new Vector3(x, 0.88f, 0f), new Vector3(0.45f, 0.18f, 0.74f));

					for (int item = 0; item < 9; item++)
					{
						sketch.Ellipsoid(_library.Plain(goods[bin], 0.3f), new Vector3(x - 0.13f + item % 3 * 0.13f, 0.99f, -0.23f + item / 3 * 0.23f), Vector3.one * 0.085f, 4, 6);
					}
				}
			}, Block(0f, 0f, 2f, 1f, 0.8f));
			Prop("NoticeBoard", sketch =>
			{
				sketch.Box(darkWood, new Vector3(-0.75f, 1f, 0f), new Vector3(0.12f, 2f, 0.12f));
				sketch.Box(darkWood, new Vector3(0.75f, 1f, 0f), new Vector3(0.12f, 2f, 0.12f));
				sketch.Box(wood, new Vector3(0f, 1.35f, 0f), new Vector3(1.5f, 1f, 0.08f));
				sketch.Slab(_library.Shingles(0x4F7F8C), new Vector3(-1f, 2.05f, -0.3f), new Vector3(1f, 2.05f, -0.3f), new Vector3(1f, 2.2f, 0.25f), new Vector3(-1f, 2.2f, 0.25f), 0.08f);
				int[] notes = { 0xFFF6E3, 0xF7D25C, 0x9DD0E8, 0xF2A7B5, 0xFFF6E3 };

				for (int note = 0; note < notes.Length; note++)
				{
					sketch.Box(_library.Plain(notes[note]), new Vector3(-0.55f + note * 0.27f, 1.35f + (note % 2 == 0 ? 0.18f : -0.18f), -0.05f), new Vector3(0.22f, 0.3f, 0.02f));
				}
			}, Block(0f, 0f, 1.65f, 2f, 0.2f));
			Prop("Bollard", sketch =>
			{
				sketch.Cylinder(white, Vector3.zero, 0.13f, 0.11f, 0.8f, 10);
				sketch.Cylinder(_library.Plain(0xD9483B), Vector3.up * 0.55f, 0.135f, 0.13f, 0.12f, 10);
			}, Block(0f, 0f, 0.28f, 0.8f, 0.28f));
			Prop("DistantTree", sketch =>
			{
				Material crown = _library.Hedge(0xA6D870);
				sketch.Cylinder(_library.Plain(0x7D5B45), Vector3.zero, 0.32f, 0.2f, 2.8f, 6);
				sketch.Ellipsoid(crown, new Vector3(0f, 4.6f, 0f), new Vector3(2.3f, 2.2f, 2.2f), 6, 9);
				sketch.Ellipsoid(crown, new Vector3(1.1f, 3.8f, 0.7f), new Vector3(1.5f, 1.3f, 1.5f), 5, 8);
				sketch.Ellipsoid(crown, new Vector3(-1.1f, 3.9f, -0.6f), new Vector3(1.6f, 1.4f, 1.5f), 5, 8);
			});
		}

		private void PatioSet(string name, int color)
		{
			Material white = _library.Plain(White);
			Material canopy = _library.Plain(color);
			Material wood = _library.Planks(WarmWood);

			Prop(name, sketch =>
			{
				sketch.Cylinder(wood, Vector3.up * 0.7f, 0.62f, 0.62f, 0.06f, 16);
				sketch.Cylinder(white, Vector3.zero, 0.3f, 0.06f, 0.1f, 12);
				sketch.Cylinder(white, Vector3.zero, 0.04f, 0.04f, 2.5f, 8);
				const int panels = 8;
				const float radius = 1.5f;

				for (int panel = 0; panel < panels; panel++)
				{
					float from = panel * Mathf.PI * 2f / panels;
					float to = (panel + 1) * Mathf.PI * 2f / panels;
					Vector3 left = new Vector3(Mathf.Cos(from) * radius, 2.15f, Mathf.Sin(from) * radius);
					Vector3 right = new Vector3(Mathf.Cos(to) * radius, 2.15f, Mathf.Sin(to) * radius);
					Material fabric = panel % 2 == 0 ? canopy : white;
					sketch.Face(fabric, Vector3.up, Vector3.up * 2.65f, left, right);
					sketch.Face(fabric, Vector3.down, Vector3.up * 2.62f, left, right);
				}

				for (int chair = 0; chair < 4; chair++)
				{
					Quaternion turn = Quaternion.Euler(0f, 45f + chair * 90f, 0f);
					sketch.Space = Matrix4x4.TRS(turn * Vector3.forward * 1f, turn, Vector3.one);
					sketch.Box(white, new Vector3(0f, 0.44f, 0f), new Vector3(0.44f, 0.05f, 0.44f));
					sketch.Box(canopy, new Vector3(0f, 0.48f, 0f), new Vector3(0.4f, 0.05f, 0.4f));
					sketch.Box(white, new Vector3(0f, 0.7f, 0.2f), new Vector3(0.44f, 0.45f, 0.05f));

					foreach (float x in new[] { -0.18f, 0.18f })
					{
						sketch.Box(white, new Vector3(x, 0.21f, -0.18f), new Vector3(0.05f, 0.42f, 0.05f));
						sketch.Box(white, new Vector3(x, 0.21f, 0.18f), new Vector3(0.05f, 0.42f, 0.05f));
					}
				}

				sketch.Space = Matrix4x4.identity;
			}, Block(0f, 0f, 2.1f, 0.9f, 2.1f));
		}

		private void BuildNature()
		{
			Material fresh = _library.Foliage("Leaves_NormalTree", 0x93CC50, true);
			Material deep = _library.Foliage("Leaves_NormalTree", 0x6BAF4E, true);
			Material lime = _library.Foliage("Leaves_NormalTree", 0xB4D65C, true);
			Material blossom = _library.Foliage("Leaves_NormalTree", 0xFFB9D2, true);
			Material pine = _library.Foliage("Leaves_Pine", 0x5C9E63, true);
			Material petals = _library.Foliage("Flowers", 0xFFFFFF, false);
			Material stems = _library.Foliage("Leaves", 0xFFFFFF, false);
			Material blades = _library.Foliage("Grass", 0x9BD055, true);
			Material bark = _library.Plain(0x86634A, 0.05f);
			Material rock = _library.Plain(0xAFAEA6, 0.1f);

			Plant("TreeFresh", "CommonTree_1", 0.32f, bark, fresh);
			Plant("TreeDeep", "CommonTree_2", 0.32f, bark, deep);
			Plant("TreeLime", "CommonTree_5", 0.32f, bark, lime);
			Plant("TreeTall", "CommonTree_3", 0.32f, bark, fresh);
			Plant("TreeBlossom", "CommonTree_1", 0.32f, bark, blossom);
			Plant("TreeGrand", "TwistedTree_1", 0f, bark, deep);
			Plant("Pine", "Pine_1", 0.32f, bark, pine);
			Plant("PineWide", "Pine_2", 0.32f, bark, pine);
			Plant("Bush", "Bush_Common", 0f, deep);
			Plant("BushFresh", "Bush_Common", 0f, fresh);
			Plant("BushFlowers", "Bush_Common_Flowers", 0f, fresh, petals);
			Plant("FlowersPink", "Flower_3_Group", 0f, petals, stems);
			Plant("FlowersYellow", "Flower_4_Group", 0f, stems, petals);
			Plant("GroundViolet", "Plant_7_Big", 0f, stems);
			Plant("GrassTuft", "Grass_Common_Short", 0f, blades);
			Plant("Rock", "Rock_Medium_1", 0f, rock);
			Plant("RockFlat", "Rock_Medium_2", 0f, rock);
		}

		private void Plant(string name, string source, float trunkRadius, params Material[] materials)
		{
			GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(NatureFolder + source + ".fbx")
				?? throw new InvalidOperationException("Missing nature model " + source);

			SavePrefab(name, root =>
			{
				foreach (MeshRenderer original in model.GetComponentsInChildren<MeshRenderer>())
				{
					Mesh mesh = original.GetComponent<MeshFilter>().sharedMesh;

					if (mesh.subMeshCount != materials.Length)
					{
						throw new InvalidOperationException(source + " has " + mesh.subMeshCount + " material slots.");
					}

					GameObject part = new GameObject("Model");
					part.transform.SetParent(root, false);
					part.transform.SetPositionAndRotation(original.transform.position, original.transform.rotation);
					part.transform.localScale = original.transform.lossyScale;
					part.AddComponent<MeshFilter>().sharedMesh = mesh;
					part.AddComponent<MeshRenderer>().sharedMaterials = materials;
				}

				if (trunkRadius > 0f)
				{
					CapsuleCollider trunk = root.gameObject.AddComponent<CapsuleCollider>();
					trunk.center = Vector3.up;
					trunk.height = 2f;
					trunk.radius = trunkRadius;
				}
			});
		}
	}
}
