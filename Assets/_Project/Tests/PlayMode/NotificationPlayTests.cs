using System;
using System.Collections;
using System.Collections.Generic;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.UI.Notifications;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using RD.DependencyInjection;
using Object = UnityEngine.Object;

namespace LifeSim.PlayModeTests
{
	public sealed class NotificationPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string OtherActor = "actor.notice_other";
		private const string SecondPlayer = "actor.notice_second";
		private const string PauseOwner = "test.notices";
		private const float LongWaitSeconds = 90f;

		private static readonly string[] Locales = { "en", "ru", "uk", "zh_cn", "es", "pt_br", "de", "fr", "ja", "pl", "ko", "tr", "zh_tw" };

		private InteractionController _controller;
		private InteractionHudView _hud;
		private GameSession _session;
		private ActionService _service;
		private TextService _text;
		private VisualElement _root;
		private InteractionPoint _bed;
		private InteractionPoint _sofa;
		private string _initialLanguage;

		[UnitySetUp]
		public IEnumerator LoadScene()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			InteractionPrototypeScope scope = Object.FindAnyObjectByType<InteractionPrototypeScope>();
			_controller = Object.FindAnyObjectByType<InteractionController>();
			_hud = Object.FindAnyObjectByType<InteractionHudView>();
			_session = scope.Container.Resolve<GameSession>();
			_service = _session.Actions;
			_text = scope.Container.Resolve<TextService>();
			_root = _hud.GetComponent<UIDocument>().rootVisualElement;
			_initialLanguage = _text.Language;
			_session.Characters.Register(OtherActor, CharacterControl.Npc, "account." + OtherActor);
			TestCharacterViews.SpawnNearPlayer(_session.Characters.Get(OtherActor));

			foreach (InteractionPoint point in Object.FindObjectsByType<InteractionPoint>())
			{
				if (point.TargetId == "bed_basic")
				{
					_bed = point;
				}
				else if (point.TargetId == "sofa_basic")
				{
					_sofa = point;
				}
			}

			Assert.IsNotNull(_bed);
			Assert.IsNotNull(_sofa);
		}

		[TearDown]
		public void Restore()
		{
			Time.timeScale = 1f;
			_text?.SetLanguage(_initialLanguage);
		}

		[UnityTest]
		public IEnumerator BusyUnreachableAndSuccessAreLocalizedInEveryLocale()
		{
			Assert.IsTrue(_service.Submit(new ActionCommand(OtherActor, _bed.TargetId, _bed.SlotId, _bed.Actions[0].Id)).Started);
			_controller.RequestAction(_bed, _bed.Actions[0]);
			_hud.ShowFailure(ActionFailure.Unreachable);
			_hud.Notify(new Notice(NoticeKind.Success, NoticeCategories.Action, "notice.action_done", arguments: new NoticeArgument("action", _bed.Actions[0].LabelKey)));

			yield return null;

			Assert.AreEqual(2, Cards().Count);

			foreach (string locale in Locales)
			{
				_text.SetLanguage(locale);

				yield return null;

				string busy = ActionMessages.Describe(_text, ActionFailure.SlotOccupied);
				string unreachable = ActionMessages.Describe(_text, ActionFailure.Unreachable);
				Assert.AreEqual(busy, CardText(0), locale);
				Assert.AreEqual(unreachable, CardText(1), locale);
				Assert.IsFalse(busy.StartsWith("["), locale);
				Assert.IsFalse(_text.Get("notice.action_done").StartsWith("["), locale);
				Assert.IsFalse(_text.Get("error.money").StartsWith("["), locale);
			}

			Dismiss(0);
			Dismiss(0);

			yield return null;

			Assert.AreEqual(1, Cards().Count);
			string done = _text.Format("notice.action_done", new TextArguments().Text("action", _text.Get(_bed.Actions[0].LabelKey)));
			Assert.AreEqual(done, CardText(0));
			_service.Cancel(OtherActor);
		}

		[UnityTest]
		public IEnumerator CompletedActionsAtTimesTenGroupIntoOneCard()
		{
			ActionDefinitionAsset sit = _sofa.Actions[0];
			_session.Clock.SetSpeed(GameSpeed.Fastest);
			List<string> finished = new List<string>();
			_service.ExecutionChanged += execution =>
			{
				if (execution.Stage == ActionStage.Finished)
				{
					finished.Add(execution.Outcome + "/" + execution.Failure + "@" + Time.realtimeSinceStartup.ToString("0.0"));
				}
			};

			for (int i = 0; i < 3; i++)
			{
				Assert.IsTrue(new PlayerActionQueueProbe(_session).Enqueue(_controller.ActorId, _sofa, sit));
			}

			float deadline = Time.realtimeSinceStartup + LongWaitSeconds;

			while (Time.realtimeSinceStartup < deadline && (_service.CurrentOf(_controller.ActorId) != null || _session.Queue.QueueOf(_controller.ActorId).Count > 0))
			{
				yield return null;
			}

			yield return null;

			Assert.IsNull(_service.CurrentOf(_controller.ActorId));
			string done = _text.Format("notice.action_done", new TextArguments().Text("action", _text.Get(sit.LabelKey)));
			Assert.AreEqual(1, Cards().Count, string.Join(" / ", Texts()));
			Assert.AreEqual(3, finished.Count, string.Join(", ", finished));
			Assert.AreEqual(done + "  ×3", CardText(0), string.Join(", ", finished) + " now " + Time.realtimeSinceStartup.ToString("0.0"));
		}

		[UnityTest]
		public IEnumerator PausedGameStillExpiresNoticesOnRealTime()
		{
			Time.timeScale = 0f;
			_session.Clock.RequestPause(PauseOwner);
			_hud.Notify(new Notice(NoticeKind.Info, NoticeCategories.Travel, "map.visit_queued"));

			yield return null;

			Assert.AreEqual(1, Cards().Count);

			yield return new WaitForSecondsRealtime(3.5f);

			Assert.AreEqual(0, Cards().Count);
		}

		[UnityTest]
		public IEnumerator ClosingANoticeDoesNotCancelTheAction()
		{
			_controller.RequestAction(_bed, _bed.Actions[0]);
			ActionExecution current = _service.CurrentOf(_controller.ActorId);
			Assert.IsNotNull(current);
			_hud.Notify(new Notice(NoticeKind.Info, NoticeCategories.Travel, "map.visit_queued"));

			yield return null;

			Dismiss(0);

			yield return null;

			Assert.AreEqual(0, Cards().Count);
			Assert.AreSame(current, _service.CurrentOf(_controller.ActorId));
		}

		[UnityTest]
		public IEnumerator AFailedExecutionIsReportedOnceAndActionableErrorsStay()
		{
			_hud.ShowFailure(ActionFailure.Unreachable, "failed:x1");
			_hud.ShowFailure(ActionFailure.Unreachable, "failed:x1");

			yield return new WaitForSecondsRealtime(3.5f);

			Assert.AreEqual(1, Cards().Count);
			Assert.AreEqual(ActionMessages.Describe(_text, ActionFailure.Unreachable), CardText(0));
		}

		[UnityTest]
		public IEnumerator AtMostTwoAreVisibleAndSwitchingTheControlledActorClearsThem()
		{
			_hud.ShowFailure(ActionFailure.Unreachable);
			_hud.ShowFailure(ActionFailure.SlotOccupied);
			_hud.Notify(new Notice(NoticeKind.Info, NoticeCategories.Travel, "map.visit_queued"));

			yield return null;

			Assert.AreEqual(2, Cards().Count);
			Assert.AreEqual(1, _hud.Notices.PendingCount);

			_session.Ledger.OpenAccount("account." + SecondPlayer, SecondPlayer, Money.Zero, _session.Clock.Tick);
			_session.Characters.Register(SecondPlayer, CharacterControl.Player, "account." + SecondPlayer);
			Assert.IsTrue(_session.TryControl(SecondPlayer));

			yield return null;

			Assert.AreEqual(0, Cards().Count);
			Assert.AreEqual(0, _hud.Notices.PendingCount);
			Assert.AreEqual(0, _hud.Notices.History.Count);
		}

		private List<VisualElement> Cards()
		{
			return _root.Q("notice-stack").Query<VisualElement>("notice").ToList();
		}

		private List<string> Texts()
		{
			List<string> texts = new List<string>();

			foreach (VisualElement card in Cards())
			{
				texts.Add(card.Q<Label>("notice-text").text);
			}

			return texts;
		}

		private string CardText(int index)
		{
			return Cards()[index].Q<Label>("notice-text").text;
		}

		private void Dismiss(int index)
		{
			Button close = Cards()[index].Q<Button>("notice-close");

			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = close;
				close.SendEvent(submit);
			}
		}

		private sealed class PlayerActionQueueProbe
		{
			private readonly GameSession _session;

			public PlayerActionQueueProbe(GameSession session)
			{
				_session = session;
			}

			public bool Enqueue(string actorId, InteractionPoint point, ActionDefinitionAsset action)
			{
				return _session.Queue.Enqueue(new ActionCommand(actorId, point.TargetId, point.SlotId, action.Id)).Accepted;
			}
		}
	}
}
