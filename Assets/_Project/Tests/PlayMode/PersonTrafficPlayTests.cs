using System.Collections;
using System.Collections.Generic;
using LifeSim.Presentation.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace LifeSim.PlayModeTests
{
	public sealed class PersonTrafficPlayTests
	{
		private const string AgentTypeName = "Person";
		private const float BodyRadius = 0.3f;
		private const float TouchTolerance = 0.02f;
		private const float RoomSize = 12f;
		private const float DoorHalfWidth = 0.5f;
		private const float WallThickness = 0.15f;
		private const float VoxelSize = 0.06f;
		private const float GoalTolerance = 0.3f;
		private const float WaitLimitGameSeconds = 30f;
		private const float SpreadSeconds = 3f;

		private static readonly Vector3 South = new Vector3(0f, 0f, -4f);
		private static readonly Vector3 North = new Vector3(0f, 0f, 4f);

		private readonly List<CharacterMover> _people = new List<CharacterMover>();
		private readonly List<GameObject> _objects = new List<GameObject>();

		private NavMeshDataInstance _navMesh;
		private NavMeshData _navMeshData;
		private NavMeshTravelRouteProvider _provider;
		private float _nearest;

		[TearDown]
		public void DestroyWorld()
		{
			foreach (GameObject person in _objects)
			{
				Object.Destroy(person);
			}

			_objects.Clear();
			_people.Clear();

			if (_navMesh.valid)
			{
				NavMesh.RemoveNavMeshData(_navMesh);
			}

			if (_navMeshData != null)
			{
				Object.Destroy(_navMeshData);
			}
		}

		[UnityTest]
		public IEnumerator TwoPeopleMeeting_PassWithoutTouchingAndBothArrive([Values(false, true)] bool hasDoorway, [Values(1f, 10f)] float timeScale)
		{
			BuildRoom(hasDoorway);
			CharacterMover first = AddPerson(South, timeScale);
			CharacterMover second = AddPerson(North, timeScale);

			Assert.IsTrue(first.TryMoveTo(North));
			Assert.IsTrue(second.TryMoveTo(South));

			yield return WalkUntilArrived(timeScale, first, second);

			AssertNoTouch();
			AssertAt(first, North);
			AssertAt(second, South);
		}

		[UnityTest]
		public IEnumerator SittingPerson_IsWalkedAround([Values(1f, 10f)] float timeScale)
		{
			BuildRoom(false);
			CharacterMover walker = AddPerson(South, timeScale);
			CharacterMover sitter = AddPerson(Vector3.zero, timeScale);
			sitter.Suspend();

			Assert.IsTrue(walker.TryMoveTo(North));

			yield return WalkUntilArrived(timeScale, walker);

			AssertNoTouch();
			AssertAt(walker, North);
			Assert.Less(Vector3.Distance(sitter.Position, Vector3.zero), GoalTolerance);
		}

		[UnityTest]
		public IEnumerator PersonStandingInTheDoorway_StepsAside([Values(1f, 10f)] float timeScale)
		{
			BuildRoom(true);
			CharacterMover walker = AddPerson(South, timeScale);
			AddPerson(Vector3.zero, timeScale);

			Assert.IsTrue(walker.TryMoveTo(North));

			yield return WalkUntilArrived(timeScale, walker);

			AssertNoTouch();
			AssertAt(walker, North);
		}

		[UnityTest]
		public IEnumerator TakenSpot_IsNotEntered([Values(1f, 10f)] float timeScale)
		{
			BuildRoom(false);
			CharacterMover walker = AddPerson(South, timeScale);
			CharacterMover sitter = AddPerson(Vector3.zero, timeScale);
			sitter.Suspend();

			Assert.IsTrue(walker.TryMoveTo(Vector3.zero));

			yield return WalkUntilArrived(timeScale, walker);

			AssertNoTouch();
			Assert.AreEqual(MoveStatus.Arrived, walker.Status);
			Assert.Less(TrafficRules.Separation(walker.Position, sitter.Position), BodyRadius * 2f + GoalTolerance);
		}

		[UnityTest]
		public IEnumerator PeopleOnOneSpot_SpreadOut([Values(false, true)] bool isSitting)
		{
			BuildRoom(false);
			CharacterMover first = AddPerson(Vector3.zero, 1f);
			CharacterMover second = AddPerson(Vector3.zero, 1f);

			if (isSitting)
			{
				first.Suspend();
			}

			yield return new WaitForSeconds(SpreadSeconds);

			Assert.GreaterOrEqual(TrafficRules.Separation(first.Position, second.Position), BodyRadius * 2f - TouchTolerance);
		}

		[UnityTest]
		public IEnumerator LeavingTraffic_ReleasesAWaitingPerson()
		{
			BuildRoom(true);
			CharacterMover first = AddPerson(South, 1f);
			CharacterMover second = AddPerson(North, 1f);
			Assert.IsTrue(first.TryMoveTo(North));
			Assert.IsTrue(second.TryMoveTo(South));
			yield return null;
			second.Hold();

			_provider.UnregisterActor(second.name, second);

			Assert.IsFalse(second.IsHolding);
			Assert.IsTrue(second.IsTravelling);
			Assert.Less(Vector3.Distance(second.Goal, South), GoalTolerance);
		}

		private IEnumerator WalkUntilArrived(float timeScale, params CharacterMover[] walkers)
		{
			_nearest = float.PositiveInfinity;
			float walked = 0f;

			while (System.Array.Exists(walkers, walker => walker.IsMoving))
			{
				yield return new WaitForEndOfFrame();

				walked += Time.deltaTime * timeScale;
				Assert.Less(walked, WaitLimitGameSeconds, "Somebody is stuck.");

				for (int index = 0; index < _people.Count; index++)
				{
					for (int other = index + 1; other < _people.Count; other++)
					{
						_nearest = Mathf.Min(_nearest, TrafficRules.Separation(_people[index].Position, _people[other].Position));
					}
				}
			}
		}

		private void AssertNoTouch()
		{
			Assert.GreaterOrEqual(_nearest, BodyRadius * 2f - TouchTolerance);
		}

		private static void AssertAt(CharacterMover person, Vector3 goal)
		{
			Assert.AreEqual(MoveStatus.Arrived, person.Status);
			Assert.Less(TrafficRules.Separation(person.Position, goal), GoalTolerance);
		}

		private CharacterMover AddPerson(Vector3 position, float timeScale)
		{
			GameObject person = new GameObject("person." + _people.Count);
			_objects.Add(person);
			person.transform.SetPositionAndRotation(position, Quaternion.LookRotation(position.z > 0f ? Vector3.back : Vector3.forward));
			NavMeshAgent agent = person.AddComponent<NavMeshAgent>();
			agent.agentTypeID = AgentTypeId();
			agent.radius = BodyRadius;
			CharacterMover mover = person.AddComponent<CharacterMover>();
			Assert.IsTrue(mover.Resume(position, person.transform.rotation));
			_provider.RegisterActor(person.name, mover);
			mover.SetTimeScale(timeScale);
			_people.Add(mover);

			return mover;
		}

		private void BuildRoom(bool hasDoorway)
		{
			NavMesh.RemoveAllNavMeshData();
			_provider = new NavMeshTravelRouteProvider();
			List<NavMeshBuildSource> sources = new List<NavMeshBuildSource> { Box(Vector3.down * 0.05f, new Vector3(RoomSize, 0.1f, RoomSize), 0) };

			if (hasDoorway)
			{
				float wallLength = RoomSize * 0.5f;
				float wallCenter = DoorHalfWidth + wallLength * 0.5f;
				sources.Add(Box(new Vector3(-wallCenter, 1f, 0f), new Vector3(wallLength, 2f, WallThickness), 1));
				sources.Add(Box(new Vector3(wallCenter, 1f, 0f), new Vector3(wallLength, 2f, WallThickness), 1));
			}

			NavMeshBuildSettings settings = NavMesh.GetSettingsByID(AgentTypeId());
			settings.overrideVoxelSize = true;
			settings.voxelSize = VoxelSize;
			Bounds bounds = new Bounds(Vector3.zero, new Vector3(RoomSize + 2f, 6f, RoomSize + 2f));
			_navMeshData = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
			_navMesh = NavMesh.AddNavMeshData(_navMeshData);
		}

		private static NavMeshBuildSource Box(Vector3 center, Vector3 size, int area)
		{
			return new NavMeshBuildSource
			{
				shape = NavMeshBuildSourceShape.Box,
				size = size,
				transform = Matrix4x4.Translate(center),
				area = area
			};
		}

		private static int AgentTypeId()
		{
			for (int index = 0; index < NavMesh.GetSettingsCount(); index++)
			{
				int candidate = NavMesh.GetSettingsByIndex(index).agentTypeID;

				if (NavMesh.GetSettingsNameFromID(candidate) == AgentTypeName)
				{
					return candidate;
				}
			}

			Assert.Fail("NavMesh agent type " + AgentTypeName + " is not registered.");

			return 0;
		}
	}
}
