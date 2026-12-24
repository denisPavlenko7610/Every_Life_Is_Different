using System;

namespace LifeSim.Infrastructure.Persistence
{
	public static class LifeSlots
	{
		private const string LifeIdFormat = "N";
		private const string AutosaveSuffix = "-auto";

		public static string NewLifeId()
		{
			return Guid.NewGuid().ToString(LifeIdFormat);
		}

		public static string ManualOf(string lifeId)
		{
			return lifeId;
		}

		public static string AutosaveOf(string lifeId)
		{
			return lifeId + AutosaveSuffix;
		}

		public static bool BelongsTo(string slotId, string lifeId)
		{
			return slotId == ManualOf(lifeId) || slotId == AutosaveOf(lifeId);
		}
	}
}
