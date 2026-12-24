using UnityEngine;

namespace LifeSim.Presentation.Characters
{
	public static class CharacterBones
	{
		private const string HeadName = "Head";

		public static Transform FindHead(Transform root)
		{
			foreach (Animator animator in root.GetComponentsInChildren<Animator>(true))
			{
				Transform head = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;

				if (head != null)
				{
					return head;
				}
			}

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
