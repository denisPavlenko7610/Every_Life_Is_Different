using UnityEngine;

namespace LifeSim.Presentation.Animation
{
	public static class ClipWeights
	{
		public static void Advance(float[] weights, int target, float step)
		{
			float raised = Mathf.MoveTowards(weights[target], 1f, step);
			float others = 0f;

			for (int index = 0; index < weights.Length; index++)
			{
				others += index == target ? 0f : weights[index];
			}

			float share = others > 0f ? (1f - raised) / others : 0f;

			for (int index = 0; index < weights.Length; index++)
			{
				weights[index] = index == target ? raised : weights[index] * share;
			}

			if (others <= 0f)
			{
				weights[target] = 1f;
			}
		}
	}
}
