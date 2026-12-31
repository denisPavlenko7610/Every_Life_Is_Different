using System;
using System.Collections.Generic;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.Interaction;
using UnityEngine;
using UnityEngine.UIElements;
using RD.DependencyInjection;

namespace LifeSim.Presentation.UI.HUD
{
	public sealed class ActionQueueView : IStartable, ITickable, IDisposable
	{
		private const int PreviewCount = 4;
		private const int NoPointer = -1;
		private const float FeedbackSeconds = 5f;
		private const float DragThreshold = 8f;
		private const string Hidden = "hidden";

		private readonly UIDocument _document;
		private readonly GameSession _session;
		private readonly PlayerActionQueue _actions;
		private readonly TextService _text;
		private readonly Dictionary<int, Button> _rows = new Dictionary<int, Button>();
		private readonly List<int> _stale = new List<int>();
		private IReadOnlyList<ActionQueueEntry> _entries = Array.Empty<ActionQueueEntry>();
		private VisualElement _panel;
		private VisualElement _preview;
		private ScrollView _overflow;
		private VisualElement _details;
		private VisualElement _confirm;
		private Label _result;
		private Button _overflowToggle;
		private Button _earlier;
		private Button _later;
		private Button _remove;
		private Button _run;
		private int _selected;
		private bool _expanded;
		private bool _isRefused;
		private bool _dirty = true;
		private long _lastTick = -1;
		private bool _lastPause;
		private int[] _clearIds;
		private string _clearActor;
		private string _resultKey;
		private string _resultActionKey;
		private float _resultExpires;
		private int _dragPointer = NoPointer;
		private int _dragItem;
		private string _dragActor;
		private Vector2 _dragStart;

		public ActionQueueView(UIDocument document, GameSession session, PlayerActionQueue actions, TextService text)
		{
			_document = document;
			_session = session;
			_actions = actions;
			_text = text;
		}

		public void Start()
		{
			_panel = _document.rootVisualElement.Q("queue-panel");
			_preview = _panel.Q("queue-preview");
			_overflow = _panel.Q<ScrollView>("queue-overflow");
			_details = _panel.Q("queue-details");
			_confirm = _panel.Q("queue-confirm");
			_result = _panel.Q<Label>("queue-result");
			_overflowToggle = Wire("queue-overflow-toggle", ToggleOverflow);
			_earlier = Wire("queue-earlier", () => MoveSelection(-1));
			_later = Wire("queue-later", () => MoveSelection(1));
			_remove = Wire("queue-remove", Remove);
			_run = Wire("queue-run-now", RunNow);
			Wire("queue-clear", AskToClear);
			Wire("queue-clear-cancel", CloseConfirm);
			Wire("queue-clear-confirm", ConfirmClear);
			_panel.RegisterCallback<PointerDownEvent>(BeginDrag, TrickleDown.TrickleDown);
			_panel.RegisterCallback<PointerUpEvent>(EndDrag, TrickleDown.TrickleDown);
			_panel.RegisterCallback<PointerCaptureOutEvent>(OnCaptureLost);
			_session.Queue.Changed += OnQueueChanged;
			_session.Actions.ExecutionChanged += OnExecutionChanged;
			_session.Actions.SocialActionResolved += OnSocialActionResolved;
			_session.ControlledActorChanged += OnControlledActorChanged;
			_text.LanguageChanged += OnLanguageChanged;
			OnLanguageChanged(_text.Language);
		}

		public void Tick()
		{
			if (_panel == null)
			{
				return;
			}

			if (_resultKey != null && Time.unscaledTime >= _resultExpires)
			{
				_resultKey = null;
				_dirty = true;
			}

			long tick = _session.Clock.Tick;
			bool paused = _session.Clock.IsPaused;

			if (!_dirty && _lastPause == paused && (_lastTick == tick || _entries.Count == 0))
			{
				return;
			}

			_lastTick = tick;
			_lastPause = paused;
			_dirty = false;
			Render();
		}

		public void Dispose()
		{
			_session.Queue.Changed -= OnQueueChanged;
			_session.Actions.ExecutionChanged -= OnExecutionChanged;
			_session.Actions.SocialActionResolved -= OnSocialActionResolved;
			_session.ControlledActorChanged -= OnControlledActorChanged;
			_text.LanguageChanged -= OnLanguageChanged;
			_panel?.UnregisterCallback<PointerDownEvent>(BeginDrag, TrickleDown.TrickleDown);
			_panel?.UnregisterCallback<PointerUpEvent>(EndDrag, TrickleDown.TrickleDown);
			_panel?.UnregisterCallback<PointerCaptureOutEvent>(OnCaptureLost);
			ReleaseDrag();
			_panel = null;
		}

		private void Render()
		{
			_entries = _actions.Pending();
			_stale.Clear();
			_stale.AddRange(_rows.Keys);

			for (int index = 0; index < _entries.Count; index++)
			{
				ActionQueueEntry entry = _entries[index];

				if (!_rows.TryGetValue(entry.ItemId, out Button row))
				{
					row = CreateRow(entry);
					_rows.Add(entry.ItemId, row);
				}

				_stale.Remove(entry.ItemId);
				PlaceRow(row, index);
				string name = _text.Get(entry.ActionKey);
				row.Q<Label>(className: "queue-tile__name").text = name;
				row.Q<Label>(className: "queue-tile__state").text = TileState(entry);
				row.tooltip = name + "\n" + TileState(entry);
				row.EnableInClassList("queue-tile--selected", _selected == entry.ItemId);
				row.EnableInClassList("queue-tile--blocked", entry.Failure != ActionFailure.None);
			}

			foreach (int id in _stale)
			{
				_rows[id].RemoveFromHierarchy();
				_rows.Remove(id);
			}

			int selectedIndex = IndexOf(_selected);
			_selected = selectedIndex < 0 ? 0 : _selected;
			int extra = Math.Max(0, _entries.Count - PreviewCount);
			_expanded &= extra > 0;
			bool isIdle = _session.Actions.CurrentOf(_actions.ActorId) == null;
			_panel.EnableInClassList(Hidden, isIdle && _entries.Count == 0 && _resultKey == null);
			_overflow.EnableInClassList(Hidden, !_expanded);
			_overflowToggle.EnableInClassList(Hidden, extra == 0);
			_overflowToggle.text = "+" + extra;
			_panel.Q("queue-clear").EnableInClassList(Hidden, _entries.Count == 0);
			_confirm.EnableInClassList(Hidden, _clearIds == null);
			_details.EnableInClassList(Hidden, selectedIndex < 0 || _clearIds != null);
			_result.EnableInClassList(Hidden, _resultKey == null);
			_result.text = _resultKey == null ? string.Empty
				: _resultActionKey == null ? _text.Get(_resultKey) : _text.Get(_resultActionKey) + " · " + _text.Get(_resultKey);

			if (selectedIndex >= 0)
			{
				RenderDetails(_entries[selectedIndex]);
			}
		}

		private Button CreateRow(ActionQueueEntry entry)
		{
			Button row = new Button(() => Select(entry.ActorId, entry.ItemId))
			{
				name = "queue-item-" + entry.ItemId,
				userData = entry.ItemId
			};
			row.AddToClassList("button");
			row.AddToClassList("queue-tile");
			row.AddToClassList(TooltipView.CaptionedClass);
			Label name = new Label { pickingMode = PickingMode.Ignore };
			name.AddToClassList("queue-tile__name");
			Label state = new Label { pickingMode = PickingMode.Ignore };
			state.AddToClassList("queue-tile__state");
			VisualElement iconHost = new VisualElement { pickingMode = PickingMode.Ignore };
			iconHost.AddToClassList("queue-tile__icon");
			VisualElement icon = ActionIcon.Create();
			ActionIcon.Show(icon, entry.ActionId);
			iconHost.Add(icon);
			VisualElement caption = new VisualElement { pickingMode = PickingMode.Ignore };
			caption.AddToClassList("queue-tile__caption");
			caption.Add(name);
			caption.Add(state);
			row.Add(iconHost);
			row.Add(caption);

			return row;
		}

		private void PlaceRow(Button row, int index)
		{
			VisualElement parent = index < PreviewCount ? _preview : _overflow.contentContainer;
			int position = index < PreviewCount ? index : index - PreviewCount;

			if (row.parent != parent || parent.IndexOf(row) != position)
			{
				row.RemoveFromHierarchy();
				parent.Insert(position, row);
			}
		}

		private void RenderDetails(ActionQueueEntry entry)
		{
			_details.Q<Label>("queue-details-title").text = _text.Get(entry.ActionKey);
			string state = TileState(entry);

			if (entry.Failure == ActionFailure.None && entry.TargetKey != null)
			{
				state += " · " + _text.Get("common.pending");
			}

			_details.Q<Label>("queue-details-state").text = state
				+ (entry.Source == QueueSource.Autonomy ? " · " + _text.Get("settings.autonomy") : string.Empty);
			_earlier.SetEnabled(Has(entry, ActionQueueCommands.Earlier));
			_later.SetEnabled(Has(entry, ActionQueueCommands.Later));
			_remove.SetEnabled(Has(entry, ActionQueueCommands.Remove));
			_run.SetEnabled(Has(entry, ActionQueueCommands.RunNow));
		}

		private string TileState(ActionQueueEntry entry)
		{
			if (entry.Failure == ActionFailure.UnknownTarget)
			{
				return _text.Get("error.target_gone");
			}

			if (entry.Failure == ActionFailure.SlotOccupied)
			{
				return _text.Get("error.busy");
			}

			return _text.Get(entry.TargetKey ?? "common.pending");
		}

		private static bool Has(ActionQueueEntry entry, ActionQueueCommands command)
		{
			return (entry.Allowed & command) != 0;
		}

		private int IndexOf(int itemId)
		{
			for (int index = 0; index < _entries.Count; index++)
			{
				if (_entries[index].ItemId == itemId)
				{
					return index;
				}
			}

			return -1;
		}

		private Button Wire(string name, Action action)
		{
			Button button = _panel.Q<Button>(name);
			button.clicked += action;

			return button;
		}

		private void Select(string actorId, int itemId)
		{
			if (_actions.ActorId == actorId && IndexOf(itemId) >= 0)
			{
				_selected = _selected == itemId ? 0 : itemId;
				CloseConfirm();
			}
		}

		private void MoveSelection(int offset)
		{
			int from = IndexOf(_selected);
			int to = from + offset;

			if (from >= 0 && to >= 0 && to < _entries.Count)
			{
				ActionQueueEntry entry = _entries[from];
				_actions.Move(entry.ActorId, entry.ItemId, _entries[to].ItemId);
			}
		}

		private void Remove()
		{
			int index = IndexOf(_selected);

			if (index >= 0)
			{
				ActionQueueEntry entry = _entries[index];
				_actions.Remove(entry.ActorId, entry.ItemId);
			}
		}

		private void RunNow()
		{
			int index = IndexOf(_selected);

			if (index < 0)
			{
				return;
			}

			ActionQueueEntry entry = _entries[index];
			SubmitResult result = _actions.RunNow(entry.ActorId, entry.ItemId);

			if (!result.Started)
			{
				PublishResult(ActionMessages.KeyFor(result.Failure) ?? "error.action_unavailable", entry.ActionKey);
			}
		}

		private void ToggleOverflow()
		{
			_expanded = !_expanded;
			_dirty = true;
		}

		private void AskToClear()
		{
			_clearActor = _actions.ActorId;
			_clearIds = new int[_entries.Count];

			for (int index = 0; index < _entries.Count; index++)
			{
				_clearIds[index] = _entries[index].ItemId;
			}

			_dirty = true;
		}

		private void ConfirmClear()
		{
			if (_clearIds != null)
			{
				_actions.Clear(_clearActor, _clearIds);
				CloseConfirm();
			}
		}

		private void CloseConfirm()
		{
			_clearIds = null;
			_clearActor = null;
			_dirty = true;
		}

		private void BeginDrag(PointerDownEvent evt)
		{
			int item = evt.button == 0 ? ItemAt(evt.target as VisualElement) : 0;

			if (item == 0 || _dragPointer != NoPointer)
			{
				return;
			}

			_dragItem = item;
			_dragPointer = evt.pointerId;
			_dragActor = _actions.ActorId;
			_dragStart = evt.position;
			_rows[item].Focus();
			_panel.CapturePointer(evt.pointerId);
			evt.StopImmediatePropagation();
		}

		private void EndDrag(PointerUpEvent evt)
		{
			if (evt.button != 0 || evt.pointerId != _dragPointer)
			{
				return;
			}

			int item = _dragItem;
			string actorId = _dragActor;
			int destination = ItemAt(_panel.panel.Pick(evt.position));
			Vector2 delta = new Vector2(evt.position.x, evt.position.y) - _dragStart;
			ReleaseDrag();
			evt.StopImmediatePropagation();

			if (delta.sqrMagnitude >= DragThreshold * DragThreshold)
			{
				if (destination != 0)
				{
					_actions.Move(actorId, item, destination);
				}
			}
			else if (destination == item)
			{
				Select(actorId, item);
			}
		}

		private void ReleaseDrag()
		{
			int pointer = _dragPointer;
			_dragPointer = NoPointer;

			if (pointer != NoPointer && _panel != null && _panel.HasPointerCapture(pointer))
			{
				_panel.ReleasePointer(pointer);
			}
		}

		private void OnCaptureLost(PointerCaptureOutEvent evt)
		{
			if (evt.pointerId == _dragPointer)
			{
				_dragPointer = NoPointer;
			}
		}

		private int ItemAt(VisualElement element)
		{
			while (element != null && element != _panel)
			{
				if (element.userData is int id && _rows.TryGetValue(id, out Button row) && row == element)
				{
					return id;
				}

				element = element.parent;
			}

			return 0;
		}

		private void OnQueueChanged(QueueChange change)
		{
			if (change.ActorId != _actions.ActorId)
			{
				return;
			}

			_dirty = true;

			if (change.Kind == QueueChangeKind.Skipped)
			{
				int index = IndexOf(change.ItemId);
				string key = change.SkipReason switch
				{
					QueueSkipReason.TargetUnavailable => "error.target_gone",
					QueueSkipReason.SlotOccupied => ActionMessages.SlotOccupiedKey,
					QueueSkipReason.TooTired => ActionAvailability.TiredReasonKey,
					QueueSkipReason.TooHungry => ActionAvailability.HungryReasonKey,
					_ => "error.action_unavailable"
				};
				PublishResult(key, index < 0 ? null : _entries[index].ActionKey);
			}
		}

		private void OnExecutionChanged(ActionExecution execution)
		{
			_dirty = true;

			if (execution.Command.ActorId != _actions.ActorId || execution.Stage != ActionStage.Finished)
			{
				return;
			}

			ActionQueueEntry entry = _actions.Describe(execution);
			string result = entry.Outcome switch
			{
				ActionOutcome.Completed => _isRefused ? "error.consent" : "common.completed",
				ActionOutcome.Cancelled => "hud.action_cancelled",
				_ => ActionMessages.KeyFor(entry.Failure) ?? "common.failed"
			};
			_isRefused = false;
			PublishResult(result, entry.ActionKey);
		}

		private void OnSocialActionResolved(SocialActionResult result)
		{
			if (result.ActorId == _actions.ActorId)
			{
				_isRefused = result.Response == SocialActionResponse.Declined;
			}
		}

		private void PublishResult(string key, string actionKey)
		{
			_resultKey = key;
			_resultActionKey = actionKey;
			_resultExpires = Time.unscaledTime + FeedbackSeconds;
			_dirty = true;
		}

		private void OnControlledActorChanged(string actorId)
		{
			_selected = 0;
			ReleaseDrag();
			_expanded = false;
			_resultKey = null;
			CloseConfirm();
		}

		private void OnLanguageChanged(string language)
		{
			_panel.Q<Label>("queue-confirm-title").text = _text.Get("hud.queue_clear_confirm");
			_panel.Q<Button>("queue-clear").tooltip = _text.Get("hud.clear_queue");
			_panel.Q<Button>("queue-clear-confirm").text = _text.Get("common.confirm");
			_panel.Q<Button>("queue-clear-cancel").text = _text.Get("common.cancel");
			_overflowToggle.tooltip = _text.Get("common.all");
			_earlier.tooltip = _text.Get("hud.queue_earlier");
			_later.tooltip = _text.Get("hud.queue_later");
			_remove.tooltip = _text.Get("hud.queue_remove");
			_run.text = _text.Get("hud.queue_run_now");
			_dirty = true;
		}
	}
}
