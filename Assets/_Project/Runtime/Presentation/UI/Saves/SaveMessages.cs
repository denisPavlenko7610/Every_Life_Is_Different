using LifeSim.Application.Session;

namespace LifeSim.Presentation.UI.Saves
{
	public static class SaveMessages
	{
		public const string SavedKey = "save.saved";
		public const string SaveFailedKey = "error.save";
		public const string OlderLoadedKey = "save.older_loaded";

		private const string NoSavesKey = "save.no_saves";
		private const string LoadFailedKey = "error.load";
		private const string IncompatibleKey = "error.save_incompatible";

		public static string FailureKeyOf(LoadOutcome outcome)
		{
			return outcome switch
			{
				LoadOutcome.Ready => null,
				LoadOutcome.ReadyFromOlderSave => null,
				LoadOutcome.Missing => NoSavesKey,
				LoadOutcome.Incompatible => IncompatibleKey,
				_ => LoadFailedKey
			};
		}
	}
}
