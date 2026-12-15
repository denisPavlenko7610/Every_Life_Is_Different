using System;
using System.Collections;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation;
using LifeSim.Gameplay.World;
using LifeSim.Presentation.Interaction;
using NUnit.Framework;
using LifeSim.Gameplay.Actions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;
using VContainer.Unity;

namespace LifeSim.PlayModeTests
{
	public sealed class WorldObjectsPlayTests
	{
		private const string ScenePath = "Assets/_Project/Scenes/Prototypes/InteractionPrototype.unity";
		private const string BedTargetId = "bed_basic";
		private const string ExtraBedId = "object.bed.extra";
		private const string ExtraBedSlot = "object.bed.extra.slot0";
		private const string ExtraActorId = "actor.extra";
		private const string DraftActionId = "nap";

		private GameSession _session;
		private InteractionPoint[] _points;

		[UnitySetUp]
		public IEnumerator LoadScene()
		{
			yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
			yield return null;
			yield return null;

			InteractionPrototypeScope scope = UnityEngine.Object.FindAnyObjectByType<InteractionPrototypeScope>();
			Assert.IsNotNull(scope);
			_session = scope.Container.Resolve(typeof(GameSession), null) as GameSession;
			_points = UnityEngine.Object.FindObjectsByType<InteractionPoint>();
		}

		[Test]
		public void EveryScenePointIsARegisteredObjectWithItsOwnDefinitionAndSlot()
		{
			Assert.GreaterOrEqual(_points.Length, 3);
			Assert.AreEqual(_points.Length, _session.Objects.All.Count);

			HashSet<string> targets = new HashSet<string>(StringComparer.Ordinal);
			HashSet<string> slots = new HashSet<string>(StringComparer.Ordinal);

			foreach (InteractionPoint point in _points)
			{
				Assert.IsTrue(targets.Add(point.TargetId), "Duplicate target id " + point.TargetId);
				Assert.IsTrue(slots.Add(point.SlotId), "Duplicate slot id " + point.SlotId);
				Assert.IsTrue(_session.Objects.TryGet(point.TargetId, out WorldObject worldObject), point.TargetId);
				Assert.AreEqual(point.DefinitionId, worldObject.DefinitionId);
				Assert.IsTrue(worldObject.HasSlot(point.SlotId));
				Assert.IsTrue(_session.Catalog.TryGetItem(point.DefinitionId, out ItemDefinition _), point.DefinitionId);
			}
		}

		[Test]
		public void ASecondObjectOfTheSameDefinitionHasAnIndependentSlot()
		{
			InteractionPoint bed = FindPoint(BedTargetId);
			ActionDefinitionAsset sleep = bed.Actions[0];
			TestCharacterViews.SpawnNearPlayer(_session.Characters.Register(ExtraActorId, CharacterControl.Npc, "account." + ExtraActorId));
			Vector3 approach = bed.ApproachPosition;
			_session.Objects.Register(ExtraBedId, bed.DefinitionId, new[] { ExtraBedSlot }, WorldObjectAccess.Accessible, new WorldPosition(approach.x, approach.y, approach.z));

			SubmitResult player = _session.Actions.Submit(new ActionCommand(_session.PlayerActorId, bed.TargetId, bed.SlotId, sleep.Id));
			SubmitResult other = _session.Actions.Submit(new ActionCommand(ExtraActorId, ExtraBedId, ExtraBedSlot, sleep.Id));

			Assert.IsTrue(player.Started);
			Assert.IsTrue(other.Started);
			Assert.AreNotEqual(_session.Actions.SlotOwnerOf(bed.SlotId), _session.Actions.SlotOwnerOf(ExtraBedSlot));
			Assert.AreEqual(ActionFailure.SlotOccupied, _session.Actions.Submit(new ActionCommand(ExtraActorId, bed.TargetId, bed.SlotId, sleep.Id)).Failure);
		}

		[Test]
		public void ReusingASceneInstanceIdIsDiagnosed()
		{
			InteractionPoint bed = FindPoint(BedTargetId);

			Assert.Throws<InvalidOperationException>(() => _session.Objects.Register(bed.TargetId, bed.DefinitionId, new[] { ExtraBedSlot }));
			Assert.Throws<InvalidOperationException>(() => _session.Objects.Register(ExtraBedId, bed.DefinitionId, new[] { bed.SlotId }));
			Assert.IsFalse(_session.Objects.Contains(ExtraBedId));
		}

		[Test]
		public void EveryActionOfferedByTheSceneIsContentThatCanStart()
		{
			foreach (InteractionPoint point in _points)
			{
				Assert.IsNotEmpty(point.Actions, point.TargetId);

				foreach (ActionDefinitionAsset action in point.Actions)
				{
					Assert.IsTrue(_session.Actions.IsContentAvailable(action.Id), point.TargetId + "/" + action.Id);
				}
			}
		}

		[Test]
		public void TheMenuDisablesDraftContentWithTheSameContractAsExecution()
		{
			InteractionController controller = UnityEngine.Object.FindAnyObjectByType<InteractionController>();
			InteractionPoint bed = FindPoint(BedTargetId);
			ActionDefinitionAsset sleep = bed.Actions[0];
			ActionDefinitionAsset draft = ScriptableObject.CreateInstance<ActionDefinitionAsset>();
			SerializedObject serialized = new SerializedObject(draft);
			serialized.FindProperty("_id").stringValue = DraftActionId;
			serialized.ApplyModifiedPropertiesWithoutUndo();

			try
			{
				ActionAvailability allowed = controller.AvailabilityOf(bed, sleep);
				ActionAvailability blocked = controller.AvailabilityOf(bed, draft);

				Assert.IsTrue(allowed.IsAvailable);
				Assert.IsFalse(blocked.IsAvailable);
				Assert.AreEqual(ActionAvailability.UnavailableReasonKey, blocked.ReasonKey);
				Assert.IsNull(blocked.HintKey);
				Assert.AreEqual(ActionFailure.Unavailable, _session.Actions.Validate(new ActionCommand(_session.PlayerActorId, bed.TargetId, bed.SlotId, DraftActionId)));
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(draft);
			}
		}

		private InteractionPoint FindPoint(string targetId)
		{
			foreach (InteractionPoint point in _points)
			{
				if (point.TargetId == targetId)
				{
					return point;
				}
			}

			Assert.Fail("No interaction point " + targetId);

			return null;
		}
	}
}
