using System.Linq;
using LifeSim.Editor.Animation;
using LifeSim.Presentation.Navigation;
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
		private const string MalePerson = "Adult_A";
		private const float YawTolerance = 4f;

		private static readonly string[] LoopingKeys = { "idle", "walk", "jog", "interact", "sit_loop", "lie_loop" };
		private static readonly string[] OneShotKeys = {
			"sit_enter", "sit_enter_left", "sit_enter_right", "sit_exit", "sit_exit_left", "sit_exit_right", "lie_enter", "lie_exit",
			TurnClips.LeftQuarter, TurnClips.RightQuarter, TurnClips.LeftHalf, TurnClips.RightHalf
		};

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

		[TestCase(false)]
		[TestCase(true)]
		public void SetMapsEveryKeyToTheClipOfThatBody(bool isMale)
		{
			CharacterClipSet set = AssetDatabase.LoadAssetAtPath<CharacterClipSet>(HouseholdAnimationBuilder.SetPath(isMale));
			CollectionAssert.AreEquivalent(HouseholdAnimationBuilder.ClipKeys(), set.Entries.Select(entry => entry.Key));

			foreach (CharacterClipSet.Entry entry in set.Entries)
			{
				Assert.AreEqual(HouseholdAnimationBuilder.ClipPath(entry.Key, isMale), AssetDatabase.GetAssetPath(entry.Clip), entry.Key);
				Assert.AreEqual(entry.Clip.length, entry.Root.Length, 0.05f, entry.Key);
			}
		}

		[TestCase(false)]
		[TestCase(true)]
		public void BakedRootMotionMatchesWhatTheClipShows(bool isMale)
		{
			CharacterClipSet set = AssetDatabase.LoadAssetAtPath<CharacterClipSet>(HouseholdAnimationBuilder.SetPath(isMale));

			Assert.That(TrackOf(set, "walk").Speed, Is.InRange(1.1f, GaitRules.WalkSpeed));
			Assert.That(TrackOf(set, "jog").Speed, Is.InRange(2f, GaitRules.JogSpeed));
			Assert.AreEqual(-90f, TrackOf(set, TurnClips.LeftQuarter).Yaw, YawTolerance);
			Assert.AreEqual(90f, TrackOf(set, TurnClips.RightQuarter).Yaw, YawTolerance);
			Assert.AreEqual(-180f, TrackOf(set, TurnClips.LeftHalf).Yaw, YawTolerance);
			Assert.AreEqual(180f, TrackOf(set, TurnClips.RightHalf).Yaw, YawTolerance);
			Assert.Less(TrackOf(set, "sit_enter").Travel.y, -0.3f);
			Assert.Greater(TrackOf(set, "sit_exit").Travel.y, 0.3f);
			Assert.AreEqual(-90f, TrackOf(set, "sit_enter_left").Yaw, YawTolerance);
			Assert.AreEqual(90f, TrackOf(set, "sit_enter_right").Yaw, YawTolerance);
		}

		private static RootTrack TrackOf(CharacterClipSet set, string key)
		{
			return set.Entries[set.IndexOf(key)].Root;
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
						bool isMale = player.transform.parent.name == MalePerson;
						Object set = new SerializedObject(player).FindProperty("_set").objectReferenceValue;
						Assert.AreEqual(HouseholdAnimationBuilder.SetPath(isMale), AssetDatabase.GetAssetPath(set), player.transform.parent.name);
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
