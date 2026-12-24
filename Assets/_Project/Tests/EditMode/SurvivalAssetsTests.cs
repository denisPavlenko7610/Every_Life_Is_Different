using System.Collections.Generic;
using LifeSim.Editor.Survival;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Tests
{
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	public sealed class SurvivalAssetsTests
	{
		private const float GroundToleranceMeters = 0.02f;
		private const int MaxTriangles = 40000;
		private const int MaxSeaplaneTriangles = 80000;
		private const float StandingHeight = 1.8f;

		private static readonly Dictionary<string, Vector3> MaxSizes = new Dictionary<string, Vector3>
		{
			{ "camp_fire", new Vector3(1.1f, 0.6f, 1.1f) },
			{ "camp_lean_to", new Vector3(3.2f, 2.5f, 2.7f) },
			{ "camp_water_collector", new Vector3(1.7f, 1.5f, 1.7f) },
			{ "camp_drying_rack", new Vector3(1.9f, 1.6f, 0.8f) },
			{ "camp_receiver_mast", new Vector3(2.8f, 5.1f, 2.8f) },
			{ "raft", new Vector3(3.2f, 3.7f, 4.8f) },
			{ "station_fork_1", new Vector3(0.16f, 0.62f, 0.09f) },
			{ "station_fork_2", new Vector3(0.16f, 0.62f, 0.09f) },
			{ "station_fork_3", new Vector3(0.16f, 0.62f, 0.09f) },
			{ "station_fork_4", new Vector3(0.16f, 0.62f, 0.09f) },
			{ "station_fork_5", new Vector3(0.16f, 0.62f, 0.09f) },
			{ "station_console", new Vector3(2.45f, 1.36f, 1f) },
			{ "station_tape_recorder", new Vector3(0.47f, 0.47f, 0.27f) },
			{ "station_generator", new Vector3(1.6f, 1.1f, 1f) },
			{ "station_switchboard", new Vector3(1.05f, 1.65f, 0.55f) },
			{ "camp_fishing_rod", new Vector3(0.12f, 0.2f, 1.9f) },
			{ "seaplane", new Vector3(17.2f, 4.1f, 12.1f) },
			{ "seaplane_wreck", new Vector3(20f, 5f, 17f) }
		};

		private static readonly Dictionary<string, string[]> Roles = new Dictionary<string, string[]>
		{
			{ "camp_fire", new[] { "approach", "cook", "sit_1", "sit_2", "sit_3", "sit_4" } },
			{ "camp_lean_to", new[] { "approach", "shelter_1", "shelter_2" } },
			{ "camp_water_collector", new[] { "approach", "collect", "water_level_min", "water_level_max" } },
			{ "camp_drying_rack", new[] { "approach", "hang_slot_1", "hang_slot_9" } },
			{ "camp_receiver_mast", new[] { "approach", "wire_end" } },
			{ "raft", new[] { "approach", "board", "steer", "sail_handle", "passenger_1", "passenger_2", "passenger_3" } },
			{ "station_fork_1", new[] { "grip" } },
			{ "station_fork_2", new[] { "grip" } },
			{ "station_fork_3", new[] { "grip" } },
			{ "station_fork_4", new[] { "grip" } },
			{ "station_fork_5", new[] { "grip" } },
			{ "station_console", new[] { "approach", "fork_socket", "knob_1", "knob_2", "knob_3", "switch", "wrench" } },
			{ "station_tape_recorder", new[] { "approach", "keys", "reel_left", "reel_right" } },
			{ "station_generator", new[] { "approach", "crank", "refuel", "cable_end", "switchboard_spot" } },
			{ "station_switchboard", new[] { "approach", "socket", "switch_1", "switch_2", "switch_3" } },
			{ "camp_fishing_rod", new[] { "grip_right", "tip" } },
			{ "seaplane", new[] { "approach", "float_step", "door_inside", "door_handle", "pilot", "copilot", "instruments", "radio", "seat_1", "seat_8" } },
			{ "seaplane_wreck", new[] { "approach", "beam_grip_low", "beam_grip_high", "door_handle", "instruments", "radio" } }
		};

		private static IEnumerable<string> Ids()
		{
			return SurvivalPrefabBuilder.Ids;
		}

		[TestCaseSource(nameof(Ids))]
		public void PrefabStandsOnGroundWithinItsSizeAndBudget(string id)
		{
			GameObject prefab = Load(id);
			MeshRenderer[] renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
			Assert.Greater(renderers.Length, 0);
			Bounds bounds = TightBounds(prefab);
			int triangles = 0;

			foreach (MeshRenderer renderer in renderers)
			{
				Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
				Assert.IsNotNull(mesh, renderer.name);

				for (int index = 0; index < mesh.subMeshCount; index++)
				{
					triangles += (int)mesh.GetIndexCount(index) / 3;
				}

				foreach (Material material in renderer.sharedMaterials)
				{
					Assert.IsNotNull(material, renderer.name);
					Assert.AreNotEqual("Hidden/InternalErrorShader", material.shader.name, renderer.name);
				}
			}

			Vector3 limit = MaxSizes[id];
			Assert.AreEqual(0f, bounds.min.y, GroundToleranceMeters);
			Assert.LessOrEqual(bounds.size.x, limit.x);
			Assert.LessOrEqual(bounds.size.y, limit.y);
			Assert.LessOrEqual(bounds.size.z, limit.z);
			Assert.LessOrEqual(triangles, id.StartsWith("seaplane") ? MaxSeaplaneTriangles : MaxTriangles);
		}

		[TestCaseSource(nameof(Ids))]
		public void PrefabHasAnchorsAndColliders(string id)
		{
			GameObject prefab = Load(id);

			foreach (string role in Roles[id])
			{
				Assert.IsNotNull(prefab.transform.Find(SurvivalPrefabBuilder.AnchorsName + "/" + SurvivalPrefabBuilder.AnchorPrefix + role), role);
			}

			Assert.Greater(prefab.GetComponentsInChildren<Collider>().Length, 0);
		}

		[Test]
		public void FireShowsOneStateAtATime()
		{
			Transform model = Load("camp_fire").transform.Find(SurvivalPrefabBuilder.ModelName);

			Assert.IsTrue(model.Find("State_Laid").gameObject.activeSelf);
			Assert.IsFalse(model.Find("State_Burning").gameObject.activeSelf);
			Assert.IsFalse(model.Find("State_Embers").gameObject.activeSelf);
			Assert.IsNotNull(model.Find("State_Burning").GetComponentInChildren<ParticleSystem>(true));
		}

		[Test]
		public void RaftIsBuiltFromFivePartsWithMovingSailAndOar()
		{
			GameObject prefab = Load("raft");
			Transform model = prefab.transform.Find(SurvivalPrefabBuilder.ModelName);

			foreach (string part in new[] { "Part_1_Logs", "Part_2_Deck", "Part_3_MastStep", "Part_4_Sail", "Part_5_Rudder" })
			{
				Assert.IsNotNull(model.Find(part), part);
			}

			Transform mast = prefab.transform.Find(SurvivalPrefabBuilder.CollidersName + "/Post");
			Assert.AreEqual(mast.position.x, model.Find("Part_4_Sail").position.x, 0.01f);
			Assert.AreEqual(mast.position.z, model.Find("Part_4_Sail").position.z, 0.01f);
			Assert.Greater(model.Find("Part_5_Rudder/Rudder_Oar").position.y, 1f);
		}

		[TestCase("station_console", "Panel/Knob_1", "Panel/Knob_2", "Panel/Knob_3", "Panel/Wave_1", "Panel/Wave_2", "Panel/Wave_3", "Panel/Switch_Lever", "Panel/Gauge_Needle", "Bolts_Loose", "Bolts_Fixed", "Wrench")]
		[TestCase("station_tape_recorder", "Reel_Left", "Reel_Right", "Tape_Left", "Tape_Right", "Tape_Path", "Key_1", "Key_2", "Key_3", "Key_4", "Key_5")]
		[TestCase("station_generator", "Flywheel", "Cable_Loose", "Cable_Plugged")]
		[TestCase("station_switchboard", "Switch_Lever_1", "Switch_Lever_2", "Switch_Lever_3", "Lamp_Lit_1", "Lamp_Lit_2", "Lamp_Lit_3")]
		[TestCase("camp_fishing_rod", "Rod", "Line_On_Rod", "Tackle_Stowed", "Tackle_Cast/Line", "Tackle_Cast/Float")]
		[TestCase("seaplane", "Hull/Fuselage", "Wing_Left", "Wing_Right", "Tail", "Float_Left", "Float_Right", "Hull/Door", "Hull/Cockpit_Door", "Hull/Propeller", "Hull/Dashboard/Radio", "Hull/Dashboard/Yoke_Left", "Hull/Dashboard/Yoke_Right", "Hull/Dashboard/Throttle")]
		[TestCase("seaplane_wreck", "Hull/Fuselage", "Hull/Wing_Right", "Hull/Wing_Left_Stub", "Wing_Left_Torn", "Tail", "Float_Ashore", "Hull/Door", "Hull/Dashboard/Radio", "Beam")]
		public void StationItemHasItsMovingParts(string id, params string[] parts)
		{
			Transform model = Load(id).transform.Find(SurvivalPrefabBuilder.ModelName);

			foreach (string part in parts)
			{
				Transform found = model.Find(part);
				Assert.IsNotNull(found, part);
				Assert.IsNotNull(found.GetComponent<MeshRenderer>(), part);
			}
		}

		[TestCase("station_console", "Panel/Knob_1", "Panel/Knob_2")]
		[TestCase("station_console", "Panel/Knob_2", "Panel/Knob_3")]
		[TestCase("station_switchboard", "Switch_Lever_1", "Switch_Lever_2")]
		[TestCase("station_switchboard", "Switch_Lever_2", "Switch_Lever_3")]
		[TestCase("station_tape_recorder", "Reel_Left", "Reel_Right")]
		[TestCase("station_tape_recorder", "Key_1", "Key_5")]
		public void PartsReadLeftToRightForThePersonInFront(string id, string left, string right)
		{
			Transform model = Load(id).transform.Find(SurvivalPrefabBuilder.ModelName);

			Assert.Greater(model.Find(left).position.x, model.Find(right).position.x);
		}

		[Test]
		public void ConsoleStartsWithEmptyCradleThatFitsTheFork()
		{
			GameObject console = Load("station_console");
			Transform model = console.transform.Find(SurvivalPrefabBuilder.ModelName);
			Vector3 socket = console.transform.Find(SurvivalPrefabBuilder.AnchorsName + "/Anchor_fork_socket").position;
			Bounds bolts = model.Find("Bolts_Fixed").GetComponent<MeshRenderer>().bounds;

			Assert.IsTrue(model.Find("Bolts_Loose").gameObject.activeSelf);
			Assert.IsFalse(model.Find("Bolts_Fixed").gameObject.activeSelf);
			Assert.AreEqual(socket.x, bolts.center.x, 0.005f);
			Assert.AreEqual(socket.z, bolts.center.z, 0.005f);
		}

		[TestCase("seaplane")]
		[TestCase("seaplane_wreck")]
		public void StoryInstrumentsHaveTheirOwnNeedles(string id)
		{
			Transform dashboard = Load(id).transform.Find(SurvivalPrefabBuilder.ModelName + "/Hull/Dashboard");

			foreach (string needle in new[] { "Needle_Clock_Hour", "Needle_Clock_Minute", "Needle_Compass", "Needle_Altimeter" })
			{
				Assert.IsNotNull(dashboard.Find(needle), needle);
			}
		}

		[Test]
		public void SeaplaneCabinLetsAnAdultStand()
		{
			GameObject seaplane = Load("seaplane");
			float floor = seaplane.transform.Find(SurvivalPrefabBuilder.AnchorsName + "/Anchor_door_inside").position.y;
			float ceiling = seaplane.transform.Find(SurvivalPrefabBuilder.ModelName + "/Hull/Cabin_Light").GetComponent<MeshRenderer>().bounds.min.y;

			Assert.GreaterOrEqual(ceiling - floor, StandingHeight);
		}

		[Test]
		public void GeneratorPlugReachesTheSwitchboardSocket()
		{
			GameObject generator = Load("station_generator");
			Vector3 spot = generator.transform.Find(SurvivalPrefabBuilder.AnchorsName + "/Anchor_switchboard_spot").position;
			Vector3 socket = spot + Load("station_switchboard").transform.Find(SurvivalPrefabBuilder.AnchorsName + "/Anchor_socket").position;
			Bounds cable = generator.transform.Find(SurvivalPrefabBuilder.ModelName + "/Cable_Plugged").GetComponent<MeshRenderer>().bounds;

			Assert.Less(cable.min.x, socket.x);
			Assert.AreEqual(socket.x, cable.min.x, 0.05f);
		}

		[Test]
		public void WaterStaysInsideTheBucketBetweenItsLevels()
		{
			GameObject prefab = Load("camp_water_collector");
			Transform water = prefab.transform.Find(SurvivalPrefabBuilder.ModelName + "/Bucket/Water");
			Transform anchors = prefab.transform.Find(SurvivalPrefabBuilder.AnchorsName);

			Assert.Greater(water.position.y, anchors.Find("Anchor_water_level_min").position.y);
			Assert.Less(water.position.y, anchors.Find("Anchor_water_level_max").position.y);
		}

		[Test]
		public void BuildAgainKeepsPrefabsAndMeshes()
		{
			Dictionary<string, string> before = Snapshot();
			SurvivalPrefabBuilder.Build();

			CollectionAssert.AreEqual(before, Snapshot());
		}

		private static Dictionary<string, string> Snapshot()
		{
			Dictionary<string, string> hashes = new Dictionary<string, string>();

			foreach (string guid in AssetDatabase.FindAssets(string.Empty, new[] { SurvivalPrefabBuilder.OutputFolder, SurvivalPrefabBuilder.MeshFolder }))
			{
				string path = AssetDatabase.GUIDToAssetPath(guid);
				hashes[path] = guid + AssetDatabase.GetAssetDependencyHash(path);
			}

			return hashes;
		}

		private static Bounds TightBounds(GameObject prefab)
		{
			Bounds bounds = new Bounds();
			bool isEmpty = true;

			foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
			{
				if (!IsShown(filter.transform))
				{
					continue;
				}

				foreach (Vector3 vertex in filter.sharedMesh.vertices)
				{
					Vector3 point = filter.transform.TransformPoint(vertex);

					if (isEmpty)
					{
						bounds = new Bounds(point, Vector3.zero);
						isEmpty = false;
					}

					bounds.Encapsulate(point);
				}
			}

			return bounds;
		}

		private static bool IsShown(Transform part)
		{
			while (part != null)
			{
				if (!part.gameObject.activeSelf)
				{
					return false;
				}

				part = part.parent;
			}

			return true;
		}

		private static GameObject Load(string id)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SurvivalPrefabBuilder.PrefabPath(id));
			Assert.IsNotNull(prefab, id);

			return prefab;
		}
	}
}
