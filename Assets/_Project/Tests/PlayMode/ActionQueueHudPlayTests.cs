using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Interaction;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.PlayModeTests
{
	public sealed class ActionQueueHudPlayTests
	{
		private const string Scene = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string PauseOwner = "test.queue";
		private GameSession _session;
		private PlayerActionQueue _actions;
		private InteractionController _controller;
		private VisualElement _root;
		private TextService _text;
		private string _previousLanguage;
		private InteractionPoint _bed;
		private InteractionPoint _fridge;
		private InteractionPoint _sofa;

		[UnitySetUp]
		public IEnumerator Load()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			InteractionPrototypeScope scope = Object.FindAnyObjectByType<InteractionPrototypeScope>();
			_session = scope.Container.Resolve<GameSession>();
			_actions = scope.Container.Resolve<PlayerActionQueue>();
			_text = scope.Container.Resolve<TextService>();
			_previousLanguage = _text.Language;
			_controller = Object.FindAnyObjectByType<InteractionController>();
			_root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			_bed = Point("bed_basic");
			_fridge = Point("fridge_basic");
			_sofa = Point("sofa_basic");
			_session.Clock.RequestPause(PauseOwner);
		}

		[TearDown]
		public void RestoreLanguage()
		{
			_text?.SetLanguage(_previousLanguage);
		}

		[UnityTest]
		public IEnumerator MenuQueuesSleepFoodAndRestWhilePausedAndOverflowKeepsStableRows()
		{
			MenuEnqueue(_bed);
			MenuEnqueue(_fridge);
			MenuEnqueue(_sofa);
			MenuEnqueue(_bed);
			MenuEnqueue(_sofa);
			MenuEnqueue(_fridge);

			yield return null;
			yield return null;

			string actorId = _session.PlayerActorId;
			IReadOnlyList<QueuedAction> queue = _session.Queue.QueueOf(actorId);
			int sleep = queue[0].Id;
			int food = queue[1].Id;
			Assert.AreEqual(6, queue.Count);
			Assert.AreEqual(_bed.Actions[0].Id, queue[0].Command.ActionId);
			Assert.AreEqual(_fridge.Actions[0].Id, queue[1].Command.ActionId);
			Assert.AreEqual(_sofa.Actions[0].Id, queue[2].Command.ActionId);
			Assert.IsNull(_session.Actions.CurrentOf(actorId));
			Assert.AreEqual(4, _root.Q("queue-preview").childCount);
			VisualElement panel = _root.Q("queue-panel");
			Assert.Less(panel.worldBound.width, _root.worldBound.width * 0.5f);
			Assert.IsFalse(panel.worldBound.Overlaps(_root.Q("actor-panel").worldBound));
			Assert.AreEqual("+2", _root.Q<Button>("queue-overflow-toggle").text);
			Button original = _root.Q<Button>("queue-item-" + food);
			Click("queue-item-" + food);
			yield return null;
			Click("queue-earlier");
			Click("queue-overflow-toggle");
			_text.SetLanguage("de");

			yield return null;
			yield return null;

			Assert.AreEqual(food, queue[0].Id);
			Assert.AreEqual(sleep, queue[1].Id);
			Assert.AreSame(original, _root.Q("queue-preview")[0]);

			yield return Drag(original, _root.Q<Button>("queue-item-" + sleep));

			Assert.AreEqual(sleep, queue[0].Id);
			Assert.AreEqual(food, queue[1].Id);
			Assert.AreSame(original, _root.Q("queue-preview")[1]);
			Assert.AreEqual(DisplayStyle.Flex, _root.Q("queue-overflow").resolvedStyle.display);
			Assert.IsFalse(_root.Q<Button>("queue-run-now").enabledSelf);
			Label title = _root.Q<Label>("queue-details-title");
			Vector2 measured = title.MeasureTextSize(title.text, title.contentRect.width,
				VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined);
			Assert.LessOrEqual(measured.y, title.contentRect.height + 1f);

			Click("queue-remove");
			yield return null;
			Assert.IsFalse(queue.Any(item => item.Id == food));
			Click("queue-clear");
			yield return null;
			Click("queue-clear-cancel");
			yield return null;
			Assert.AreEqual(5, queue.Count);
			Click("queue-clear");
			yield return null;
			MenuEnqueue(_sofa);
			Click("queue-clear-confirm");
			yield return null;
			Assert.AreEqual(6, queue.Count, "A stale confirmation must preserve newly added plans.");
			Click("queue-clear");
			yield return null;
			Click("queue-clear-confirm");
			yield return null;
			Assert.IsEmpty(queue);
		}

		[UnityTest, Timeout(20000)]
		public IEnumerator RunNowReplacesExplicitlyAndStaleCancelDoesNotTouchTheNewExecution()
		{
			string actorId = _session.PlayerActorId;
			MenuEnqueue(_bed);
			MenuEnqueue(_sofa);
			int sit = _session.Queue.QueueOf(actorId)[1].Id;
			_session.Clock.SetSpeed(GameSpeed.Fastest);
			_session.Clock.ReleasePause(PauseOwner);
			yield return Until(() => _session.Actions.CurrentOf(actorId) != null);

			string sleepExecution = _session.Actions.CurrentOf(actorId).ExecutionId;
			Click("queue-item-" + sit);
			yield return null;
			Click("queue-run-now");

			yield return Until(() => _session.Actions.CurrentOf(actorId)?.Command.ActionId == _sofa.Actions[0].Id);
			ActionExecution sitExecution = _session.Actions.CurrentOf(actorId);
			Assert.IsFalse(_actions.Cancel(actorId, sleepExecution));
			Assert.AreSame(sitExecution, _session.Actions.CurrentOf(actorId));
			Assert.AreEqual(sit, _actions.Describe(sitExecution).ItemId);
			Assert.IsEmpty(_session.Queue.QueueOf(actorId));

			yield return Until(() => sitExecution.Stage == ActionStage.Finished);
			yield return null;
			Assert.AreEqual(ActionOutcome.Completed, sitExecution.Outcome);
			StringAssert.Contains(_text.Get("common.completed"), _root.Q<Label>("queue-result").text);
		}

		[UnityTest, Timeout(20000)]
		public IEnumerator CancelButtonStopsTheCurrentExecutionAndPreservesThePlan()
		{
			string actorId = _session.PlayerActorId;
			MenuEnqueue(_bed);
			MenuEnqueue(_sofa);
			_session.Clock.SetSpeed(GameSpeed.Fastest);
			_session.Clock.ReleasePause(PauseOwner);
			yield return Until(() => _session.Actions.CurrentOf(actorId) != null);
			ActionExecution sleep = _session.Actions.CurrentOf(actorId);
			_session.Clock.RequestPause(PauseOwner);
			Click("status-cancel");

			yield return null;

			Assert.IsNull(_session.Actions.CurrentOf(actorId));
			Assert.AreEqual(ActionOutcome.Cancelled, sleep.Outcome);
			Assert.AreEqual(_sofa.Actions[0].Id, _session.Queue.QueueOf(actorId).Single().Command.ActionId);
			StringAssert.Contains(_text.Get("hud.action_cancelled"), _root.Q<Label>("queue-result").text);
		}

		[UnityTest, Timeout(20000)]
		public IEnumerator OccupiedSlotAndLostTargetAreShownWithoutNpcQueueBleed()
		{
			string actorId = _session.PlayerActorId;
			Character first = _session.Characters.Register("npc.queue.first", CharacterControl.Npc, "account.npc.first");
			Character second = _session.Characters.Register("npc.queue.second", CharacterControl.Npc, "account.npc.second");
			TestCharacterViews.SpawnNearPlayer(first);
			TestCharacterViews.SpawnNearPlayer(second);
			ActionExecution occupied = _session.Actions.Submit(Command(first.Id, _bed)).Execution;
			Assert.IsNotNull(occupied);
			int npcItem = _session.Queue.Enqueue(Command(second.Id, _sofa)).ItemId;
			int playerItem = _actions.Enqueue(Command(actorId, _bed)).ItemId;
			Assert.Positive(playerItem);
			Assert.Positive(npcItem);
			_session.Clock.SetSpeed(GameSpeed.Fastest);
			_session.Clock.ReleasePause(PauseOwner);

			yield return Until(() => _root.Q<Button>("queue-item-" + playerItem)?.ClassListContains("queue-tile--blocked") == true);

			Assert.IsNull(_root.Q("queue-item-" + npcItem));
			StringAssert.Contains(_text.Get("error.busy"), _root.Q<Button>("queue-item-" + playerItem).tooltip);
			Assert.AreEqual(occupied.ExecutionId, _session.Actions.CurrentOf(first.Id).ExecutionId);
			_session.Objects.Remove(_bed.TargetId);

			yield return Until(() => _session.Queue.QueueOf(actorId).Count == 0);
			yield return null;
			StringAssert.Contains(_text.Get("error.target_gone"), _root.Q<Label>("queue-result").text);
			Assert.IsNull(_session.Actions.CurrentOf(actorId));
		}

		private static InteractionPoint Point(string id)
		{
			return Object.FindObjectsByType<InteractionPoint>().Single(point => point.TargetId == id);
		}

		private void MenuEnqueue(InteractionPoint point)
		{
			_controller.OpenMenu(point, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
			Submit(_root.Q("menu").Q<Button>());
		}

		private static ActionCommand Command(string actorId, InteractionPoint point)
		{
			return new ActionCommand(actorId, point.TargetId, point.SlotId, point.Actions[0].Id);
		}

		private static IEnumerator Until(System.Func<bool> predicate)
		{
			float deadline = Time.realtimeSinceStartup + 8f;

			while (!predicate() && Time.realtimeSinceStartup < deadline)
			{
				yield return null;
			}

			Assert.IsTrue(predicate());
		}

		private IEnumerator Drag(VisualElement from, VisualElement to)
		{
			InputSettings settings = InputSystem.settings;
			InputSettings.EditorInputBehaviorInPlayMode previousBehavior = settings.editorInputBehaviorInPlayMode;
			settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
			Mouse mouse = InputSystem.AddDevice<Mouse>();

			try
			{
				Vector2 start = ScreenPoint(from);
				Vector2 destination = ScreenPoint(to);
				yield return SendMouse(mouse, start, false);
				yield return SendMouse(mouse, start, true);
				yield return SendMouse(mouse, destination, true);
				yield return SendMouse(mouse, destination, false);
			}
			finally
			{
				InputSystem.RemoveDevice(mouse);
				settings.editorInputBehaviorInPlayMode = previousBehavior;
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

		private Vector2 ScreenPoint(VisualElement element)
		{
			float scale = Screen.width / _root.layout.width;
			Vector2 position = element.worldBound.center;

			return new Vector2(position.x * scale, Screen.height - position.y * scale);
		}

		private void Click(string name)
		{
			Submit(_root.Q<Button>(name));
		}

		private static void Submit(Button button)
		{
			Assert.IsNotNull(button);

			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}
	}
}
