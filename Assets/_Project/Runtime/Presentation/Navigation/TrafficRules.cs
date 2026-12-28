using System;
using System.Collections.Generic;
using UnityEngine;

namespace LifeSim.Presentation.Navigation
{
	public static class TrafficRules
	{
		private const float SampleSeconds = 0.08f;
		private const float StoreyHeight = 1.5f;
		private const float ApproachEpsilon = 0.01f;

		public static Vector3 PointAlong(IReadOnlyList<Vector3> route, float distance)
		{
			RequireRoute(route);
			float remaining = Mathf.Max(0f, distance);

			for (int index = 1; index < route.Count; index++)
			{
				float length = Vector3.Distance(route[index - 1], route[index]);

				if (remaining <= length && length > 0f)
				{
					return Vector3.Lerp(route[index - 1], route[index], remaining / length);
				}

				remaining -= length;
			}

			return route[route.Count - 1];
		}

		public static bool WillMeet(IReadOnlyList<Vector3> first, float firstSpeed, IReadOnlyList<Vector3> second, float secondSpeed,
			float horizonSeconds, float contact)
		{
			float start = Separation(PointAlong(first, 0f), PointAlong(second, 0f));

			for (float time = SampleSeconds; time <= horizonSeconds; time += SampleSeconds)
			{
				float distance = Separation(PointAlong(first, firstSpeed * time), PointAlong(second, secondSpeed * time));

				if (distance < contact && distance < start - ApproachEpsilon)
				{
					return true;
				}
			}

			return false;
		}

		public static float DistanceToRoute(IReadOnlyList<Vector3> route, Vector3 point, float lookAhead)
		{
			RequireRoute(route);
			float nearest = Separation(route[0], point);
			float travelled = 0f;

			for (int index = 1; index < route.Count && travelled < lookAhead; index++)
			{
				Vector3 from = route[index - 1];
				Vector3 to = route[index];
				float length = Vector3.Distance(from, to);

				if (length <= 0f)
				{
					continue;
				}

				Vector3 end = Vector3.Lerp(from, to, (lookAhead - travelled) / length);
				Vector3 along = end - from;
				float amount = Mathf.Clamp01(Vector3.Dot(point - from, along) / Mathf.Max(along.sqrMagnitude, Mathf.Epsilon));
				nearest = Mathf.Min(nearest, Separation(from + along * amount, point));
				travelled += length;
			}

			return nearest;
		}

		public static float GapAhead(Vector3 position, Vector3 direction, Vector3 other, float contact)
		{
			Vector3 offset = other - position;

			if (Mathf.Abs(offset.y) > StoreyHeight)
			{
				return float.PositiveInfinity;
			}

			offset.y = 0f;
			direction.y = 0f;
			direction.Normalize();
			float along = Vector3.Dot(offset, direction);
			float sideSquared = (offset - direction * along).sqrMagnitude;

			if (along <= 0f || sideSquared >= contact * contact)
			{
				return float.PositiveInfinity;
			}

			return along - Mathf.Sqrt(contact * contact - sideSquared);
		}

		public static float Separation(Vector3 first, Vector3 second)
		{
			Vector3 offset = second - first;

			if (Mathf.Abs(offset.y) > StoreyHeight)
			{
				return float.PositiveInfinity;
			}

			offset.y = 0f;

			return offset.magnitude;
		}

		private static void RequireRoute(IReadOnlyList<Vector3> route)
		{
			if (route == null || route.Count == 0)
			{
				throw new ArgumentException("A route must contain at least one point.", nameof(route));
			}
		}
	}
}
