using System;

namespace LifeSim.Gameplay.Economy
{
	public enum PartyKind
	{
		Account,
		External
	}

	public readonly struct Party : IEquatable<Party>
	{
		private Party(PartyKind kind, string id)
		{
			if (string.IsNullOrWhiteSpace(id))
			{
				throw new ArgumentException("Party id must not be empty.", nameof(id));
			}

			Kind = kind;
			Id = id;
		}

		public PartyKind Kind { get; }

		public string Id { get; }

		public bool IsExternal => Kind == PartyKind.External;

		public static Party ForAccount(string accountId)
		{
			return new Party(PartyKind.Account, accountId);
		}

		public static Party ForExternal(string externalId)
		{
			return new Party(PartyKind.External, externalId);
		}

		public bool Equals(Party other)
		{
			return Kind == other.Kind && string.Equals(Id, other.Id, StringComparison.Ordinal);
		}

		public override bool Equals(object obj)
		{
			return obj is Party other && Equals(other);
		}

		public override int GetHashCode()
		{
			return ((int)Kind * 397) ^ (Id == null ? 0 : StringComparer.Ordinal.GetHashCode(Id));
		}
	}
}
