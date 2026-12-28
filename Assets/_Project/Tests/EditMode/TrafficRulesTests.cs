using System;
using LifeSim.Presentation.Navigation;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class TrafficRulesTests
	{
		private const float Contact = 0.6f;
		private const float Horizon = 2f;
		private const float Tolerance = 0.001f;

		private static readonly Vector3[] Corner = { Vector3.zero, new Vector3(2f, 0f, 0f), new Vector3(2f, 0f, 3f) };

		[Test]
		public void PointAlongFollowsCornersAndStopsAtTheEnd()
		{
			Assert.That(Vector3.Distance(new Vector3(1f, 0f, 0f), TrafficRules.PointAlong(Corner, 1f)), Is.LessThan(Tolerance));
			Assert.That(Vector3.Distance(new Vector3(2f, 0f, 1f), TrafficRules.PointAlong(Corner, 3f)), Is.LessThan(Tolerance));
			Assert.That(Vector3.Distance(Corner[2], TrafficRules.PointAlong(Corner, 50f)), Is.LessThan(Tolerance));
		}

		[Test]
		public void PeopleWalkingTowardsEachOtherMeet()
		{
			Assert.IsTrue(TrafficRules.WillMeet(Line(0f, 4f), 1.5f, Line(4f, 0f), 1.5f, Horizon, Contact));
		}

		[Test]
		public void PeopleInSeparateLanesOrWalkingApartDoNotMeet()
		{
			Vector3[] otherLane = { new Vector3(4f, 0f, 1f), new Vector3(0f, 0f, 1f) };

			Assert.IsFalse(TrafficRules.WillMeet(Line(0f, 4f), 1.5f, otherLane, 1.5f, Horizon, Contact));
			Assert.IsFalse(TrafficRules.WillMeet(Line(0f, -4f), 1.5f, Line(0.5f, 4f), 1.5f, Horizon, Contact));
		}

		[Test]
		public void PeopleOnDifferentStoreysDoNotMeet()
		{
			Vector3[] upstairs = { new Vector3(4f, 3f, 0f), new Vector3(0f, 3f, 0f) };

			Assert.IsFalse(TrafficRules.WillMeet(Line(0f, 4f), 1.5f, upstairs, 1.5f, Horizon, Contact));
		}

		[Test]
		public void DistanceToRouteIgnoresWhatIsBeyondTheLookAhead()
		{
			Vector3 person = new Vector3(5f, 0f, 0.2f);

			Assert.AreEqual(0.2f, TrafficRules.DistanceToRoute(Line(0f, 8f), person, 8f), Tolerance);
			Assert.Greater(TrafficRules.DistanceToRoute(Line(0f, 8f), person, 2f), 2.9f);
		}

		[Test]
		public void GapAheadStopsAtContactAndIgnoresPeopleBehindOrAside()
		{
			Assert.AreEqual(2f - Contact, TrafficRules.GapAhead(Vector3.zero, Vector3.right, new Vector3(2f, 0f, 0f), Contact), Tolerance);
			Assert.AreEqual(float.PositiveInfinity, TrafficRules.GapAhead(Vector3.zero, Vector3.right, new Vector3(-1f, 0f, 0f), Contact));
			Assert.AreEqual(float.PositiveInfinity, TrafficRules.GapAhead(Vector3.zero, Vector3.right, new Vector3(2f, 0f, 1f), Contact));
		}

		[Test]
		public void EmptyRouteIsRejected()
		{
			Assert.Throws<ArgumentException>(() => TrafficRules.PointAlong(Array.Empty<Vector3>(), 1f));
			Assert.Throws<ArgumentException>(() => TrafficRules.DistanceToRoute(null, Vector3.zero, 1f));
		}

		private static Vector3[] Line(float from, float to)
		{
			return new[] { new Vector3(from, 0f, 0f), new Vector3(to, 0f, 0f) };
		}
	}
}
