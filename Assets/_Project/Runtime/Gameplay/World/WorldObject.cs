using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LifeSim.Gameplay.World
{
	public sealed class WorldObject
	{
		private readonly ReadOnlyCollection<string> _slotIds;

		internal WorldObject(string instanceId, string definitionId, IList<string> slotIds)
		{
			InstanceId = instanceId;
			DefinitionId = definitionId;
			_slotIds = new ReadOnlyCollection<string>(new List<string>(slotIds));
		}

		public string InstanceId { get; }

		public string DefinitionId { get; }

		public IReadOnlyList<string> SlotIds => _slotIds;

		public bool HasSlot(string slotId)
		{
			return slotId != null && _slotIds.Contains(slotId);
		}
	}
}
