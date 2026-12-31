using System.Linq;
using LifeSim.Editor.Animation;
using LifeSim.Editor.Characters;
using LifeSim.Presentation.Navigation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using LifeSim.Presentation.Animation;

namespace LifeSim.Tests
{
	public sealed class HouseholdAnimationAssetsTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string MalePerson = "Adult_A";
		private const float YawTolerance = 4f;
		private const float FingerThickness = 0.01f;
		private const float SeatTolerance = 0.05f;
		private const float HighestAnkle = 0.2f;
		private const float VisitStep = 1f / 15f;

		private static readonly string[] LoopingKeys = { "idle", "walk", "jog", "interact", "sit_loop", "lie_loop", "eat", "type", "read", "cook", "wash", "drink", "phone", "talk", "listen", "wave", "refuse" };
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
		public void SleepBreathRaisesBothArmsWithoutMovingTheRoot()
		{
			AnimationClip exit =
				AssetDatabase.LoadAssetAtPath<AnimationClip>(HouseholdAnimationBuilder.ClipPath("lie_exit"));
			AnimationClip enter =
				AssetDatabase.LoadAssetAtPath<AnimationClip>(HouseholdAnimationBuilder.ClipPath("lie_enter"));
			AnimationClip sleep =
				AssetDatabase.LoadAssetAtPath<AnimationClip>(HouseholdAnimationBuilder.ClipPath("lie_loop"));

			Assert.AreEqual(exit.length, enter.length, 0.05f);
			Assert.Greater(sleep.length, 2f);

			foreach (string property in new[] { "Left Arm Front-Back", "Right Arm Front-Back" })
			{
				EditorCurveBinding binding = AnimationUtility.GetCurveBindings(sleep).Single(candidate => candidate.propertyName == property);
				AnimationCurve arm = AnimationUtility.GetEditorCurve(sleep, binding);
				AnimationCurve originalArm = AnimationUtility.GetEditorCurve(exit, binding);

				Assert.Less(arm.Evaluate(0f), originalArm.Evaluate(0f) - 0.1f, property);
			}

			foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(sleep))
			{
				AnimationCurve curve = AnimationUtility.GetEditorCurve(sleep, binding);
				float resting = curve.Evaluate(0f);
				float midpoint = curve.Evaluate(sleep.length * 0.5f);

				Assert.AreEqual(resting, curve.Evaluate(sleep.length), 0.0001f, binding.propertyName);
				if (binding.propertyName == "Chest Front-Back")
				{
					Assert.Greater(Mathf.Abs(midpoint - resting), 0.01f);
				}
				else
				{
					Assert.AreEqual(resting, midpoint, 0.0001f, binding.propertyName);
				}
			}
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

				if (entry.Clip.isLooping)
				{
					Assert.AreEqual(0f, entry.Root.Start, 0.0001f, entry.Key);
					Assert.AreEqual(entry.Clip.length, entry.Root.Length, 0.05f, entry.Key);
				}
				else
				{
					Assert.GreaterOrEqual(entry.Root.Start, 0f, entry.Key);
					Assert.Greater(entry.Root.Length, 0f, entry.Key);
					Assert.LessOrEqual(entry.Root.Start + entry.Root.Length, entry.Clip.length + 0.05f, entry.Key);
				}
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

		[TestCase("cook", 0.78f, 0.19f)]
		[TestCase("wash", 0.78f, 0.18f)]
		[TestCase("type", 0.79f, 0.43f)]
		[TestCase("eat", 0.76f, 0.35f)]
		public void HandsWorkAboveTheSurfaceAndNeverGoThroughIt(string key, float surface, float edge)
		{
			foreach (bool isMale in new[] { false, true })
			{
				float reach = float.MinValue;

				VisitFrames(key, isMale, animator =>
				{
					for (HumanBodyBones bone = HumanBodyBones.LeftThumbProximal; bone <= HumanBodyBones.RightLittleDistal; bone++)
					{
						Vector3 joint = animator.GetBoneTransform(bone).position;
						reach = Mathf.Max(reach, joint.z);

						if (joint.z > edge)
						{
							Assert.Greater(joint.y, surface + FingerThickness, key + " " + bone + (isMale ? " man" : " woman"));
						}
					}
				});

				Assert.Greater(reach, edge, key);
			}
		}

		[TestCase("eat")]
		[TestCase("type")]
		[TestCase("read")]
		public void SeatedWorkKeepsTheBodyOnTheSeat(string key)
		{
			foreach (bool isMale in new[] { false, true })
			{
				float seated = 0f;
				VisitFrames("sit_loop", isMale, animator => seated = animator.GetBoneTransform(HumanBodyBones.Hips).position.y);
				VisitFrames(key, isMale, animator =>
				{
					Assert.AreEqual(seated, animator.GetBoneTransform(HumanBodyBones.Hips).position.y, SeatTolerance, key);
					Assert.Less(animator.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, HighestAnkle, key);
				});
			}
		}

		[Test]
		public void EatingBringsTheHandToTheMouth()
		{
			foreach (bool isMale in new[] { false, true })
			{
				float closest = float.MaxValue;
				float furthest = 0f;

				VisitFrames("eat", isMale, animator =>
				{
					float distance = Vector3.Distance(animator.GetBoneTransform(HumanBodyBones.RightIndexDistal).position, animator.GetBoneTransform(HumanBodyBones.Head).position);
					closest = Mathf.Min(closest, distance);
					furthest = Mathf.Max(furthest, distance);
				});

				Assert.Less(closest, 0.2f);
				Assert.Greater(furthest, 0.4f);
			}
		}

		private static void VisitFrames(string key, bool isMale, System.Action<Animator> visit)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPrefabBuilder.ReferencePrefab(isMale));
			AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(HouseholdAnimationBuilder.ClipPath(key, isMale));
			GameObject body = Object.Instantiate(prefab.GetComponentInChildren<Animator>(true).gameObject);
			body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
			PlayableGraph graph = PlayableGraph.Create(nameof(HouseholdAnimationAssetsTests));

			try
			{
				Animator animator = body.GetComponent<Animator>();
				animator.runtimeAnimatorController = null;
				animator.applyRootMotion = false;
				animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
				graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
				AnimationClipPlayable playable = AnimationClipPlayable.Create(graph, clip);
				AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(playable);

				for (float time = 0f; time < clip.length; time += VisitStep)
				{
					playable.SetTime(time);
					graph.Evaluate(0f);
					visit(animator);
				}
			}
			finally
			{
				graph.Destroy();
				Object.DestroyImmediate(body);
			}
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
