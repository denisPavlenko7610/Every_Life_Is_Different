using System;
using LifeSim.Gameplay.Content;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class ParameterSetTests
	{
		private static ParameterDefinition Parameter(string system, string key, decimal value)
		{
			return new ParameterDefinition(system, key, value, string.Empty, string.Empty, string.Empty, null, null, string.Empty, string.Empty);
		}

		[Test]
		public void ConstructorRejectsNullCollection()
		{
			Assert.Throws<ArgumentNullException>(() => new ParameterSet(null));
		}

		[Test]
		public void ConstructorRejectsNullEntries()
		{
			Assert.Throws<ArgumentException>(() => new ParameterSet(new ParameterDefinition[] { null }));
		}

		[Test]
		public void ConstructorRejectsDuplicateCompositeIds()
		{
			Assert.Throws<ArgumentException>(() => new ParameterSet(new[]
			{
				Parameter("needs", "start", 1m),
				Parameter("needs", "start", 2m)
			}));
		}

		[Test]
		public void TryGetUsesCompositeSystemAndKeyAndReturnsMissingResult()
		{
			ParameterDefinition first = Parameter("a", "b.c", 1m);
			ParameterDefinition second = Parameter("a.b", "c", 2m);
			ParameterSet parameters = new ParameterSet(new[] { first, second });

			Assert.That(parameters.TryGet("a", "b.c", out ParameterDefinition found), Is.True);
			Assert.That(found, Is.SameAs(first));
			Assert.That(parameters.TryGet("a.b", "c", out found), Is.True);
			Assert.That(found, Is.SameAs(second));
			Assert.That(parameters.TryGet("missing", "key", out found), Is.False);
			Assert.That(found, Is.Null);
		}
	}
}