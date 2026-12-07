using System;

namespace LifeSim.Interaction.Domain
{
	public sealed class ActionDefinition
	{
		public ActionDefinition(string id, string labelKey, string poseKey, int durationTicks, int approachTimeoutTicks)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				throw new ArgumentException("Action id must not be empty.", nameof(id));
			}

			if (string.IsNullOrWhiteSpace(labelKey))
			{
				throw new ArgumentException("Action label key must not be empty.", nameof(labelKey));
			}

			if (string.IsNullOrWhiteSpace(poseKey))
			{
				throw new ArgumentException("Action pose key must not be empty.", nameof(poseKey));
			}

			if (durationTicks <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(durationTicks), "Duration must be positive.");
			}

			if (approachTimeoutTicks <= 0)
			{
				throw new ArgumentOutOfRangeException(nameof(approachTimeoutTicks), "Approach timeout must be positive.");
			}

			Id = id;
			LabelKey = labelKey;
			PoseKey = poseKey;
			DurationTicks = durationTicks;
			ApproachTimeoutTicks = approachTimeoutTicks;
		}

		public string Id { get; }

		public string LabelKey { get; }

		public string PoseKey { get; }

		public int DurationTicks { get; }

		public int ApproachTimeoutTicks { get; }
	}
}
