using System;

namespace LifeSim.Gameplay.Content
{
	public sealed class ParameterDefinition
	{
		public ParameterDefinition(
			string system,
			string key,
			decimal value,
			string unit,
			string status,
			string valueType,
			decimal? minimum,
			decimal? maximum,
			string edition,
			string integrationStatus)
		{
			DefinitionValidation.RequireId(system, nameof(system));
			DefinitionValidation.RequireId(key, nameof(key));

			if (minimum.HasValue && maximum.HasValue && minimum.Value > maximum.Value)
			{
				throw new ArgumentException("Minimum must not exceed maximum.");
			}

			if (minimum.HasValue && value < minimum.Value)
			{
				throw new ArgumentOutOfRangeException(nameof(value), "Value is below the declared minimum.");
			}

			if (maximum.HasValue && value > maximum.Value)
			{
				throw new ArgumentOutOfRangeException(nameof(value), "Value is above the declared maximum.");
			}

			System = system;
			Key = key;
			Value = value;
			Unit = unit ?? string.Empty;
			Status = status ?? string.Empty;
			ValueType = valueType ?? string.Empty;
			Minimum = minimum;
			Maximum = maximum;
			Edition = edition ?? string.Empty;
			IntegrationStatus = integrationStatus ?? string.Empty;
		}

		public string System { get; }

		public string Key { get; }

		public decimal Value { get; }

		public string Unit { get; }

		public string Status { get; }

		public string ValueType { get; }

		public decimal? Minimum { get; }

		public decimal? Maximum { get; }

		public string Edition { get; }

		public string IntegrationStatus { get; }
	}
}
