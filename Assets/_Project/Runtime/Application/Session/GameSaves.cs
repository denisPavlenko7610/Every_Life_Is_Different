using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Simulation.Clock;

namespace LifeSim.Application.Session
{
	public enum LoadOutcome
	{
		Ready,
		ReadyFromOlderSave,
		Missing,
		Incompatible,
		Failed
	}

	public interface ISavedGames
	{
		string SceneName { get; }

		bool HasSave { get; }

		SavedLife LatestLife();

		IReadOnlyList<SavedLife> Lives();

		LoadOutcome PrepareLoad();

		LoadOutcome PrepareLoad(string lifeId);

		void CancelLoad();
	}

	public sealed class SavedLife
	{
		public SavedLife(string lifeId, GameDateTime gameTime, DateTime savedAtUtc)
		{
			LifeId = lifeId;
			GameTime = gameTime;
			SavedAtUtc = savedAtUtc;
		}

		public string LifeId { get; }

		public GameDateTime GameTime { get; }

		public DateTime SavedAtUtc { get; }
	}

	public interface ISessionSaver
	{
		bool Save();

		bool Autosave();
	}

	public sealed class SessionOrigin
	{
		public SessionOrigin(string lifeId, bool isFromOlderSave)
		{
			LifeId = lifeId;
			IsFromOlderSave = isFromOlderSave;
		}

		public string LifeId { get; }

		public bool IsFromOlderSave { get; }
	}
}
