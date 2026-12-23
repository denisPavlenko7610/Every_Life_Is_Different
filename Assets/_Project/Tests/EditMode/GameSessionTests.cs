using System;
using LifeSim.Application.Session;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.AI;
using LifeSim.Gameplay.Content;
using LifeSim.Gameplay.World;
using NUnit.Framework;

namespace LifeSim.Tests
{
	public sealed class GameSessionTests
	{
		private const string PlayerActorId = "actor.player";
		private const string PlayerAccountId = "account.player";
		private const long Seed = 12345;
		private const string GeneratorVersion = "generator.test";
		private const string ContentVersion = "content.test";
		private const string BuildVersion = "build.test";
		private const string SaveId = "save.test";

		private static GameDataCatalog CreateCatalog()
		{
			ParameterDefinition[] parameters =
			{
				NeedParameter("hunger_decay", 3m),
				NeedParameter("energy_decay", 4m),
				NeedParameter("hygiene_decay", 2.5m),
				NeedParameter("social_decay", 2m),
				NeedParameter("fun_decay", 2.5m),
				NeedParameter("warning_threshold", 30m),
				NeedParameter("critical_threshold", 15m),
				NeedParameter("initial_value", 75m),
				new ParameterDefinition("economy", "minor_units_per_unit", 100m, "minor_units/unit", "PROPOSED_NOT_MEASURED", "int", null, null, "both", "legacy_contract"),
				new ParameterDefinition("economy", "start_cash", 500m, "units", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "legacy_contract")
			};

			return new GameDataCatalog(
				new ItemDefinition[0],
				new FoodDefinition[0],
				new RecipeDefinition[0],
				new ActionDefinition[0],
				parameters);
		}

		private static ParameterDefinition NeedParameter(string key, decimal value)
		{
			return new ParameterDefinition("needs", key, value, "points", "PROPOSED_NOT_MEASURED", "decimal", null, null, "both", "legacy_contract");
		}

		private static GameSessionSettings CreateSettings(long seed = Seed)
		{
			return new GameSessionSettings(PlayerActorId, PlayerAccountId, 8, GameEdition.Full, 60, seed: seed);
		}

		private static SaveMetadata CreateMetadata(long seed)
		{
			return new SaveMetadata(seed, GeneratorVersion, ContentVersion, BuildVersion, SaveId, "Test life");
		}

		[Test]
		public void StartNewWithRouteProviderRejectsNullSettingsAndCatalog()
		{
			GameDataCatalog catalog = CreateCatalog();

			Assert.Throws<ArgumentNullException>(() => GameSession.StartNewWithRouteProvider(null, catalog, null));
			Assert.Throws<ArgumentNullException>(() => GameSession.StartNewWithRouteProvider(CreateSettings(), null, null));
		}

		[Test]
		public void Settings_IsNpcActorMatchesConfiguredNpcIds()
		{
			GameSessionSettings settings = new GameSessionSettings(
				PlayerActorId,
				PlayerAccountId,
				8,
				GameEdition.Full,
				60,
				Seed,
				new[] { "actor.npc" },
				new NpcUtilityWeights(1m, 1m, 1m, 1m, 1m, 1m, 1m, 1m, 1m));

			Assert.That(settings.IsNpcActor("actor.npc"), Is.True);
			Assert.That(settings.IsNpcActor(PlayerActorId), Is.False);
			Assert.That(settings.IsNpcActor("actor.missing"), Is.False);
			Assert.That(settings.IsNpcActor(null), Is.False);
		}

		[Test]
		public void CaptureSnapshotRequiresMetadataWithMatchingSeed()
		{
			using (GameSession session = GameSession.StartNewWithRouteProvider(CreateSettings(), CreateCatalog(), null))
			{
				Assert.Throws<ArgumentNullException>(() => session.CaptureSnapshot(null));
				Assert.Throws<ArgumentException>(() => session.CaptureSnapshot(CreateMetadata(Seed + 1)));
				Assert.That(session.CaptureSnapshot(CreateMetadata(Seed)), Is.Not.Null);
			}
		}
	}
}