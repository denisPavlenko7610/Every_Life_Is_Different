using UnityEngine;

namespace LifeSim.Presentation.Animation
{
	public static class LegSolver
	{
		private const float LongestReach = 0.998f;
		private const float ShortestReach = 0.05f;

		public static void Solve(Transform upper, Transform lower, Transform foot, Vector3 ankle, Quaternion footRotation, Vector3 forward)
		{
			Vector3 hip = upper.position;
			float thigh = Vector3.Distance(hip, lower.position);
			float shin = Vector3.Distance(lower.position, foot.position);
			Vector3 toAnkle = ankle - hip;
			float distance = Mathf.Clamp(toAnkle.magnitude, ShortestReach, (thigh + shin) * LongestReach);
			Vector3 direction = toAnkle.normalized;
			float along = (thigh * thigh + distance * distance - shin * shin) / (2f * distance);
			float aside = Mathf.Sqrt(Mathf.Max(0f, thigh * thigh - along * along));
			Vector3 bend = Vector3.ProjectOnPlane(lower.position - hip, (foot.position - hip).normalized);
			bend = Vector3.ProjectOnPlane(bend + forward * (thigh * 0.1f), direction).normalized;
			Vector3 knee = hip + direction * along + bend * aside;
			upper.rotation = Quaternion.FromToRotation(lower.position - hip, knee - hip) * upper.rotation;
			lower.rotation = Quaternion.FromToRotation(foot.position - lower.position, hip + direction * distance - lower.position) * lower.rotation;
			foot.rotation = footRotation;
		}
	}
}
