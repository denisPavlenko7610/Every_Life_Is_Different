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
		private const string SetPath = "Assets/_Project/Art/Animation/Household/HouseholdClips_Female.asset";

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
			serialized.FindProperty("_set").objectReferenceValue = AssetDatabase.LoadAssetAtPath<CharacterClipSet>(SetPath);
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
			Assert.Greater(_player.TrackOf("sit_enter").Length, 0f);
			Assert.LessOrEqual(_player.TrackOf("sit_enter").Length, _player.LengthOf("sit_enter") + 0.05f);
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
