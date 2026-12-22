using UnityEngine;

namespace LifeSim.Presentation.Characters
{
	public static class CharacterBones
	{
		private const string HeadName = "Head";

		public static Transform FindHead(Transform root)
		{
			foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
			{
				if (bone.name == HeadName)
				{
					return bone;
				}
			}

			return root;
		}
	}
}
