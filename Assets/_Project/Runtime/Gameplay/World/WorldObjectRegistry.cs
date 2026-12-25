using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation;

namespace LifeSim.Gameplay.World
{
	public sealed class WorldObjectRegistry
	{
		private readonly GameDataCatalog _catalog;
		private readonly Dictionary<string, WorldObject> _byInstance = new Dictionary<string, WorldObject>(StringComparer.Ordinal);
		private readonly Dictionary<string, WorldObject> _bySlot = new Dictionary<string, WorldObject>(StringComparer.Ordinal);
		private readonly List<WorldObject> _ordered = new List<WorldObject>();

		public WorldObjectRegistry(GameDataCatalog catalog)
		{
			_catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
		}

		public event Action<WorldObject> Removed;

		public IReadOnlyList<WorldObject> All => _ordered;

		public WorldObject Register(
			string instanceId,
			string definitionId,
			IEnumerable<string> slotIds,
			WorldObjectAccess access = WorldObjectAccess.Accessible,
			WorldPosition? approachPosition = null,
			string homeId = WorldObject.NoHome)
		{
			DefinitionValidation.RequireId(instanceId, nameof(instanceId));
			DefinitionValidation.RequireText(definitionId, nameof(definitionId));

			if (!Enum.IsDefined(typeof(WorldObjectAccess), access))
			{
				throw new ArgumentOutOfRangeException(nameof(access), "Unknown access policy.");
			}

			if (homeId != WorldObject.NoHome)
			{
				DefinitionValidation.RequireId(homeId, nameof(homeId));
			}

			if (slotIds == null)
			{
				throw new ArgumentNullException(nameof(slotIds));
			}

			if (!_catalog.TryGetItem(definitionId, out ItemDefinition _))
			{
				throw new ArgumentException("Definition '" + definitionId + "' is not in the catalog.", nameof(definitionId));
			}

			if (_byInstance.ContainsKey(instanceId))
			{
				throw new InvalidOperationException("Object '" + instanceId + "' is already registered.");
			}

			List<string> slots = new List<string>();

			foreach (string slotId in slotIds)
			{
				DefinitionValidation.RequireId(slotId, nameof(slotIds));

				if (slots.Contains(slotId))
				{
					throw new InvalidOperationException("Slot '" + slotId + "' is listed twice for object '" + instanceId + "'.");
				}

				if (_bySlot.TryGetValue(slotId, out WorldObject owner))
				{
					throw new InvalidOperationException("Slot '" + slotId + "' already belongs to object '" + owner.InstanceId + "'.");
				}

				slots.Add(slotId);
			}

			WorldObject worldObject = new WorldObject(instanceId, definitionId, slots, access, approachPosition, homeId);
			_byInstance.Add(instanceId, worldObject);

			foreach (string slotId in slots)
			{
				_bySlot.Add(slotId, worldObject);
			}

			int index = _ordered.FindIndex(existing => string.CompareOrdinal(existing.InstanceId, instanceId) > 0);

			if (index < 0)
			{
				_ordered.Add(worldObject);
			}
			else
			{
				_ordered.Insert(index, worldObject);
			}

			return worldObject;
		}

		public bool Remove(string instanceId)
		{
			if (!TryGet(instanceId, out WorldObject worldObject))
			{
				return false;
			}

			_byInstance.Remove(instanceId);
			_ordered.Remove(worldObject);

			foreach (string slotId in worldObject.SlotIds)
			{
				_bySlot.Remove(slotId);
			}

			Removed?.Invoke(worldObject);

			return true;
		}

		public bool Contains(string instanceId)
		{
			return instanceId != null && _byInstance.ContainsKey(instanceId);
		}

		public bool TryGet(string instanceId, out WorldObject worldObject)
		{
			worldObject = null;

			return instanceId != null && _byInstance.TryGetValue(instanceId, out worldObject);
		}

		public WorldObject Get(string instanceId)
		{
			if (!TryGet(instanceId, out WorldObject worldObject))
			{
				throw new KeyNotFoundException("Object '" + instanceId + "' is not registered.");
			}

			return worldObject;
		}

		public bool TryGetOwnerOfSlot(string slotId, out WorldObject worldObject)
		{
			worldObject = null;

			return slotId != null && _bySlot.TryGetValue(slotId, out worldObject);
		}

		internal bool TryUpdateApproachPosition(string instanceId, WorldPosition approachPosition)
		{
			if (!TryGet(instanceId, out WorldObject current))
			{
				return false;
			}

			int index = _ordered.IndexOf(current);

			if (index < 0)
			{
				return false;
			}

			WorldObject updated = new WorldObject(
				current.InstanceId,
				current.DefinitionId,
				new List<string>(current.SlotIds),
				current.Access,
				approachPosition,
				current.HomeId);
			_byInstance[instanceId] = updated;
			_ordered[index] = updated;

			foreach (string slotId in updated.SlotIds)
			{
				_bySlot[slotId] = updated;
			}

			return true;
		}

		public WorldObjectRegistrySnapshot CaptureSnapshot()
		{
			List<WorldObjectSnapshot> objects = new List<WorldObjectSnapshot>();

			foreach (WorldObject worldObject in _ordered)
			{
				objects.Add(new WorldObjectSnapshot
				{
					InstanceId = worldObject.InstanceId,
					DefinitionId = worldObject.DefinitionId,
					SlotIds = CopySlotIds(worldObject.SlotIds),
					Access = worldObject.Access,
					HomeId = worldObject.HomeId,
					HasApproachPosition = worldObject.HasApproachPosition,
					ApproachPositionX = worldObject.ApproachPosition.X,
					ApproachPositionY = worldObject.ApproachPosition.Y,
					ApproachPositionZ = worldObject.ApproachPosition.Z
				});
			}

			return new WorldObjectRegistrySnapshot { Objects = objects.ToArray() };
		}

		public bool TryRestoreSnapshot(WorldObjectRegistrySnapshot snapshot)
		{
			if (snapshot == null || snapshot.Objects == null || _byInstance.Count > 0 || _bySlot.Count > 0 || _ordered.Count > 0)
			{
				return false;
			}

			WorldObjectRegistry restored = new WorldObjectRegistry(_catalog);

			try
			{
				foreach (WorldObjectSnapshot worldObject in snapshot.Objects)
				{
					if (worldObject == null || worldObject.SlotIds == null)
					{
						return false;
					}

					WorldPosition? approachPosition = worldObject.HasApproachPosition
						? new WorldPosition(worldObject.ApproachPositionX, worldObject.ApproachPositionY, worldObject.ApproachPositionZ)
						: (WorldPosition?)null;
					restored.Register(worldObject.InstanceId, worldObject.DefinitionId, worldObject.SlotIds, worldObject.Access, approachPosition,
						worldObject.HomeId ?? WorldObject.NoHome);
				}
			}
			catch (ArgumentException)
			{
				return false;
			}
			catch (InvalidOperationException)
			{
				return false;
			}

			_byInstance.Clear();
			_bySlot.Clear();
			_ordered.Clear();

			foreach (WorldObject worldObject in restored._ordered)
			{
				_byInstance.Add(worldObject.InstanceId, worldObject);
				_ordered.Add(worldObject);

				foreach (string slotId in worldObject.SlotIds)
				{
					_bySlot.Add(slotId, worldObject);
				}
			}

			return true;
		}

		private static string[] CopySlotIds(IReadOnlyList<string> slotIds)
		{
			string[] copied = new string[slotIds.Count];

			for (int index = 0; index < slotIds.Count; index++)
			{
				copied[index] = slotIds[index];
			}

			return copied;
		}
	}

	[Serializable]
	public sealed class WorldObjectRegistrySnapshot
	{
		public WorldObjectSnapshot[] Objects;
	}

	[Serializable]
	public sealed class WorldObjectSnapshot
	{
		public string InstanceId;
		public string DefinitionId;
		public string[] SlotIds;
		public WorldObjectAccess Access;
		public string HomeId;
		public bool HasApproachPosition;
		public float ApproachPositionX;
		public float ApproachPositionY;
		public float ApproachPositionZ;
	}
}
