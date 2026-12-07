using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.Prototype
{
	public sealed class VisualPrototypeConfig : ScriptableObject
	{
		public const string AssetPath = "Assets/_Project/Editor/Build/Prototypes/VisualPrototypeConfig.asset";

		private const string SushiRoot = "Assets/ThirdPartyAssets/Packs/Sushi Restaurant Kit - May 2023/";
		private const string DowntownRoot = "Assets/ThirdPartyAssets/Packs/Downtown City MegaKit[Standard]/Exports/FBX (Unity)/";
		private const string NatureRoot = "Assets/ThirdPartyAssets/Packs/Stylized Nature MegaKit[Standard]/FBX (Unity)/";
		private const string HouseRoot = "Assets/ThirdPartyAssets/Packs/Ultimate House Interior Pack - June 2020-20261207T115214Z-1-001/Ultimate House Interior Pack - June 2020/FBX/";
		private const string MenRoot = "Assets/ThirdPartyAssets/Characters/Ultimate Modular Men- Feb 2022-20261207T115237Z-1-001/Ultimate Modular Men- Feb 2022/Individual Characters/FBX/";
		private const string WomenRoot = "Assets/ThirdPartyAssets/Characters/Ultimate Modular Women - April 2022-20261207T115250Z-1-001/Ultimate Modular Women - April 2022/Individual Characters/FBX/";
		private const string SushiTexturePath = SushiRoot + "Sushi_Atlas.png";

		[Header("Interior kit")]
		public float InteriorKitScale = 0.5f;
		public Texture2D InteriorAtlas;

		[Header("Apartment shell (required)")]
		public GameObject FloorMain;
		public GameObject FloorKitchen;
		public GameObject WallPlain;
		public GameObject WallDoor;
		public GameObject WallWindow;

		[Header("Furniture (required)")]
		public GameObject Sofa;
		public GameObject Table;
		public GameObject ChairTall;
		public GameObject ChairRound;
		public GameObject Fridge;
		public GameObject Oven;
		public GameObject CounterSink;
		public GameObject CounterEnd;

		[Header("Decor (optional)")]
		public GameObject CabinetShelves;
		public GameObject CoffeeTable;
		public GameObject Carpet;
		public GameObject Painting;
		public GameObject PlantTall;
		public GameObject PlantLow;
		public GameObject FloorLamp;

		[Header("Street fragment (optional)")]
		public GameObject Sidewalk;
		public GameObject Asphalt;
		public GameObject FacadeGroundWindow;
		public GameObject FacadeDoorFrame;
		public GameObject FacadeUpperWindow;
		public GameObject FacadeCornice;
		public GameObject Planter;
		public GameObject Bollard;
		public GameObject Manhole;
		public GameObject TreeLarge;
		public GameObject Bush;

		[Header("Bed and people: an empty slot builds a labelled placeholder")]
		public GameObject Bed;
		public GameObject Nightstand;
		public GameObject CharacterA;
		public GameObject CharacterB;

		public static VisualPrototypeConfig LoadOrCreate(out List<string> messages)
		{
			messages = new List<string>();
			VisualPrototypeConfig config = AssetDatabase.LoadAssetAtPath<VisualPrototypeConfig>(AssetPath);

			if (config == null)
			{
				EnsureFolder("Assets/_Project/Editor/Build/Prototypes");
				config = CreateInstance<VisualPrototypeConfig>();
				AssetDatabase.CreateAsset(config, AssetPath);
				messages.Add("Created " + AssetPath);
			}

			bool changed = false;
			changed |= Fill(ref config.InteriorAtlas, SushiTexturePath, messages);
			changed |= Fill(ref config.FloorMain, SushiRoot + "Environment/FBX/Floor_Wood.fbx", messages);
			changed |= Fill(ref config.FloorKitchen, SushiRoot + "Environment/FBX/Floor_Kitchen1.fbx", messages);
			changed |= Fill(ref config.WallPlain, SushiRoot + "Environment/FBX/Wall_Normal.fbx", messages);
			changed |= Fill(ref config.WallDoor, SushiRoot + "Environment/FBX/Wall_Door.fbx", messages);
			changed |= Fill(ref config.WallWindow, SushiRoot + "Environment/FBX/Wall_Shoji.fbx", messages);
			changed |= Fill(ref config.Sofa, SushiRoot + "Environment/FBX/Environment_Sofa.fbx", messages);
			changed |= Fill(ref config.Table, SushiRoot + "Environment/FBX/Environment_Table.fbx", messages);
			changed |= Fill(ref config.ChairTall, SushiRoot + "Environment/FBX/Environment_Chair1.fbx", messages);
			changed |= Fill(ref config.ChairRound, SushiRoot + "Environment/FBX/Environment_Chair2.fbx", messages);
			changed |= Fill(ref config.Fridge, SushiRoot + "Environment/FBX/Environment_Fridge.fbx", messages);
			changed |= Fill(ref config.Oven, SushiRoot + "Environment/FBX/Environment_Oven.fbx", messages);
			changed |= Fill(ref config.CounterSink, SushiRoot + "Environment/FBX/Environment_Counter_Sink.fbx", messages);
			changed |= Fill(ref config.CounterEnd, SushiRoot + "Environment/FBX/Environment_Counter_End.fbx", messages);
			changed |= Fill(ref config.CabinetShelves, SushiRoot + "Environment/FBX/Environment_Cabinet_Shelves.fbx", messages);
			changed |= Fill(ref config.CoffeeTable, SushiRoot + "Environment/FBX/Environment_Bench.fbx", messages);
			changed |= Fill(ref config.Carpet, SushiRoot + "Decoration/FBX/Decoration_Carpet.fbx", messages);
			changed |= Fill(ref config.Painting, SushiRoot + "Decoration/FBX/Decoration_Painting_Small.fbx", messages);
			changed |= Fill(ref config.PlantTall, SushiRoot + "Decoration/FBX/Decoration_Plant2.fbx", messages);
			changed |= Fill(ref config.PlantLow, SushiRoot + "Decoration/FBX/Decoration_Plant1.fbx", messages);
			changed |= Fill(ref config.FloorLamp, SushiRoot + "Decoration/FBX/Decoration_Light.fbx", messages);
			changed |= Fill(ref config.Sidewalk, DowntownRoot + "Sidewalk_Straight_3m.fbx", messages);
			changed |= Fill(ref config.Asphalt, DowntownRoot + "Street_Asphalt_6x6.fbx", messages);
			changed |= Fill(ref config.FacadeGroundWindow, DowntownRoot + "Trim_FirstFloor_Window_001.fbx", messages);
			changed |= Fill(ref config.FacadeDoorFrame, DowntownRoot + "DoorFrame_Wooden.fbx", messages);
			changed |= Fill(ref config.FacadeUpperWindow, DowntownRoot + "Brick_Window_Square_Single.fbx", messages);
			changed |= Fill(ref config.FacadeCornice, DowntownRoot + "Cornice_Brick_Center.fbx", messages);
			changed |= Fill(ref config.Planter, DowntownRoot + "Sidewalk_Planter.fbx", messages);
			changed |= Fill(ref config.Bollard, DowntownRoot + "Prop_Bollard.fbx", messages);
			changed |= Fill(ref config.Manhole, DowntownRoot + "Prop_ManholeCover.fbx", messages);
			changed |= Fill(ref config.TreeLarge, NatureRoot + "CommonTree_1.fbx", messages);
			changed |= Fill(ref config.Bush, NatureRoot + "Bush_Common_Flowers.fbx", messages);
			changed |= Fill(ref config.Bed, HouseRoot + "Bed_King.fbx", messages);
			changed |= Fill(ref config.Nightstand, HouseRoot + "NightStand_1.fbx", messages);
			changed |= Fill(ref config.CharacterA, MenRoot + "Casual_Hoodie.fbx", messages);
			changed |= Fill(ref config.CharacterB, WomenRoot + "Casual.fbx", messages);

			if (changed)
			{
				EditorUtility.SetDirty(config);
				AssetDatabase.SaveAssets();
			}

			return config;
		}

		public List<string> FindMissingRequired()
		{
			List<string> missing = new List<string>();
			Require(InteriorAtlas, nameof(InteriorAtlas), missing);
			Require(FloorMain, nameof(FloorMain), missing);
			Require(FloorKitchen, nameof(FloorKitchen), missing);
			Require(WallPlain, nameof(WallPlain), missing);
			Require(WallDoor, nameof(WallDoor), missing);
			Require(WallWindow, nameof(WallWindow), missing);
			Require(Sofa, nameof(Sofa), missing);
			Require(Table, nameof(Table), missing);
			Require(ChairTall, nameof(ChairTall), missing);
			Require(ChairRound, nameof(ChairRound), missing);
			Require(Fridge, nameof(Fridge), missing);
			Require(Oven, nameof(Oven), missing);
			Require(CounterSink, nameof(CounterSink), missing);
			Require(CounterEnd, nameof(CounterEnd), missing);

			if (!(InteriorKitScale > 0f) || float.IsInfinity(InteriorKitScale))
			{
				missing.Add(nameof(InteriorKitScale) + " must be positive");
			}

			return missing;
		}

		public bool HasAllRealPeopleAndBed()
		{
			return Bed != null && CharacterA != null && CharacterB != null;
		}

		private static void Require(Object value, string slotName, List<string> missing)
		{
			if (value == null)
			{
				missing.Add(slotName);
			}
		}

		private static bool Fill<T>(ref T slot, string path, List<string> messages) where T : Object
		{
			if (slot != null)
			{
				return false;
			}

			T asset = AssetDatabase.LoadAssetAtPath<T>(path);

			if (asset == null)
			{
				messages.Add("Missing on disk, slot left empty: " + path);

				return false;
			}

			slot = asset;

			return true;
		}

		private static void EnsureFolder(string folder)
		{
			if (AssetDatabase.IsValidFolder(folder))
			{
				return;
			}

			string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
			EnsureFolder(parent);
			AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
		}
	}
}
