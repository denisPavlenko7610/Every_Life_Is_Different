using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Simulation;
using LifeSim.Presentation.Navigation;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEngine.AI;

namespace LifeSim.EditModeTests
{
	public sealed class NavMeshTravelRouteProviderTests
	{
		private readonly List<GameObject> _gameObjects = new List<GameObject>();
		private NavMeshTravelRouteProvider _provider;

		[SetUp]
		public void SetUp()
		{
			_provider = new NavMeshTravelRouteProvider();
		}

		[TearDown]
		public void TearDown()
		{
 		foreach (GameObject gameObject in _gameObjects)
 		{
 			UnityEngine.Object.DestroyImmediate(gameObject);
 		}

			_gameObjects.Clear();
		}

		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void RegisterActor_RejectsEmptyActorIds(string actorId)
		{
			Assert.Throws<ArgumentException>(() => _provider.RegisterActor(actorId, null));
		}

		[Test]
		public void RegisterActor_RejectsNullMover()
		{
			Assert.Throws<ArgumentNullException>(() => _provider.RegisterActor("actor", null));
		}

		[Test]
		public void ActorLookupAndUnregister_KeepTheRegisteredViewUntilItIsRemoved()
		{
			CharacterMover registered = CreateMover("registered");
			CharacterMover stale = CreateMover("stale");
			_provider.RegisterActor("actor", registered);

			Assert.That(_provider.TryGetActor("actor", out CharacterMover actual), Is.True);
			Assert.That(actual, Is.SameAs(registered));
			_provider.UnregisterActor("actor", stale);
			Assert.That(_provider.TryGetActor("actor", out actual), Is.True);

			_provider.UnregisterActor("actor", registered);

			Assert.That(_provider.TryGetActor("actor", out actual), Is.False);
			Assert.That(actual, Is.Null);
			Assert.That(_provider.TryCreateRoute("missing", default(WorldPosition), default(WorldPosition), out TravelRoute route), Is.False);
			Assert.That(route, Is.Null);
		}

		private CharacterMover CreateMover(string name)
		{
			GameObject gameObject = new GameObject(name);
			_gameObjects.Add(gameObject);

			CharacterMover mover = gameObject.AddComponent<CharacterMover>();
			SerializedObject serialized = new SerializedObject(mover);
			serialized.FindProperty("_agent").objectReferenceValue = gameObject.GetComponent<NavMeshAgent>();
			serialized.ApplyModifiedPropertiesWithoutUndo();

			return mover;
		}
	}
}