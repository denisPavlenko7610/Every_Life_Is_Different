using System;

namespace LifeSim.Gameplay.AI
{
	public static class NpcUtilitySnapshotValue
	{
		public const long UnitsPerValue = 1000000;
		private const decimal DecimalUnitsPerValue = 1000000m;

		public static long Encode(decimal value)
		{
			return decimal.ToInt64(decimal.Round(value * DecimalUnitsPerValue, 0, MidpointRounding.AwayFromZero));
		}

		public static decimal Decode(long value)
		{
			return value / DecimalUnitsPerValue;
		}
	}

	public sealed class NpcUtilityWeights
	{
		private const decimal MaximumSerializableWeight = 9223372036854.775807m;
		public NpcUtilityWeights(
			decimal need,
			decimal goal,
			decimal schedule,
			decimal trait,
			decimal social,
			decimal emotion,
			decimal time,
			decimal repetition,
			decimal risk)
		{
			RequireWeight(need, nameof(need));
			RequireWeight(goal, nameof(goal));
			RequireWeight(schedule, nameof(schedule));
			RequireWeight(trait, nameof(trait));
			RequireWeight(social, nameof(social));
			RequireWeight(emotion, nameof(emotion));
			RequireWeight(time, nameof(time));
			RequireWeight(repetition, nameof(repetition));
			RequireWeight(risk, nameof(risk));

			if (need + goal + schedule + trait + social + emotion + time + repetition + risk <= 0m)
			{
				throw new ArgumentException("At least one utility weight must be positive.");
			}

			Need = need;
			Goal = goal;
			Schedule = schedule;
			Trait = trait;
			Social = social;
			Emotion = emotion;
			Time = time;
			Repetition = repetition;
			Risk = risk;
		}

		public decimal Need { get; }

		public decimal Goal { get; }

		public decimal Schedule { get; }

		public decimal Trait { get; }

		public decimal Social { get; }

		public decimal Emotion { get; }

		public decimal Time { get; }

		public decimal Repetition { get; }

		public decimal Risk { get; }

		private static void RequireWeight(decimal value, string parameterName)
		{
			if (value < 0m || value > MaximumSerializableWeight)
			{
				throw new ArgumentOutOfRangeException(parameterName, "Utility weight is outside the supported range.");
			}
		}
	}
}