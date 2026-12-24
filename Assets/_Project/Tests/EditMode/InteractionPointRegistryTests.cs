using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Content;
using LifeSim.Presentation.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class InteractionPointRegistryTests
	{
		private readonly List<GameObject> _gameObjects = new List<GameObject>();
		private InteractionPointRegistry _registry;

		[SetUp]
		public void SetUp()
		{
			_registry = new InteractionPointRegistry();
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

		[Test]
		public void Register_NullPointThrowsArgumentNullException()
		{
			Assert.Throws<ArgumentNullException>(() => _registry.Register(null));
		}

		[TestCase("", "slot")]
		[TestCase("target", "")]
		public void Register_EmptyTargetOrSlotIdThrowsArgumentException(string targetId, string slotId)
		{
			InteractionPoint point = CreatePoint(targetId, slotId);

			Assert.Throws<ArgumentException>(() => _registry.Register(point));
		}

		[Test]
		public void Register_DuplicateTargetAndSlotThrowsInvalidOperationException()
		{
			_registry.Register(CreatePoint("target", "slot"));

			Assert.Throws<InvalidOperationException>(() => _registry.Register(CreatePoint("target", "slot")));
		}

		[Test]
		public void TryGet_RegisteredPointReturnsTrueAndPoint()
		{
			InteractionPoint expected = CreatePoint("target", "slot");
			_registry.Register(expected);

			Assert.That(_registry.TryGet("target", "slot", out InteractionPoint actual), Is.True);
			Assert.That(actual, Is.SameAs(expected));
		}

		[Test]
		public void TryGet_UnknownOrNullIdsReturnFalse()
		{
			_registry.Register(CreatePoint("target", "slot"));

			Assert.That(_registry.TryGet("unknown", "slot", out InteractionPoint unknownTarget), Is.False);
			Assert.That(unknownTarget, Is.Null);
			Assert.That(_registry.TryGet("target", "unknown", out InteractionPoint unknownSlot), Is.False);
			Assert.That(unknownSlot, Is.Null);
			Assert.That(_registry.TryGet(null, "slot", out InteractionPoint nullTarget), Is.False);
			Assert.That(nullTarget, Is.Null);
			Assert.That(_registry.TryGet("target", null, out InteractionPoint nullSlot), Is.False);
			Assert.That(nullSlot, Is.Null);
		}

		[Test]
		public void Remove_RegisteredPointReturnsTrueOnlyOnceAndNullReturnsFalse()
		{
			InteractionPoint point = CreatePoint("target", "slot");
			_registry.Register(point);

			Assert.That(_registry.Remove(point), Is.True);
			Assert.That(_registry.Remove(point), Is.False);
			Assert.That(_registry.Remove(null), Is.False);
		}

		[Test]
		public void Register_DifferentSlotsForSameTargetRemainIndependent()
		{
			InteractionPoint first = CreatePoint("target", "first");
			InteractionPoint second = CreatePoint("target", "second");
			_registry.Register(first);
			_registry.Register(second);

			Assert.That(_registry.TryGet("target", "first", out InteractionPoint actualFirst), Is.True);
			Assert.That(actualFirst, Is.SameAs(first));
			Assert.That(_registry.TryGet("target", "second", out InteractionPoint actualSecond), Is.True);
			Assert.That(actualSecond, Is.SameAs(second));

			Assert.That(_registry.Remove(first), Is.True);
			Assert.That(_registry.TryGet("target", "second", out actualSecond), Is.True);
			Assert.That(actualSecond, Is.SameAs(second));
		}

		private InteractionPoint CreatePoint(string targetId, string slotId)
		{
			GameObject gameObject = new GameObject("point");
			_gameObjects.Add(gameObject);
			InteractionPoint point = gameObject.AddComponent<InteractionPoint>();
			point.Configure(targetId, "definition", slotId, gameObject.transform, gameObject.transform, new ActionDefinitionAsset[0]);

			return point;
		}
	}
}