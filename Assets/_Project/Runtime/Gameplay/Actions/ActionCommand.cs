using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LifeSim.Gameplay.Actions
{
	public readonly struct ActionCommand
	{
		private readonly ReadOnlyCollection<ActionReservation> _reservations;

		public ActionCommand(string actorId, string targetId, string slotId, string actionId)
			: this(actorId, new[] { new ActionReservation(targetId, slotId) }, actionId)
		{
		}

		public ActionCommand(string actorId, IEnumerable<ActionReservation> reservations, string actionId)
		{
			if (string.IsNullOrWhiteSpace(actorId))
			{
				throw new ArgumentException("Actor id must not be empty.", nameof(actorId));
			}

			if (string.IsNullOrWhiteSpace(actionId))
			{
				throw new ArgumentException("Action id must not be empty.", nameof(actionId));
			}

			if (reservations == null)
			{
				throw new ArgumentNullException(nameof(reservations));
			}

			List<ActionReservation> copiedReservations = new List<ActionReservation>();
			HashSet<string> slotIds = new HashSet<string>(StringComparer.Ordinal);

			foreach (ActionReservation reservation in reservations)
			{
				if (string.IsNullOrWhiteSpace(reservation.TargetId) || string.IsNullOrWhiteSpace(reservation.SlotId))
				{
					throw new ArgumentException("Reservation target and slot ids must not be empty.", nameof(reservations));
				}

				if (!slotIds.Add(reservation.SlotId))
				{
					throw new ArgumentException("Reservation slot ids must be unique.", nameof(reservations));
				}

				copiedReservations.Add(reservation);
			}

			if (copiedReservations.Count == 0)
			{
				throw new ArgumentException("At least one reservation is required.", nameof(reservations));
			}

			ActorId = actorId;
			_reservations = new ReadOnlyCollection<ActionReservation>(copiedReservations);
			TargetId = _reservations[0].TargetId;
			SlotId = _reservations[0].SlotId;
			ActionId = actionId;
		}

		public string ActorId { get; }

		public string TargetId { get; }

		public string SlotId { get; }

		public string ActionId { get; }

		public IReadOnlyList<ActionReservation> Reservations => _reservations;
	}

	public readonly struct ActionReservation
	{
		public ActionReservation(string targetId, string slotId)
		{
			if (string.IsNullOrWhiteSpace(targetId))
			{
				throw new ArgumentException("Target id must not be empty.", nameof(targetId));
			}

			if (string.IsNullOrWhiteSpace(slotId))
			{
				throw new ArgumentException("Slot id must not be empty.", nameof(slotId));
			}

			TargetId = targetId;
			SlotId = slotId;
		}

		public string TargetId { get; }

		public string SlotId { get; }
	}

	[Serializable]
	public sealed class ActionReservationSnapshot
	{
		public string TargetId;
		public string SlotId;
	}
}
