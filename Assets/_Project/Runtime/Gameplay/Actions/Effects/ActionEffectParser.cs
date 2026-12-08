using System;
using System.Collections.Generic;
using System.Globalization;
using LifeSim.Gameplay.Needs;

namespace LifeSim.Gameplay.Actions.Effects
{
	public static class ActionEffectParser
	{
		public const string NoEffects = "none";
		public const string FoodValueToken = "food_value";
		public const string ComfortKey = "comfort";

		private const decimal SupportProbeFoodValue = 0m;
		private const char EffectSeparator = ';';
		private const char ValueSeparator = ':';

		public static IReadOnlyList<ActionEffect> Parse(string effectText, decimal? foodValue = null)
		{
			List<ActionEffect> effects = new List<ActionEffect>();
			string text = effectText == null ? string.Empty : effectText.Trim();

			if (text.Length == 0 || text == NoEffects)
			{
				return effects.AsReadOnly();
			}

			foreach (string rawToken in text.Split(EffectSeparator))
			{
				effects.Add(ParseToken(rawToken.Trim(), foodValue));
			}

			return effects.AsReadOnly();
		}

		public static bool IsSupported(string effectText)
		{
			return TryParse(effectText, SupportProbeFoodValue, out IReadOnlyList<ActionEffect> _);
		}

		public static bool TryParse(string effectText, decimal? foodValue, out IReadOnlyList<ActionEffect> effects)
		{
			try
			{
				effects = Parse(effectText, foodValue);

				return true;
			}
			catch (FormatException)
			{
				effects = null;

				return false;
			}
		}

		private static ActionEffect ParseToken(string token, decimal? foodValue)
		{
			int separator = token.IndexOf(ValueSeparator);

			if (separator <= 0 || separator == token.Length - 1)
			{
				throw Unsupported(token);
			}

			string key = token.Substring(0, separator).Trim();
			string valueText = token.Substring(separator + 1).Trim();
			decimal amount = ParseAmount(token, valueText, foodValue);

			if (key == ComfortKey)
			{
				if (amount != decimal.Truncate(amount))
				{
					throw new FormatException("Comfort effect '" + token + "' must be a whole number.");
				}

				return new ActionEffect(ActionEffectKind.Comfort, default, amount);
			}

			for (int index = 0; index < NeedKinds.Count; index++)
			{
				if (NeedKinds.ParameterName((NeedKind)index) == key)
				{
					return new ActionEffect(ActionEffectKind.Need, (NeedKind)index, amount);
				}
			}

			throw Unsupported(token);
		}

		private static decimal ParseAmount(string token, string valueText, decimal? foodValue)
		{
			if (valueText == FoodValueToken)
			{
				if (!foodValue.HasValue)
				{
					throw new FormatException("Effect '" + token + "' needs a food value.");
				}

				return foodValue.Value;
			}

			if (!decimal.TryParse(valueText, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal amount))
			{
				throw Unsupported(token);
			}

			return amount;
		}

		private static FormatException Unsupported(string token)
		{
			return new FormatException("Unsupported effect '" + token + "'.");
		}
	}
}
