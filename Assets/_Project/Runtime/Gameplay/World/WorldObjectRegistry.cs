using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Content;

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

		public WorldObject Register(string instanceId, string definitionId, IEnumerable<string> slotIds)
		{
			DefinitionValidation.RequireId(instanceId, nameof(instanceId));
			DefinitionValidation.RequireText(definitionId, nameof(definitionId));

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

			WorldObject worldObject = new WorldObject(instanceId, definitionId, slots);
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
	}
}
