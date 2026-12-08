using System;
using LifeSim.Gameplay.Content;

namespace LifeSim.Gameplay.Economy
{
	public sealed class EconomyRules
	{
		public const string ParameterSystem = "economy";
		public const string StartCashKey = "start_cash";
		public const string MinorUnitsKey = "minor_units_per_unit";

		public EconomyRules(Money startingBalance)
		{
			if (startingBalance.IsNegative)
			{
				throw new ArgumentOutOfRangeException(nameof(startingBalance), "Starting balance must not be negative.");
			}

			StartingBalance = startingBalance;
		}

		public Money StartingBalance { get; }

		public static EconomyRules FromCatalog(GameDataCatalog catalog)
		{
			if (catalog == null)
			{
				throw new ArgumentNullException(nameof(catalog));
			}

			decimal minorUnits = Require(catalog, MinorUnitsKey);

			if (minorUnits != Money.MinorUnitsPerUnit)
			{
				throw new ArgumentException("Parameter '" + ParameterSystem + "/" + MinorUnitsKey + "' must be " + Money.MinorUnitsPerUnit + ".");
			}

			return new EconomyRules(Money.FromUnits(Require(catalog, StartCashKey)));
		}

		private static decimal Require(GameDataCatalog catalog, string key)
		{
			if (!catalog.TryGetParameter(ParameterSystem, key, out ParameterDefinition parameter))
			{
				throw new ArgumentException("Parameter '" + ParameterSystem + "/" + key + "' is missing from the catalog.");
			}

			return parameter.Value;
		}
	}
}
