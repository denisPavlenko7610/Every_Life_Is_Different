using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Gameplay.Needs;

namespace LifeSim.Gameplay.Content
{
	public static class RestBonus
	{
		public const int MaximumPercent = 20;

		private const int PercentPerQualityLevel = 5;
		private const int ComfortPerPercent = 2;
		private const int BaseQuality = 1;
		private const decimal HundredPercent = 100m;

		private static readonly HashSet<string> RestActionIds = new HashSet<string>(StringComparer.Ordinal)
		{
			"sleep",
			"nap",
			"relax",
			"read",
			"watch_tv",
			"play_game"
		};

		public static int PercentOf(ItemDefinition item)
		{
			if (item == null)
			{
				throw new ArgumentNullException(nameof(item));
			}

			foreach (string actionId in item.ActionIds)
			{
				if (RestActionIds.Contains(actionId))
				{
					int percent = (item.Quality - BaseQuality) * PercentPerQualityLevel + item.Comfort / ComfortPerPercent;

					return Math.Min(MaximumPercent, percent);
				}
			}

			return 0;
		}

		public static bool IsRestAction(string actionId)
		{
			return actionId != null && RestActionIds.Contains(actionId);
		}

		public static IReadOnlyList<ActionEffect> Apply(IReadOnlyList<ActionEffect> effects, int percent)
		{
			if (effects == null)
			{
				throw new ArgumentNullException(nameof(effects));
			}

			if (percent <= 0)
			{
				return effects;
			}

			ActionEffect[] improved = new ActionEffect[effects.Count];

			for (int index = 0; index < effects.Count; index++)
			{
				ActionEffect effect = effects[index];
				bool isRestored = effect.Kind == ActionEffectKind.Need && effect.Amount > 0m
					&& (effect.Need == NeedKind.Energy || effect.Need == NeedKind.Fun);
				improved[index] = isRestored
					? new ActionEffect(effect.Kind, effect.Need, effect.Amount * (HundredPercent + percent) / HundredPercent)
					: effect;
			}

			return improved;
		}
	}
}
