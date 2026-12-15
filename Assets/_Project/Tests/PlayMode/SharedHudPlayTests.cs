using System;
using System.Collections;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.Navigation;
using LifeSim.Presentation.UI.HUD;
using LifeSim.Presentation.UI.Interaction;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using VContainer;
using VContainer.Unity;

namespace LifeSim.PlayModeTests
{
	public sealed class SharedHudPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string SecondPlayer = "actor.b";
		private const string FirstNpc = "npc.1";
		private const string SecondNpc = "npc.2";
		private const string BedTargetId = "bed_basic";
		private const string SofaTargetId = "sofa_basic";
		private const string SitActionId = "sit";
		private const decimal SecondPlayerCash = 1234.5m;
		private const decimal CriticalPoints = 10m;
		private const float WaitLimitRealSeconds = 30f;
		private const int SettleFrames = 3;
		private const long TicksToObserve = 5;
		private const string PauseOwner = "test.pause";

		private GameSession _session;
		private TextService _text;
		private InteractionController _controller;
		private InteractionHudView _hud;
		private LiveHudView _live;
		private CharacterMover _mover;
		private VisualElement _root;
		private InteractionPoint _bed;
		private InteractionPoint _sofa;

		[UnitySetUp]
		public IEnumerator LoadScene()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			InteractionPrototypeScope scope = UnityEngine.Object.FindAnyObjectByType<InteractionPrototypeScope>();
			Assert.IsNotNull(scope);
			_session = scope.Container.Resolve(typeof(GameSession), null) as GameSession;
			_text = scope.Container.Resolve(typeof(TextService), null) as TextService;
			_controller = UnityEngine.Object.FindAnyObjectByType<InteractionController>();
			_hud = UnityEngine.Object.FindAnyObjectByType<InteractionHudView>();
			_live = UnityEngine.Object.FindAnyObjectByType<LiveHudView>();
			_mover = _controller.GetComponent<CharacterMover>();
			_root = _live.GetComponent<UIDocument>().rootVisualElement;

			foreach (InteractionPoint point in UnityEngine.Object.FindObjectsByType<InteractionPoint>())
			{
				if (point.TargetId == BedTargetId)
				{
					_bed = point;
				}
				else if (point.TargetId == SofaTargetId)
				{
					_sofa = point;
				}
			}

			Register(SecondPlayer, CharacterControl.Player, SecondPlayerCash);
			Register(FirstNpc, CharacterControl.Npc, 0m);
			Register(SecondNpc, CharacterControl.Npc, 0m);
			yield return null;
		}

		[UnityTest]
		public IEnumerator NpcActivityNeverTouchesTheControlledCharactersStatusOrToasts()
		{
			_controller.RequestAction(_bed, _bed.Actions[0]);

			yield return null;

			Assert.IsTrue(_hud.IsStatusVisible);
			string playerStatus = _hud.StatusTextValue;

			ActionExecution npc = _session.Actions.Submit(new ActionCommand(FirstNpc, _sofa.TargetId, _sofa.SlotId, SitActionId)).Execution;

			yield return null;

			Assert.IsTrue(_hud.IsStatusVisible);
			Assert.AreEqual(playerStatus, _hud.StatusTextValue);

			Assert.IsTrue(_session.Actions.NotifyUnreachable(npc.ExecutionId));

			yield return null;

			Assert.AreEqual(ActionFailure.Unreachable, npc.Failure);
			Assert.IsTrue(_hud.IsStatusVisible);
			Assert.AreEqual(playerStatus, _hud.StatusTextValue);
			Assert.IsNull(_hud.ToastTextValue);
		}

		[UnityTest]
		public IEnumerator NpcNeedsNeverReachTheHud()
		{
			_session.Characters.Get(FirstNpc).Needs.SetPoints(NeedKind.Hunger, CriticalPoints);
			_session.Characters.Get(SecondNpc).Needs.SetPoints(NeedKind.Social, CriticalPoints);

			yield return Frames(SettleFrames);

			foreach (VisualElement row in _root.Query<VisualElement>(className: "need").ToList())
			{
				Assert.IsFalse(row.ClassListContains("need--critical"));
				Assert.IsFalse(row.ClassListContains("need--warning"));
			}

			Assert.IsNull(_hud.ToastTextValue);
		}

		[UnityTest]
		public IEnumerator SwitchingTheControlledCharacterRedrawsMoneyNeedsAndStatus()
		{
			Needs(SecondPlayer).SetPoints(NeedKind.Hunger, CriticalPoints);
			ActionExecution second = _session.Actions.Submit(new ActionCommand(SecondPlayer, _sofa.TargetId, _sofa.SlotId, SitActionId)).Execution;
			string playerMoney = _root.Q<Label>("money-label").text;

			yield return Frames(SettleFrames);

			Assert.IsFalse(_hud.IsStatusVisible);
			Assert.IsFalse(RowOf(NeedKind.Hunger).ClassListContains("need--critical"));

			Assert.IsTrue(_session.TryControl(SecondPlayer));

			yield return Frames(SettleFrames);

			Assert.AreEqual(MoneyText(SecondPlayer), _root.Q<Label>("money-label").text);
			Assert.AreNotEqual(playerMoney, _root.Q<Label>("money-label").text);
			Assert.IsTrue(RowOf(NeedKind.Hunger).ClassListContains("need--critical"));
			Assert.IsTrue(_hud.IsStatusVisible);
			StringAssert.Contains(_text.Get(second.Definition.NameKey), _hud.StatusTextValue);
			Assert.IsNull(_hud.ToastTextValue, "A need that was already critical must not toast again for the newly controlled character.");

			Assert.IsTrue(_session.TryControl(_session.PlayerActorId));

			yield return Frames(SettleFrames);

			Assert.AreEqual(playerMoney, _root.Q<Label>("money-label").text);
			Assert.IsFalse(RowOf(NeedKind.Hunger).ClassListContains("need--critical"));
			Assert.IsFalse(_hud.IsStatusVisible);
		}

		[UnityTest]
		public IEnumerator OnlyTheControlledCharacterFinishingHidesTheStatus()
		{
			_session.TryControl(SecondPlayer);
			ActionExecution second = _session.Actions.Submit(new ActionCommand(SecondPlayer, _sofa.TargetId, _sofa.SlotId, SitActionId)).Execution;

			yield return null;

			Assert.IsTrue(_hud.IsStatusVisible);

			_session.Actions.Cancel(SecondPlayer);

			yield return null;

			Assert.AreEqual(ActionOutcome.Cancelled, second.Outcome);
			Assert.IsFalse(_hud.IsStatusVisible);
		}

		[UnityTest]
		public IEnumerator ACharacterThatIsNotControlledIgnoresTheClicks()
		{
			_session.TryControl(SecondPlayer);

			Assert.IsFalse(_controller.IsControlled);

			_controller.RequestMove(_bed.ApproachPosition);
			_controller.OpenMenu(_bed, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
			_controller.RequestAction(_bed, _bed.Actions[0]);

			yield return Frames(SettleFrames);

			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
			Assert.IsFalse(_hud.IsMenuOpen);
			Assert.IsNull(_session.Actions.CurrentOf(_session.PlayerActorId));
			Assert.AreEqual(0, _session.Actions.ActiveCount);
		}

		[UnityTest]
		public IEnumerator ClosingTheViewsDoesNotFreezeTheWorld()
		{
			_session.Clock.SetSpeed(GameSpeed.Fastest);
			_live.enabled = false;
			_hud.enabled = false;
			UnityEngine.Object.Destroy(_controller);

			yield return null;

			long tick = _session.Clock.Tick;
			decimal hunger = Needs(FirstNpc).PointsOf(NeedKind.Hunger);

			yield return WaitUntil(() => _session.Clock.Tick >= tick + TicksToObserve);

			Assert.Less(Needs(FirstNpc).PointsOf(NeedKind.Hunger), hunger);
			Assert.AreEqual(_session.PlayerActorId, _session.ControlledActorId);

			ActionExecution npc = _session.Actions.Submit(new ActionCommand(SecondNpc, _sofa.TargetId, _sofa.SlotId, SitActionId)).Execution;

			Assert.IsNotNull(npc);
			Assert.IsTrue(_session.Actions.NotifyUnreachable(npc.ExecutionId));

			_live.enabled = true;
			_hud.enabled = true;
			_session.Clock.RequestPause(PauseOwner);

			yield return Frames(SettleFrames);

			Assert.AreEqual(_text.Format("hud.time", new TextArguments().Time("time", _session.Clock.Now)), _root.Q<Label>("time-label").text);
		}

		private void Register(string actorId, CharacterControl control, decimal cash)
		{
			string accountId = "account." + actorId;
			_session.Ledger.OpenAccount(accountId, actorId, Money.FromUnits(cash), _session.Clock.Tick);
			TestCharacterViews.SpawnNearPlayer(_session.Characters.Register(actorId, control, accountId));
		}

		private NeedsState Needs(string actorId)
		{
			return _session.Characters.Get(actorId).Needs;
		}

		private string MoneyText(string actorId)
		{
			Money balance = _session.Ledger.BalanceOf(_session.Characters.Get(actorId).AccountId);

			return _text.Format("hud.money", new TextArguments().Money("amount", balance));
		}

		private VisualElement RowOf(NeedKind need)
		{
			return _root.Query<VisualElement>(className: "need").ToList()[(int)need];
		}

		private static IEnumerator Frames(int count)
		{
			for (int frame = 0; frame < count; frame++)
			{
				yield return null;
			}
		}

		private static IEnumerator WaitUntil(Func<bool> condition)
		{
			float startedAt = Time.realtimeSinceStartup;

			while (!condition())
			{
				if (Time.realtimeSinceStartup - startedAt > WaitLimitRealSeconds)
				{
					Assert.Fail("Timed out waiting for the condition.");
				}

				yield return null;
			}
		}
	}
}
