using System;
using System.Collections.Generic;
using LifeSim.Gameplay.Actions;
using LifeSim.Gameplay.Actions.Effects;
using LifeSim.Infrastructure.Content;

namespace LifeSim.Editor.Content
{
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	internal static class StatusChecks
	{
		private const string ActionsCatalog = "Actions";
		private const string EffectsColumn = "effects";

		private static readonly IReadOnlyDictionary<string, string[]> KnownStatuses = new Dictionary<string, string[]>
		{
			{ ActionsCatalog, new[] { GameDataDefinitionLoader.ImplementedStatus, "existing_definition_unverified", "candidate_unverified" } },
			{ "Recipes", new[] { GameDataDefinitionLoader.ImplementedStatus, "draft_requires_implementation", "blocked_equipment_validation", "blocked_action_binding" } }
		};

		public static void Run(GameDataSet set, ValidationReport report)
		{
			foreach (KeyValuePair<string, string[]> known in KnownStatuses)
			{
				CheckCatalog(known.Key, set.Get(known.Key), known.Value, report);
			}
		}

		private static void CheckCatalog(string catalog, CsvTable table, string[] knownStatuses, ValidationReport report)
		{
			if (table == null || !table.HasColumn(GameDataDefinitionLoader.StatusField))
			{
				return;
			}

			foreach (CsvRow row in table.Rows)
			{
				string status = row.Get(GameDataDefinitionLoader.StatusField).Trim();

				if (Array.IndexOf(knownStatuses, status) < 0)
				{
					report.Add(
						ValidationSeverity.Warning,
						"GD050",
						table.Name,
						row.Line,
						GameDataDefinitionLoader.StatusField,
						"Unknown status '" + status + "'; the row stays a draft and cannot start",
						"Use one of: " + string.Join(", ", knownStatuses));

					continue;
				}

				string effectHint = row.Get(EffectsColumn);

				if (catalog == ActionsCatalog && status == GameDataDefinitionLoader.ImplementedStatus
					&& !ActionEffectParser.IsSupported(effectHint)
					&& !SocialActionHandler.SupportsDefinition(row.Get("id"), effectHint)
					&& !HouseholdActionHandler.SupportsStateDefinition(row.Get("id"), effectHint))
				{
					report.Add(
						ValidationSeverity.Error,
						"GD051",
						table.Name,
						row.Line,
						EffectsColumn,
						"'" + row.Get("id") + "' is implemented but its effects '" + effectHint + "' have no handler",
						"Implement the effect handler first or keep the row a draft");
				}
			}
		}
	}
}
