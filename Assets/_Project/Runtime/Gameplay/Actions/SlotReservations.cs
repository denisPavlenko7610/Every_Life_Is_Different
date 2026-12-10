using System.Collections.Generic;

namespace LifeSim.Gameplay.Actions
{
	public sealed class SlotReservations
	{
		private readonly Dictionary<string, string> _owners = new Dictionary<string, string>();

		public int Count => _owners.Count;

		public bool IsAvailableFor(string slotId, string actorId)
		{
			return !_owners.TryGetValue(slotId, out string owner) || owner == actorId;
		}

		public bool TryReserve(string slotId, string actorId)
		{
			return TryReserveSlots(new[] { slotId }, actorId);
		}

		public bool TryReserve(IReadOnlyList<ActionReservation> reservations, string ownerId)
		{
			if (reservations == null)
			{
				throw new System.ArgumentNullException(nameof(reservations));
			}

			List<string> slotIds = new List<string>(reservations.Count);

			foreach (ActionReservation reservation in reservations)
			{
				slotIds.Add(reservation.SlotId);
			}

			return TryReserveSlots(slotIds, ownerId);
		}

		public bool Release(IReadOnlyList<ActionReservation> reservations, string ownerId)
		{
			if (reservations == null)
			{
				throw new System.ArgumentNullException(nameof(reservations));
			}

			bool released = false;

			foreach (ActionReservation reservation in reservations)
			{
				released |= Release(reservation.SlotId, ownerId);
			}

			return released;
		}

		public bool Release(string slotId, string actorId)
		{
			if (!_owners.TryGetValue(slotId, out string owner) || owner != actorId)
			{
				return false;
			}

			_owners.Remove(slotId);

			return true;
		}

		public string OwnerOf(string slotId)
		{
			return _owners.TryGetValue(slotId, out string owner) ? owner : null;
		}

		private bool TryReserveSlots(IReadOnlyList<string> slotIds, string ownerId)
		{
			if (string.IsNullOrWhiteSpace(ownerId))
			{
				throw new System.ArgumentException("Reservation owner id must not be empty.", nameof(ownerId));
			}

			if (slotIds == null || slotIds.Count == 0)
			{
				throw new System.ArgumentException("At least one slot is required.", nameof(slotIds));
			}

			HashSet<string> uniqueSlots = new HashSet<string>();

			for (int index = 0; index < slotIds.Count; index++)
			{
				string slotId = slotIds[index];

				if (string.IsNullOrWhiteSpace(slotId) || !uniqueSlots.Add(slotId))
				{
					throw new System.ArgumentException("Slot ids must be non-empty and unique.", nameof(slotIds));
				}

				if (_owners.TryGetValue(slotId, out string currentOwner) && currentOwner != ownerId)
				{
					return false;
				}
			}

			for (int index = 0; index < slotIds.Count; index++)
			{
				_owners[slotIds[index]] = ownerId;
			}

			return true;
		}
	}
}
