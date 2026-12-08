using LifeSim.Gameplay.Characters;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.Needs;
using LifeSim.Gameplay.World;

namespace LifeSim.Tests
{
	internal static class ActionTestWorld
	{
		public static NeedsRules Rules()
		{
			return new NeedsRules(new[] { 3m, 4m, 2.5m, 2m, 2.5m }, 30m, 15m, 75m);
		}

		public static GameDataCatalog Catalog(params ActionDefinition[] actions)
		{
			return new GameDataCatalog(new ItemDefinition[0], new FoodDefinition[0], new RecipeDefinition[0], actions, new ParameterDefinition[0]);
		}

		public static GameDataCatalog ItemCatalog(params string[] definitionIds)
		{
			ItemDefinition[] items = new ItemDefinition[definitionIds.Length];

			for (int index = 0; index < definitionIds.Length; index++)
			{
				items[index] = new ItemDefinition(definitionIds[index], "furniture", 0, 1, 0, 1m, 1m, "floor", new string[0], EditionAvailability.AllEditions);
			}

			return new GameDataCatalog(items, new FoodDefinition[0], new RecipeDefinition[0], new ActionDefinition[0], new ParameterDefinition[0]);
		}

		public static WorldObjectRegistry Objects(params (string Target, string Slot)[] objects)
		{
			string[] definitionIds = new string[objects.Length];

			for (int index = 0; index < objects.Length; index++)
			{
				definitionIds[index] = objects[index].Target;
			}

			WorldObjectRegistry registry = new WorldObjectRegistry(ItemCatalog(definitionIds));

			foreach ((string Target, string Slot) item in objects)
			{
				registry.Register(item.Target, item.Target, new[] { item.Slot });
			}

			return registry;
		}

		public static CharacterRegistry Characters(params string[] ids)
		{
			CharacterRegistry registry = new CharacterRegistry(Rules());

			foreach (string id in ids)
			{
				registry.Register(id, CharacterControl.Npc, "account." + id);
			}

			return registry;
		}
	}
}
