using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Economy;
using LifeSim.Gameplay.Simulation.Clock;

namespace LifeSim.Application.Text
{
	public sealed class TextArguments
	{
		private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);

		internal enum EntryKind
		{
			Text,
			Integer,
			Money,
			Percent,
			ClockTime
		}

		public int Count => _entries.Count;

		public bool Contains(string name)
		{
			return _entries.ContainsKey(name);
		}

		public TextArguments Text(string name, string value)
		{
			return Set(name, new Entry(EntryKind.Text, value ?? string.Empty, 0, 0m));
		}

		public TextArguments Integer(string name, long value)
		{
			return Set(name, new Entry(EntryKind.Integer, null, value, 0m));
		}

		public TextArguments Money(string name, Money value)
		{
			return Set(name, new Entry(EntryKind.Money, null, value.MinorUnits, 0m));
		}

		public TextArguments Percent(string name, decimal percentPoints)
		{
			return Set(name, new Entry(EntryKind.Percent, null, 0, percentPoints));
		}

		public TextArguments Time(string name, GameDateTime value)
		{
			return Set(name, new Entry(EntryKind.ClockTime, null, value.MinuteOfDay, 0m));
		}

		internal bool TryGet(string name, out Entry entry)
		{
			return _entries.TryGetValue(name, out entry);
		}

		private TextArguments Set(string name, Entry entry)
		{
			if (string.IsNullOrEmpty(name))
			{
				throw new ArgumentException("Argument name must not be empty.", nameof(name));
			}

			_entries[name] = entry;

			return this;
		}

		internal readonly struct Entry
		{
			public Entry(EntryKind kind, string text, long whole, decimal fraction)
			{
				Kind = kind;
				Text = text;
				Whole = whole;
				Fraction = fraction;
			}

			public EntryKind Kind { get; }

			public string Text { get; }

			public long Whole { get; }

			public decimal Fraction { get; }
		}
	}
}
