using System.Collections.Generic;
using LifeSim.Presentation.Characters;
using NUnit.Framework;
using UnityEditor;

namespace LifeSim.Tests
{
	public sealed class CharacterCatalogTests
	{
		[Test]
		public void RocketboxPresetsResolveToUniqueCharacterPrefabs()
		{
			CharacterCatalog catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(
				"Assets/_Project/Content/Definitions/RocketboxCharacters.asset"
			);
			Assert.That(catalog, Is.Not.Null);
			Assert.That(catalog.Entries, Has.Count.EqualTo(115));

			HashSet<string> ids = new HashSet<string>(System.StringComparer.Ordinal);
			int children = 0;

			foreach (CharacterCatalog.Entry entry in catalog.Entries)
			{
				Assert.That(entry.Id, Is.Not.Empty);
				Assert.That(ids.Add(entry.Id), Is.True, entry.Id);
				Assert.That(entry.Prefab, Is.Not.Null, entry.Id);
				Assert.That(entry.Prefab.GetComponent<CharacterView>(), Is.Not.Null, entry.Id);
				Assert.That(catalog.Get(entry.Id), Is.SameAs(entry));

				if (entry.AgeGroup == CharacterCatalog.Age.Child)
				{
					Assert.That(entry.PlayerEligible, Is.False, entry.Id);
					children++;
				}
			}

			Assert.That(children, Is.EqualTo(4));
			Assert.Throws<KeyNotFoundException>(() => catalog.Get("missing.character.preset"));
		}
	}
}