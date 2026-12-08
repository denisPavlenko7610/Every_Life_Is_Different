using System;
using LifeSim.Gameplay.Needs;

namespace LifeSim.Gameplay.Characters
{
	public enum CharacterControl
	{
		Player,
		Npc
	}

	public sealed class Character
	{
		internal Character(string id, CharacterControl control, string accountId, NeedsState needs)
		{
			Id = id;
			Control = control;
			AccountId = accountId;
			Needs = needs ?? throw new ArgumentNullException(nameof(needs));
		}

		public string Id { get; }

		public CharacterControl Control { get; }

		public string AccountId { get; }

		public NeedsState Needs { get; }
	}
}
