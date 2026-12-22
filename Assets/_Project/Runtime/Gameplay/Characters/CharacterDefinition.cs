using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LifeSim.Gameplay.Characters
{
	public enum CharacterAgeGroup
	{
		Unknown,
		Adult,
		Minor
	}

	public sealed class CharacterDefinition
	{
		public const string UnassignedAppearanceId = "appearance.unassigned";

		private readonly string[] _traits;
		private readonly string[] _values;
		private readonly string[] _interests;
		private readonly ReadOnlyCollection<string> _readOnlyTraits;
		private readonly ReadOnlyCollection<string> _readOnlyValues;
		private readonly ReadOnlyCollection<string> _readOnlyInterests;

		public CharacterDefinition(
			string id,
			string name,
			string appearanceId,
			IEnumerable<string> traits,
			IEnumerable<string> values,
			IEnumerable<string> interests,
			CharacterAgeGroup ageGroup = CharacterAgeGroup.Unknown)
		{
			if (!Enum.IsDefined(typeof(CharacterAgeGroup), ageGroup))
			{
				throw new ArgumentOutOfRangeException(nameof(ageGroup), "Unknown character age group.");
			}

			Id = RequireId(id, nameof(id));
			Name = RequireId(name, nameof(name));
			AppearanceId = RequireId(appearanceId, nameof(appearanceId));
			AgeGroup = ageGroup;
			_traits = CopyIds(traits, nameof(traits));
			_values = CopyIds(values, nameof(values));
			_interests = CopyIds(interests, nameof(interests));
			_readOnlyTraits = Array.AsReadOnly(_traits);
			_readOnlyValues = Array.AsReadOnly(_values);
			_readOnlyInterests = Array.AsReadOnly(_interests);
		}

		public string Id { get; }

		public string Name { get; }

		public string AppearanceId { get; }

		public CharacterAgeGroup AgeGroup { get; }

		public IReadOnlyList<string> Traits => _readOnlyTraits;

		public IReadOnlyList<string> Values => _readOnlyValues;

		public IReadOnlyList<string> Interests => _readOnlyInterests;

		internal CharacterDefinitionSnapshot CaptureSnapshot()
		{
			return new CharacterDefinitionSnapshot
			{
				Id = Id,
				Name = Name,
				AppearanceId = AppearanceId,
				AgeGroup = AgeGroup,
				Traits = (string[])_traits.Clone(),
				Values = (string[])_values.Clone(),
				Interests = (string[])_interests.Clone()
			};
		}

		internal static bool TryRestoreSnapshot(CharacterDefinitionSnapshot snapshot, out CharacterDefinition definition)
		{
			definition = null;

			if (snapshot == null || snapshot.Traits == null || snapshot.Values == null || snapshot.Interests == null)
			{
				return false;
			}

			try
			{
				definition = new CharacterDefinition(
					snapshot.Id,
					snapshot.Name,
					snapshot.AppearanceId,
					snapshot.Traits,
					snapshot.Values,
					snapshot.Interests,
					snapshot.AgeGroup);
			}
			catch (ArgumentException)
			{
				return false;
			}

			return true;
		}

		private static string RequireId(string value, string parameterName)
		{
			if (string.IsNullOrWhiteSpace(value))
			{
				throw new ArgumentException("Character definition values must not be empty.", parameterName);
			}

			return value;
		}

		private static string[] CopyIds(IEnumerable<string> values, string parameterName)
		{
			if (values == null)
			{
				throw new ArgumentNullException(parameterName);
			}

			List<string> copied = new List<string>();
			HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);

			foreach (string value in values)
			{
				string id = RequireId(value, parameterName);

				if (!seen.Add(id))
				{
					throw new ArgumentException("Character definition lists must not contain duplicate ids.", parameterName);
				}

				copied.Add(id);
			}

			return copied.ToArray();
		}
	}

	[Serializable]
	public sealed class CharacterDefinitionSnapshot
	{
		public string Id;
		public string Name;
		public string AppearanceId;
		public CharacterAgeGroup AgeGroup;
		public string[] Traits;
		public string[] Values;
		public string[] Interests;
	}
}