using System;
using System.Collections.Generic;
using LifeSim.Application.Session;
using LifeSim.Application.World;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Simulation.Clock;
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

		public bool HasSave => Slots(_lifeId).Count > 0;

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

		public SavedLife LatestLife()
		{
			foreach (SavedLife life in ReadLives())
			{
				return life;
			}

			return null;
		}

		public IReadOnlyList<SavedLife> Lives()
		{
			return new List<SavedLife>(ReadLives());
		}

		public LoadOutcome PrepareLoad()
		{
			return PrepareLoad(_lifeId);
		}

		public LoadOutcome PrepareLoad(string lifeId)
		{
			LoadOutcome newestFailure = LoadOutcome.Missing;

			foreach (string slotId in Slots(lifeId))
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

		private IEnumerable<SavedLife> ReadLives()
		{
			HashSet<string> listed = new HashSet<string>(StringComparer.Ordinal);

			foreach (string slotId in Slots(_lifeId))
			{
				string lifeId = LifeSlots.LifeOf(slotId);

				if (listed.Contains(lifeId))
				{
					continue;
				}

				SaveSlotLoadResult result = _store.Load(slotId);

				if (!result.Succeeded || !_store.TryGetSavedTime(slotId, out DateTime savedAt))
				{
					continue;
				}

				listed.Add(lifeId);
				GameClockSnapshot clock = result.Snapshot.Clock;

				yield return new SavedLife(lifeId, GameCalendar.At(clock.Tick, clock.EpochDayOfWeek), savedAt);
			}
		}

		private List<string> Slots(string lifeId)
		{
			List<string> slots = new List<string>();

			foreach (string slotId in _store.SlotsByNewest())
			{
				if (lifeId == null || LifeSlots.BelongsTo(slotId, lifeId))
				{
					slots.Add(slotId);
				}
			}

			return slots;
		}
	}
}
