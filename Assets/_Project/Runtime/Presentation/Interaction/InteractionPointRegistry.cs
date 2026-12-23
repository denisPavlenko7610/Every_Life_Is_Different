using System;
using System.Collections.Generic;

namespace LifeSim.Presentation.Interaction
{
	public sealed class InteractionPointRegistry
	{
		private readonly Dictionary<string, Dictionary<string, InteractionPoint>> _byTarget = new Dictionary<string, Dictionary<string, InteractionPoint>>(StringComparer.Ordinal);

		public void Register(InteractionPoint point)
		{
			if (point == null)
			{
				throw new ArgumentNullException(nameof(point));
			}

			if (string.IsNullOrWhiteSpace(point.TargetId) || string.IsNullOrWhiteSpace(point.SlotId))
			{
				throw new ArgumentException("Interaction point target and slot ids must not be empty.", nameof(point));
			}

			if (!_byTarget.TryGetValue(point.TargetId, out Dictionary<string, InteractionPoint> slots))
			{
				slots = new Dictionary<string, InteractionPoint>(StringComparer.Ordinal);
				_byTarget.Add(point.TargetId, slots);
			}

			if (slots.ContainsKey(point.SlotId))
			{
				throw new InvalidOperationException("Interaction point for target '" + point.TargetId + "' and slot '" + point.SlotId + "' is already registered.");
			}

			slots.Add(point.SlotId, point);
		}

		public bool Remove(InteractionPoint point)
		{
			if (point == null || !_byTarget.TryGetValue(point.TargetId, out Dictionary<string, InteractionPoint> slots) || !slots.Remove(point.SlotId))
			{
				return false;
			}

			if (slots.Count == 0)
			{
				_byTarget.Remove(point.TargetId);
			}

			return true;
		}

		public bool TryGet(string targetId, string slotId, out InteractionPoint point)
		{
			point = null;

			return targetId != null && slotId != null
				&& _byTarget.TryGetValue(targetId, out Dictionary<string, InteractionPoint> slots)
				&& slots.TryGetValue(slotId, out point);
		}
	}
}