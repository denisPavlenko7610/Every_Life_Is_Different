using System.Collections.Generic;
using System.Globalization;
using System.Text;
using LifeSim.Application.Session;
using LifeSim.Bootstrap;
using LifeSim.Gameplay.AI;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Needs;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Editor.Debugging
{
	public sealed class SimulationDebuggerWindow : EditorWindow
	{
		private const string VisualTreePath = "Assets/_Project/Editor/Debugging/SimulationDebuggerWindow.uxml";
		private const string StyleSheetPath = "Assets/_Project/Editor/Debugging/SimulationDebuggerWindow.uss";
		private const int RefreshIntervalMilliseconds = 500;

		private enum DebugPanel
		{
			NpcInspector,
			ActionDebugger
		}

		private Button _npcInspectorButton;
		private Button _actionDebuggerButton;
		private Button _refreshButton;
		private DropdownField _actorField;
		private Label _sessionStatus;
		private ScrollView _details;
		private IVisualElementScheduledItem _refreshSchedule;
		private GameSession _session;
		private string _selectedActorId = string.Empty;
		private DebugPanel _activePanel;
		private bool _isRefreshing;

		[MenuItem("LifeSim/Debug/Simulation Debugger")]
		private static void OpenWindow()
		{
			SimulationDebuggerWindow window = GetWindow<SimulationDebuggerWindow>();
			window.titleContent = new GUIContent("LifeSim Debugger");
			window.minSize = new Vector2(600f, 500f);
		}

		public void CreateGUI()
		{
			if (_refreshSchedule != null)
			{
				_refreshSchedule.Pause();
			}

			rootVisualElement.Clear();
			VisualTreeAsset visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(VisualTreePath);
			StyleSheet styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath);

			if (visualTree == null || styleSheet == null)
			{
				rootVisualElement.Add(new Label("Simulation debugger UI assets are missing."));

				return;
			}

			if (!rootVisualElement.styleSheets.Contains(styleSheet))
			{
				rootVisualElement.styleSheets.Add(styleSheet);
			}

			rootVisualElement.AddToClassList("editor-window-root");
			visualTree.CloneTree(rootVisualElement);
			_npcInspectorButton = rootVisualElement.Q<Button>("npc-inspector-button");
			_actionDebuggerButton = rootVisualElement.Q<Button>("action-debugger-button");
			_refreshButton = rootVisualElement.Q<Button>("refresh-button");
			_actorField = rootVisualElement.Q<DropdownField>("actor-select");
			_sessionStatus = rootVisualElement.Q<Label>("session-status");
			_details = rootVisualElement.Q<ScrollView>("details-panel");

			_npcInspectorButton.clicked += ShowNpcInspector;
			_actionDebuggerButton.clicked += ShowActionDebugger;
			_refreshButton.clicked += Refresh;
			_actorField.RegisterValueChangedCallback(OnActorChanged);
			_refreshSchedule = rootVisualElement.schedule.Execute(Refresh).Every(RefreshIntervalMilliseconds);
			Refresh();
		}

		private void OnDisable()
		{
			if (_refreshSchedule != null)
			{
				_refreshSchedule.Pause();
				_refreshSchedule = null;
			}
		}

		public void ShowNpcInspector()
		{
			_activePanel = DebugPanel.NpcInspector;
			_selectedActorId = string.Empty;
			Refresh();
		}

		public void ShowActionDebugger()
		{
			_activePanel = DebugPanel.ActionDebugger;
			_selectedActorId = string.Empty;
			Refresh();
		}

		private void OnActorChanged(ChangeEvent<string> changeEvent)
		{
			if (_isRefreshing)
			{
				return;
			}

			_selectedActorId = changeEvent.newValue;
			RefreshDetails();
		}

		private void Refresh()
		{
			if (_actorField == null || _sessionStatus == null || _details == null)
			{
				return;
			}

			if (!UnityEngine.Application.isPlaying)
			{
				_session = null;
				SetNoSession("Enter Play Mode to inspect a simulation session.");

				return;
			}

			InteractionPrototypeScope[] scopes = UnityEngine.Object.FindObjectsByType<InteractionPrototypeScope>();

			if (scopes.Length == 0)
			{
				_session = null;
				SetNoSession("No active InteractionPrototypeScope found in the loaded scene.");

				return;
			}

			if (scopes.Length != 1)
			{
				_session = null;
				SetNoSession("More than one simulation scope is active; debugger selection is ambiguous.");

				return;
			}

			GameSession session = scopes[0].DebugSession;

			if (session == null || session.IsDisposed)
			{
				_session = null;
				SetNoSession("The active simulation session is unavailable.");

				return;
			}

			if (!ReferenceEquals(_session, session))
			{
				_selectedActorId = string.Empty;
			}

			_session = session;
			_sessionStatus.text = "PLAYING  ·  Tick " + session.Clock.Tick;
			List<Character> actors = AvailableActors(session);
			UpdateTabStyles();

			if (actors.Count == 0)
			{
				_actorField.choices = new List<string>();
				_actorField.SetValueWithoutNotify(string.Empty);
				_actorField.SetEnabled(false);
				RenderEmptyState(_activePanel == DebugPanel.NpcInspector ? "No NPCs are registered in this session." : "No characters are registered in this session.");

				return;
			}

			List<string> actorIds = new List<string>(actors.Count);

			foreach (Character actor in actors)
			{
				actorIds.Add(actor.Id);
			}

			if (!actorIds.Contains(_selectedActorId))
			{
				_selectedActorId = _activePanel == DebugPanel.ActionDebugger && actorIds.Contains(session.ControlledActorId)
					? session.ControlledActorId
					: actorIds[0];
			}

			_isRefreshing = true;
			_actorField.choices = actorIds;
			_actorField.SetValueWithoutNotify(_selectedActorId);
			_actorField.SetEnabled(true);
			_isRefreshing = false;
			RefreshDetails();
		}

		private void SetNoSession(string message)
		{
			_sessionStatus.text = "NO ACTIVE SESSION";
			_actorField.choices = new List<string>();
			_actorField.SetValueWithoutNotify(string.Empty);
			_actorField.SetEnabled(false);
			UpdateTabStyles();
			RenderEmptyState(message);
		}

		private List<Character> AvailableActors(GameSession session)
		{
			List<Character> actors = new List<Character>();

			foreach (Character actor in session.Characters.All)
			{
				if (_activePanel == DebugPanel.ActionDebugger || actor.Control == CharacterControl.Npc)
				{
					actors.Add(actor);
				}
			}

			return actors;
		}

		private void RefreshDetails()
		{
			if (_session == null || _details == null)
			{
				return;
			}

			Character selectedActor = FindSelectedActor();

			if (selectedActor == null)
			{
				RenderEmptyState("Select a character to inspect.");

				return;
			}

			Vector2 scrollOffset = _details.scrollOffset;
			_details.Clear();

			if (_activePanel == DebugPanel.NpcInspector)
			{
				RenderNpcInspector(selectedActor);
			}
			else
			{
				RenderActionDebugger(selectedActor);
			}

			_details.scrollOffset = scrollOffset;
		}

		private Character FindSelectedActor()
		{
			foreach (Character actor in _session.Characters.All)
			{
				if (actor.Id == _selectedActorId)
				{
					return actor;
				}
			}

			return null;
		}

		private void RenderNpcInspector(Character actor)
		{
			VisualElement identity = CreateSection(_details, "Character");
			AddValue(identity, "Name", actor.Name);
			AddValue(identity, "Actor ID", actor.Id);
			AddValue(identity, "Control", actor.Control.ToString());

			VisualElement needs = CreateSection(_details, "Needs");

			for (int index = 0; index < NeedKinds.Count; index++)
			{
				NeedKind need = (NeedKind)index;
				AddValue(needs, need.ToString(), actor.Needs.PointsOf(need).ToString("0.0", CultureInfo.InvariantCulture) + " / 100");
			}

			AddValue(needs, "Comfort", actor.Needs.Comfort.ToString(CultureInfo.InvariantCulture));
			RenderCurrentAction(CreateSection(_details, "Current Action"), actor);

			VisualElement utility = CreateSection(_details, "Utility Decision");

			if (_session.UtilityPlanner == null)
			{
				AddEmptyState(utility, "No utility planner is configured for this session.");
			}
			else if (!_session.UtilityPlanner.TryGetLastDecision(actor.Id, out UtilityDecision decision))
			{
				AddEmptyState(utility, "No decision has been recorded for this NPC.");
			}
			else
			{
				AddValue(utility, "Game Tick", decision.GameTick.ToString(CultureInfo.InvariantCulture));
				AddValue(utility, "Idle Reason", decision.IdleReason.ToString());
				AddValue(utility, "Selected", decision.Selected == null ? "None" : ActionSummary(decision.Selected.Command));

				foreach (UtilityCandidateEvaluation candidate in decision.Candidates)
				{
					bool isSelected = ReferenceEquals(candidate, decision.Selected);
					string candidateTitle = (isSelected ? "Selected  ·  " : string.Empty) + ActionSummary(candidate.Command);
					VisualElement card = CreateSection(utility, candidateTitle);
					card.AddToClassList(candidate.IsEligible ? "candidate-eligible" : "candidate-rejected");
					AddValue(card, "Eligible", candidate.IsEligible ? "Yes" : "No");
					AddValue(card, "Rejection", candidate.Rejection.ToString());
					AddValue(card, "Score", Format(candidate.Score));
					AddValue(card, "Need Fit", Format(candidate.NeedFit));
					AddValue(card, "Goal Progress", Format(candidate.GoalProgress));
					AddValue(card, "Schedule Pressure", Format(candidate.SchedulePressure));
					AddValue(card, "Trait Bias", Format(candidate.TraitBias));
					AddValue(card, "Social Fit", Format(candidate.SocialFit));
					AddValue(card, "Emotion", Format(candidate.Emotion));
					AddValue(card, "Time Cost", Format(candidate.TimeCost));
					AddValue(card, "Repetition Penalty", Format(candidate.RepetitionPenalty));
					AddValue(card, "Risk", Format(candidate.Risk));
					AddValue(card, "Tie Break", Format(candidate.TieBreakNoise));
				}
			}
		}

		private void RenderActionDebugger(Character actor)
		{
			VisualElement action = CreateSection(_details, "Current Action");
			RenderCurrentAction(action, actor);

			VisualElement failure = CreateSection(_details, "Last Failure / Rejection");

			if (_session.Actions.TryGetLastFailure(actor.Id, out ActionServiceDebugRecord failedRecord))
			{
				AddValue(failure, "Action", failedRecord.Command.ActionId);
				AddValue(failure, "Result", failedRecord.Outcome.ToString());
				AddValue(failure, "Reason", failedRecord.Failure.ToString());
				AddValue(failure, "Execution", string.IsNullOrEmpty(failedRecord.ExecutionId) ? "Rejected before execution" : failedRecord.ExecutionId);
				AddValue(failure, "Elapsed", failedRecord.ElapsedTicks.ToString(CultureInfo.InvariantCulture) + " ticks");
				AddValue(failure, "Travel", failedRecord.TravelTicks.ToString(CultureInfo.InvariantCulture) + " ticks");
				AddValue(failure, "Action Duration", failedRecord.DurationTicks.ToString(CultureInfo.InvariantCulture) + " ticks");
				AddValue(failure, "Target", failedRecord.Command.TargetId);
				AddValue(failure, "Reservation", ReservationSummary(_session.Actions, failedRecord.Command, failedRecord.ExecutionId));
			}
			else
			{
				AddEmptyState(failure, "No action failure or rejection has been recorded for this character.");
			}

			VisualElement successful = CreateSection(_details, "Last Successful Action");

			if (_session.Actions.TryGetLastSuccessful(actor.Id, out ActionServiceDebugRecord successfulRecord))
			{
				AddValue(successful, "Action", successfulRecord.Command.ActionId);
				AddValue(successful, "Outcome", successfulRecord.Outcome.ToString());
				AddValue(successful, "Execution", successfulRecord.ExecutionId);
				AddValue(successful, "Elapsed", successfulRecord.ElapsedTicks.ToString(CultureInfo.InvariantCulture) + " ticks");
				AddValue(successful, "Travel", successfulRecord.TravelTicks.ToString(CultureInfo.InvariantCulture) + " ticks");
				AddValue(successful, "Action Duration", successfulRecord.DurationTicks.ToString(CultureInfo.InvariantCulture) + " ticks");
				AddValue(successful, "Target", successfulRecord.Command.TargetId);
				AddValue(successful, "Reservation", ReservationSummary(_session.Actions, successfulRecord.Command, successfulRecord.ExecutionId));
			}
			else
			{
				AddEmptyState(successful, "No successful action has been recorded for this character.");
			}
		}

		private void RenderCurrentAction(VisualElement section, Character actor)
		{
			ActionExecution current = _session.Actions.CurrentOf(actor.Id);

			if (current == null)
			{
				AddEmptyState(section, "No active action.");

				return;
			}

			int routeTicks = current.Route == null ? 0 : current.Route.DurationTicks;
			int elapsedTicks = current.Stage == ActionStage.Approach ? current.StageTicks : routeTicks + current.PerformedTicks;

			AddValue(section, "Action", current.Command.ActionId);
			AddValue(section, "Stage", current.Stage.ToString());
			AddValue(section, "Outcome", current.Outcome.ToString());
			AddValue(section, "Elapsed", elapsedTicks.ToString(CultureInfo.InvariantCulture) + " / " + (routeTicks + current.DurationTicks).ToString(CultureInfo.InvariantCulture) + " ticks");
			AddValue(section, "Perform", current.PerformedTicks.ToString(CultureInfo.InvariantCulture) + " / " + current.DurationTicks.ToString(CultureInfo.InvariantCulture) + " ticks");
			AddValue(section, "Target", current.Command.TargetId);
			AddValue(section, "Reservation", ReservationSummary(_session.Actions, current.Command, current.ExecutionId));
		}

		private void UpdateTabStyles()
		{
			if (_npcInspectorButton == null || _actionDebuggerButton == null)
			{
				return;
			}

			_npcInspectorButton.EnableInClassList("tab-selected", _activePanel == DebugPanel.NpcInspector);
			_actionDebuggerButton.EnableInClassList("tab-selected", _activePanel == DebugPanel.ActionDebugger);
		}

		private void RenderEmptyState(string message)
		{
			if (_details == null)
			{
				return;
			}

			_details.Clear();
			AddEmptyState(_details, message);
		}

		private static VisualElement CreateSection(VisualElement parent, string title)
		{
			VisualElement section = new VisualElement();
			section.AddToClassList("section");

			Label heading = new Label(title);
			heading.AddToClassList("section-title");
			section.Add(heading);
			parent.Add(section);

			return section;
		}

		private static void AddValue(VisualElement parent, string labelText, string valueText)
		{
			VisualElement row = new VisualElement();
			row.AddToClassList("value-row");

			Label key = new Label(labelText);
			key.AddToClassList("value-key");
			row.Add(key);

			Label value = new Label(valueText);
			value.AddToClassList("value-text");
			row.Add(value);
			parent.Add(row);
		}

		private static void AddEmptyState(VisualElement parent, string message)
		{
			Label label = new Label(message);
			label.AddToClassList("empty-state");
			parent.Add(label);
		}

		private static string ReservationSummary(ActionService actions, ActionCommand command, string executionId)
		{
			StringBuilder summary = new StringBuilder();

			for (int index = 0; index < command.Reservations.Count; index++)
			{
				if (index > 0)
				{
					summary.Append("  ·  ");
				}

				ActionReservation reservation = command.Reservations[index];
				string owner = actions.SlotOwnerOf(reservation.SlotId);
				string status = owner == executionId && executionId.Length > 0
					? "held"
					: owner == null ? "released" : "owned by " + owner;

				summary.Append(reservation.TargetId)
					.Append(" / ")
					.Append(reservation.SlotId)
					.Append(" (")
					.Append(status)
					.Append(')');
			}

			return summary.ToString();
		}

		private static string ActionSummary(ActionCommand command)
		{
			return command.ActionId + "  ·  " + command.TargetId + " / " + command.SlotId;
		}

		private static string Format(decimal value)
		{
			return value.ToString("0.##", CultureInfo.InvariantCulture);
		}
	}
}