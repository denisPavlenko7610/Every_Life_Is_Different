using System;
using System.Collections.Generic;

namespace LifeSim.Gameplay.Content
{
	internal static class DefinitionValidation
	{
		public static void RequireId(string value, string parameterName)
		{
			RequireText(value, parameterName);

			for (int index = 0; index < value.Length; index++)
			{
				char character = value[index];
				bool valid = (character >= 'a' && character <= 'z')
					|| (character >= '0' && character <= '9')
					|| character == '_'
					|| character == '.'
					|| character == '-';

				if (!valid || (index == 0 && (character < 'a' || character > 'z') && (character < '0' || character > '9')))
				{
					throw new ArgumentException("ID must match [a-z0-9][a-z0-9_.-]*.", parameterName);
				}
			}
		}

		public static void RequireText(string value, string parameterName)
		{
			if (string.IsNullOrWhiteSpace(value))
			{
				throw new ArgumentException("Value must not be empty.", parameterName);
			}
		}

		public static void RequireNonNegative(int value, string parameterName)
		{
			if (value < 0)
			{
				throw new ArgumentOutOfRangeException(parameterName, "Value must not be negative.");
			}
		}

		public static void RequirePositive(int value, string parameterName)
		{
			if (value <= 0)
			{
				throw new ArgumentOutOfRangeException(parameterName, "Value must be positive.");
			}
		}

		public static void RequireNonNegative(decimal value, string parameterName)
		{
			if (value < 0m)
			{
				throw new ArgumentOutOfRangeException(parameterName, "Value must not be negative.");
			}
		}

		public static void RequireRange(int value, int minimum, int maximum, string parameterName)
		{
			if (value < minimum || value > maximum)
			{
				throw new ArgumentOutOfRangeException(parameterName, "Value is outside the allowed range.");
			}
		}

		public static void RequireRange(decimal value, decimal minimum, decimal maximum, string parameterName)
		{
			if (value < minimum || value > maximum)
			{
				throw new ArgumentOutOfRangeException(parameterName, "Value is outside the allowed range.");
			}
		}

		public static void RequireEdition(EditionAvailability edition, string parameterName)
		{
			if (!Enum.IsDefined(typeof(EditionAvailability), edition))
			{
				throw new ArgumentOutOfRangeException(parameterName, "Edition availability is invalid.");
			}
		}

		public static void RequireStatus(ContentStatus status, string parameterName)
		{
			if (!Enum.IsDefined(typeof(ContentStatus), status))
			{
				throw new ArgumentOutOfRangeException(parameterName, "Content status is invalid.");
			}
		}

		public static void RequireGameEdition(GameEdition edition, string parameterName)
		{
			if (!Enum.IsDefined(typeof(GameEdition), edition))
			{
				throw new ArgumentOutOfRangeException(parameterName, "Game edition is invalid.");
			}
		}

		public static List<string> CopyIds(IEnumerable<string> values, string parameterName)
		{
			List<string> copy = new List<string>();

			if (values == null)
			{
				return copy;
			}

			foreach (string value in values)
			{
				RequireId(value, parameterName);
				copy.Add(value);
			}

			return copy;
		}

		public static List<T> CopyValues<T>(IEnumerable<T> values, string parameterName) where T : class
		{
			if (values == null)
			{
				throw new ArgumentNullException(parameterName);
			}

			List<T> copy = new List<T>();

			foreach (T value in values)
			{
				if (value == null)
				{
					throw new ArgumentException("Collection must not contain null values.", parameterName);
				}

				copy.Add(value);
			}

			return copy;
		}
	}
}
