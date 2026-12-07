using System;
using System.Collections.Generic;
using System.Linq;
using LifeSim.Editor.Content.Localization;
using NUnit.Framework;
using UnityEditor;

namespace LifeSim.Tests
{
	public sealed class GameDataLocalizationImporterTests
	{
		private static readonly string[] LocaleCodes =
		{
			"en", "ru", "uk", "zh_cn", "es", "pt_br", "de", "fr", "ja", "pl", "ko", "tr", "zh_tw"
		};

		private static readonly string[] RequiredContentKeys =
		{
			"action.sleep.name",
			"item.bed_basic.name"
		};

		[Test]
		public void ValidSourceMapsAllThirteenLocalesAndReviewedContentNames()
		{
			GameDataLocalizationImportPlan plan = CreatePlan(CreateSource("owner_reviewed_final", "owner_reviewed_final"));

			Assert.IsTrue(plan.CanApply, plan.ToText());
			Assert.AreEqual(8, plan.Entries.Count);
			Assert.AreEqual(LocaleCodes.Length, FindEntry(plan, "hud.cancel").Values.Count);
			Assert.AreEqual("zh-CN", FindValue(FindEntry(plan, "hud.cancel"), "zh-CN").LocaleCode);
			Assert.AreEqual("pt-BR", FindValue(FindEntry(plan, "hud.cancel"), "pt-BR").LocaleCode);
			Assert.IsTrue(plan.Entries.Any(entry => entry.Key == "action.sleep.name"));
			Assert.IsTrue(plan.Entries.Any(entry => entry.Key == "item.bed_basic.name"));
		}

		[Test]
		public void DuplicateKeysAndEmptyTranslationsBlockPlan()
		{
			Dictionary<string, string> source = CreateSource("owner_reviewed_final", "owner_reviewed_final", emptyRussianTranslation: true, duplicateUiKey: true);
			GameDataLocalizationImportPlan plan = CreatePlan(source);

			Assert.IsFalse(plan.CanApply);
			Assert.IsTrue(plan.Issues.Any(issue => issue.Code == "LOC005"));
			Assert.IsTrue(plan.Issues.Any(issue => issue.Code == "LOC008"));
		}

		[Test]
		public void MissingLocaleColumnBlocksPlan()
		{
			GameDataLocalizationImportPlan plan = CreatePlan(CreateSource("owner_reviewed_final", "owner_reviewed_final", missingLocaleColumn: "zh_tw"));

			Assert.IsFalse(plan.CanApply);
			Assert.IsTrue(plan.Issues.Any(issue => issue.Code == "LOC003" && issue.Message.Contains("zh_tw")));
		}

		[Test]
		public void MismatchedAndMalformedPlaceholdersBlockPlan()
		{
			GameDataLocalizationImportPlan mismatchPlan = CreatePlan(CreateSource(
				"owner_reviewed_final",
				"owner_reviewed_final",
				placeholderMismatchLocale: "ru"));
			GameDataLocalizationImportPlan malformedPlan = CreatePlan(CreateSource(
				"owner_reviewed_final",
				"owner_reviewed_final",
				malformedPlaceholderLocale: "ja"));

			Assert.IsTrue(mismatchPlan.Issues.Any(issue => issue.Code == "LOC010"));
			Assert.IsTrue(malformedPlan.Issues.Any(issue => issue.Code == "LOC009"));
		}

		[Test]
		public void UnreviewedContentStatusBlocksNamesAndRuntimeCoverage()
		{
			GameDataLocalizationImportPlan plan = CreatePlan(CreateSource("draft_ai_review_required", "owner_reviewed_final"));

			Assert.IsFalse(plan.CanApply);
			Assert.IsFalse(plan.Entries.Any(entry => entry.Key == "action.sleep.name"));
			Assert.IsTrue(plan.Issues.Any(issue => issue.Code == "LOC007" && issue.Key == "action.sleep.name"));
			Assert.IsTrue(plan.Issues.Any(issue => issue.Code == "LOC012" && issue.Key == "action.sleep.name"));
		}

		[Test]
		public void MissingRuntimeKeyBlocksPlan()
		{
			Dictionary<string, string> source = CreateSource("owner_reviewed_final", "owner_reviewed_final");
			GameDataLocalizationImportPlan plan = GameDataLocalizationImporter.CreatePlanFromTexts(
				source,
				new[] { "action.sleep.name", "item.bed_basic.name", "action.unknown.name" });

			Assert.IsFalse(plan.CanApply);
			Assert.IsTrue(plan.Issues.Any(issue => issue.Code == "LOC012" && issue.Key == "action.unknown.name"));
		}

		[Test]
		public void FingerprintIsDeterministicAndDetectsEditedValues()
		{
			GameDataLocalizationImportPlan plan = CreatePlan(CreateSource("owner_reviewed_final", "owner_reviewed_final"));
			GameDataLocalizationImportPlan repeatedPlan = CreatePlan(CreateSource("owner_reviewed_final", "owner_reviewed_final"));
			List<GameDataLocalizationEntry> editedEntries = new List<GameDataLocalizationEntry>(plan.Entries);
			GameDataLocalizationEntry original = FindEntry(plan, "hud.cancel");
			List<GameDataLocalizationValue> editedValues = new List<GameDataLocalizationValue>(original.Values);
			GameDataLocalizationValue firstValue = editedValues[0];
			editedValues[0] = new GameDataLocalizationValue(firstValue.LocaleCode, firstValue.Value + " edited", firstValue.IsSmart);
			int entryIndex = editedEntries.FindIndex(entry => entry.Key == original.Key);
			editedEntries[entryIndex] = new GameDataLocalizationEntry(original.Key, editedValues.AsReadOnly());
			string unchangedFingerprint = GameDataLocalizationFingerprint.Compute(plan.Entries);
			string editedFingerprint = GameDataLocalizationFingerprint.Compute(editedEntries);

			Assert.AreEqual(plan.ContentFingerprint, unchangedFingerprint);
			Assert.AreEqual(plan.ContentFingerprint, repeatedPlan.ContentFingerprint);
			Assert.AreNotEqual(unchangedFingerprint, editedFingerprint);
			Assert.IsTrue(GameDataLocalizationImporter.IsGeneratedTableUnmodified(unchangedFingerprint, unchangedFingerprint));
			Assert.IsFalse(GameDataLocalizationImporter.IsGeneratedTableUnmodified(unchangedFingerprint, editedFingerprint));
			Assert.IsFalse(GameDataLocalizationImporter.IsGeneratedTableUnmodified(string.Empty, unchangedFingerprint));
		}

		[Test]
		public void ProjectDryRunDoesNotChangeAssetPaths()
		{
			string[] before = AssetDatabase.GetAllAssetPaths();
			GameDataLocalizationImportPlan plan = GameDataLocalizationImporter.CreateProjectPlan();
			string[] after = AssetDatabase.GetAllAssetPaths();

			TestContext.WriteLine(plan.ToText());
			CollectionAssert.AreEquivalent(before, after);
		}

		[Test]
		public void InvalidPlanCannotBeAppliedOrCreateAssets()
		{
			GameDataLocalizationImportPlan plan = CreatePlan(CreateSource("draft_ai_review_required", "draft_ai_review_required"));
			string[] before = AssetDatabase.GetAllAssetPaths();

			Assert.Throws<InvalidOperationException>(() => GameDataLocalizationImporter.Apply(plan));
			CollectionAssert.AreEquivalent(before, AssetDatabase.GetAllAssetPaths());
		}

		private static GameDataLocalizationImportPlan CreatePlan(Dictionary<string, string> source)
		{
			return GameDataLocalizationImporter.CreatePlanFromTexts(source, RequiredContentKeys);
		}

		private static Dictionary<string, string> CreateSource(
			string actionStatus,
			string itemStatus,
			bool emptyRussianTranslation = false,
			bool duplicateUiKey = false,
			string missingLocaleColumn = null,
			string placeholderMismatchLocale = null,
			string malformedPlaceholderLocale = null)
		{
			List<string> uiHeader = new List<string> { "key" };
			List<string> actionHeader = new List<string> { "id" };
			List<string> itemHeader = new List<string> { "id" };

			foreach (string locale in LocaleCodes)
			{
				if (locale == missingLocaleColumn)
				{
					continue;
				}

				uiHeader.Add(locale);
				actionHeader.Add("name_" + locale);
				itemHeader.Add("name_" + locale);
			}

			uiHeader.Add("integration_status");
			uiHeader.Add("localization_status");
			actionHeader.Add("localization_status");
			itemHeader.Add("localization_status");

			List<string> uiRows = new List<string>();
			string[] uiKeys =
			{
				"status.approach",
				"hud.cancel",
				"msg.slot_occupied",
				"msg.approach_timeout",
				"msg.unreachable",
				"format.demo"
			};

			foreach (string key in uiKeys)
			{
				List<string> row = new List<string> { key };

				foreach (string locale in LocaleCodes)
				{
					if (locale == missingLocaleColumn)
					{
						continue;
					}

					string value = key == "format.demo" ? "Value {0}" : key + " " + locale;

					if (key == "format.demo" && locale == placeholderMismatchLocale)
					{
						value = "Value {1}";
					}

					if (key == "format.demo" && locale == malformedPlaceholderLocale)
					{
						value = "Value {0";
					}

					if (key == "hud.cancel" && locale == "ru" && emptyRussianTranslation)
					{
						value = string.Empty;
					}

					row.Add(value);
				}

				row.Add("legacy_contract");
				row.Add("draft_translation");
				uiRows.Add(ToCsvRow(row));
			}

			if (duplicateUiKey)
			{
				uiRows.Add(uiRows[1]);
			}

			return new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "UIStrings", string.Join("\n", new[] { ToCsvRow(uiHeader) }.Concat(uiRows)) },
				{ "Actions", string.Join("\n", new[]
					{
						ToCsvRow(actionHeader),
						ToCsvRow(CreateContentRow("sleep", "Sleep", actionStatus, missingLocaleColumn))
					}) },
				{ "Items", string.Join("\n", new[]
					{
						ToCsvRow(itemHeader),
						ToCsvRow(CreateContentRow("bed_basic", "Simple bed", itemStatus, missingLocaleColumn))
					}) }
			};
		}

		private static List<string> CreateContentRow(string id, string name, string status, string missingLocaleColumn)
		{
			List<string> row = new List<string> { id };

			foreach (string locale in LocaleCodes)
			{
				if (locale != missingLocaleColumn)
				{
					row.Add(name + " " + locale);
				}
			}

			row.Add(status);

			return row;
		}

		private static string ToCsvRow(IReadOnlyList<string> cells)
		{
			string[] escaped = new string[cells.Count];

			for (int index = 0; index < cells.Count; index++)
			{
				string value = cells[index] ?? string.Empty;

				if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
				{
					value = "\"" + value.Replace("\"", "\"\"") + "\"";
				}

				escaped[index] = value;
			}

			return string.Join(",", escaped);
		}

		private static GameDataLocalizationEntry FindEntry(GameDataLocalizationImportPlan plan, string key)
		{
			return plan.Entries.First(entry => entry.Key == key);
		}

		private static GameDataLocalizationValue FindValue(GameDataLocalizationEntry entry, string localeCode)
		{
			return entry.Values.First(value => value.LocaleCode == localeCode);
		}
	}
}