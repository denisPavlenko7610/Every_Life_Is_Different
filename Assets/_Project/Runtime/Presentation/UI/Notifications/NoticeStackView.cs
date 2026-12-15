using System;
using System.Collections.Generic;
using LifeSim.Application.Text;
using UnityEngine.UIElements;

namespace LifeSim.Presentation.UI.Notifications
{
	public sealed class NoticeStackView : IDisposable
	{
		private const string WithHintKey = "msg.with_hint";
		private const string CloseKey = "common.close";
		private const string ReasonArgument = "reason";
		private const string HintArgument = "hint";
		private const string CountSeparator = "  ×";

		private readonly VisualElement _layer;
		private readonly TextService _text;
		private readonly NoticeQueue _queue;
		private readonly Func<double> _now;
		private readonly List<Label> _labels = new List<Label>();

		public NoticeStackView(VisualElement layer, TextService text, NoticeQueue queue, Func<double> now)
		{
			_layer = layer ?? throw new ArgumentNullException(nameof(layer));
			_text = text ?? throw new ArgumentNullException(nameof(text));
			_queue = queue ?? throw new ArgumentNullException(nameof(queue));
			_now = now ?? throw new ArgumentNullException(nameof(now));
			_queue.Changed += Render;
			_text.LanguageChanged += OnLanguageChanged;
			Render();
		}

		public string NewestText => _labels.Count == 0 ? null : _labels[_labels.Count - 1].text;

		public string Describe(NoticeEntry entry)
		{
			Notice notice = entry.Notice;
			string message;

			if (notice.Arguments.Count == 0)
			{
				message = _text.Get(notice.MessageKey);
			}
			else
			{
				TextArguments arguments = new TextArguments();

				foreach (NoticeArgument argument in notice.Arguments)
				{
					arguments.Text(argument.Name, _text.Get(argument.TextKey));
				}

				message = _text.Format(notice.MessageKey, arguments);
			}

			if (notice.HintKey != null)
			{
				message = _text.Format(WithHintKey, new TextArguments().Text(ReasonArgument, message).Text(HintArgument, _text.Get(notice.HintKey)));
			}

			return entry.Count > 1 ? message + CountSeparator + entry.Count : message;
		}

		public void Dispose()
		{
			_queue.Changed -= Render;
			_text.LanguageChanged -= OnLanguageChanged;
			_layer.Clear();
			_labels.Clear();
		}

		private void OnLanguageChanged(string language)
		{
			Render();
		}

		private void Render()
		{
			_layer.Clear();
			_labels.Clear();

			foreach (NoticeEntry entry in _queue.Visible)
			{
				_layer.Add(CreateCard(entry));
			}
		}

		private VisualElement CreateCard(NoticeEntry entry)
		{
			VisualElement card = new VisualElement { name = "notice" };
			card.AddToClassList("notice");
			card.AddToClassList("toast-surface");
			card.AddToClassList("notice--" + entry.Notice.Kind.ToString().ToLowerInvariant());
			VisualElement accent = new VisualElement { pickingMode = PickingMode.Ignore };
			accent.AddToClassList("notice__accent");
			card.Add(accent);
			Label label = new Label(Describe(entry)) { name = "notice-text", pickingMode = PickingMode.Ignore };
			label.AddToClassList("notice__text");
			card.Add(label);
			Button close = new Button(() => _queue.Dismiss(entry, _now())) { name = "notice-close", text = "×", tooltip = _text.Get(CloseKey) };
			close.AddToClassList("notice__close");
			card.Add(close);
			_labels.Add(label);

			return card;
		}
	}
}
