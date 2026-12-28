using System;
using System.Collections;
using LifeSim.Gameplay.Simulation;
using LifeSim.Presentation.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace LifeSim.PlayModeTests
{
	public sealed class CharacterMoverPlayTests
	{
		private const float FloorThickness = 0.1f;
		private const float IslandSize = 12f;
		private const float FarIslandX = 40f;
		private const float SurfaceY = FloorThickness * 0.5f;
		private const float WaitLimitRealSeconds = 15f;
		private const int SettleFrames = 3;
		private const float FastScale = 10f;
		private const float SpeedTolerance = 0.01f;

		private NavMeshDataInstance _navMesh;
		private NavMeshData _navMeshData;
		private GameObject _character;
		private NavMeshAgent _agent;
		private CharacterMover _mover;

		private static Vector3 Start => new Vector3(0f, SurfaceY, 0f);

		private static Vector3 NearGoal => new Vector3(3f, SurfaceY, 0f);

		private static Vector3 OtherIslandGoal => new Vector3(FarIslandX, SurfaceY, 0f);

		[UnitySetUp]
		public IEnumerator CreateWorld()
		{
			NavMesh.RemoveAllNavMeshData();
			_navMeshData = BuildTwoIslands();
			_navMesh = NavMesh.AddNavMeshData(_navMeshData);

			_character = new GameObject("Character");
			_character.transform.position = Start;
			_agent = _character.AddComponent<NavMeshAgent>();
			_mover = _character.AddComponent<CharacterMover>();

			yield return null;

			Assert.IsTrue(_agent.isOnNavMesh, "The test character must start on the navigation mesh.");
		}

		[TearDown]
		public void DestroyWorld()
		{
			if (_navMesh.valid)
			{
				NavMesh.RemoveNavMeshData(_navMesh);
			}

			if (_navMeshData != null)
			{
				UnityEngine.Object.Destroy(_navMeshData);
			}

			if (_character != null)
			{
				UnityEngine.Object.Destroy(_character);
			}
		}

		[UnityTest]
		public IEnumerator ReachableGoal_StartsMovingAndOnlyThenArrives()
		{
			Assert.IsTrue(_mover.CanReach(NearGoal));
			Assert.IsTrue(_mover.TryMoveTo(NearGoal));
			Assert.AreEqual(MoveStatus.Moving, _mover.Status);

			yield return WaitUntil(() => _mover.Status == MoveStatus.Arrived);

			Assert.Less(FlatDistance(_character.transform.position, NearGoal), 0.5f);
		}

		[Test]
		public void GoalOnAnotherIsland_IsRefusedWithoutMoving()
		{
			Assert.IsFalse(_mover.CanReach(OtherIslandGoal));
			Assert.IsFalse(_mover.TryMoveTo(OtherIslandGoal));
			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
			Assert.IsFalse(_agent.hasPath);
		}

		[Test]
		public void GoalOffTheMesh_IsRefusedWithoutMoving()
		{
			foreach (Vector3 goal in new[] { new Vector3(0f, 6f, 0f), new Vector3(0f, SurfaceY, 90f), new Vector3(-200f, SurfaceY, -200f) })
			{
				Assert.IsFalse(_mover.CanReach(goal), goal.ToString());
				Assert.IsFalse(_mover.TryMoveTo(goal), goal.ToString());
				Assert.AreEqual(MoveStatus.Idle, _mover.Status, goal.ToString());
			}
		}

		[Test]
		public void RefusedGoal_DoesNotCancelTheMoveInProgress()
		{
			Assert.IsTrue(_mover.TryMoveTo(NearGoal));

			Assert.IsFalse(_mover.TryMoveTo(OtherIslandGoal));
			Assert.AreEqual(MoveStatus.Moving, _mover.Status);
			Assert.IsTrue(_agent.hasPath);
		}

		[UnityTest]
		public IEnumerator LosingTheAgentWhileMoving_EndsIdleAndNeverReportsArrival()
		{
			Assert.IsTrue(_mover.TryMoveTo(NearGoal));
			yield return null;

			_agent.enabled = false;

			for (int frame = 0; frame < SettleFrames; frame++)
			{
				yield return null;

				Assert.AreNotEqual(MoveStatus.Arrived, _mover.Status);
			}

			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
			Assert.IsTrue(_mover.IsSuspended);
		}

		[UnityTest]
		public IEnumerator LosingTheMeshWhileMoving_NeverReportsArrival()
		{
			Assert.IsTrue(_mover.TryMoveTo(NearGoal));
			yield return null;

			NavMesh.RemoveNavMeshData(_navMesh);

			for (int frame = 0; frame < SettleFrames; frame++)
			{
				yield return null;

				Assert.AreNotEqual(MoveStatus.Arrived, _mover.Status);
			}

			Assert.IsFalse(_mover.CanReach(NearGoal));
			Assert.IsFalse(_mover.TryMoveTo(NearGoal));
		}

		[Test]
		public void SuspendedCharacter_CountsAsReachableBecauseItRejoinsTheMeshOnResume()
		{
			_mover.Suspend();

			Assert.IsTrue(_mover.IsSuspended);
			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
			Assert.IsTrue(_mover.CanReach(OtherIslandGoal));
			Assert.IsFalse(_mover.TryMoveTo(NearGoal));
			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
		}

		[Test]
		public void SuspendedCharacter_StillPlansTheNextTripWhileLeavingFurniture()
		{
			_mover.Suspend();

			Assert.IsTrue(_mover.TryCreateTravelRoute(ToWorld(Start), ToWorld(NearGoal), out TravelRoute route));
			Assert.IsNotNull(route);
			Assert.IsFalse(_mover.TryCreateTravelRoute(ToWorld(Start), ToWorld(OtherIslandGoal), out _));
		}

		[Test]
		public void Resume_OnTheMesh_RestoresMovement()
		{
			_mover.Suspend();

			Assert.IsTrue(_mover.Resume(new Vector3(1f, SurfaceY, 1f), Quaternion.identity));
			Assert.IsFalse(_mover.IsSuspended);
			Assert.IsTrue(_agent.isOnNavMesh);
			Assert.IsTrue(_mover.TryMoveTo(NearGoal));
			Assert.AreEqual(MoveStatus.Moving, _mover.Status);
		}

		[Test]
		public void Resume_OffTheMesh_ReportsFailureAndLeavesNoFalseReachability()
		{
			_mover.Suspend();

			bool resumed = _mover.Resume(new Vector3(0f, 30f, -300f), Quaternion.identity);

			Assert.IsFalse(resumed);
			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
			Assert.IsFalse(_mover.CanReach(NearGoal));
			Assert.IsFalse(_mover.TryMoveTo(NearGoal));
			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
		}

		[Test]
		public void Stop_ClearsThePathAndGoesIdle()
		{
			Assert.IsTrue(_mover.TryMoveTo(NearGoal));

			_mover.Stop();

			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
			Assert.IsFalse(_agent.hasPath);
		}

		[UnityTest]
		public IEnumerator SlowingTheClock_SlowsTheBodyAtOnce()
		{
			_mover.SetTimeScale(FastScale);
			Assert.IsTrue(_mover.TryMoveTo(new Vector3(0f, SurfaceY, 5f)));
			yield return WaitUntil(() => _agent.velocity.magnitude > GaitRules.JogSpeed);

			_mover.SetTimeScale(1f);

			Assert.LessOrEqual(_agent.velocity.magnitude, GaitRules.SpeedOf(_mover.Gait) + SpeedTolerance);
		}

		private IEnumerator WaitUntil(Func<bool> condition)
		{
			float startedAt = Time.realtimeSinceStartup;

			while (!condition())
			{
				if (Time.realtimeSinceStartup - startedAt > WaitLimitRealSeconds)
				{
					Assert.Fail("Timed out waiting for the condition.");
				}

				yield return null;
			}
		}

		private static WorldPosition ToWorld(Vector3 position)
		{
			return new WorldPosition(position.x, position.y, position.z);
		}

		private static float FlatDistance(Vector3 a, Vector3 b)
		{
			return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
		}

		private static NavMeshData BuildTwoIslands()
		{
			NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
			System.Collections.Generic.List<NavMeshBuildSource> sources = new System.Collections.Generic.List<NavMeshBuildSource>
			{
				Floor(0f),
				Floor(FarIslandX)
			};
			Bounds bounds = new Bounds(new Vector3(FarIslandX * 0.5f, 0f, 0f), new Vector3(FarIslandX + IslandSize * 2f, 20f, IslandSize * 2f));

			return NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
		}

		private static NavMeshBuildSource Floor(float centerX)
		{
			return new NavMeshBuildSource
			{
				shape = NavMeshBuildSourceShape.Box,
				size = new Vector3(IslandSize, FloorThickness, IslandSize),
				transform = Matrix4x4.TRS(new Vector3(centerX, 0f, 0f), Quaternion.identity, Vector3.one),
				area = 0
			};
		}
	}
}
