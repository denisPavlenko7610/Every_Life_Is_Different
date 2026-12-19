using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation.Clock;

namespace LifeSim.Gameplay.AI
{
	public static class NpcRoutineSchedule
	{
		public const string ReliableTraitId = "reliable";
		public const decimal ReliableTraitBias = 0.25m;

		private const string SleepActionId = "sleep";
		private const decimal SleepNeedThreshold = 85m;
		private const decimal MealNeedThreshold = 85m;
		private const decimal HygieneNeedThreshold = 85m;
		private const int SleepStartMinute = 22 * GameCalendar.MinutesPerHour;
		private const int SleepEndMinute = 6 * GameCalendar.MinutesPerHour;
		private const int BreakfastStartMinute = 7 * GameCalendar.MinutesPerHour;
		private const int BreakfastEndMinute = 9 * GameCalendar.MinutesPerHour;
		private const int LunchStartMinute = 12 * GameCalendar.MinutesPerHour;
		private const int LunchEndMinute = 14 * GameCalendar.MinutesPerHour;
		private const int DinnerStartMinute = 18 * GameCalendar.MinutesPerHour;
		private const int DinnerEndMinute = 20 * GameCalendar.MinutesPerHour;
		private const int ShowerStartMinute = 20 * GameCalendar.MinutesPerHour;
		private const int ShowerEndMinute = 22 * GameCalendar.MinutesPerHour;

		public static decimal Score(Character actor, string actionId, IReadOnlyList<ActionEffect> effects, long currentTick)
		{
			if (actor == null)
			{
				throw new ArgumentNullException(nameof(actor));
			}

			if (string.IsNullOrWhiteSpace(actionId))
			{
				throw new ArgumentException("Action id must not be empty.", nameof(actionId));
			}

			if (currentTick < 0)
			{
				throw new ArgumentOutOfRangeException(nameof(currentTick), "Tick must not be negative.");
			}

			if (effects == null)
			{
				return 0m;
			}

			int minuteOfDay = (int)(currentTick % GameCalendar.MinutesPerDay);

			if (actionId == SleepActionId && HasPositiveEffect(effects, NeedKind.Energy))
			{
				bool inSleepWindow = minuteOfDay >= SleepStartMinute || minuteOfDay < SleepEndMinute;

				return ScoreRoutine(actor.Needs, NeedKind.Energy, SleepNeedThreshold, inSleepWindow);
			}

			if (HasPositiveEffect(effects, NeedKind.Hunger))
			{
				bool inMealWindow = IsInWindow(minuteOfDay, BreakfastStartMinute, BreakfastEndMinute)
					|| IsInWindow(minuteOfDay, LunchStartMinute, LunchEndMinute)
					|| IsInWindow(minuteOfDay, DinnerStartMinute, DinnerEndMinute);

				return ScoreRoutine(actor.Needs, NeedKind.Hunger, MealNeedThreshold, inMealWindow);
			}

			if (HasPositiveEffect(effects, NeedKind.Hygiene))
			{
				bool inShowerWindow = IsInWindow(minuteOfDay, ShowerStartMinute, ShowerEndMinute);

				return ScoreRoutine(actor.Needs, NeedKind.Hygiene, HygieneNeedThreshold, inShowerWindow);
			}

			return 0m;
		}

		private static decimal ScoreRoutine(NeedsState needs, NeedKind need, decimal threshold, bool inWindow)
		{
			if (needs.PointsOf(need) > threshold)
			{
				return -1m;
			}

			if (inWindow)
			{
				return 1m;
			}

			return needs.LevelOf(need) == NeedLevel.Critical ? 0m : -1m;
		}

		private static bool HasPositiveEffect(IReadOnlyList<ActionEffect> effects, NeedKind need)
		{
			foreach (ActionEffect effect in effects)
			{
				if (effect.Kind == ActionEffectKind.Need && effect.Need == need && effect.Amount > 0m)
				{
					return true;
				}
			}

			return false;
		}

		private static bool IsInWindow(int minuteOfDay, int startMinute, int endMinute)
		{
			return minuteOfDay >= startMinute && minuteOfDay < endMinute;
		}
	}
}