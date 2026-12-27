using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Application.World;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Infrastructure.Content;
using LifeSim.Infrastructure.Persistence;

namespace LifeSim.Bootstrap
{
	public sealed class SavedGames : ISavedGames
	{
		private const string TownSceneName = "Willowbrook";

		private readonly SaveSlotStore _store;
		private readonly string _lifeId;

		public SavedGames(SaveSlotStore store, string lifeId = null)
		{
			_store = store;
			_lifeId = lifeId;
		}

		public string SceneName => TownSceneName;

		public bool HasSave => Slots().Count > 0;

		public static GameDataCatalog LoadCatalog(GameDataDefinitionsAsset definitions)
		{
			return GameDataDefinitionLoader.LoadWithSceneDefinitions(
				definitions,
				TownVisits.EntranceItem(),
				TownVisits.VisitAction(),
				FoodActionHandler.CreateBuyFoodActionDefinition());
		}

		public static SaveSlotStore CreateStore(GameDataCatalog catalog)
		{
			return SaveSlotStore.CreateDefault(catalog, SaveVersions.Generator, SaveVersions.Content);
		}

		public LoadOutcome PrepareLoad()
		{
			LoadOutcome newestFailure = LoadOutcome.Missing;

			foreach (string slotId in Slots())
			{
				SaveSlotLoadResult result = _store.Load(slotId);

				if (result.Succeeded)
				{
					bool isOlder = result.UsedBackup || newestFailure != LoadOutcome.Missing;
					PendingLoad.Create(result.Snapshot, isOlder);

					return isOlder ? LoadOutcome.ReadyFromOlderSave : LoadOutcome.Ready;
				}

				if (newestFailure == LoadOutcome.Missing)
				{
					newestFailure = result.Status switch
					{
						SaveLoadStatus.Missing => LoadOutcome.Missing,
						SaveLoadStatus.Incompatible => LoadOutcome.Incompatible,
						_ => LoadOutcome.Failed
					};
				}
			}

			return newestFailure;
		}

		public void CancelLoad()
		{
			PendingLoad.Discard();
		}

		private List<string> Slots()
		{
			List<string> slots = new List<string>();

			foreach (string slotId in _store.SlotsByNewest())
			{
				if (_lifeId == null || LifeSlots.BelongsTo(slotId, _lifeId))
				{
					slots.Add(slotId);
				}
			}

			return slots;
		}
	}
}
