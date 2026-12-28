using System.Collections.Generic;
using System.Collections.ObjectModel;
using LifeSim.Gameplay.Simulation;

namespace LifeSim.Gameplay.World
{
	public enum WorldObjectAccess
	{
		Accessible,
		Inaccessible
	}

	public sealed class WorldObject
	{
		public const string NoHome = "";

		private readonly ReadOnlyCollection<string> _slotIds;

		internal WorldObject(
			string instanceId,
			string definitionId,
			IList<string> slotIds,
			WorldObjectAccess access,
			WorldPosition? approachPosition,
			string homeId)
		{
			InstanceId = instanceId;
			DefinitionId = definitionId;
			Access = access;
			HomeId = homeId;
			HasApproachPosition = approachPosition.HasValue;
			ApproachPosition = approachPosition.GetValueOrDefault();
			_slotIds = new ReadOnlyCollection<string>(new List<string>(slotIds));
		}

		public string InstanceId { get; }

		public string DefinitionId { get; }

		public WorldObjectAccess Access { get; }

		public bool IsAccessible => Access == WorldObjectAccess.Accessible;

		public string HomeId { get; }

		public bool HasApproachPosition { get; }

		public WorldPosition ApproachPosition { get; }

		public IReadOnlyList<string> SlotIds => _slotIds;

		public bool IsForeignTo(string homeId)
		{
			return HomeId != NoHome && !string.IsNullOrEmpty(homeId) && HomeId != homeId;
		}

		public bool HasSlot(string slotId)
		{
			return slotId != null && _slotIds.Contains(slotId);
		}
	}
}
