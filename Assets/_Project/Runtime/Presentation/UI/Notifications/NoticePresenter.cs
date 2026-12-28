using System;
using LifeSim.Application.Text;
using LifeSim.Gameplay.Actions;
using LifeSim.Presentation.UI.Interaction;
using LifeSim.Presentation.UI.Settings;
using UnityEngine;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Notifications
{
	public sealed class NoticePresenter
	{
		private TextService _text;
		private GameSettings _settings;
		private VisualElement _stack;
		private NoticeStackView _view;

		public NoticeQueue Queue { get; private set; }

		public string NewestText => _view?.NewestText;

		private static double Now => Time.unscaledTimeAsDouble;

		public void Bind(TextService text, GameSettings settings)
		{
			_text = text;
			_settings = settings;
			DisposeView();
		}

		public void Attach(VisualElement stack)
		{
			_stack = stack;
		}

		public void EnsureView(float toastSeconds, float cooldownSeconds, bool isHostActive)
		{
			Queue ??= new NoticeQueue(toastSeconds, cooldownSeconds);

			if (_view == null && _stack != null && _text != null && isHostActive)
			{
				_view = new NoticeStackView(_stack, _text, Queue, () => Now);
			}
		}

		public void DisposeView()
		{
			_view?.Dispose();
			_view = null;
		}

		public void Post(Notice notice)
		{
			if (notice.Kind == NoticeKind.Success && _settings != null && !_settings.SuccessNotices)
			{
				return;
			}

			Queue?.Post(notice, Now);
		}

		public void PostFailure(ActionFailure failure, string factId)
		{
			string key = ActionMessages.KeyFor(failure);

			if (key != null)
			{
				string hint = ActionMessages.HintKeyFor(failure);
				Post(new Notice(NoticeKind.Error, NoticeCategories.Action, key, hint, factId, factId, hint != null));
			}
		}

		public void Tick()
		{
			Queue?.Tick(Now);
		}

		public void Clear()
		{
			Queue?.Clear();
		}
	}
}
