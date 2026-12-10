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
		internal Character(CharacterDefinition definition, CharacterControl control, CharacterState state)
		{
			Definition = definition ?? throw new ArgumentNullException(nameof(definition));
			Control = control;
			State = state ?? throw new ArgumentNullException(nameof(state));
		}

		public CharacterDefinition Definition { get; }

		public CharacterState State { get; }

		public string Id => Definition.Id;

		public string Name => Definition.Name;

		public string AppearanceId => Definition.AppearanceId;

		public CharacterControl Control { get; }

		public string AccountId => State.AccountId;

		public NeedsState Needs => State.Needs;
	}
}
