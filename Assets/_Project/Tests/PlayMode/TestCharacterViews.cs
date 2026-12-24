using LifeSim.Bootstrap;
using LifeSim.Gameplay.Characters;
using LifeSim.Presentation.Characters;
using LifeSim.Presentation.Interaction;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using RD.DependencyInjection;

namespace LifeSim.PlayModeTests
{
	public static class TestCharacterViews
	{
		public const string PrefabPath = "Assets/_Project/Prefabs/Characters/character_female_adult_17.prefab";

		public static CharacterView SpawnNearPlayer(Character character)
		{
			InteractionController player = Object.FindAnyObjectByType<InteractionController>();
			Assert.IsNotNull(player, "The scene has no player controller to spawn next to.");

			return Spawn(character, player.transform.position);
		}

		public static CharacterView Spawn(Character character, Vector3 position)
		{
			InteractionPrototypeScope scope = Object.FindAnyObjectByType<InteractionPrototypeScope>();
			Assert.IsNotNull(scope);
			CharacterViewFactory factory = scope.Container.Resolve<CharacterViewFactory>();
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
			Assert.IsNotNull(prefab, PrefabPath);

			return factory.Create(character, prefab, position, Quaternion.identity);
		}
	}
}
