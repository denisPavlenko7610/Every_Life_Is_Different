using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Characters;
using NUnit.Framework;

namespace LifeSim.Tests
{
	[TestFixture]
	public sealed class CharacterDefinitionTests
	{
		[Test]
		public void Definition_CopiesAndExposesReadOnlyIdentityLists()
		{
			List<string> traits = new List<string> { "creative" };
			CharacterDefinition definition = new CharacterDefinition("actor.a", "Alex", "appearance.men.casual", traits, new[] { "freedom" }, new[] { "books" });

			traits[0] = "frugal";

			Assert.That(definition.Id, Is.EqualTo("actor.a"));
			Assert.That(definition.Name, Is.EqualTo("Alex"));
			Assert.That(definition.AppearanceId, Is.EqualTo("appearance.men.casual"));
			Assert.That(definition.Traits, Is.EqualTo(new[] { "creative" }));
			Assert.That(definition.Values, Is.EqualTo(new[] { "freedom" }));
			Assert.That(definition.Interests, Is.EqualTo(new[] { "books" }));
			Assert.Throws<NotSupportedException>(() => ((IList<string>)definition.Traits).Add("sociable"));
		}

		[Test]
		public void Definition_RejectsMissingAndDuplicateIds()
		{
			Assert.Throws<ArgumentException>(() => new CharacterDefinition(" ", "Alex", "appearance.men.casual", new string[0], new string[0], new string[0]));
			Assert.Throws<ArgumentException>(() => new CharacterDefinition("actor.a", "Alex", " ", new string[0], new string[0], new string[0]));
			Assert.Throws<ArgumentException>(() => new CharacterDefinition("actor.a", "Alex", "appearance.men.casual", new[] { "creative", "creative" }, new string[0], new string[0]));
		}

		[Test]
		public void DefinitionSnapshot_RestoresAnIndependentDefinition()
		{
			CharacterDefinition definition = new CharacterDefinition("actor.a", "Alex", "appearance.men.casual", new[] { "creative" }, new[] { "freedom" }, new[] { "books" });
			CharacterRegistry registry = new CharacterRegistry(ActionTestWorld.Rules());
			registry.Register(definition, CharacterControl.Player, "account.actor.a");
			CharacterRegistrySnapshot snapshot = registry.CaptureSnapshot();
			CharacterRegistry restored = new CharacterRegistry(ActionTestWorld.Rules());

			Assert.That(restored.TryRestoreSnapshot(snapshot), Is.True);
			Assert.That(restored.Get("actor.a").Definition.Name, Is.EqualTo("Alex"));
			Assert.That(restored.Get("actor.a").Definition.Traits, Is.EqualTo(new[] { "creative" }));
			Assert.That(restored.Get("actor.a").Definition.AgeGroup, Is.EqualTo(CharacterAgeGroup.Unknown));
		}

		[Test]
		public void DefinitionSnapshot_PreservesMinorAgeGroup()
		{
			CharacterDefinition definition = new CharacterDefinition(
				"actor.a",
				"Alex",
				"appearance.men.casual",
				new string[0],
				new string[0],
				new string[0],
				CharacterAgeGroup.Minor);
			CharacterRegistry registry = new CharacterRegistry(ActionTestWorld.Rules());
			registry.Register(definition, CharacterControl.Player, "account.actor.a");
			CharacterRegistry restored = new CharacterRegistry(ActionTestWorld.Rules());

			Assert.That(restored.TryRestoreSnapshot(registry.CaptureSnapshot()), Is.True);
			Assert.That(restored.Get("actor.a").Definition.AgeGroup, Is.EqualTo(CharacterAgeGroup.Minor));
		}
	}
}