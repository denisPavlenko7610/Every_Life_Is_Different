using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace LifeSim.Infrastructure.Content
{
	public enum GameDataCatalogKind
	{
		Items,
		Food,
		Recipes,
		Actions,
		Parameters
	}

	[Serializable]
	public sealed class GameDataDefinitionField
	{
		[SerializeField] private string _name;
		[SerializeField] private string _value;

		public GameDataDefinitionField(string name, string value)
		{
			if (string.IsNullOrWhiteSpace(name))
			{
				throw new ArgumentException("Field name must not be empty.", nameof(name));
			}

			_name = name;
			_value = value ?? string.Empty;
		}

		public string Name => _name;

		public string Value => _value;
	}

	[Serializable]
	public sealed class GameDataDefinitionRow
	{
		[SerializeField] private GameDataCatalogKind _catalog;
		[SerializeField] private string _id;
		[SerializeField] private List<GameDataDefinitionField> _fields = new List<GameDataDefinitionField>();

		public GameDataDefinitionRow(GameDataCatalogKind catalog, string id, IEnumerable<GameDataDefinitionField> fields)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				throw new ArgumentException("Definition ID must not be empty.", nameof(id));
			}

			if (fields == null)
			{
				throw new ArgumentNullException(nameof(fields));
			}

			_catalog = catalog;
			_id = id;
			_fields = new List<GameDataDefinitionField>();
			HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);

			foreach (GameDataDefinitionField field in fields)
			{
				if (field == null || !names.Add(field.Name))
				{
					throw new ArgumentException("Fields must be non-null and unique.", nameof(fields));
				}

				_fields.Add(field);
			}
		}

		public GameDataCatalogKind Catalog => _catalog;

		public string Id => _id;

		public IReadOnlyList<GameDataDefinitionField> Fields => (_fields ?? new List<GameDataDefinitionField>()).AsReadOnly();

		public bool TryGetField(string name, out string value)
		{
			if (_fields != null)
			{
				foreach (GameDataDefinitionField field in _fields)
				{
					if (field.Name == name)
					{
						value = field.Value;

						return true;
					}
				}
			}

			value = string.Empty;

			return false;
		}

		public bool HasSameContent(GameDataDefinitionRow other)
		{
			if (other == null || Catalog != other.Catalog || Id != other.Id || Fields.Count != other.Fields.Count)
			{
				return false;
			}

			foreach (GameDataDefinitionField field in Fields)
			{
				if (!other.TryGetField(field.Name, out string value) || value != field.Value)
				{
					return false;
				}
			}

			return true;
		}
	}

	[CreateAssetMenu(menuName = "LifeSim/Content/GameData Definitions", fileName = "GameDataDefinitions")]
	public sealed class GameDataDefinitionsAsset : ScriptableObject
	{
		[SerializeField] private List<GameDataDefinitionRow> _rows = new List<GameDataDefinitionRow>();
		[SerializeField] private string _generatedFingerprint = string.Empty;

		public IReadOnlyList<GameDataDefinitionRow> Rows => (_rows ?? new List<GameDataDefinitionRow>()).AsReadOnly();

		public string GeneratedFingerprint => _generatedFingerprint;

		public string CurrentFingerprint => CalculateFingerprint(Rows);

		public bool IsUntouchedImportedAsset => !string.IsNullOrEmpty(_generatedFingerprint) && _generatedFingerprint == CurrentFingerprint;

#if UNITY_EDITOR
		public void ReplaceImportedRows(IEnumerable<GameDataDefinitionRow> rows)
		{
			if (rows == null)
			{
				throw new ArgumentNullException(nameof(rows));
			}

			List<GameDataDefinitionRow> replacement = new List<GameDataDefinitionRow>();
			HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);

			foreach (GameDataDefinitionRow row in rows)
			{
				if (row == null || !keys.Add(GetIdentity(row)))
				{
					throw new ArgumentException("Imported rows must be non-null and have unique catalog IDs.", nameof(rows));
				}

				replacement.Add(row);
			}

			replacement.Sort(CompareRows);
			_rows = replacement;
			_generatedFingerprint = CalculateFingerprint(_rows);
		}
#endif

		private static string CalculateFingerprint(IReadOnlyList<GameDataDefinitionRow> rows)
		{
			List<GameDataDefinitionRow> ordered = new List<GameDataDefinitionRow>(rows);
			ordered.Sort(CompareRows);
			StringBuilder canonical = new StringBuilder();

			foreach (GameDataDefinitionRow row in ordered)
			{
				Append(canonical, ((int)row.Catalog).ToString(CultureInfo.InvariantCulture));
				Append(canonical, row.Id);
				List<GameDataDefinitionField> fields = new List<GameDataDefinitionField>(row.Fields);
				fields.Sort((left, right) => string.CompareOrdinal(left.Name, right.Name));

				foreach (GameDataDefinitionField field in fields)
				{
					Append(canonical, field.Name);
					Append(canonical, field.Value);
				}
			}

			using (SHA256 sha256 = SHA256.Create())
			{
				byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(canonical.ToString()));

				return BitConverter.ToString(hash).Replace("-", string.Empty);
			}
		}

		private static void Append(StringBuilder builder, string value)
		{
			builder.Append(value.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(value);
		}

		private static string GetIdentity(GameDataDefinitionRow row)
		{
			return ((int)row.Catalog).ToString(CultureInfo.InvariantCulture) + ":" + row.Id;
		}

		private static int CompareRows(GameDataDefinitionRow left, GameDataDefinitionRow right)
		{
			int catalogComparison = left.Catalog.CompareTo(right.Catalog);

			return catalogComparison != 0 ? catalogComparison : string.CompareOrdinal(left.Id, right.Id);
		}
	}
}
