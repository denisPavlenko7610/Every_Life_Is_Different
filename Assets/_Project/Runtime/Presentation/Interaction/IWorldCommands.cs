using LifeSim.Presentation.Characters;
using UnityEngine;

namespace LifeSim.Presentation.Interaction
{
	public interface IWorldCommands
	{
		void OpenMenu(InteractionPoint point, Vector2 screenPosition);

		bool OpenPersonMenu(CharacterView person, Vector2 screenPosition);

		void RequestMove(Vector3 destination);
	}
}
