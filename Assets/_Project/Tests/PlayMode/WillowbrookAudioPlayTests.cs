using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.Audio;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.HUD;
using LifeSim.Presentation.UI.MainMenu;
using NUnit.Framework;
using RD.Audio;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace LifeSim.PlayModeTests
{
	public sealed class WillowbrookAudioPlayTests
	{
		private const string TownPath = "Assets/_Project/Scenes/Willowbrook.unity";
		private const string MenuPath = "Assets/_Project/Scenes/MainMenu.unity";
		private const string BookshelfId = "town_willowbrook.h01.bookshelf_basic";
		private const string ReadActionId = "read";
		private const string AmbienceOwnerId = "ambience.willowbrook.market";
		private const string ClickCueName = "AudioCue_UI_Click";
		private const string ReadStartedCueName = "AudioCue_ReadStarted";
		private const string ReadCompletedCueName = "AudioCue_ReadCompleted";
		private const float WaitLimitRealSeconds = 30f;
		private const float NavMeshSearchRadius = 20f;

		private readonly List<string> _heard = new List<string>();

		private AudioService _audio;
		private VisualElement _root;

		[UnityTearDown]
		public IEnumerator TearDown()
		{
			_heard.Clear();
			_audio = null;
			yield return null;
		}

		[UnityTest, Timeout(90000)]
		public IEnumerator MouseClickOnAMenuButtonIsHeardOnce()
		{
			yield return Load(MenuPath);
			Listen(UnityEngine.Object.FindAnyObjectByType<MainMenuScope>().Container.Resolve<AudioService>());
			_root = UnityEngine.Object.FindAnyObjectByType<MainMenuBootstrap>().GetComponent<UIDocument>().rootVisualElement;

			yield return ClickWithMouse(_root.Q<Button>("entry-settings"));

			CollectionAssert.AreEqual(new[] { ClickCueName }, _heard);
		}

		[UnityTest, Timeout(90000)]
		public IEnumerator MouseClickOnAHudButtonIsHeardOnce()
		{
			yield return Load(TownPath);
			WillowbrookScope scope = UnityEngine.Object.FindAnyObjectByType<WillowbrookScope>();
			Listen(scope.Container.Resolve<AudioService>());
			_root = UnityEngine.Object.FindAnyObjectByType<LiveHudView>().GetComponent<UIDocument>().rootVisualElement;

			yield return ClickWithMouse(_root.Q<Button>("needs-toggle"));

			CollectionAssert.AreEqual(new[] { ClickCueName }, _heard);
		}

		[UnityTest, Timeout(90000)]
		public IEnumerator ReadingIsHeardAtItsStartAndItsEnd()
		{
			yield return Load(TownPath);
			WillowbrookScope scope = UnityEngine.Object.FindAnyObjectByType<WillowbrookScope>();
			GameSession session = scope.Session;
			Listen(scope.Container.Resolve<AudioService>());
			CharacterView actor = UnityEngine.Object.FindAnyObjectByType<CharacterView>();
			InteractionPoint shelf = UnityEngine.Object.FindObjectsByType<InteractionPoint>().Single(point => point.TargetId == BookshelfId);
			ActionDefinitionAsset read = shelf.Actions.Single(action => action.Id == ReadActionId);
			ActionOutcome? outcome = null;
			session.Actions.ExecutionChanged += execution =>
			{
				if (execution.Command.ActionId == ReadActionId && execution.Stage == ActionStage.Finished)
				{
					outcome = execution.Outcome;
				}
			};
			session.Clock.SetSpeed(GameSpeed.Fastest);

			EnqueueResult result = scope.Container.Resolve<PlayerActionQueue>().Enqueue(InteractionRequests.Command(actor.ActorId, shelf, read));
			Assert.IsTrue(result.Accepted, result.Failure.ToString());
			yield return Until(() => _heard.Contains(ReadStartedCueName), "start of reading");
			CollectionAssert.DoesNotContain(_heard, ReadCompletedCueName);
			yield return Until(() => outcome.HasValue, "end of reading");

			Assert.AreEqual(ActionOutcome.Completed, outcome);
			CollectionAssert.AreEqual(new[] { ReadStartedCueName, ReadCompletedCueName }, _heard.Where(cue => cue != ClickCueName));
		}

		[UnityTest, Timeout(90000)]
		public IEnumerator MarketAmbienceFollowsTheHeroInAndOut()
		{
			yield return Load(TownPath);
			WillowbrookScope scope = UnityEngine.Object.FindAnyObjectByType<WillowbrookScope>();
			AudioLoopRegistry loops = scope.Container.Resolve<AudioLoopRegistry>();
			AmbienceZone zone = UnityEngine.Object.FindAnyObjectByType<AmbienceZone>();
			NavMeshAgent agent = UnityEngine.Object.FindAnyObjectByType<CharacterView>().GetComponent<NavMeshAgent>();
			Vector3 home = agent.transform.position;
			scope.Session.Clock.SetSpeed(GameSpeed.Normal);
			Assert.IsFalse(loops.IsPlaying(AmbienceOwnerId));

			Assert.IsTrue(NavMesh.SamplePosition(zone.transform.position, out NavMeshHit market, NavMeshSearchRadius, agent.areaMask));
			Assert.IsTrue(agent.Warp(market.position));
			yield return Until(() => loops.IsPlaying(AmbienceOwnerId), "market ambience");

			Assert.IsTrue(agent.Warp(home));
			yield return Until(() => !loops.IsPlaying(AmbienceOwnerId), "silence at home");
		}

		private void Listen(AudioService audio)
		{
			_audio = audio;
			_audio.VoiceStarted += voice => _heard.Add(voice.Cue.name);
		}

		private IEnumerator ClickWithMouse(VisualElement target)
		{
			Assert.IsNotNull(target);
			GameViewInputScope input = new GameViewInputScope();
			Mouse mouse = InputSystem.AddDevice<Mouse>();

			try
			{
				float scale = Screen.width / _root.layout.width;
				Vector2 center = target.worldBound.center;
				Vector2 pixel = new Vector2(center.x * scale, Screen.height - center.y * scale);
				yield return SendMouse(mouse, pixel, false);
				yield return SendMouse(mouse, pixel, true);
				yield return SendMouse(mouse, pixel, false);
			}
			finally
			{
				InputSystem.RemoveDevice(mouse);
				input.Dispose();
			}
		}

		private static IEnumerator SendMouse(Mouse mouse, Vector2 pixel, bool pressed)
		{
			MouseState state = new MouseState { position = pixel };
			InputSystem.QueueStateEvent(mouse, state.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, pressed));

			yield return null;
			yield return null;
			yield return null;
		}

		private static IEnumerator Load(string path)
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;
			yield return null;
		}

		private static IEnumerator Until(Func<bool> condition, string label)
		{
			float deadline = Time.realtimeSinceStartup + WaitLimitRealSeconds;

			while (!condition())
			{
				Assert.Less(Time.realtimeSinceStartup, deadline, "Timed out: " + label);
				yield return null;
			}
		}
	}
}
