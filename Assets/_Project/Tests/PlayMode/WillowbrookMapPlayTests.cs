using System.Collections;
using System.Linq;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Application.World;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.Simulation.Clock;
using LifeSim.Gameplay.World;
using LifeSim.Presentation.Cameras;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.UI.Common;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using VContainer;

namespace LifeSim.PlayModeTests
{
	public sealed class WillowbrookMapPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Willowbrook.unity";
		private WillowbrookScope _scope;
		private GameSession _session;
		private VisualElement _root;
		private TownVisits _visits;
		private PrototypeCameraController _rig;

		[UnitySetUp]
		public IEnumerator LoadTown()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			_scope = Object.FindAnyObjectByType<WillowbrookScope>();
			_session = _scope.Session;
			_root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
			_visits = _scope.Container.Resolve<TownVisits>();
			_rig = Object.FindAnyObjectByType<PrototypeCameraController>();
			_rig.SmoothMotion = false;
		}

		[UnityTest]
		public IEnumerator MapFiltersRealLotsAndFocusDoesNotMoveThePlayer()
		{
			WorldPosition before = _session.Characters.Get(_session.PlayerActorId).State.Position;
			Click("map-open");
			yield return null;
			yield return null;

			Assert.AreEqual(UiRoute.Map, _scope.Container.Resolve<UiRouter>().Current);
			Assert.AreEqual(17, _root.Q("map-markers").childCount);
			Click("map-public-filter");
			Assert.IsTrue(_root.Q("lot-h02").ClassListContains("hidden"));
			Assert.IsFalse(_root.Q("lot-park").ClassListContains("hidden"));
			Click("map-all");
			Click("lot-h02");
			Assert.IsFalse(_root.Q<Button>("map-visit").enabledSelf);
			Assert.AreEqual(ActionFailure.Unavailable, _visits.Visit("town_willowbrook.h02.home", "town_willowbrook.h02.entrance_home").Failure);
			Click("map-focus");
			yield return null;

			Assert.AreEqual(UiRoute.Live, _scope.Container.Resolve<UiRouter>().Current);
			Assert.AreEqual(-68f, _rig.Target.Pivot.x, 0.01f);
			Assert.AreEqual(71f, _rig.Target.Pivot.z, 0.01f);
			Assert.AreEqual(before, _session.Characters.Get(_session.PlayerActorId).State.Position);
			Assert.IsEmpty(_session.Queue.QueueOf(_session.PlayerActorId));
		}

		[UnityTest, Timeout(20000)]
		public IEnumerator VisitWalksToTheAuthoredEntranceAndHomeUsesTheSessionDwelling()
		{
			string actorId = _session.PlayerActorId;
			CharacterView actor = Object.FindAnyObjectByType<CharacterView>();
			WorldPosition start = actor.Character.State.Position;
			LotDefinition park = _visits.City.Lots.Single(lot => lot.Id == "town_willowbrook.park");
			TownEntrance destination = _visits.DestinationFor(park);
			Assert.IsNotNull(destination);
			Transform marker = GameObject.Find(park.Id).transform.Find(destination.Id.Substring(park.Id.Length + 1) + "/Inside");
			Assert.AreEqual(marker.position, new Vector3(destination.Arrival.X, destination.Arrival.Y, destination.Arrival.Z));

			_session.Clock.RequestPause("test.map");
			Click("map-open");
			Click("lot-park");
			Click("map-visit");
			Assert.AreEqual(destination.Id, _session.Queue.QueueOf(actorId).Single().Command.TargetId);
			Assert.AreEqual(start, actor.Character.State.Position);
			_session.Clock.SetSpeed(GameSpeed.Fastest);
			_session.Clock.ReleasePause("test.map");

			yield return WaitForCompletion(actorId, destination);
			Assert.That(Vector3.Distance(actor.transform.position, marker.position), Is.LessThan(0.75f));
			Click("map-open");
			Click("lot-h01");
			Click("map-visit");
			TownEntrance home = _visits.DestinationFor(_visits.City.Lots.Single(lot => _visits.IsHome(lot)));

			yield return WaitForCompletion(actorId, home);
			Assert.AreEqual("town_willowbrook.h01.home", home.DwellingId);
		}

		[UnityTest]
		public IEnumerator ClosedBuildingAndDestroyedLotAreRefusedAcrossLocaleAndReload()
		{
			TextService text = _scope.Container.Resolve<TextService>();
			string previousLanguage = text.Language;

			try
			{
				Click("map-open");
				Click("lot-cafe");
				Assert.IsFalse(_root.Q<Button>("map-visit").enabledSelf);
				Assert.AreEqual(ActionFailure.Unavailable, _visits.Visit("town_willowbrook.cafe.place", "town_willowbrook.cafe.entrance_w").Failure);

				foreach (string locale in new[] { "de", "ja", "zh_tw" })
				{
					text.SetLanguage(locale);
					yield return null;
					yield return null;
					Label status = _root.Q<Label>("map-lot-access");
					Assert.AreEqual(text.Get("map.closed"), status.text);
					Vector2 size = status.MeasureTextSize(status.text, status.contentRect.width,
						VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined);
					Assert.LessOrEqual(size.y, status.contentRect.height + 1f);
					Assert.IsFalse(_root.Q<Button>("map-visit").enabledSelf);
				}

				Object.Destroy(GameObject.Find("town_willowbrook.cafe"));
				yield return null;
				yield return null;

				Assert.IsNull(_root.Q("lot-cafe"));
				Assert.IsTrue(_root.Q("map-lot").ClassListContains("hidden"));
				Assert.IsFalse(_session.Objects.Contains("town_willowbrook.cafe.entrance_w"));
				GameSession previous = _session;
				yield return LoadTown();

				Assert.IsTrue(previous.IsDisposed);
				Assert.AreEqual(1, _root.Query("map-overview").ToList().Count);
				Assert.IsTrue(_root.Q("map-overview").ClassListContains("hidden"));
				Assert.IsNotNull(_root.Q("lot-cafe"));
			}
			finally
			{
				_scope.Container.Resolve<TextService>().SetLanguage(previousLanguage);
			}
		}

		private IEnumerator WaitForCompletion(string actorId, TownEntrance entrance)
		{
			bool done = false;
			ActionExecution terminal = null;
			void Record(ActionExecution execution)
			{
				if (execution.Command.TargetId == entrance.Id && execution.Stage == ActionStage.Finished)
				{
					terminal = execution;
					done = true;
				}
			}

			_session.Actions.ExecutionChanged += Record;

			try
			{
				float deadline = Time.realtimeSinceStartup + 8f;

				while (!done && Time.realtimeSinceStartup < deadline)
				{
					yield return null;
				}

				Assert.IsTrue(done, entrance.Id);
				Assert.AreEqual(ActionOutcome.Completed, terminal.Outcome);
				Assert.That(_session.Characters.Get(actorId).State.Position.DistanceTo(entrance.Arrival), Is.LessThan(0.6f));
			}
			finally
			{
				_session.Actions.ExecutionChanged -= Record;
			}
		}

		private void Click(string name)
		{
			Button button = _root.Q<Button>(name);
			Assert.IsNotNull(button, name);

			using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
			{
				submit.target = button;
				button.SendEvent(submit);
			}
		}
	}
}
