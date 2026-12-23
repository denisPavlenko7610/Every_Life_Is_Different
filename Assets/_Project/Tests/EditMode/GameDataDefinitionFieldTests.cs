using System;
using LifeSim.Infrastructure.Content;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class GameDataDefinitionFieldTests
	{
		[TestCase(null)]
		[TestCase("")]
		[TestCase(" ")]
		public void ConstructorRejectsEmptyNames(string name)
		{
			Assert.Throws<ArgumentException>(() => new GameDataDefinitionField(name, "value"));
		}

		[Test]
		public void ConstructorKeepsValidNameAndValue()
		{
			GameDataDefinitionField field = new GameDataDefinitionField("title", "Quiet home");

			Assert.That(field.Name, Is.EqualTo("title"));
			Assert.That(field.Value, Is.EqualTo("Quiet home"));
		}
	}
}