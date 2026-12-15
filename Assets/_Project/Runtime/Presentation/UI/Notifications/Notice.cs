using System;
using System.Collections.Generic;

namespace LifeSim.Presentation.UI.Notifications
{
	public enum NoticeKind
	{
		Info,
		Success,
		Error
	}

	public readonly struct NoticeArgument
	{
		public NoticeArgument(string name, string textKey)
		{
			Name = name;
			TextKey = textKey;
		}

		public string Name { get; }

		public string TextKey { get; }
	}

	public sealed class Notice
	{
		private readonly NoticeArgument[] _arguments;

		public Notice(NoticeKind kind, string category, string messageKey, string hintKey = null, string correlationId = null,
			string factId = null, bool requiresAction = false, params NoticeArgument[] arguments)
		{
			if (string.IsNullOrWhiteSpace(category))
			{
				throw new ArgumentException("A notice needs a category.", nameof(category));
			}

			if (string.IsNullOrWhiteSpace(messageKey))
			{
				throw new ArgumentException("A notice needs a message key.", nameof(messageKey));
			}

			Kind = kind;
			Category = category;
			MessageKey = messageKey;
			HintKey = hintKey;
			CorrelationId = correlationId;
			FactId = factId;
			RequiresAction = requiresAction;
			_arguments = arguments ?? Array.Empty<NoticeArgument>();
			GroupKey = BuildGroupKey();
		}

		public NoticeKind Kind { get; }

		public string Category { get; }

		public string MessageKey { get; }

		public string HintKey { get; }

		public string CorrelationId { get; }

		public string FactId { get; }

		public bool RequiresAction { get; }

		public IReadOnlyList<NoticeArgument> Arguments => _arguments;

		public string GroupKey { get; }

		private string BuildGroupKey()
		{
			string key = Kind + "|" + Category + "|" + MessageKey + "|" + HintKey;

			foreach (NoticeArgument argument in _arguments)
			{
				key += "|" + argument.Name + "=" + argument.TextKey;
			}

			return key;
		}
	}
}
