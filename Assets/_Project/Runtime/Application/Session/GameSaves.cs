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

		LoadOutcome PrepareLoad();

		void CancelLoad();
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
