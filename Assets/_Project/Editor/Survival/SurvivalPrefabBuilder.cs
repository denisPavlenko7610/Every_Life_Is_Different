using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.Survival
{
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	public static class SurvivalPrefabBuilder
	{
		public const string MenuPath = "LifeSim/Survival/Build Prefabs";
		public const string OutputFolder = "Assets/_Project/Prefabs/Survival";
		public const string MeshFolder = "Assets/_Project/Art/Survival/Meshes";
		public const string ModelName = "Model";
		public const string AnchorsName = "Anchors";
		public const string AnchorPrefix = "Anchor_";
		public const string CollidersName = "Colliders";

		private static readonly Dictionary<string, Action<CampAssembly>> Items = new Dictionary<string, Action<CampAssembly>>
		{
			{ "camp_fire", CampItems.BuildFire },
			{ "camp_lean_to", CampItems.BuildLeanTo },
			{ "camp_water_collector", CampItems.BuildWaterCollector },
			{ "camp_drying_rack", CampItems.BuildDryingRack },
			{ "camp_receiver_mast", CampItems.BuildReceiverMast },
			{ "raft", CampItems.BuildRaft },
			{ "camp_fishing_rod", CampItems.BuildFishingRod },
			{ "station_fork_1", assembly => StationItems.BuildFork(assembly, 1) },
			{ "station_fork_2", assembly => StationItems.BuildFork(assembly, 2) },
			{ "station_fork_3", assembly => StationItems.BuildFork(assembly, 3) },
			{ "station_fork_4", assembly => StationItems.BuildFork(assembly, 4) },
			{ "station_fork_5", assembly => StationItems.BuildFork(assembly, 5) },
			{ "station_console", StationItems.BuildConsole },
			{ "station_tape_recorder", StationItems.BuildTapeRecorder },
			{ "station_generator", StationItems.BuildGenerator },
			{ "station_switchboard", StationItems.BuildSwitchboard },
			{ "seaplane", SeaplaneItems.BuildSeaplane },
			{ "seaplane_wreck", SeaplaneItems.BuildWreck }
		};

		public static IReadOnlyCollection<string> Ids => Items.Keys;

		public static string PrefabPath(string id)
		{
			return OutputFolder + "/" + id + ".prefab";
		}

		[MenuItem(MenuPath)]
		public static void Build()
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Debug.LogError("Survival prefab build is not available in Play mode.");

				return;
			}

			EnsureFolder(OutputFolder);
			EnsureFolder(MeshFolder);
			CampMaterials materials = new CampMaterials();

			foreach (KeyValuePair<string, Action<CampAssembly>> item in Items)
			{
				if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(item.Key)) != null)
				{
					continue;
				}

				CampAssembly assembly = new CampAssembly(item.Key, MeshFolder, materials);

				try
				{
					item.Value(assembly);
					PrefabUtility.SaveAsPrefabAsset(assembly.Root, PrefabPath(item.Key));
				}
				finally
				{
					UnityEngine.Object.DestroyImmediate(assembly.Root);
				}
			}

			AssetDatabase.SaveAssets();
		}

		private static void EnsureFolder(string path)
		{
			if (AssetDatabase.IsValidFolder(path))
			{
				return;
			}

			int split = path.LastIndexOf('/');
			EnsureFolder(path.Substring(0, split));
			AssetDatabase.CreateFolder(path.Substring(0, split), path.Substring(split + 1));
		}
	}
}
