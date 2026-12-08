using System.Collections;
using LifeSim.Presentation.Animation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace LifeSim.PlayModeTests
{
	public sealed class CharacterClipPlayerPlayTests
	{
		private const float EnterWaitMargin = 0.4f;
		private const string ClipFolder = "Assets/_Project/Art/Animation/Household/Household_";

		private GameObject _host;
		private CharacterClipPlayer _player;

		[SetUp]
		public void CreatePlayer()
		{
			_host = new GameObject("clip-player-test");
			_host.SetActive(false);
			_host.AddComponent<Animator>();
			_player = _host.AddComponent<CharacterClipPlayer>();
			SerializedObject serialized = new SerializedObject(_player);
			SerializedProperty entries = serialized.FindProperty("_entries");
			string[] keys = { "idle", "sit_enter", "sit_loop" };
			entries.arraySize = keys.Length;

			for (int index = 0; index < keys.Length; index++)
			{
				SerializedProperty entry = entries.GetArrayElementAtIndex(index);
				entry.FindPropertyRelative("Key").stringValue = keys[index];
				entry.FindPropertyRelative("Clip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipFolder + keys[index] + ".anim");
			}

			serialized.ApplyModifiedPropertiesWithoutUndo();
			_host.SetActive(true);
		}

		[TearDown]
		public void DestroyPlayer()
		{
			Object.Destroy(_host);
		}

		[Test]
		public void HasAndLengthReportMappedKeysOnly()
		{
			Assert.IsTrue(_player.Has("sit_enter"));
			Assert.IsFalse(_player.Has("shower"));
			Assert.AreEqual(1.3f, _player.LengthOf("sit_enter"), 0.05f);
			Assert.AreEqual(0f, _player.LengthOf("shower"));
		}

		[Test]
		public void PlayingAnUnmappedKeyKeepsTheCurrentClip()
		{
			LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("shower"));

			Assert.IsTrue(_player.Play("idle"));
			Assert.IsFalse(_player.Play("shower"));
			Assert.AreEqual("idle", _player.CurrentKey);
		}

		[UnityTest]
		public IEnumerator OneShotClipHandsOverToTheNextKeyWhenItEnds()
		{
			_player.PlayThen("sit_enter", "sit_loop");

			Assert.AreEqual("sit_enter", _player.CurrentKey);

			yield return new WaitForSeconds(_player.LengthOf("sit_enter") + EnterWaitMargin);

			Assert.AreEqual("sit_loop", _player.CurrentKey);
		}

		[UnityTest]
		public IEnumerator PlayCancelsAPendingHandover()
		{
			_player.PlayThen("sit_enter", "sit_loop");
			_player.Play("idle");

			yield return new WaitForSeconds(_player.LengthOf("sit_enter") + EnterWaitMargin);

			Assert.AreEqual("idle", _player.CurrentKey);
		}

		[Test]
		public void MissingFirstKeyFallsBackToTheNextOne()
		{
			LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("shower"));

			Assert.IsTrue(_player.PlayThen("shower", "sit_loop"));
			Assert.AreEqual("sit_loop", _player.CurrentKey);
		}
	}
}
