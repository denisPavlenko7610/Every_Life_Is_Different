using System.Collections.Generic;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Characters;

namespace LifeSim.Presentation.UI.HUD
{
	public static class ActorNames
	{
		private const string MemberKey = "hud.household_member";
		private const string DefaultNameKeyPrefix = "hud.member_name.";
		private const string NumberArgument = "number";
		private const int DefaultNameCount = 4;

		public static bool IsNamed(string id, string name)
		{
			return !string.IsNullOrWhiteSpace(name) && name != id;
		}

		public static int MemberNumber(IEnumerable<Character> characters, string actorId)
		{
			int number = 0;

			foreach (Character character in characters)
			{
				if (character.Control != CharacterControl.Player)
				{
					continue;
				}

				number++;

				if (character.Id == actorId)
				{
					return number;
				}
			}

			return 0;
		}

		public static string DisplayName(TextService text, IEnumerable<Character> characters, Character character)
		{
			if (IsNamed(character.Id, character.Name) || character.Control != CharacterControl.Player)
			{
				return character.Name;
			}

			int number = MemberNumber(characters, character.Id);

			return number > 0 && number <= DefaultNameCount
				? text.Get(DefaultNameKeyPrefix + number.ToString(System.Globalization.CultureInfo.InvariantCulture))
				: text.Format(MemberKey, new TextArguments().Integer(NumberArgument, number));
		}
	}
}
