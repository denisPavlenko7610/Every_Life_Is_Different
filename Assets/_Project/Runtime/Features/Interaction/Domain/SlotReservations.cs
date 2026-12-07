using System.Collections.Generic;

namespace LifeSim.Interaction.Domain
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
			if (!IsAvailableFor(slotId, actorId))
			{
				return false;
			}

			_owners[slotId] = actorId;

			return true;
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
	}
}
