using System;
using LifeSim.Gameplay.Characters;

namespace LifeSim.Gameplay.Economy
{
	public sealed class DailyIncome
	{
		public const string SourceId = "external.livelihood";
		public const string Category = "income";

		private const string Cause = "daily income before employment";
		private const string IdPrefix = "income:";

		private readonly Ledger _ledger;
		private readonly CharacterRegistry _characters;
		private readonly Money _amount;
		private readonly Money _ceiling;

		public DailyIncome(Ledger ledger, CharacterRegistry characters, EconomyRules rules)
		{
			_ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
			_characters = characters ?? throw new ArgumentNullException(nameof(characters));

			if (rules == null)
			{
				throw new ArgumentNullException(nameof(rules));
			}

			_amount = rules.DailyIncome;
			_ceiling = rules.StartingBalance;
		}

		public void Pay(long tick)
		{
			if (!_amount.IsPositive)
			{
				return;
			}

			foreach (Character character in _characters.All)
			{
				if (character.Control != CharacterControl.Npc || _ledger.BalanceOf(character.AccountId) >= _ceiling)
				{
					continue;
				}

				_ledger.Post(new Transaction(
					IdPrefix + character.AccountId + ":" + tick,
					Party.ForExternal(SourceId),
					Party.ForAccount(character.AccountId),
					_amount,
					Category,
					tick,
					Cause));
			}
		}
	}
}
