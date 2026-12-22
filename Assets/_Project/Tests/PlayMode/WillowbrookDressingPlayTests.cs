using System.Collections;
using System.Linq;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Interaction;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LifeSim.PlayModeTests
{
	public sealed class WillowbrookDressingPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Willowbrook.unity";
		private const string RootName = "__GeneratedByWillowbrookGrayboxBuilder";
		private const string DressingName = "__GeneratedByWillowbrookDressingBuilder";
		private const string ExclusionSuffix = " exclusion";

		[UnityTest]
		public IEnumerator EveryLotIsDressedAndTheGrayboxStaysHidden()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;

			Transform root = GameObject.Find(RootName).transform;
			Transform dressing = root.Find(DressingName);
			Assert.IsNotNull(dressing);
			Assert.AreEqual(17, dressing.Find("Lots").childCount);

			foreach (Transform location in root.Find("Locations"))
			{
				string lotId = location.name.Split('.').Last();
				Transform lot = dressing.Find("Lots/" + lotId);
				Assert.IsNotNull(lot, lotId);
				Assert.Greater(lot.GetComponentsInChildren<MeshRenderer>().Length, 10, lotId);
			}

			foreach (string group in new[] { "Environment", "Locations" })
			{
				Assert.IsFalse(root.Find(group).GetComponentsInChildren<MeshRenderer>(true).Any(renderer => renderer.enabled), group);
			}

			foreach (MeshRenderer renderer in dressing.GetComponentsInChildren<MeshRenderer>(true))
			{
				Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
				Assert.IsNotNull(mesh, renderer.name);
				Assert.AreEqual(mesh.subMeshCount, renderer.sharedMaterials.Length, renderer.name);
				Assert.IsFalse(renderer.sharedMaterials.Any(material => material == null), renderer.name);
			}
		}

		[UnityTest]
		public IEnumerator WaterIsNotWalkable()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;

			Transform lots = GameObject.Find(RootName).transform.Find(DressingName + "/Lots");
			Transform[] water = lots.GetComponentsInChildren<Transform>().Where(area => area.name.EndsWith(ExclusionSuffix)).ToArray();
			int agentId = Enumerable.Range(0, NavMesh.GetSettingsCount())
				.Select(index => NavMesh.GetSettingsByIndex(index).agentTypeID)
				.Single(id => NavMesh.GetSettingsNameFromID(id) == "Person");
			NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = agentId, areaMask = NavMesh.AllAreas };
			Assert.Greater(water.Length, 1);

			foreach (Transform area in water)
			{
				Assert.IsFalse(NavMesh.SamplePosition(area.position, out _, 1f, filter), area.parent.name);
			}
		}

		[UnityTest]
		public IEnumerator EveryBodyOfWaterFillsAnOpenBasin()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;

			Transform dressing = GameObject.Find(RootName).transform.Find(DressingName);
			MeshRenderer[] surfaces = dressing.GetComponentsInChildren<MeshRenderer>().Where(renderer => renderer.name == "Water").ToArray();
			MeshFilter townGround = dressing.Find("Terrain/Town ground").GetComponent<MeshFilter>();
			Assert.Greater(surfaces.Length, 1);

			foreach (MeshRenderer water in surfaces)
			{
				Transform lot = water.transform.parent;
				Vector3 center = water.bounds.center;
				Assert.Less(center.y, 0f, lot.name);
				Assert.IsNull(HighestSurface(townGround, center), lot.name);
				float? bottom = HighestSurface(lot.Find("Ground").GetComponent<MeshFilter>(), center);
				Assert.IsNotNull(bottom, lot.name);
				Assert.Less(bottom.Value, center.y - 0.8f, lot.name);
			}
		}

		[UnityTest]
		public IEnumerator DoorOpensForACharacterAndClosesBehind()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;

			CharacterView resident = Object.FindAnyObjectByType<CharacterView>();
			ProximityDoor door = Object.FindObjectsByType<ProximityDoor>()
				.OrderBy(candidate => (candidate.transform.position - resident.transform.position).sqrMagnitude).First();
			yield return new WaitForSeconds(1f);

			Assert.IsTrue(door.IsOpen);
			resident.gameObject.SetActive(false);
			yield return new WaitForSeconds(1f);

			Assert.IsFalse(door.IsOpen);
			Assert.AreEqual(0f, Quaternion.Angle(door.transform.GetChild(0).localRotation, Quaternion.identity), 0.01f);
		}

		private static float? HighestSurface(MeshFilter filter, Vector3 point)
		{
			Vector3[] vertices = filter.sharedMesh.vertices;
			int[] triangles = filter.sharedMesh.triangles;
			float? highest = null;

			for (int index = 0; index < triangles.Length; index += 3)
			{
				Vector3 a = filter.transform.TransformPoint(vertices[triangles[index]]);
				Vector3 b = filter.transform.TransformPoint(vertices[triangles[index + 1]]);
				Vector3 c = filter.transform.TransformPoint(vertices[triangles[index + 2]]);
				float area = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z);

				if (Mathf.Abs(area) < 0.000001f)
				{
					continue;
				}

				float alongB = ((point.x - a.x) * (c.z - a.z) - (c.x - a.x) * (point.z - a.z)) / area;
				float alongC = ((b.x - a.x) * (point.z - a.z) - (point.x - a.x) * (b.z - a.z)) / area;

				if (alongB >= 0f && alongC >= 0f && alongB + alongC <= 1f)
				{
					float height = a.y + alongB * (b.y - a.y) + alongC * (c.y - a.y);
					highest = highest.HasValue ? Mathf.Max(highest.Value, height) : height;
				}
			}

			return highest;
		}
	}
}
