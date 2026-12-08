using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LifeSim.Gameplay.Content
{
	public sealed class ParameterSet
	{
		private readonly IReadOnlyDictionary<string, ParameterDefinition> _parameters;

		public ParameterSet(IEnumerable<ParameterDefinition> parameters)
		{
			if (parameters == null)
			{
				throw new ArgumentNullException(nameof(parameters));
			}

			Dictionary<string, ParameterDefinition> indexed = new Dictionary<string, ParameterDefinition>(StringComparer.Ordinal);

			foreach (ParameterDefinition parameter in parameters)
			{
				if (parameter == null)
				{
					throw new ArgumentException("Parameters must not contain null values.", nameof(parameters));
				}

				string id = Identity(parameter.System, parameter.Key);

				if (indexed.ContainsKey(id))
				{
					throw new ArgumentException("Duplicate parameter ID '" + id + "'.", nameof(parameters));
				}

				indexed.Add(id, parameter);
			}

			_parameters = new ReadOnlyDictionary<string, ParameterDefinition>(indexed);
		}

		public bool TryGet(string system, string key, out ParameterDefinition parameter)
		{
			DefinitionValidation.RequireId(system, nameof(system));
			DefinitionValidation.RequireId(key, nameof(key));

			return _parameters.TryGetValue(Identity(system, key), out parameter);
		}

		private static string Identity(string system, string key)
		{
			return system.Length + ":" + system + key;
		}
	}
}
