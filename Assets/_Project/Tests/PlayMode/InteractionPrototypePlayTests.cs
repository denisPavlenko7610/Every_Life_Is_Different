using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LifeSim.Application.Session;
using LifeSim.Application.Simulation;
using LifeSim.Application.Text;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Kitchen;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Gameplay.World;
using LifeSim.Infrastructure.Settings;
using LifeSim.Presentation.Animation;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Input;
using LifeSim.Presentation.Interaction;
using LifeSim.Presentation.Audio;
using LifeSim.Presentation.Navigation;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.UI.Settings;
using LifeSim.Presentation.Vfx;
using NUnit.Framework;
using RD.Audio;
using RD.Menus;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.PlayModeTests
{
	public sealed class InteractionPrototypePlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string JacketManPrefabPath = "Assets/_Project/Prefabs/Characters/character_male_adult_04.prefab";
		private const string ManPrefabPath = "Assets/_Project/Prefabs/Characters/character_male_adult_02.prefab";
		private const string WomanPrefabPath = "Assets/_Project/Prefabs/Characters/character_female_adult_17.prefab";
		private const string ActorB = "actor.b";
		private const string BedTargetId = "bed_basic";
		private const string FridgeTargetId = "fridge_basic";
		private const string SofaTargetId = "sofa_basic";
		private const string ShowerTargetId = "shower_basic";
		private const string ToiletTargetId = "toilet_basic";
		private const float TestTimeScale = 8f;
		private const float ArriveDistance = 0.35f;
		private const float WaitLimitRealSeconds = 40f;
		private const float SleepSeconds = 48f;
		private const float SleepToleranceSeconds = 0.5f;

		private InteractionController _controller;
		private CharacterMover _mover;
		private CharacterClipPlayer _clips;
		private InteractionHudView _hud;
		private GameSession _session;
		private AudioService _audioService;
		private AudioLoopRegistry _audioLoops;
		private ActionVfxPresenter _vfx;
		private GameSettings _settings;
		private SettingsScreenView _settingsScreen;
		private ActionService _service;
		private CharacterRegistry _characters;
		private GameClock _clock;
		private SimulationRunner _runner;
		private TextService _text;
		private IPointerBlocker _blocker;
		private InteractionPoint _bed;
		private InteractionPoint _fridge;
		private InteractionPoint _sofa;
		private InteractionPoint _shower;
		private InteractionPoint _toilet;
		private float _previousTimeScale;

		[UnitySetUp]
		public IEnumerator LoadScene()
		{
			_previousTimeScale = Time.timeScale;
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			_controller = UnityEngine.Object.FindAnyObjectByType<InteractionController>();
			_hud = UnityEngine.Object.FindAnyObjectByType<InteractionHudView>();
			InteractionPrototypeScope scope = UnityEngine.Object.FindAnyObjectByType<InteractionPrototypeScope>();
			Assert.IsNotNull(_controller);
			Assert.IsNotNull(_hud);
			Assert.IsNotNull(scope);

			_mover = _controller.GetComponent<CharacterMover>();
			_clips = _controller.GetComponentInChildren<CharacterClipPlayer>();
			_session = scope.Container.Resolve(typeof(GameSession), null) as GameSession;
			_audioService = scope.Container.Resolve(typeof(AudioService), null) as AudioService;
			_audioLoops = scope.Container.Resolve(typeof(AudioLoopRegistry), null) as AudioLoopRegistry;
			_vfx = scope.Container.Resolve(typeof(ActionVfxPresenter), null) as ActionVfxPresenter;
			_settings = scope.Container.Resolve(typeof(GameSettings), null) as GameSettings;
			UiShellView shell = scope.Container.Resolve<UiShellView>();
			FieldInfo settingsViewField = typeof(UiShellView).GetField("_settingsView", BindingFlags.Instance | BindingFlags.NonPublic);
			_settingsScreen = settingsViewField.GetValue(shell) as SettingsScreenView;
			_service = scope.Container.Resolve(typeof(ActionService), null) as ActionService;
			_characters = scope.Container.Resolve(typeof(CharacterRegistry), null) as CharacterRegistry;
			_characters.Register(ActorB, CharacterControl.Npc, "account." + ActorB);
			_text = scope.Container.Resolve(typeof(TextService), null) as TextService;
			_clock = scope.Container.Resolve(typeof(GameClock), null) as GameClock;
			_runner = scope.Container.Resolve(typeof(SimulationRunner), null) as SimulationRunner;
			_service.ExecutionChanged += SpeedUpWhenPerformingSleep;
			_blocker = scope.Container.Resolve(typeof(IPointerBlocker), null) as IPointerBlocker;

			foreach (InteractionPoint point in UnityEngine.Object.FindObjectsByType<InteractionPoint>())
			{
				if (point.TargetId == BedTargetId)
				{
					_bed = point;
				}
				else if (point.TargetId == FridgeTargetId)
				{
					_fridge = point;
				}
				else if (point.TargetId == SofaTargetId)
				{
					_sofa = point;
				}
				else if (point.TargetId == ShowerTargetId)
				{
					_shower = point;
				}
				else if (point.TargetId == ToiletTargetId)
				{
					_toilet = point;
				}
			}

			Assert.IsNotNull(_characters);
			Assert.IsNotNull(_bed);
			Assert.IsNotNull(_fridge);
			Assert.IsNotNull(_sofa);
			Assert.IsNotNull(_shower);
			Assert.IsNotNull(_toilet);
			Assert.IsNotNull(_session);
			Assert.IsNotNull(_audioService);
			Assert.IsNotNull(_audioLoops);
			Assert.IsNotNull(_vfx);
			Assert.IsNotNull(_settings);
			yield return new WaitUntil(() => _session.Objects.Contains(FridgeTargetId));
			ActionCommand takeFood = new ActionCommand(_controller.ActorId, _fridge.TargetId, _fridge.SlotId, _fridge.Actions[0].Id);
			Assert.AreEqual(ActionFailure.None, _service.Validate(takeFood));
			Time.timeScale = TestTimeScale;
		}

		[TearDown]
		public void RestoreTimeScale()
		{
			_service.ExecutionChanged -= SpeedUpWhenPerformingSleep;
			Time.timeScale = _previousTimeScale;
		}

		[UnityTest]
		public IEnumerator SceneContainsFifteenHouseholdActionsWithOnlySupportedPoses()
		{
			HashSet<string> actionIds = new HashSet<string>(StringComparer.Ordinal);
			string[] supportedPoseKeys = { "lie", "sit", "interact", "eat", "type", "read", "cook", "wash" };

			foreach (InteractionPoint point in UnityEngine.Object.FindObjectsByType<InteractionPoint>())
			{
				foreach (ActionDefinitionAsset action in point.Actions)
				{
					Assert.IsNotNull(action);
					Assert.IsTrue(_session.Catalog.TryGetAction(action.Id, out ActionDefinition definition), action.Id);
					Assert.IsTrue(definition.IsPlayableIn(_session.Settings.Edition), action.Id + ": " + definition.Status + ", " + definition.Edition + ", " + _session.Settings.Edition);
					Assert.IsTrue(_service.IsContentAvailable(action.Id), action.Id + ": food handler " + FoodActionHandler.IsFoodActionId(action.Id));
					actionIds.Add(action.Id);

					if (action.HideActorWhilePerforming)
					{
						Assert.IsEmpty(action.PoseKey, action.Id);
					}
					else
					{
						CollectionAssert.Contains(supportedPoseKeys, action.PoseKey, action.Id);
						bool hasRequestedClip = _clips.Has(action.PoseKey + "_loop") || _clips.Has(action.PoseKey);
						bool hasNeutralFallback = _clips.Has(CharacterClipPlayer.IdleKey + "_loop") || _clips.Has(CharacterClipPlayer.IdleKey);
						Assert.IsTrue(hasRequestedClip || hasNeutralFallback, action.Id);
					}
				}
			}

			CollectionAssert.AreEquivalent(new[]
			{
				"sleep", "sit", "take_food", "nap", "relax", "store_food", "wash_dishes", "shower", "use_toilet",
				"wash_hands", "play_game", "watch_tv", "read", "eat", "prepare_food", "buy_food"
			}, actionIds);
			yield return null;
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator PrivateHouseholdActionsHideAndRestoreTheCharacter()
		{
			Renderer[] renderers = _clips.GetComponentsInChildren<Renderer>(true);
			bool[] initialEnabled = renderers.Select(renderer => renderer.enabled).ToArray();
			Assert.IsNotEmpty(renderers);

			_controller.RequestAction(_shower, _shower.Actions[0]);
			ActionExecution shower = _service.CurrentOf(_controller.ActorId);
			Assert.IsNotNull(shower);
			yield return WaitUntil(() => shower.Stage == ActionStage.Perform && _controller.IsPosed);
			Assert.IsTrue(renderers.All(renderer => !renderer.enabled));

			_controller.CancelCurrent();
			yield return WaitUntil(() => _controller.VisualStateName == "Standing");
			Assert.AreEqual(ActionOutcome.Cancelled, shower.Outcome);
			AssertRendererStates(renderers, initialEnabled);

			_controller.RequestAction(_toilet, _toilet.Actions[0]);
			ActionExecution toilet = _service.CurrentOf(_controller.ActorId);
			Assert.IsNotNull(toilet);
			yield return WaitUntil(() => toilet.Stage == ActionStage.Perform && _controller.IsPosed);
			Assert.IsTrue(renderers.All(renderer => !renderer.enabled));
			_service.Advance(toilet.DurationTicks);
			yield return WaitUntil(() => toilet.Outcome == ActionOutcome.Completed && _controller.VisualStateName == "Standing");
			AssertRendererStates(renderers, initialEnabled);
		}

		private static void AssertRendererStates(Renderer[] renderers, bool[] initialEnabled)
		{
			for (int index = 0; index < renderers.Length; index++)
			{
				Assert.AreEqual(initialEnabled[index], renderers[index].enabled, renderers[index].name);
			}
		}

		[UnityTest]
		public IEnumerator EmptyFridge_DisablesTakeFoodAndExplainsRejectedCommand()
		{
			Assert.IsTrue(_controller.AvailabilityOf(_fridge, _fridge.Actions[0]).IsAvailable);

			int appleCount = _session.Kitchen.AvailableOf(FridgeTargetId, "apple");
			Assert.Greater(appleCount, 0);

			for (int index = 0; index < appleCount; index++)
			{
				Assert.AreEqual(TakeFoodStatus.Taken, _session.Kitchen.TakeFood(_controller.ActorId, FridgeTargetId, "apple"));
				_session.Kitchen.ConsumeCarried(_controller.ActorId, WorldObject.NoHome);
			}

			ActionAvailability availability = _controller.AvailabilityOf(_fridge, _fridge.Actions[0]);
			Assert.AreEqual(ActionAvailability.UnavailableReasonKey, availability.ReasonKey);

			_controller.RequestAction(_fridge, _fridge.Actions[0]);

			Assert.AreEqual(_text.Get(ActionAvailability.UnavailableReasonKey), _hud.ToastTextValue);
			Assert.IsNull(_service.CurrentOf(_controller.ActorId));
			yield return null;
		}

		[UnityTest]
		public IEnumerator PurchaseAction_IsRegisteredAndValidatesThroughThePrototypeSession()
		{
			Assert.IsTrue(_service.IsContentAvailable(FoodActionHandler.BuyFoodActionId));
			Character actor = _characters.Get(_controller.ActorId);
			FoodDefinition food = _session.Catalog.AllFood.FirstOrDefault(candidate => candidate.Hunger > 0m
				&& _session.Kitchen.CanBuy(actor.AccountId, FridgeTargetId, candidate.Id, 1, _session.Settings.Edition) == BuyStatus.Bought);

			Assert.IsNotNull(food);
			int initialQuantity = _session.Kitchen.Pantry.StockOf(FridgeTargetId).QuantityOf(food.Id);
			Money initialBalance = _session.Ledger.BalanceOf(actor.AccountId);
			ActionCommand command = new ActionCommand(
				_controller.ActorId,
				FridgeTargetId,
				_fridge.SlotId,
				FoodActionHandler.BuyFoodActionId,
				new FoodPurchaseRequest("external.prototype_shop", FridgeTargetId, food.Id, 1));
			Assert.AreEqual(ActionFailure.None, _service.Validate(command));
			Assert.AreEqual(initialQuantity, _session.Kitchen.Pantry.StockOf(FridgeTargetId).QuantityOf(food.Id));
			Assert.AreEqual(initialBalance, _session.Ledger.BalanceOf(actor.AccountId));
			yield return null;
		}

		[UnityTest]
		public IEnumerator Paused_ApproachStartsAfterResuming()
		{
			const string pauseOwner = "test.pause";
			_clock.RequestPause(pauseOwner);
			_controller.RequestAction(_sofa, _sofa.Actions[0]);
			ActionExecution execution = _service.CurrentOf(_controller.ActorId);
			Assert.IsNotNull(execution);

			yield return null;
			yield return null;

			Assert.AreEqual(ActionStage.Approach, execution.Stage);
			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
			Assert.AreEqual(CharacterClipPlayer.IdleKey, _clips.CurrentKey);

			_clock.ReleasePause(pauseOwner);
			yield return WaitUntil(() => execution.Stage != ActionStage.Approach);

			Assert.AreEqual(ActionStage.Perform, execution.Stage);
		}

		[UnityTest]
		public IEnumerator Paused_ExitPoseKeepsRootAndModelInPlace()
		{
			const string pauseOwner = "test.pause";
			_controller.RequestAction(_sofa, _sofa.Actions[0]);
			yield return WaitUntil(() => _controller.IsPosed);

			_clock.RequestPause(pauseOwner);
			yield return null;
			yield return null;

			_controller.CancelCurrent();
			Vector3 pausedRoot = _controller.transform.position;
			Vector3 pausedModel = _clips.transform.localPosition;
			Quaternion pausedModelRotation = _clips.transform.localRotation;
			Assert.IsNotNull(_service.SlotOwnerOf(_sofa.SlotId));
			yield return new WaitForSeconds(0.3f);

			Assert.AreEqual("Exiting", _controller.VisualStateName);
			Assert.AreEqual(pausedRoot, _controller.transform.position);
			Assert.AreEqual(pausedModel, _clips.transform.localPosition);
			Assert.AreEqual(pausedModelRotation, _clips.transform.localRotation);

			_clock.ReleasePause(pauseOwner);
			yield return WaitUntil(() => _controller.VisualStateName == "Standing");

			Assert.IsNull(_service.SlotOwnerOf(_sofa.SlotId));
			Assert.Less(FlatDistance(_controller.transform.position, _sofa.ApproachPosition), ArriveDistance);
		}

		[UnityTest]
		public IEnumerator ClosingSession_CancelsActionWithoutStartingVisualExit()
		{
			_controller.RequestAction(_sofa, _sofa.Actions[0]);
			yield return WaitUntil(() => _controller.IsPosed);

			_session.Dispose();

			Assert.IsNull(_service.CurrentOf(_controller.ActorId));
			Assert.IsNull(_service.SlotOwnerOf(_sofa.SlotId));
			Assert.IsTrue(_controller.IsPosed);
		}

		private void SpeedUpWhenPerformingSleep(ActionExecution execution)
		{
			if (execution.Stage == ActionStage.Perform && execution.Command.ActionId == ActionService.SleepActionId)
			{
				_clock.SetSpeed(GameSpeed.Fastest);
			}
		}

		[UnityTest]
		public IEnumerator CharacterViews_CreateThreeActorsAndDestroyingAViewPreservesItsState()
		{
			InteractionPrototypeScope scope = UnityEngine.Object.FindAnyObjectByType<InteractionPrototypeScope>();
			CharacterViewFactory factory = scope.Container.Resolve(typeof(CharacterViewFactory), null) as CharacterViewFactory;
			GameSession session = scope.Container.Resolve(typeof(GameSession), null) as GameSession;
			session.Ledger.OpenAccount("account.actor.c", "actor.c", Money.Zero, session.Clock.Tick);
			session.Ledger.OpenAccount("account.actor.d", "actor.d", Money.Zero, session.Clock.Tick);
			session.Characters.Register("actor.c", CharacterControl.Player, "account.actor.c");
			session.Characters.Register("actor.d", CharacterControl.Npc, "account.actor.d");
			Character[] characters =
			{
				session.Characters.Get(ActorB),
				session.Characters.Get("actor.c"),
				session.Characters.Get("actor.d")
			};
			GameObject[] prefabs =
			{
				AssetDatabase.LoadAssetAtPath<GameObject>(JacketManPrefabPath),
				AssetDatabase.LoadAssetAtPath<GameObject>(WomanPrefabPath),
				AssetDatabase.LoadAssetAtPath<GameObject>(ManPrefabPath)
			};
			Vector3[] positions = { _controller.transform.position, _controller.transform.position, _controller.transform.position };
			IReadOnlyList<CharacterView> views = null;

			try
			{
				Assert.IsNotNull(factory);
				Assert.IsNotNull(prefabs[0]);
				Assert.IsNotNull(prefabs[1]);
				Assert.IsNotNull(prefabs[2]);
				views = factory.CreateMany(characters, prefabs, positions);
				Assert.AreEqual(3, views.Count);
				Assert.AreEqual(ActorB, views[0].ActorId);
				Assert.AreEqual("actor.c", views[1].ActorId);
				Assert.AreEqual("actor.d", views[2].ActorId);

				foreach (CharacterView view in views)
				{
					Assert.IsNotNull(view.GetComponent<NavMeshAgent>());
					Assert.IsNotNull(view.Mover);
					Assert.IsNotNull(view.GetComponent<CapsuleCollider>());
				}

				session.Characters.Get("actor.c").State.SetSkillLevel("cooking", 24);
				Assert.IsTrue(session.TryControl("actor.c"));
				UnityEngine.Object.Destroy(views[1].gameObject);
				yield return null;
				Assert.AreEqual(24, session.Characters.Get("actor.c").State.SkillLevels["cooking"]);
				Assert.AreEqual("actor.c", session.ControlledActorId);
			}
			finally
			{
				if (views != null)
				{
					foreach (CharacterView view in views)
					{
						if (view != null)
						{
							UnityEngine.Object.Destroy(view.gameObject);
						}
					}
				}

			}
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator CharacterViewCreatedDuringAction_RestoresAnchorAndProgress()
		{
			InteractionPrototypeScope scope = UnityEngine.Object.FindAnyObjectByType<InteractionPrototypeScope>();
			CharacterViewFactory factory = scope.Container.Resolve(typeof(CharacterViewFactory), null) as CharacterViewFactory;
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WomanPrefabPath);
			Character actor = _characters.Get(ActorB);
			string pauseOwner = "test.character-view-rebind";
			CharacterView view = null;
			ActionExecution execution = null;
			float expectedProgress = 0f;

			try
			{
				Assert.IsTrue(_clock.RequestPause(pauseOwner));
				Assert.IsNotNull(factory);
				Assert.IsNotNull(prefab);
				view = factory.Create(actor, prefab, _controller.transform.position, Quaternion.identity);
				ActionDefinitionAsset sleep = Array.Find(_bed.Actions, action => action != null && action.Id == ActionService.SleepActionId);
				Assert.IsNotNull(sleep);

				ActionCommand command = new ActionCommand(ActorB, _bed.TargetId, _bed.SlotId, sleep.Id);
				Assert.IsTrue(actor.State.HasPosition);
				Assert.AreEqual(ActionFailure.None, _service.Validate(command));
				WorldObject bed = _session.Objects.Get(_bed.TargetId);
				Assert.IsTrue(bed.HasApproachPosition);
				Assert.IsTrue(_session.TravelRouteProvider.TryCreateRoute(ActorB, actor.State.Position, bed.ApproachPosition, out TravelRoute measuredRoute));
				SubmitResult submitted = _service.Submit(command);
				Assert.IsTrue(submitted.Started, "Action failed with " + submitted.Failure + ".");
				execution = submitted.Execution;
				Assert.IsNotNull(execution.Route);
				Assert.AreEqual(measuredRoute.DurationTicks, execution.Route.DurationTicks);
				Assert.Greater(execution.Route.DurationTicks, 0);
				_service.Advance(execution.Route.DurationTicks);
				Assert.AreEqual(ActionStage.Perform, execution.Stage);
				_service.Advance(1);
				expectedProgress = execution.PerformProgress;
				Assert.Greater(expectedProgress, 0f);
				Assert.Less(expectedProgress, 1f);

				UnityEngine.Object.Destroy(view.gameObject);
				view = null;
				yield return null;

				view = factory.Create(actor, prefab, _controller.transform.position, Quaternion.identity);
				Assert.AreSame(execution, view.CurrentExecution);
				Assert.AreEqual(expectedProgress, view.CurrentActionProgress);
				Assert.Less(Vector3.Distance(_bed.AnchorPosition, view.transform.position), 0.05f);
			}
			finally
			{
				_clock.ReleasePause(pauseOwner);

				if (execution != null && _service.CurrentOf(ActorB) != null)
				{
					_service.Cancel(ActorB);
				}

				if (view != null)
				{
					UnityEngine.Object.Destroy(view.gameObject);
				}
			}

			yield return null;
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator ClickMove_WalksToPointThenStopsIdle()
		{
			Vector3 target = new Vector3(0.5f, 0f, -1f);
			bool sawWalk = false;

			_controller.RequestMove(target);

			yield return WaitUntil(() =>
			{
				sawWalk |= _clips.CurrentKey == CharacterClipPlayer.WalkKey;

				return _mover.Status == MoveStatus.Idle && _mover.enabled && FlatDistance(_controller.transform.position, target) < ArriveDistance;
			});

			Assert.IsTrue(sawWalk, "Walk clip was never used while moving.");
			Assert.AreEqual(CharacterClipPlayer.IdleKey, _clips.CurrentKey);
			Assert.AreEqual(0, _service.ActiveCount);
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator ClickMove_UnreachablePointShowsMessageAndDoesNotMove()
		{
			Vector3 start = _controller.transform.position;

			_controller.RequestMove(new Vector3(40f, 0f, 40f));

			yield return WaitUntil(() => _hud.ToastTextValue != null);

			Assert.AreEqual(ActionMessages.Describe(_text, ActionFailure.Unreachable), _hud.ToastTextValue);
			Assert.Less(FlatDistance(start, _controller.transform.position), 0.1f);
			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator Sleep_RestoresEnergyOnceWhenCompleted()
		{
			NeedsState needs = _characters.Get(_controller.ActorId).Needs;
			needs.SetPoints(NeedKind.Energy, 10m);
			int committedBefore = _service.CommittedEffectCount;
			decimal energyAtPerformStart = -1m;
			decimal energyAtFinish = -1m;
			Action<ActionExecution> track = execution =>
			{
				if (execution.Stage == ActionStage.Perform)
				{
					energyAtPerformStart = needs.PointsOf(NeedKind.Energy);
				}
				else if (execution.Stage == ActionStage.Finished)
				{
					energyAtFinish = needs.PointsOf(NeedKind.Energy);
				}
			};
			_service.ExecutionChanged += track;

			_controller.RequestAction(_bed, _bed.Actions[0]);

			yield return WaitUntil(() => _service.CurrentOf(_controller.ActorId) == null && _controller.VisualStateName == "Standing");
			_service.ExecutionChanged -= track;

			Assert.Greater(energyAtPerformStart, 0m);
			Assert.AreEqual(energyAtPerformStart + 85m, energyAtFinish);
			Assert.AreEqual(committedBefore + 1, _service.CommittedEffectCount);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator Sleep_CancelledMidwayKeepsOnlyReceivedEnergy()
		{
			NeedsState needs = _characters.Get(_controller.ActorId).Needs;
			needs.SetPoints(NeedKind.Energy, 10m);
			int committedBefore = _service.CommittedEffectCount;

			_controller.RequestAction(_bed, _bed.Actions[0]);

			yield return WaitUntil(() => _controller.IsPosed);
			decimal atPose = needs.PointsOf(NeedKind.Energy);
			yield return new WaitForSeconds(1f);

			_controller.RequestMove(_bed.ApproachPosition);
			decimal energy = needs.PointsOf(NeedKind.Energy);

			yield return WaitUntil(() => _service.CurrentOf(_controller.ActorId) == null && _controller.VisualStateName == "Standing");

			Assert.Greater(energy, atPose);
			Assert.Less(energy, 95m);
			Assert.AreEqual(committedBefore, _service.CommittedEffectCount);
			Assert.IsNull(_service.SlotOwnerOf(_bed.SlotId));
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator Sleep_RunsFullCycleAndReturnsToApproachPoint()
		{
			ActionDefinitionAsset sleep = _bed.Actions[0];
			float performStarted = -1f;
			float performFinished = -1f;
			Action<ActionExecution> track = execution =>
			{
				if (execution.Stage == ActionStage.Perform)
				{
					performStarted = Time.time;
				}
				else if (execution.Stage == ActionStage.Finished)
				{
					performFinished = Time.time;
				}
			};
			_service.ExecutionChanged += track;

			_controller.RequestAction(_bed, sleep);

			Assert.AreEqual(ActionStage.Approach, _service.CurrentOf(_controller.ActorId).Stage);
			Assert.AreEqual(_service.CurrentOf(_controller.ActorId).ExecutionId, _service.SlotOwnerOf(_bed.SlotId));

			yield return WaitUntil(() => _controller.IsPosed);

			Assert.AreEqual("lie_loop", _clips.CurrentKey);
			Assert.IsTrue(_hud.IsStatusVisible);

			yield return WaitUntil(() => _service.CurrentOf(_controller.ActorId) == null && _controller.VisualStateName == "Standing");
			_service.ExecutionChanged -= track;

			Assert.IsNull(_service.SlotOwnerOf(_bed.SlotId));
			Assert.IsFalse(_hud.IsStatusVisible);
			Assert.Less(FlatDistance(_controller.transform.position, _bed.ApproachPosition), ArriveDistance);
			Assert.AreEqual(CharacterClipPlayer.IdleKey, _clips.CurrentKey);

			float performSeconds = performFinished - performStarted;
			Assert.AreEqual(SleepSeconds, performSeconds, SleepToleranceSeconds);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator TakeFood_UsesInteractClipAndReturns()
		{
			bool sawInteract = false;

			_controller.RequestAction(_fridge, _fridge.Actions[0]);

			yield return WaitUntil(() =>
			{
				sawInteract |= _clips.CurrentKey == "interact";

				return _service.CurrentOf(_controller.ActorId) == null && _controller.VisualStateName == "Standing";
			});

			Assert.IsTrue(sawInteract);
			Assert.IsNull(_service.SlotOwnerOf(_fridge.SlotId));
			Assert.Less(FlatDistance(_controller.transform.position, _fridge.ApproachPosition), ArriveDistance);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator Sit_PosesOnSofaThenReturns()
		{
			List<string> keys = new List<string>();

			_controller.RequestAction(_sofa, _sofa.Actions[0]);

			yield return WaitUntil(() =>
			{
				if (_controller.VisualStateName != "Standing" && (keys.Count == 0 || keys[keys.Count - 1] != _clips.CurrentKey))
				{
					keys.Add(_clips.CurrentKey);
				}

				return _service.CurrentOf(_controller.ActorId) == null && _controller.VisualStateName == "Standing";
			});

			CollectionAssert.AreEqual(new[] { "sit_enter", "sit_loop", "sit_exit" }, keys);
			Assert.AreEqual(CharacterClipPlayer.IdleKey, _clips.CurrentKey);
			Assert.IsNull(_service.SlotOwnerOf(_sofa.SlotId));
			Assert.Less(FlatDistance(_controller.transform.position, _sofa.ApproachPosition), ArriveDistance);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator Cancel_WhilePerformingHoldsSlotUntilVisualExitCompletes()
		{
			InteractionPrototypeScope scope = UnityEngine.Object.FindAnyObjectByType<InteractionPrototypeScope>();
			CharacterViewFactory factory = scope.Container.Resolve<CharacterViewFactory>();
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ManPrefabPath);
			CharacterView competitor = factory.Create(
				_characters.Get(ActorB),
				prefab,
				_bed.ApproachPosition,
				_bed.ApproachRotation
			);

			_controller.RequestAction(_bed, _bed.Actions[0]);

			yield return WaitUntil(() => _controller.IsPosed);

			ActionExecution execution = _service.CurrentOf(_controller.ActorId);
			_controller.CancelCurrent();

			Assert.AreEqual("Exiting", _controller.VisualStateName);
			Assert.AreEqual(execution.ExecutionId, _service.SlotOwnerOf(_bed.SlotId));
			ActionCommand competingCommand = new ActionCommand(ActorB, _bed.TargetId, _bed.SlotId, _bed.Actions[0].Id);
			Assert.IsNull(_service.CurrentOf(_controller.ActorId));

			yield return WaitUntil(() =>
				{
					if (_controller.VisualStateName == "Standing")
					{
						return true;
					}

					SubmitResult blocked = _service.Submit(competingCommand);
					Assert.IsFalse(blocked.Started);
					Assert.AreEqual(ActionFailure.SlotOccupied, blocked.Failure);
					Assert.IsNull(competitor.CurrentExecution);
					Assert.AreEqual(execution.ExecutionId, _service.SlotOwnerOf(_bed.SlotId));

					return false;
				}
			);

			Assert.IsNull(_service.SlotOwnerOf(_bed.SlotId));
			Assert.Less(FlatDistance(_controller.transform.position, _bed.ApproachPosition), ArriveDistance);
			Assert.IsFalse(_hud.IsStatusVisible);

			SubmitResult next = _service.Submit(competingCommand);
			Assert.IsTrue(next.Started, next.Failure.ToString());
			Assert.AreEqual(next.Execution.ExecutionId, _service.SlotOwnerOf(_bed.SlotId));
			Assert.IsFalse(_service.CompleteVisualExit(execution.ExecutionId));

			yield return WaitUntil(() => competitor.CurrentExecution?.Stage == ActionStage.Perform);

			Assert.AreEqual(next.Execution.ExecutionId, competitor.CurrentExecution.ExecutionId);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator Cancel_WhileApproachingStopsWalkingAndReleasesSlot()
		{
			_controller.RequestAction(_fridge, _fridge.Actions[0]);

			yield return new WaitForSeconds(0.3f);

			Assert.AreEqual(MoveStatus.Moving, _mover.Status);

			_controller.CancelCurrent();
			yield return null;
			yield return null;

			Assert.AreEqual(MoveStatus.Idle, _mover.Status);
			Assert.IsNull(_service.SlotOwnerOf(_fridge.SlotId));
			Assert.AreEqual(CharacterClipPlayer.IdleKey, _clips.CurrentKey);
		}

		[UnityTest, Timeout(120000)]
		public IEnumerator NewCommand_ReplacesCurrentActionAndReleasesItsSlot()
		{
			Vector3 target = new Vector3(-1.5f, 0f, -2f);
			_controller.RequestAction(_bed, _bed.Actions[0]);

			yield return WaitUntil(() => _controller.IsPosed);

			ActionExecution execution = _service.CurrentOf(_controller.ActorId);
			_controller.RequestMove(target);

			Assert.AreEqual(execution.ExecutionId, _service.SlotOwnerOf(_bed.SlotId));

			yield return WaitUntil(() => _controller.VisualStateName == "Standing" && _mover.Status == MoveStatus.Idle && FlatDistance(_controller.transform.position, target) < ArriveDistance);

			Assert.IsNull(_service.SlotOwnerOf(_bed.SlotId));
			Assert.IsFalse(_controller.IsPosed);
			Assert.AreEqual(0, _service.ActiveCount);
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator OccupiedSlot_IsRejectedWithLocalizedMessage()
		{
			TestCharacterViews.SpawnNearPlayer(_characters.Get(ActorB));
			SubmitResult other = _service.Submit(new ActionCommand(ActorB, _bed.TargetId, _bed.SlotId, _bed.Actions[0].Id));
			Assert.IsTrue(other.Started);

			_controller.RequestAction(_bed, _bed.Actions[0]);

			yield return WaitUntil(() => _hud.ToastTextValue != null);

			Assert.AreEqual(ActionMessages.Describe(_text, ActionFailure.SlotOccupied), _hud.ToastTextValue);
			Assert.IsNull(_service.CurrentOf(_controller.ActorId));
			Assert.AreEqual(other.Execution.ExecutionId, _service.SlotOwnerOf(_bed.SlotId));

			_service.Cancel(ActorB);

			Assert.IsNull(_service.SlotOwnerOf(_bed.SlotId));
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator ActionLoopStopsWhenItsExecutionIsCanceled()
		{
			AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/_Project/Settings/Audio/GameAudio.mixer");
			Assert.IsNotNull(mixer);
			AudioClip clip = AudioClip.Create("AudioLoopRegistryTest", 4800, 1, 48000, false);
			AudioCue cue = CreateTestLoopCue(AudioMixerBuses.FindGroup(mixer, AudioBus.WorldSfx), clip);
			AudioClipDefinition definition = CreateTestActionDefinition(
				"test.action.started.loop", cue, _fridge.Actions[0].Id, AudioCueSignal.ActionStarted);
			AudioActionSignalBridge bridge = new AudioActionSignalBridge(_session, _audioService,
				new AudioCueCatalog(new[] { definition }), _audioLoops);

			try
			{
				bridge.Start();
				_controller.RequestAction(_fridge, _fridge.Actions[0]);
				yield return WaitUntil(() => _service.CurrentOf(_controller.ActorId)?.Stage == ActionStage.Perform);

				ActionExecution execution = _service.CurrentOf(_controller.ActorId);

				Assert.AreEqual(1, _audioLoops.ActiveCount);
				Assert.AreEqual(1, _audioService.ActiveVoiceCount);

				_controller.CancelCurrent();
				yield return WaitUntil(() => _audioLoops.ActiveCount == 0 && _audioService.ActiveVoiceCount == 0);
				yield return WaitUntil(() => _controller.VisualStateName == "Standing");

				Assert.IsFalse(_audioLoops.IsPlaying(execution.ExecutionId));
				Assert.IsFalse(_audioLoops.Stop(execution.ExecutionId));
			}
			finally
			{
				bridge.Dispose();
				UnityEngine.Object.Destroy(definition);
				UnityEngine.Object.Destroy(cue);
				UnityEngine.Object.Destroy(clip);
			}
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator AudioBridgeRestoresOnlyAnActiveLoopWithoutRepeatingStartJingles()
		{
			AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/_Project/Settings/Audio/GameAudio.mixer");
			AudioClip loopClip = AudioClip.Create("AudioRestoreLoopTest", 4800, 1, 48000, false);
			AudioClip completeClip = AudioClip.Create("AudioRestoreJingleTest", 4800, 1, 48000, false);
			AudioCue loopCue = CreateTestLoopCue(AudioMixerBuses.FindGroup(mixer, AudioBus.WorldSfx), loopClip);
			AudioCue completeCue = CreateTestOneShotCue(AudioMixerBuses.FindGroup(mixer, AudioBus.WorldSfx), completeClip);
			AudioClipDefinition startDefinition = CreateTestActionDefinition(
				"test.action.started.loop", loopCue, _fridge.Actions[0].Id, AudioCueSignal.ActionStarted);
			AudioClipDefinition completeDefinition = CreateTestActionDefinition(
				"test.action.completed.jingle", completeCue, _fridge.Actions[0].Id, AudioCueSignal.ActionCompleted);
			AudioActionSignalBridge restoredBridge = new AudioActionSignalBridge(_session, _audioService,
				new AudioCueCatalog(new[] { startDefinition, completeDefinition }), _audioLoops);

			try
			{
				_controller.RequestAction(_fridge, _fridge.Actions[0]);
				yield return WaitUntil(() => _service.CurrentOf(_controller.ActorId)?.Stage == ActionStage.Perform);

				restoredBridge.Start();
				Assert.AreEqual(1, _audioLoops.ActiveCount);
				Assert.AreEqual(1, _audioService.ActiveVoiceCount);

				_controller.CancelCurrent();
				yield return WaitUntil(() => _audioLoops.ActiveCount == 0 && _audioService.ActiveVoiceCount == 0);
				yield return WaitUntil(() => _controller.VisualStateName == "Standing");
			}
			finally
			{
				restoredBridge.Dispose();
				UnityEngine.Object.Destroy(startDefinition);
				UnityEngine.Object.Destroy(completeDefinition);
				UnityEngine.Object.Destroy(loopCue);
				UnityEngine.Object.Destroy(completeCue);
				UnityEngine.Object.Destroy(loopClip);
				UnityEngine.Object.Destroy(completeClip);
			}
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator AudioBridgeCreatedAfterCompletionDoesNotReplayTheJingle()
		{
			_controller.RequestAction(_fridge, _fridge.Actions[0]);
			yield return WaitUntil(() => _service.CurrentOf(_controller.ActorId)?.Stage == ActionStage.Perform);
			ActionExecution completedExecution = _service.CurrentOf(_controller.ActorId);
			yield return WaitUntil(() => completedExecution.Stage == ActionStage.Finished && _controller.VisualStateName == "Standing");

			AudioClip clip = AudioClip.Create("AudioLoadJingleTest", 4800, 1, 48000, false);
			AudioCue cue = CreateTestOneShotCue(AudioMixerBuses.FindGroup(
				AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/_Project/Settings/Audio/GameAudio.mixer"), AudioBus.WorldSfx), clip);
			AudioClipDefinition definition = ScriptableObject.CreateInstance<AudioClipDefinition>();
			SerializedObject serializedDefinition = new SerializedObject(definition);
			serializedDefinition.FindProperty("_key").stringValue = "test.action.completed";
			serializedDefinition.FindProperty("_cue").objectReferenceValue = cue;
			serializedDefinition.FindProperty("_bus").enumValueIndex = (int)AudioBus.WorldSfx;
			serializedDefinition.FindProperty("_actionId").stringValue = completedExecution.Command.ActionId;
			serializedDefinition.FindProperty("_signal").enumValueIndex = (int)AudioCueSignal.ActionCompleted;
			serializedDefinition.ApplyModifiedPropertiesWithoutUndo();
			AudioActionSignalBridge loadedBridge = new AudioActionSignalBridge(_session, _audioService,
				new AudioCueCatalog(new[] { definition }), _audioLoops);

			try
			{
				loadedBridge.Start();
				yield return null;

				Assert.AreEqual(0, _audioService.ActiveVoiceCount);
				Assert.AreEqual(0, _audioLoops.ActiveCount);
			}
			finally
			{
				loadedBridge.Dispose();
				UnityEngine.Object.Destroy(definition);
				UnityEngine.Object.Destroy(cue);
				UnityEngine.Object.Destroy(clip);
			}
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator Menu_BlocksWorldPointerOnlyWhereItIsDrawn()
		{
			_controller.OpenMenu(_bed, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));

			yield return null;
			yield return null;

			UIDocument document = _hud.GetComponent<UIDocument>();
			VisualElement root = document.rootVisualElement;
			VisualElement menu = root.Q<VisualElement>("menu");
			float scale = root.layout.width / Screen.width;
			Vector2 center = menu.worldBound.center;
			Vector2 insideMenu = new Vector2(center.x / scale, Screen.height - center.y / scale);
			Vector2 emptyCorner = new Vector2(5f, Screen.height - 5f);

			Assert.IsTrue(_hud.IsMenuOpen);
			Assert.AreEqual(_settings.ReducedMotion ? 0 : 1, _vfx.ActiveParticleSystemCount);

			if (!_settings.ReducedMotion)
			{
				ParticleSystem highlight = _vfx.CurrentHighlight;
				Assert.IsNotNull(highlight);
				Assert.AreEqual("VFX.TargetHighlight", highlight.gameObject.name);
				Assert.IsNotNull(highlight.GetComponent<ParticleSystemRenderer>().sharedMaterial);
				Assert.Less(Vector3.Distance(highlight.transform.position, _bed.transform.position), 0.1f);
			}

			Assert.IsTrue(_blocker.IsPointerOverUi(insideMenu.x, insideMenu.y));
			Assert.IsFalse(_blocker.IsPointerOverUi(emptyCorner.x, emptyCorner.y));

			_hud.HideMenu();

			yield return null;

			Assert.IsFalse(_hud.IsMenuOpen);
			Assert.IsFalse(_blocker.IsPointerOverUi(insideMenu.x, insideMenu.y));
			yield return null;
			Assert.IsNull(_vfx.CurrentHighlight);
		}

		[UnityTest, Timeout(60000)]
		public IEnumerator ActionVfxStopsOnCancelAndReducedMotionSuppressesEffects()
		{
			_settingsScreen.Open();
			yield return null;
			Toggle reducedMotion = _settingsScreen.Root.Q<Toggle>(GameSettings.ReducedMotionId);
			Assert.IsNotNull(reducedMotion);
			bool previousReducedMotion = _settings.ReducedMotion;
			const string pauseOwnerId = "test.action.vfx.pause";
			bool pauseAcquired = false;
			string reducedMotionKey = SettingsKeyValueStore.Prefix + GameSettings.ReducedMotionId;
			bool hadReducedMotionPreference = PlayerPrefs.HasKey(reducedMotionKey);
			string previousReducedMotionPreference = PlayerPrefs.GetString(reducedMotionKey, string.Empty);

			try
			{
				reducedMotion.value = false;
				ClickUiButton(_settingsScreen.Root.Q<Button>("settings-apply"));
				yield return null;
				_controller.RequestAction(_fridge, _fridge.Actions[0]);
				yield return WaitUntil(() => _service.CurrentOf(_controller.ActorId)?.Stage == ActionStage.Perform);
				ActionExecution execution = _service.CurrentOf(_controller.ActorId);
				Assert.IsTrue(_vfx.StartLoop(execution.ExecutionId, ActionVfxCue.Steam | ActionVfxCue.Dust, _fridge.transform.position));
				Assert.AreEqual(1, _vfx.ActiveActionEffectCount);
				Assert.AreEqual(2, _vfx.ActiveParticleSystemCount);
				ParticleSystemRenderer[] renderers = _vfx.GetComponentsInChildren<ParticleSystemRenderer>(true);
				Assert.AreEqual(2, renderers.Length);

				foreach (ParticleSystemRenderer renderer in renderers)
				{
					Assert.IsNotNull(renderer.sharedMaterial);
				}

				pauseAcquired = _session.Clock.RequestPause(pauseOwnerId);
				Assert.IsTrue(pauseAcquired);
				yield return WaitUntil(() => _session.Clock.IsPaused && _vfx.ActiveParticleSystemCount == 0);
				yield return WaitUntil(() => _vfx.GetComponentsInChildren<ParticleSystem>(true).Length == 0);
				Assert.IsTrue(_session.Clock.ReleasePause(pauseOwnerId));
				pauseAcquired = false;
				yield return WaitUntil(() => !_session.Clock.IsPaused);
				Assert.IsTrue(_vfx.StartLoop(execution.ExecutionId, ActionVfxCue.Steam | ActionVfxCue.Dust, _bed.transform.position));

				_controller.CancelCurrent();
				yield return WaitUntil(() => _vfx.ActiveActionEffectCount == 0);
				yield return WaitUntil(() => _vfx.GetComponentsInChildren<ParticleSystem>(true).Length == 0);
				yield return WaitUntil(() => _controller.VisualStateName == "Standing");

				reducedMotion.value = true;
				ClickUiButton(_settingsScreen.Root.Q<Button>("settings-apply"));
				yield return null;
				Assert.IsTrue(_settings.ReducedMotion);
				Assert.IsFalse(_vfx.StartLoop("reduced-motion-test", ActionVfxCue.Steam, _bed.transform.position));
				_vfx.ShowHighlight(_bed);
				Assert.AreEqual(0, _vfx.ActiveParticleSystemCount);

				reducedMotion.value = false;
				ClickUiButton(_settingsScreen.Root.Q<Button>("settings-apply"));
				yield return null;
				Assert.IsTrue(_vfx.StartLoop("disable-cleanup-test", ActionVfxCue.Dust, _bed.transform.position));
				_vfx.enabled = false;
				yield return WaitUntil(() => _vfx.GetComponentsInChildren<ParticleSystem>(true).Length == 0);
				_vfx.enabled = true;
				yield return null;
				Assert.AreEqual(0, _vfx.ActiveParticleSystemCount);
			}
			finally
			{
				if (pauseAcquired)
				{
					_session.Clock.ReleasePause(pauseOwnerId);
				}

				reducedMotion.value = previousReducedMotion;
				ClickUiButton(_settingsScreen.Root.Q<Button>("settings-apply"));

				if (hadReducedMotionPreference)
				{
					PlayerPrefs.SetString(reducedMotionKey, previousReducedMotionPreference);
				}
				else
				{
					PlayerPrefs.DeleteKey(reducedMotionKey);
				}

				_settingsScreen.Close();
			}
		}

		private static float FlatDistance(Vector3 a, Vector3 b)
		{
			return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
		}

		[UnityTest]
		public IEnumerator FoodIsBoughtCookedAndEatenFromTheMenus()
		{
			InteractionPoint[] points = UnityEngine.Object.FindObjectsByType<InteractionPoint>();
			InteractionPoint counter = points.First(point => point.Actions.Any(action => action.Id == FoodActionHandler.PrepareFoodActionId));
			InteractionPoint table = points.First(point => point.Actions.Any(action => action.Id == FoodActionHandler.EatActionId));
			Character actor = _characters.Get(_controller.ActorId);
			Money balance = _session.Ledger.BalanceOf(actor.AccountId);
			int bread = _session.Kitchen.AvailableOf(FridgeTargetId, "bread");
			Assert.IsTrue(_session.Catalog.TryGetFood("bread", out FoodDefinition definition));

			yield return ChooseFromMenu(_fridge, FoodActionHandler.BuyFoodActionId, "food.bread.name");

			Assert.AreEqual(bread + 1, _session.Kitchen.AvailableOf(FridgeTargetId, "bread"));
			Assert.AreEqual(balance - Money.FromMinorUnits(definition.PriceMinorUnits), _session.Ledger.BalanceOf(actor.AccountId));

			yield return ChooseFromMenu(counter, FoodActionHandler.PrepareFoodActionId, "recipe.make_sandwich.name");

			Assert.AreEqual(bread, _session.Kitchen.AvailableOf(FridgeTargetId, "bread"));
			Assert.AreEqual(1, _session.Kitchen.AvailableOf(FridgeTargetId, "sandwich"));

			yield return ChooseFromMenu(_fridge, FoodActionHandler.TakeFoodActionId, null);

			Assert.AreEqual("sandwich", _session.Kitchen.CarriedFoodOf(_controller.ActorId));

			yield return ChooseFromMenu(table, FoodActionHandler.EatActionId, null);

			Assert.IsNull(_session.Kitchen.CarriedFoodOf(_controller.ActorId));
		}

		private IEnumerator ChooseFromMenu(InteractionPoint point, string actionId, string choiceKey)
		{
			ActionDefinitionAsset action = point.Actions.First(candidate => candidate.Id == actionId);
			ActionOutcome? outcome = null;
			Action<ActionExecution> track = execution =>
			{
				if (execution.Command.ActionId == actionId && execution.Stage == ActionStage.Finished)
				{
					outcome = execution.Outcome;
				}
			};
			_service.ExecutionChanged += track;
			_controller.OpenMenu(point, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
			yield return null;

			ClickUiButton(MenuButton(_text.Get(action.LabelKey)));

			if (choiceKey != null)
			{
				yield return null;
				ClickUiButton(MenuButton(_text.Get(choiceKey)));
			}

			yield return WaitUntil(() => outcome.HasValue);
			_service.ExecutionChanged -= track;
			Assert.AreEqual(ActionOutcome.Completed, outcome, actionId);
			yield return WaitUntil(() => _service.SlotOwnerOf(point.SlotId) == null && _mover.CanReach(point.ApproachPosition));
		}

		private Button MenuButton(string title)
		{
			Button button = _hud.GetComponent<UIDocument>().rootVisualElement.Q("menu-actions").Query<Button>().ToList()
				.FirstOrDefault(candidate => candidate.Q<Label>(className: "menu__label")?.text == title);
			Assert.IsNotNull(button, title);
			Assert.IsTrue(button.enabledSelf, title + ": " + button.Q<Label>(className: "menu__reason")?.text);

			return button;
		}

		private static void ClickUiButton(Button button)
		{
			Assert.IsNotNull(button);

			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}

		private static AudioCue CreateTestLoopCue(AudioMixerGroup output, AudioClip clip)
		{
			return CreateTestCue(output, clip, true);
		}

		private static AudioCue CreateTestOneShotCue(AudioMixerGroup output, AudioClip clip)
		{
			return CreateTestCue(output, clip, false);
		}

		private static AudioCue CreateTestCue(AudioMixerGroup output, AudioClip clip, bool loop)
		{
			AudioCue cue = ScriptableObject.CreateInstance<AudioCue>();
			SerializedObject serializedCue = new SerializedObject(cue);
			SerializedProperty clips = serializedCue.FindProperty("_clips");
			clips.arraySize = 1;
			SerializedProperty clipEntry = clips.GetArrayElementAtIndex(0);
			clipEntry.FindPropertyRelative("_clip").objectReferenceValue = clip;
			clipEntry.FindPropertyRelative("_weight").floatValue = 1f;
			serializedCue.FindProperty("_output").objectReferenceValue = output;
			serializedCue.FindProperty("_loop").boolValue = loop;
			serializedCue.FindProperty("_spatialBlend").floatValue = 1f;
			serializedCue.FindProperty("_minDistance").floatValue = 0.1f;
			serializedCue.FindProperty("_maxDistance").floatValue = 20f;
			serializedCue.FindProperty("_fadeInSeconds").floatValue = loop ? 0.02f : 0f;
			serializedCue.FindProperty("_fadeOutSeconds").floatValue = loop ? 0.02f : 0f;
			serializedCue.ApplyModifiedPropertiesWithoutUndo();

			return cue;
		}

		private static AudioClipDefinition CreateTestActionDefinition(string key, AudioCue cue, string actionId, AudioCueSignal signal)
		{
			AudioClipDefinition definition = ScriptableObject.CreateInstance<AudioClipDefinition>();
			SerializedObject serializedDefinition = new SerializedObject(definition);
			serializedDefinition.FindProperty("_key").stringValue = key;
			serializedDefinition.FindProperty("_cue").objectReferenceValue = cue;
			serializedDefinition.FindProperty("_bus").enumValueIndex = (int)AudioBus.WorldSfx;
			serializedDefinition.FindProperty("_actionId").stringValue = actionId;
			serializedDefinition.FindProperty("_signal").enumValueIndex = (int)signal;
			serializedDefinition.ApplyModifiedPropertiesWithoutUndo();

			return definition;
		}

		private IEnumerator WaitUntil(Func<bool> condition)
		{
			float startedAt = Time.realtimeSinceStartup;

			while (!condition())
			{
				if (Time.realtimeSinceStartup - startedAt > WaitLimitRealSeconds)
				{
					Assert.Fail("Timed out waiting for the condition.");
				}

				_runner.Advance(Time.unscaledDeltaTime * (TestTimeScale - 1f));

				yield return null;
			}
		}
	}
}
