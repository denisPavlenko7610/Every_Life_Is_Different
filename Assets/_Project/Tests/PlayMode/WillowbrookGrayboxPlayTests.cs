using System.Collections;
using System.Linq;
using LifeSim.Infrastructure.Content;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LifeSim.PlayModeTests
{
	public sealed class WillowbrookGrayboxPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Willowbrook.unity";
		private const string ManifestPath = "Assets/_Project/Content/World/town_willowbrook.asset";
		private const string RootName = "__GeneratedByWillowbrookGrayboxBuilder";

		[UnityTest]
		public IEnumerator LoadedTownMatchesManifestAndEveryDoorConnectsToThePedestrianNetwork()
		{
			CityLayoutData layout = AssetDatabase.LoadAssetAtPath<CityLayoutAsset>(ManifestPath).ReadLayout();
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;

			GameObject root = GameObject.Find(RootName);
			Assert.IsNotNull(root);
			Transform locations = root.transform.Find("Locations");
			Transform environment = root.transform.Find("Environment");
			Assert.AreEqual(17, locations.childCount);
			Assert.AreEqual(320f, environment.Find("Ground").localScale.x);
			Assert.AreEqual(320f, environment.Find("Ground").localScale.z);
			Assert.AreEqual(232f, environment.Find("Active bounds").localScale.x);
			Assert.AreEqual(232f, environment.Find("Active bounds").localScale.z);

			int agentId = Enumerable.Range(0, NavMesh.GetSettingsCount())
				.Select(index => NavMesh.GetSettingsByIndex(index).agentTypeID)
				.Single(id => NavMesh.GetSettingsNameFromID(id) == "Person");
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = agentId, areaMask = NavMesh.AllAreas };
			NavMeshBuildSettings person = NavMesh.GetSettingsByID(agentId);
			Vector3 parkSidewalk = locations.Find(layout.cityId + ".park/entrance_n/Sidewalk").position;
			int verified = 0;

			foreach (LayoutLot lot in layout.lots)
			{
				Transform instance = locations.Find(layout.cityId + "." + lot.id);
				Assert.IsNotNull(instance, lot.id);
				Bounds footprint = instance.Find("Lot footprint").GetComponent<Renderer>().bounds;
				Assert.AreEqual(lot.bounds.minX, footprint.min.x, 0.02f, lot.id);
				Assert.AreEqual(lot.bounds.maxX, footprint.max.x, 0.02f, lot.id);
				Assert.AreEqual(lot.bounds.minZ, footprint.min.z, 0.02f, lot.id);
				Assert.AreEqual(lot.bounds.maxZ, footprint.max.z, 0.02f, lot.id);

				foreach (LayoutEntrance entry in lot.entrances)
				{
					Transform marker = instance.Find(entry.id);
					Assert.IsNotNull(marker, lot.id + "." + entry.id);
					Vector3 inside = marker.Find("Inside").position;
					Vector3 sidewalk = marker.Find("Sidewalk").position;
					Vector3 horizontal = Vector3.ProjectOnPlane(sidewalk - inside, Vector3.up).normalized;
					Vector3 capsuleBottom = inside + Vector3.up * (person.agentRadius + 0.025f);
					Vector3 capsuleTop = inside + Vector3.up * (1.75f - person.agentRadius);
					string id = lot.id + "." + entry.id;
					Assert.IsFalse(Physics.CapsuleCast(capsuleBottom, capsuleTop, person.agentRadius,
						horizontal, Vector3.Distance(inside, sidewalk), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), id);
					AssertCompletePath(inside, sidewalk, filter, id);
					AssertCompletePath(sidewalk, parkSidewalk, filter, id);
					verified++;
				}
			}

			Assert.AreEqual(22, verified);
			Assert.IsFalse(NavMesh.SamplePosition(new Vector3(0f, 0f, 125f), out _, 1f, filter));
		}

		private static void AssertCompletePath(Vector3 from, Vector3 to, NavMeshQueryFilter filter, string id)
		{
			Assert.IsTrue(NavMesh.SamplePosition(from, out NavMeshHit start, 0.35f, filter), "Start " + id);
			Assert.IsTrue(NavMesh.SamplePosition(to, out NavMeshHit end, 0.35f, filter), "End " + id);
			NavMeshPath route = new NavMeshPath();
			Assert.IsTrue(NavMesh.CalculatePath(start.position, end.position, filter, route), id);
			Assert.AreEqual(NavMeshPathStatus.PathComplete, route.status, id);
		}
	}
}
