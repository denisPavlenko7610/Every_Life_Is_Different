using LifeSim.Application.Session;
using LifeSim.Infrastructure.Persistence;
using UnityEngine;

namespace LifeSim.Bootstrap
{
	public sealed class SessionSaver : ISessionSaver
	{
		private readonly GameSession _session;
		private readonly SaveSlotStore _store;
		private readonly SessionOrigin _origin;

		public SessionSaver(GameSession session, SaveSlotStore store, SessionOrigin origin)
		{
			_session = session;
			_store = store;
			_origin = origin;
		}

		public bool Save()
		{
			return Write(LifeSlots.ManualOf(_origin.LifeId));
		}

		public bool Autosave()
		{
			return Write(LifeSlots.AutosaveOf(_origin.LifeId));
		}

		private bool Write(string slotId)
		{
			SaveMetadata metadata = new SaveMetadata(_session.Settings.Seed, SaveVersions.Generator, SaveVersions.Content,
				UnityEngine.Application.version, _origin.LifeId, _session.PlayerActorId);
			SaveWriteResult result = _store.Save(slotId, _session.CaptureSnapshot(metadata));

			if (!result.Succeeded)
			{
				Debug.LogWarning("The game was not saved: " + result.Status + " " + result.ErrorCode);
			}

			return result.Succeeded;
		}
	}
}
