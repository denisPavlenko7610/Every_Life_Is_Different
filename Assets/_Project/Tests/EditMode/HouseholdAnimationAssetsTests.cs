using LifeSim.Editor.Animation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using LifeSim.Presentation.Animation;

namespace LifeSim.Tests
{
	public sealed class HouseholdAnimationAssetsTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private static readonly string[] LoopingKeys = { "idle", "walk", "interact", "sit_loop", "lie_loop" };
		private static readonly string[] OneShotKeys = { "sit_enter", "sit_exit", "lie_enter", "lie_exit" };
		private static readonly string[] AvatarNames = { "Men_Casual", "Women_Casual" };

		[Test]
		public void EverySemanticKeyHasAHumanoidClip()
		{
			foreach (string key in HouseholdAnimationBuilder.ClipKeys())
			{
				AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(HouseholdAnimationBuilder.ClipPath(key));

				Assert.IsNotNull(clip, key);
				Assert.IsTrue(clip.isHumanMotion, key);
				Assert.Greater(clip.length, 0f, key);
			}
		}

		[Test]
		public void LoopFlagsMatchClipRole()
		{
			foreach (string key in LoopingKeys)
			{
				Assert.IsTrue(AssetDatabase.LoadAssetAtPath<AnimationClip>(HouseholdAnimationBuilder.ClipPath(key)).isLooping, key);
			}

			foreach (string key in OneShotKeys)
			{
				Assert.IsFalse(AssetDatabase.LoadAssetAtPath<AnimationClip>(HouseholdAnimationBuilder.ClipPath(key)).isLooping, key);
			}
		}

		[Test]
		public void ReversedAndHeldLieClipsAreDerivedFromTheExitClip()
		{
			AnimationClip exit = AssetDatabase.LoadAssetAtPath<AnimationClip>(HouseholdAnimationBuilder.ClipPath("lie_exit"));
			AnimationClip enter = AssetDatabase.LoadAssetAtPath<AnimationClip>(HouseholdAnimationBuilder.ClipPath("lie_enter"));
			AnimationClip held = AssetDatabase.LoadAssetAtPath<AnimationClip>(HouseholdAnimationBuilder.ClipPath("lie_loop"));

			Assert.AreEqual(exit.length, enter.length, 0.05f);
			Assert.Less(held.length, 0.1f);
		}

		[Test]
		public void AvatarsAreValidHumanoid()
		{
			foreach (string name in AvatarNames)
			{
				Avatar avatar = AssetDatabase.LoadAssetAtPath<Avatar>(HouseholdAnimationBuilder.AvatarPath(name));

				Assert.IsNotNull(avatar, name);
				Assert.IsTrue(avatar.isValid && avatar.isHuman, name);
			}
		}

		[Test]
		public void PrototypeCharactersMapEveryKeyToItsClipAndUseHumanoidAvatars()
		{
			Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

			try
			{
				int found = 0;

				foreach (GameObject root in scene.GetRootGameObjects())
				{
					foreach (CharacterClipPlayer player in root.GetComponentsInChildren<CharacterClipPlayer>(true))
					{
						found++;
						Animator animator = player.GetComponent<Animator>();
						Assert.IsTrue(animator.avatar != null && animator.avatar.isHuman, player.transform.parent.name);
						SerializedProperty entries = new SerializedObject(player).FindProperty("_entries");
						Assert.AreEqual(HouseholdAnimationBuilder.ClipKeys().Count, entries.arraySize);

						for (int index = 0; index < entries.arraySize; index++)
						{
							SerializedProperty entry = entries.GetArrayElementAtIndex(index);
							string key = entry.FindPropertyRelative("Key").stringValue;
							Object clip = entry.FindPropertyRelative("Clip").objectReferenceValue;

							Assert.AreEqual(HouseholdAnimationBuilder.ClipPath(key), AssetDatabase.GetAssetPath(clip), key);
						}
					}
				}

				Assert.AreEqual(2, found);
			}
			finally
			{
				EditorSceneManager.CloseScene(scene, true);
			}
		}
	}
}
