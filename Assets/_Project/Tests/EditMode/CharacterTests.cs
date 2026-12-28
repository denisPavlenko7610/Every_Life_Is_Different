using System;
using System.Reflection;
using LifeSim.Gameplay.Characters;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class CharacterTests
	{
		private static CharacterDefinition CreateDefinition()
		{
			return new CharacterDefinition("actor.a", "Alex", "appearance.men.casual", new string[0], new string[0], new string[0]);
		}

		private static CharacterState CreateState()
		{
			CharacterRegistry characters = new CharacterRegistry(ActionTestWorld.Rules());

			return characters.Register("actor.a", CharacterControl.Npc, "account.a").State;
		}

		private static ConstructorInfo GetCharacterConstructor()
		{
			ConstructorInfo constructor = typeof(Character).GetConstructor(
				BindingFlags.Instance | BindingFlags.NonPublic,
				null,
				new[] { typeof(CharacterDefinition), typeof(CharacterControl), typeof(CharacterState) },
				null);

			Assert.That(constructor, Is.Not.Null);

			return constructor;
		}

		[Test]
		public void ConstructorRejectsNullDefinition()
		{
			TargetInvocationException exception = Assert.Throws<TargetInvocationException>(() => GetCharacterConstructor()
				.Invoke(new object[] { null, CharacterControl.Player, CreateState() }));

			Assert.That(exception.InnerException, Is.TypeOf<ArgumentNullException>());
			Assert.That(((ArgumentNullException)exception.InnerException).ParamName, Is.EqualTo("definition"));
		}

		[Test]
		public void ConstructorRejectsNullState()
		{
			TargetInvocationException exception = Assert.Throws<TargetInvocationException>(() => GetCharacterConstructor()
				.Invoke(new object[] { CreateDefinition(), CharacterControl.Player, null }));

			Assert.That(exception.InnerException, Is.TypeOf<ArgumentNullException>());
			Assert.That(((ArgumentNullException)exception.InnerException).ParamName, Is.EqualTo("state"));
		}

		[Test]
		public void ConstructorStoresValidData()
		{
			CharacterDefinition definition = CreateDefinition();
			CharacterState state = CreateState();
			Character character = (Character)GetCharacterConstructor().Invoke(new object[] { definition, CharacterControl.Player, state });

			Assert.That(character.Definition, Is.SameAs(definition));
			Assert.That(character.State, Is.SameAs(state));
			Assert.That(character.Control, Is.EqualTo(CharacterControl.Player));
			Assert.That(character.Id, Is.EqualTo("actor.a"));
			Assert.That(character.Name, Is.EqualTo("Alex"));
			Assert.That(character.AppearanceId, Is.EqualTo("appearance.men.casual"));
			Assert.That(character.AccountId, Is.EqualTo("account.a"));
		}
	}
}