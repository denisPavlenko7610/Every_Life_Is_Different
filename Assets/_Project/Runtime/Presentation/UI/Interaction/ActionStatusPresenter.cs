using System;
using LifeSim.Application.Actions;
using LifeSim.Application.Session;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;
using LifeSim.Presentation.UI.Common;
using LifeSim.Presentation.UI.Notifications;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Interaction
{
	public sealed class ActionStatusPresenter
	{
		private const string HiddenClass = "hidden";
		private const string StatusApproachKey = "status.approach";
		private const string ActionDoneKey = "notice.action_done";
		private const string ActionArgumentName = "action";
		private const string RefusedKey = "error.consent";
		private const string CancelKey = "common.cancel";

		private TextService _text;
		private ActionService _service;
		private GameSession _session;
		private PlayerActionQueue _playerActions;
		private VisualElement _panel;
		private VisualElement _icon;
		private Label _action;
		private VisualElement _fill;
		private Button _cancel;
		private Action _cancelExecution;
		private ActionExecution _tracked;
		private bool _isRefused;
		private readonly NoticePresenter _notices;

		public ActionStatusPresenter(NoticePresenter notices)
		{
			_notices = notices;
		}

		public bool IsVisible => _panel != null && !_panel.ClassListContains(HiddenClass);

		public bool IsAttached => _panel != null;

		public string Text => _action?.text;

		public void Bind(TextService text, ActionService service, GameSession session, PlayerActionQueue playerActions)
		{
			_text = text;
			_service = service;
			_session = session;
			_playerActions = playerActions;
		}

		public void Attach(VisualElement root)
		{
			_panel = root.Q<VisualElement>("status");
			_action = root.Q<Label>("status-text");
			VisualElement iconHost = root.Q<VisualElement>("status-icon");
			iconHost.Clear();
			_icon = ActionIcon.Create();
			iconHost.Add(_icon);
			_fill = root.Q<VisualElement>("status-fill");
			_cancel = root.Q<Button>("status-cancel");
		}

		public void Detach()
		{
			UnbindCancel();
		}

		public void Tick()
		{
			if (_tracked != null && IsVisible)
			{
				_fill.style.width = Length.Percent(_tracked.PerformProgress * 100f);
			}
		}

		public void ApplyTexts()
		{
			if (_cancel != null && _text != null)
			{
				_cancel.tooltip = _text.Get(CancelKey);
			}
		}

		public void Refresh()
		{
			if (_tracked != null)
			{
				Show(_tracked);
			}
		}

		public void Reset(string actorId)
		{
			_tracked = null;
			UnbindCancel();
			_panel.AddToClassList(HiddenClass);
			ActionExecution current = _service.CurrentOf(actorId);

			if (current != null)
			{
				Show(current);
			}
		}

		public void OnSocialActionResolved(SocialActionResult result)
		{
			if (result.ActorId == _session.ControlledActorId)
			{
				_isRefused = result.Response == SocialActionResponse.Declined;
			}
		}

		public void OnExecutionChanged(ActionExecution execution)
		{
			if (_panel == null || execution.Command.ActorId != _session.ControlledActorId)
			{
				return;
			}

			if (execution.Stage != ActionStage.Finished)
			{
				Show(execution);

				return;
			}

			if (_tracked?.ExecutionId != execution.ExecutionId)
			{
				return;
			}

			_tracked = null;
			UnbindCancel();
			_panel.AddToClassList(HiddenClass);

			bool isRefused = _isRefused;
			_isRefused = false;

			if (execution.Outcome == ActionOutcome.Completed && isRefused)
			{
				_notices.Post(new Notice(NoticeKind.Info, NoticeCategories.Action, RefusedKey, null, execution.ExecutionId, "refused:" + execution.ExecutionId));
			}
			else if (execution.Outcome == ActionOutcome.Completed)
			{
				_notices.Post(new Notice(NoticeKind.Success, NoticeCategories.Action, ActionDoneKey, null, execution.ExecutionId, "done:" + execution.ExecutionId,
					false, new NoticeArgument(ActionArgumentName, _playerActions.Describe(execution).ActionKey)));
			}
			else
			{
				_notices.PostFailure(execution.Failure, "failed:" + execution.ExecutionId);
			}
		}

		private void Show(ActionExecution execution)
		{
			ActionQueueEntry entry = _playerActions.Describe(execution);
			UnbindCancel();
			_cancelExecution = () => _playerActions.Cancel(entry.ActorId, entry.ExecutionId);
			_cancel.clicked += _cancelExecution;
			_tracked = execution;
			string label = _text.Get(entry.ActionKey);
			ActionIcon.Show(_icon, execution.Command.ActionId);
			_action.text = execution.Stage == ActionStage.Approach ? _text.Format(StatusApproachKey, new TextArguments().Text(ActionArgumentName, label)) : label;
			_panel.tooltip = entry.TargetKey == null ? _action.text : _action.text + "\n" + _text.Get(entry.TargetKey);
			bool performing = entry.Stage != ActionStage.Approach;
			_fill.parent.EnableInClassList(HiddenClass, !performing);
			_fill.style.width = Length.Percent(entry.Progress * 100f);
			_panel.RemoveFromClassList(HiddenClass);
		}

		private void UnbindCancel()
		{
			if (_cancel != null && _cancelExecution != null)
			{
				_cancel.clicked -= _cancelExecution;
				_cancelExecution = null;
			}
		}
	}
}
