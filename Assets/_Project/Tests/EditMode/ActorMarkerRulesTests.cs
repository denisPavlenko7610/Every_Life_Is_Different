using LifeSim.Gameplay.Needs;
using LifeSim.Presentation.UI.HUD;
using NUnit.Framework;
using UnityEngine;

namespace LifeSim.EditModeTests
{
	public sealed class ActorMarkerRulesTests
	{
		private static NeedsState Needs(decimal points)
		{
			NeedsState needs = new NeedsState(new NeedsRules(new decimal[NeedKinds.Count], 25m, 10m, points));

			return needs;
		}

		[TestCase(90, ActorMarkerState.Happy)]
		[TestCase(70, ActorMarkerState.Happy)]
		[TestCase(69, ActorMarkerState.Calm)]
		[TestCase(26, ActorMarkerState.Calm)]
		[TestCase(25, ActorMarkerState.Warning)]
		[TestCase(10, ActorMarkerState.Critical)]
		public void TheLowestNeedDecidesTheState(int lowest, ActorMarkerState expected)
		{
			NeedsState needs = Needs(95m);
			needs.SetPoints(NeedKind.Fun, lowest);

			Assert.AreEqual(expected, ActorMarkerRules.StateOf(needs, false));
		}

		[Test]
		public void CriticalWinsOverWarningAndSleepWinsOverEverything()
		{
			NeedsState needs = Needs(95m);
			needs.SetPoints(NeedKind.Hunger, 20m);
			needs.SetPoints(NeedKind.Fun, 5m);

			Assert.AreEqual(ActorMarkerState.Critical, ActorMarkerRules.StateOf(needs, false));
			Assert.AreEqual(ActorMarkerState.Asleep, ActorMarkerRules.StateOf(needs, true));
		}

		[TestCase(ActorMarkerState.Calm, 44)]
		[TestCase(ActorMarkerState.Happy, 20)]
		[TestCase(ActorMarkerState.Warning, 20)]
		[TestCase(ActorMarkerState.Critical, 24)]
		[TestCase(ActorMarkerState.Asleep, 96)]
		public void EveryStateHasItsOwnClosedCrystal(ActorMarkerState state, int triangleCount)
		{
			Vector3[] points = ActorCrystalShapes.Triangles(state);
			float volume = 0f;
			Vector3 area = Vector3.zero;

			Assert.AreEqual(triangleCount * 3, points.Length);

			for (int index = 0; index < points.Length; index += 3)
			{
				Vector3 cross = Vector3.Cross(points[index + 1] - points[index], points[index + 2] - points[index]);
				Assert.Greater(cross.magnitude, 0.0001f);
				area += cross;
				volume += Vector3.Dot(points[index], Vector3.Cross(points[index + 1], points[index + 2])) / 6f;
			}

			foreach (Vector3 point in points)
			{
				Assert.LessOrEqual(point.magnitude, 1.001f);
			}

			Assert.Less(area.magnitude, 0.001f);
			Assert.Greater(volume, 0.1f);
		}

		[Test]
		public void TheCrystalClearsTheHeadEvenFromAbove()
		{
			Assert.Greater(ActorMarkerRules.Lift(0.2f, 0f), 0.2f);
			Assert.Greater(ActorMarkerRules.Lift(0.2f, 60f), ActorMarkerRules.Lift(0.2f, 30f));
		}

		[TestCase(35f)]
		[TestCase(50f)]
		[TestCase(75f)]
		public void TheCrystalStaysOffTheHeadOnScreen(float pitch)
		{
			const float Crown = 0.2f;
			const float HeadRadius = 0.1f;
			float radius = ActorMarkerRules.NaturalRadiusMeters;
			float angle = pitch * Mathf.Deg2Rad;
			float onScreen = (ActorMarkerRules.Lift(radius, pitch) - Crown) * Mathf.Cos(angle);

			Assert.Greater(onScreen - HeadRadius * Mathf.Sin(angle) - radius, radius * 0.5f);
		}

		[TestCase(1f, ActorMarkerRules.MinimumRadius)]
		[TestCase(14f, 14f)]
		[TestCase(500f, ActorMarkerRules.MaximumRadius)]
		public void TheMarkerStaysReadableAtAnyZoom(float projected, float expected)
		{
			Assert.AreEqual(expected, ActorMarkerRules.Radius(projected));
		}
	}
}
