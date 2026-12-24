using System.Collections.Generic;
using LifeSim.Editor.Animation;
using LifeSim.Editor.Characters;
using LifeSim.Presentation.Animation;
using LifeSim.Presentation.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Tests
{
	public sealed class CharacterPrefabAssetsTests
	{
		private const float ShortestPerson = 1.2f;
		private const float TallestPerson = 2.2f;

		private static IEnumerable<string> Names()
		{
			foreach (string modelPath in CharacterPrefabBuilder.ModelPaths())
			{
				yield return CharacterPrefabBuilder.NameOf(modelPath);
			}
		}

		[Test]
		public void DefaultCharactersAreInTheSourcePack()
		{
			CollectionAssert.IsSubsetOf(new[] { CharacterPrefabBuilder.DefaultWoman, CharacterPrefabBuilder.DefaultMan }, new List<string>(Names()));
		}

		[TestCaseSource(nameof(Names))]
		public void CharacterIsAnimatedTexturedAndHumanSized(string name)
		{
			GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPrefabBuilder.PrefabPath(name));

			Assert.IsNotNull(prefab);
			Assert.IsNotNull(prefab.GetComponent<CharacterView>());
			Assert.That(prefab.GetComponent<CapsuleCollider>().height, Is.InRange(ShortestPerson, TallestPerson));

			Animator animator = prefab.GetComponentInChildren<Animator>(true);
			CharacterClipPlayer clips = prefab.GetComponentInChildren<CharacterClipPlayer>(true);

			Assert.IsTrue(animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman);
			Assert.That(CharacterBones.FindHead(prefab.transform).name, Does.EndWith("Head"));

			foreach (string key in HouseholdAnimationBuilder.ClipKeys())
			{
				Assert.IsTrue(clips.Has(key), key);
			}

			foreach (Renderer renderer in prefab.GetComponentsInChildren<Renderer>(true))
			{
				foreach (Material material in renderer.sharedMaterials)
				{
					Assert.IsNotNull(material);
					Assert.IsNotNull(material.GetTexture("_BaseMap"), material.name);
				}
			}
		}
	}
}
