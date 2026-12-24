using System.Collections.Generic;
using System.IO;
using LifeSim.Editor.Content;
using NUnit.Framework;

namespace LifeSim.Tests
{
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
	public sealed class GameDataValidatorTests
	{
		private const string ValidGuid = "4ea05d6c2fbbb844394ef5ec9cd0718b";
		private const string RealGameDataFolder = "Docs/Docs/GameData";

		private static string Csv(params string[] lines)
		{
			return string.Join("\n", lines) + "\n";
		}

		internal static Dictionary<string, string> Baseline()
		{
			return new Dictionary<string, string>
			{
				{ "Items", Csv("id,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,bed,180,1,0,1,2,floor,sleep,demo") },
				{ "Food", Csv("id,kind,price,hunger,edition", "bread,ingredient,3,10,demo", "toast,meal,4,30,demo") },
				{ "Recipes", Csv("id,ingredients,output,skill_min,minutes,equipment,edition", "make_toast,bread:1,toast:1,0,5,bed_basic,demo") },
				{ "Actions", Csv("id,minutes,effects,edition", "sleep,480,energy:+85,demo", "cook,0,recipe_defined,demo") },
				{ "SocialActions", Csv("id,minutes,edition", "chat,15,demo") },
				{ "Careers", Csv("id,skill,level_min,pay_hour,shift_hours,days_per_week,edition", "waiter,communication,0,16,8,5,demo") },
				{ "Projects", Csv("id,skill,skill_min,pay_min,pay_max,edition", "remote_data,communication,0,65,100,full") },
				{ "Skills", Csv("id,level_min,level_max,edition", "communication,0,10,demo") },
				{ "Traits", Csv("id,conflicts,edition", "ambitious,laid_back,demo", "laid_back,ambitious,demo") },
				{ "Values", Csv("id,edition", "security,demo") },
				{ "Interests", Csv("id,edition", "music,demo") },
				{ "Housing", Csv("id,weekly_rent,purchase_price,capacity,edition", "studio,300,20000,1,demo") },
				{ "Goals", Csv("id,value,edition", "get_job,security,demo") },
				{ "Trends", Csv("id,edition", "coffee,demo") },
				{ "EventRules", Csv("id,fact_type,visibility,edition", "rule.job,job_started,public,demo") },
				{ "Emotions", Csv("id,edition", "joy,demo") },
				{ "DialogueTemplates", Csv("id,intent,arguments,edition", "dialogue.greet.01,greet,name,demo") },
				{ "NewsTemplates", Csv("id,fact_type,visibility,arguments,edition", "news.job.01,job_started,public,employer,demo") },
				{ "StartingConditions", Csv("id,cash,edition", "standard,500,demo") },
				{ "Names", Csv("id,given,family,group", "name.001,Alex,,given", "family.001,,Morgan,family") },
				{ "BusinessTypes", Csv("id,staff_min,staff_max,edition", "cafe,2,5,full") },
				{ "Parameters", Csv("system,key,value", "needs,start,75") },
				{ "AssetBindings", Csv("logical_id,prefab_guid,license_record,status,definition_catalog,edition", "bed_basic,,,UNVERIFIED,Items.csv,demo", "bread,,,UNVERIFIED,Food.csv,demo", "toast,,,UNVERIFIED,Food.csv,demo") },
				{ "Clothing", Csv("id,slot,price,edition", "tshirt,top,20,demo") },
				{ "Employers", Csv("id,edition", "cafe_co,full") },
				{ "Services", Csv("id,price,edition", "haircut,20,demo") },
				{ "Activities", Csv("id,min_people,max_people,edition", "dinner,2,4,demo") }
			};
		}

		private static readonly string[] Locales = { "en", "ru", "uk", "zh_cn", "es", "pt_br", "de", "fr", "ja", "pl", "ko", "tr", "zh_tw" };

		private static readonly Dictionary<string, KeyValuePair<string, string[]>> TextOwners = new Dictionary<string, KeyValuePair<string, string[]>>
		{
			{ "Items", new KeyValuePair<string, string[]>("item", new[] { "name", "description" }) },
			{ "Food", new KeyValuePair<string, string[]>("food", new[] { "name", "description" }) },
			{ "Recipes", new KeyValuePair<string, string[]>("recipe", new[] { "name" }) },
			{ "Actions", new KeyValuePair<string, string[]>("action", new[] { "name" }) },
			{ "SocialActions", new KeyValuePair<string, string[]>("social", new[] { "name" }) },
			{ "Careers", new KeyValuePair<string, string[]>("career", new[] { "name", "description" }) },
			{ "Projects", new KeyValuePair<string, string[]>("project", new[] { "name", "description" }) },
			{ "Skills", new KeyValuePair<string, string[]>("skill", new[] { "name", "description" }) },
			{ "Traits", new KeyValuePair<string, string[]>("trait", new[] { "name", "description" }) },
			{ "Values", new KeyValuePair<string, string[]>("value", new[] { "name", "description" }) },
			{ "Interests", new KeyValuePair<string, string[]>("interest", new[] { "name" }) },
			{ "Housing", new KeyValuePair<string, string[]>("housing", new[] { "name", "description" }) },
			{ "Goals", new KeyValuePair<string, string[]>("goal", new[] { "name" }) },
			{ "Trends", new KeyValuePair<string, string[]>("trend", new[] { "name" }) },
			{ "EventRules", new KeyValuePair<string, string[]>("event_rule", new[] { "name" }) },
			{ "Emotions", new KeyValuePair<string, string[]>("emotion", new[] { "name" }) },
			{ "DialogueTemplates", new KeyValuePair<string, string[]>("dialogue", new[] { "text" }) },
			{ "NewsTemplates", new KeyValuePair<string, string[]>("news", new[] { "title", "body" }) },
			{ "StartingConditions", new KeyValuePair<string, string[]>("start", new[] { "name" }) },
			{ "Names", new KeyValuePair<string, string[]>("name_pool", new[] { "name" }) },
			{ "BusinessTypes", new KeyValuePair<string, string[]>("business", new[] { "name" }) },
			{ "Parameters", new KeyValuePair<string, string[]>("parameter", new[] { "name" }) },
			{ "AssetBindings", new KeyValuePair<string, string[]>("asset", new[] { "name" }) },
			{ "Clothing", new KeyValuePair<string, string[]>("clothing", new[] { "name" }) },
			{ "Employers", new KeyValuePair<string, string[]>("employer", new[] { "name" }) },
			{ "Services", new KeyValuePair<string, string[]>("service", new[] { "name" }) },
			{ "Activities", new KeyValuePair<string, string[]>("activity", new[] { "name" }) }
		};

		private static readonly Dictionary<string, string> TextOverrides = new Dictionary<string, string>
		{
			{ "dialogue.dialogue.greet.01.text", "Hi {name}!" },
			{ "news.news.job.01.body", "{employer} hires" },
			{ "hud.day", "Day {day}" }
		};

		private static string TextRow(string key)
		{
			string value = TextOverrides.TryGetValue(key, out string overridden) ? overridden : "Text " + key;

			return key + string.Concat(System.Linq.Enumerable.Repeat("," + value, Locales.Length));
		}

		internal static string TextHeader()
		{
			return "key," + string.Join(",", Locales);
		}

		internal static Dictionary<string, string> BaselineTexts(Dictionary<string, string> data)
		{
			Dictionary<string, string> texts = new Dictionary<string, string>();

			foreach (KeyValuePair<string, KeyValuePair<string, string[]>> owner in TextOwners)
			{
				if (!data.TryGetValue(owner.Key, out string csv))
				{
					continue;
				}

				List<string> lines = new List<string> { TextHeader() };

				foreach (CsvRow row in CsvTable.Parse(owner.Key + ".csv", csv).Rows)
				{
					string id = row.Get("id");

					if (owner.Key == "Parameters")
					{
						id = row.Get("system") + "." + row.Get("key");
					}
					else if (owner.Key == "AssetBindings")
					{
						id = row.Get("definition_catalog").Replace(".csv", string.Empty).ToLowerInvariant() + "." + row.Get("logical_id");
					}

					foreach (string field in owner.Value.Value)
					{
						lines.Add(TextRow(owner.Value.Key + "." + id + "." + field));
					}
				}

				texts[owner.Key] = Csv(lines.ToArray());
			}

			texts["UIStrings"] = Csv(TextHeader(), TextRow("hud.day"));

			return texts;
		}

		private static ValidationReport Validate(Dictionary<string, string> data, GameDataValidationOptions options = null)
		{
			return GameDataValidator.Validate(GameDataSet.FromTexts(data, BaselineTexts(data), null), options);
		}

		private static ValidationReport ValidateTexts(string catalog, string text)
		{
			Dictionary<string, string> data = Baseline();
			Dictionary<string, string> texts = BaselineTexts(data);
			texts[catalog] = text;

			return GameDataValidator.Validate(GameDataSet.FromTexts(data, texts, null), null);
		}

		private static ValidationReport ValidateWith(string catalog, string text, GameDataValidationOptions options = null)
		{
			Dictionary<string, string> data = Baseline();
			data[catalog] = text;

			return Validate(data, options);
		}

		private static ValidationFinding Single(ValidationReport report, string rule)
		{
			ValidationFinding found = null;

			foreach (ValidationFinding finding in report.Findings)
			{
				if (finding.Rule == rule)
				{
					Assert.IsNull(found, "Rule " + rule + " reported more than once");
					found = finding;
				}
			}

			Assert.IsNotNull(found, "Rule " + rule + " was not reported");

			return found;
		}

		[Test]
		public void Baseline_HasNoFindings()
		{
			ValidationReport report = Validate(Baseline());

			Assert.AreEqual(0, report.Findings.Count, report.ToText(0));
			Assert.IsFalse(report.HasErrors);
		}

		[Test]
		public void MissingCatalog_IsError()
		{
			Dictionary<string, string> data = Baseline();
			data.Remove("Items");

			ValidationFinding finding = Single(Validate(data), "GD001");

			Assert.AreEqual(ValidationSeverity.Error, finding.Severity);
			Assert.AreEqual("Items.csv", finding.File);
		}

		[Test]
		public void UnknownCatalog_IsWarning()
		{
			Dictionary<string, string> data = Baseline();
			data["Mystery"] = Csv("id", "x");

			Assert.AreEqual(ValidationSeverity.Warning, Single(Validate(data), "GD002").Severity);
		}

		[Test]
		public void RowWithWrongFieldCount_IsReportedWithLine()
		{
			ValidationReport report = ValidateWith("Skills", Csv("id,level_min,level_max,edition", "communication,0,10,demo", "broken,0,10"));
			ValidationFinding finding = Single(report, "GD003");

			Assert.AreEqual("Skills.csv", finding.File);
			Assert.AreEqual(3, finding.Line);
		}

		[Test]
		public void UnclosedQuote_IsReported()
		{
			ValidationReport report = ValidateWith("Skills", "id,name_en,name_ru,level_min,level_max,edition\ncommunication,\"Comm,Общение,0,10,demo\n");

			Assert.IsTrue(report.CountOf("GD003") >= 1);
		}

		[Test]
		public void QuotedFieldsWithCommaAndNewline_AreParsedAsOneCell()
		{
			CsvTable table = CsvTable.Parse("T.csv", "﻿id,text\r\na,\"x, y\"\r\nb,\"two\nlines\"\r\nc,plain\r\n");

			Assert.AreEqual(3, table.Rows.Count);
			Assert.AreEqual("x, y", table.Rows[0].Get("text"));
			Assert.AreEqual("two\nlines", table.Rows[1].Get("text"));
			Assert.AreEqual(5, table.Rows[2].Line);
			Assert.AreEqual(0, table.Issues.Count);
		}

		[Test]
		public void MissingRequiredColumn_IsError()
		{
			ValidationFinding finding = Single(ValidateWith("Skills", Csv("id,level_min,level_max", "communication,0,10")), "GD004");

			Assert.AreEqual("edition", finding.Field);
		}

		[Test]
		public void EmptyRequiredValue_IsErrorWithLineAndField()
		{
			ValidationFinding finding = Single(ValidateWith("Clothing", Csv("id,slot,price,edition", "tshirt,,20,demo")), "GD005");

			Assert.AreEqual(2, finding.Line);
			Assert.AreEqual("slot", finding.Field);
			Assert.IsNotEmpty(finding.Suggestion);
		}

		[Test]
		public void DuplicateId_IsErrorOnSecondRow()
		{
			ValidationFinding finding = Single(ValidateWith("Skills", Csv("id,level_min,level_max,edition", "communication,0,10,demo", "communication,0,10,demo")), "GD006");

			Assert.AreEqual(3, finding.Line);
		}

		[Test]
		public void DuplicateParameterKey_UsesBothColumns()
		{
			ValidationReport report = ValidateWith("Parameters", Csv("system,key,value", "needs,start,75", "needs,critical,15", "needs,start,80"));

			Assert.AreEqual(4, Single(report, "GD006").Line);
		}

		[Test]
		public void IdWithUppercaseOrSpaces_IsError()
		{
			Assert.AreEqual("id", Single(ValidateWith("Skills", Csv("id,level_min,level_max,edition", "Bad Id,0,10,demo")), "GD007").Field);
		}

		[Test]
		public void UnknownEdition_IsError()
		{
			Assert.AreEqual("edition", Single(ValidateWith("Skills", Csv("id,level_min,level_max,edition", "communication,0,10,both")), "GD008").Field);
		}

		[Test]
		public void NegativePrice_IsOutOfRange()
		{
			ValidationReport report = ValidateWith("Items", Csv("id,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,bed,-5,1,0,1,2,floor,sleep,demo"));

			Assert.AreEqual("price", Single(report, "GD011").Field);
		}

		[Test]
		public void QualityOutsideOneToThree_IsOutOfRange()
		{
			ValidationReport report = ValidateWith("Items", Csv("id,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,bed,180,4,0,1,2,floor,sleep,demo"));

			Assert.AreEqual("quality", Single(report, "GD011").Field);
		}

		[Test]
		public void ComfortAboveTwenty_IsOutOfRange()
		{
			ValidationReport report = ValidateWith("Items", Csv("id,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,bed,180,1,21,1,2,floor,sleep,demo"));

			Assert.AreEqual("comfort", Single(report, "GD011").Field);
		}

		[Test]
		public void NumberWithCommaDecimal_IsNotANumber()
		{
			ValidationReport report = ValidateWith("Items", Csv("id,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,bed,\"1,5\",1,0,1,2,floor,sleep,demo"));

			Assert.AreEqual("price", Single(report, "GD010").Field);
		}

		[Test]
		public void FractionalWholeNumber_IsError()
		{
			ValidationReport report = ValidateWith("Housing", Csv("id,weekly_rent,purchase_price,capacity,edition", "studio,300,20000,1.5,demo"));

			Assert.AreEqual("capacity", Single(report, "GD011").Field);
		}

		[Test]
		public void PayMinAbovePayMax_IsError()
		{
			ValidationReport report = ValidateWith("Projects", Csv("id,skill,skill_min,pay_min,pay_max,edition", "remote_data,communication,0,200,100,full"));

			Assert.AreEqual(2, Single(report, "GD012").Line);
		}

		[Test]
		public void ZeroMinutesWithoutDerivedMarker_IsWarning()
		{
			ValidationFinding finding = Single(ValidateWith("Actions", Csv("id,minutes,effects,edition", "sleep,480,energy:+85,demo", "cook,0,energy:+1,demo")), "GD013");

			Assert.AreEqual(ValidationSeverity.Warning, finding.Severity);
			Assert.AreEqual(3, finding.Line);
		}

		[Test]
		public void ImplementedActionWithoutAHandler_IsError()
		{
			ValidationReport report = ValidateWith("Actions", Csv("id,minutes,effects,edition,implementation_status", "sleep,480,energy:+85,demo,implemented", "flirt,20,social_command,demo,implemented", "greet,5,social_command,demo,candidate_unverified"));

			ValidationFinding finding = Single(report, "GD051");

			Assert.AreEqual(ValidationSeverity.Error, finding.Severity);
			Assert.AreEqual(3, finding.Line);
			Assert.AreEqual("effects", finding.Field);
			StringAssert.Contains("flirt", finding.Message);
		}

		[Test]
		public void ImplementedSocialCommandWithMatchingHandler_IsAllowed()
		{
			ValidationReport report = ValidateWith(
				"Actions",
				Csv(
					"id,minutes,effects,edition,implementation_status",
					"introduce,10,new_contact_if_accepted,demo,implemented",
					"invite,5,invitation_command,demo,implemented",
					"help,5,agreement_command,demo,implemented",
					"apologize,5,social_command,demo,implemented",
					"flirt,10,consent_gated_social,demo,implemented",
					"send_message,5,message_command,demo,implemented"));

			Assert.AreEqual(0, report.CountOf("GD051"));
		}

		[Test]
		public void UnknownImplementationStatus_IsWarningAndKeepsTheRowDraft()
		{
			ValidationReport report = ValidateWith("Recipes", Csv("id,ingredients,output,skill_min,minutes,edition,implementation_status", "make_salad,tomato:1,salad:1,0,15,demo,implmented", "make_soup,tomato:1,salad:1,0,15,demo,draft_requires_implementation"));

			ValidationFinding finding = Single(report, "GD050");

			Assert.AreEqual(ValidationSeverity.Warning, finding.Severity);
			Assert.AreEqual(2, finding.Line);
			Assert.AreEqual("implementation_status", finding.Field);
			StringAssert.Contains("implmented", finding.Message);
		}

		[Test]
		public void ItemActionThatDoesNotExist_IsReferenceError()
		{
			ValidationReport report = ValidateWith("Items", Csv("id,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,bed,180,1,0,1,2,floor,sleep;nap,demo"));

			ValidationFinding finding = Single(report, "GD020");

			Assert.AreEqual("actions", finding.Field);
			StringAssert.Contains("nap", finding.Message);
		}

		[Test]
		public void CommaAsListSeparator_IsReported()
		{
			ValidationReport report = ValidateWith("Items", Csv("id,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,bed,180,1,0,1,2,floor,\"sleep,nap\",demo"));

			Assert.AreEqual("actions", Single(report, "GD021").Field);
		}

		[Test]
		public void RecipeIngredientWithoutQuantity_IsError()
		{
			ValidationReport report = ValidateWith("Recipes", Csv("id,ingredients,output,skill_min,minutes,equipment,edition", "make_toast,bread,toast:1,0,5,bed_basic,demo"));

			Assert.AreEqual("ingredients", Single(report, "GD022").Field);
		}

		[Test]
		public void RecipeOutputThatIsNotFood_IsReferenceError()
		{
			ValidationReport report = ValidateWith("Recipes", Csv("id,ingredients,output,skill_min,minutes,equipment,edition", "make_toast,bread:1,ghost:1,0,5,bed_basic,demo"));

			Assert.AreEqual("output", Single(report, "GD020").Field);
		}

		[Test]
		public void RecipeEquipmentThatIsNotAnItem_IsReferenceError()
		{
			ValidationReport report = ValidateWith("Recipes", Csv("id,ingredients,output,skill_min,minutes,equipment,edition", "make_toast,bread:1,toast:1,0,5,oven_missing,demo"));

			Assert.AreEqual("equipment", Single(report, "GD020").Field);
		}

		[Test]
		public void CareerSkillAndGoalValue_MustExist()
		{
			Assert.AreEqual("skill", Single(ValidateWith("Careers", Csv("id,skill,level_min,pay_hour,shift_hours,days_per_week,edition", "waiter,nothing,0,16,8,5,demo")), "GD020").Field);
			Assert.AreEqual("value", Single(ValidateWith("Goals", Csv("id,value,edition", "get_job,nothing,demo")), "GD020").Field);
		}

		[Test]
		public void DemoItemWithFullOnlyAction_IsAllowedBecauseAvailabilityIsFilteredByEdition()
		{
			Dictionary<string, string> data = Baseline();
			data["Actions"] = Csv("id,minutes,effects,edition", "sleep,480,energy:+85,full", "cook,0,recipe_defined,demo");
			ValidationReport report = Validate(data);

			Assert.AreEqual(0, report.CountOf("GD024"));
			Assert.IsFalse(report.HasErrors);
		}

		[Test]
		public void DemoRecipeWithFullOnlyFood_IsWarning()
		{
			Dictionary<string, string> data = Baseline();
			data["Food"] = Csv(
				"id,kind,price,hunger,edition",
				"bread,ingredient,3,10,full",
				"toast,meal,4,30,demo");
			ValidationReport report = Validate(data);

			Assert.AreEqual(ValidationSeverity.Warning, Single(report, "GD024").Severity);
			Assert.AreEqual("ingredients", Single(report, "GD024").Field);
		}

		[Test]
		public void FullItemWithFullOnlyAction_IsNotReported()
		{
			Dictionary<string, string> data = Baseline();
			data["Actions"] = Csv("id,minutes,effects,edition", "sleep,480,energy:+85,full", "cook,0,recipe_defined,demo");
			data["Items"] = Csv("id,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,bed,180,1,0,1,2,floor,sleep,full");
			data["Recipes"] = Csv("id,ingredients,output,skill_min,minutes,equipment,edition", "make_toast,bread:1,toast:1,0,5,bed_basic,full");
			data["AssetBindings"] = Csv("logical_id,prefab_guid,license_record,status,definition_catalog,edition", "bed_basic,,,UNVERIFIED,Items.csv,full", "bread,,,UNVERIFIED,Food.csv,demo", "toast,,,UNVERIFIED,Food.csv,demo");

			Assert.AreEqual(0, Validate(data).CountOf("GD024"));
		}

		[Test]
		public void TraitConflictWithoutReverse_IsError()
		{
			ValidationReport report = ValidateWith("Traits", Csv("id,conflicts,edition", "ambitious,laid_back,demo", "laid_back,,demo"));
			ValidationFinding finding = Single(report, "GD023");

			Assert.AreEqual(2, finding.Line);
		}

		[Test]
		public void AdditionalTraitConflict_CompletesSymmetricPair()
		{
			ValidationReport report = ValidateWith("Traits", Csv(
				"id,conflicts,additional_conflicts,edition",
				"adventurous,,cautious,demo",
				"cautious,adventurous,,demo"));

			Assert.IsFalse(report.HasErrors, report.ToText(0));
		}

		[Test]
		public void UnknownAdditionalTraitConflict_IsError()
		{
			ValidationReport report = ValidateWith("Traits", Csv(
				"id,conflicts,additional_conflicts,edition",
				"adventurous,,missing_trait,demo"));

			Assert.AreEqual("additional_conflicts", Single(report, "GD020").Field);
		}

		private static string UiRow(string key, string english, string other)
		{
			string[] cells = new string[Locales.Length];

			for (int index = 0; index < Locales.Length; index++)
			{
				cells[index] = index == 0 ? english : other;
			}

			return key + "," + string.Join(",", cells);
		}

		[Test]
		public void PlaceholdersThatDifferBetweenLanguages_AreError()
		{
			ValidationReport report = ValidateTexts("UIStrings", Csv(TextHeader(), UiRow("hud.day", "Day {day}", "День {number}")));

			Assert.AreEqual(12, report.CountOf("GD031"));
		}

		[Test]
		public void MalformedPlaceholder_IsError()
		{
			Assert.AreEqual(13, ValidateTexts("UIStrings", Csv(TextHeader(), UiRow("hud.day", "Day {day", "Day {day"))).CountOf("GD030"));
			Assert.AreEqual(13, ValidateTexts("UIStrings", Csv(TextHeader(), UiRow("hud.day", "Day {1}", "Day {1}"))).CountOf("GD030"));
		}

		[Test]
		public void UndeclaredDialogueArgument_IsError()
		{
			ValidationReport report = ValidateWith("DialogueTemplates", Csv("id,intent,arguments,edition", "dialogue.greet.01,greet,,demo"));

			Assert.AreEqual("arguments", Single(report, "GD032").Field);
		}

		[Test]
		public void UnusedDeclaredArgument_IsInfoOnly()
		{
			ValidationReport report = ValidateWith("DialogueTemplates", Csv("id,intent,arguments,edition", "dialogue.greet.01,greet,name;mood,demo"));

			Assert.AreEqual(ValidationSeverity.Info, Single(report, "GD033").Severity);
			Assert.IsFalse(report.HasErrors);
		}

		[Test]
		public void MissingTextFile_IsError()
		{
			Dictionary<string, string> data = Baseline();
			Dictionary<string, string> texts = BaselineTexts(data);
			texts.Remove("Items");

			ValidationFinding finding = Single(GameDataValidator.Validate(GameDataSet.FromTexts(data, texts, null), null), "GD040");

			Assert.AreEqual(ValidationSeverity.Error, finding.Severity);
			Assert.AreEqual("Texts/Items.csv", finding.File);
		}

		[Test]
		public void MissingLocaleColumn_IsError()
		{
			ValidationReport report = ValidateTexts("UIStrings", Csv("key,en,ru", "hud.day,Day {day},День {day}"));

			Assert.AreEqual(11, report.CountOf("GD041"));
		}

		[Test]
		public void MissingTextKey_IsErrorOnTheDataRow()
		{
			ValidationFinding finding = Single(ValidateTexts("Recipes", Csv(TextHeader())), "GD042");

			Assert.AreEqual("Recipes.csv", finding.File);
			Assert.AreEqual(2, finding.Line);
			Assert.AreEqual("name", finding.Field);
		}

		[Test]
		public void EmptyTranslation_IsErrorForThatLocale()
		{
			string row = "item.bed_basic.name,Bed,Кровать,,ліжко,Cama,Cama,Bett,Lit,ベッド,Łóżko,침대,Yatak,床";
			ValidationReport report = ValidateTexts("Items", Csv(TextHeader(), row, TextRow("item.bed_basic.description")));
			ValidationFinding finding = Single(report, "GD043");

			Assert.AreEqual("uk", finding.Field);
		}

		[Test]
		public void TextWithoutDataRow_IsWarning()
		{
			ValidationReport report = ValidateTexts("Skills", Csv(TextHeader(), TextRow("skill.communication.name"), TextRow("skill.communication.description"), TextRow("skill.ghost.name")));
			ValidationFinding finding = Single(report, "GD044");

			Assert.AreEqual(ValidationSeverity.Warning, finding.Severity);
			Assert.IsFalse(report.HasErrors);
		}

		[Test]
		public void RepeatedTextKey_IsError()
		{
			ValidationReport report = ValidateTexts("UIStrings", Csv(TextHeader(), TextRow("hud.day"), TextRow("hud.day")));

			Assert.AreEqual(1, report.CountOf("GD045"));
		}

		[Test]
		public void UnknownTextFile_IsWarning()
		{
			Dictionary<string, string> data = Baseline();
			Dictionary<string, string> texts = BaselineTexts(data);
			texts["Mystery"] = Csv(TextHeader(), TextRow("x.y"));

			Assert.AreEqual(ValidationSeverity.Warning, Single(GameDataValidator.Validate(GameDataSet.FromTexts(data, texts, null), null), "GD046").Severity);
		}

		[Test]
		public void NewsBodyPlaceholderMismatch_IsError()
		{
			string row = "news.news.job.01.body,{employer} hires,hires,{employer} hires,{employer} hires,{employer} hires,{employer} hires,{employer} hires,{employer} hires,{employer} hires,{employer} hires,{employer} hires,{employer} hires,{employer} hires";
			ValidationReport report = ValidateTexts("NewsTemplates", Csv(TextHeader(), TextRow("news.news.job.01.title"), row));

			Assert.AreEqual("ru", Single(report, "GD031").Field);
		}

		[Test]
		public void ItemWithoutBinding_IsError()
		{
			ValidationReport report = ValidateWith("AssetBindings", Csv("logical_id,prefab_guid,license_record,status,definition_catalog,edition", "bed_basic,,,UNVERIFIED,Items.csv,demo", "bread,,,UNVERIFIED,Food.csv,demo"));
			ValidationFinding finding = Single(report, "GD040");

			Assert.AreEqual("Food.csv", finding.File);
			StringAssert.Contains("toast", finding.Message);
		}

		[Test]
		public void BindingWithoutDefinition_IsError()
		{
			ValidationReport report = ValidateWith("AssetBindings", Csv("logical_id,prefab_guid,license_record,status,definition_catalog,edition", "bed_basic,,,UNVERIFIED,Items.csv,demo", "bread,,,UNVERIFIED,Food.csv,demo", "toast,,,UNVERIFIED,Food.csv,demo", "ghost,,,UNVERIFIED,Items.csv,demo"));

			Assert.AreEqual(5, Single(report, "GD041").Line);
		}

		[Test]
		public void BindingDeclaredInWrongCatalog_IsError()
		{
			ValidationReport report = ValidateWith("AssetBindings", Csv("logical_id,prefab_guid,license_record,status,definition_catalog,edition", "bed_basic,,,UNVERIFIED,Food.csv,demo", "bread,,,UNVERIFIED,Food.csv,demo", "toast,,,UNVERIFIED,Food.csv,demo"));

			Assert.AreEqual("definition_catalog", Single(report, "GD042").Field);
		}

		[Test]
		public void SameIdInDifferentDefinitionCatalogs_IsValid()
		{
			Dictionary<string, string> data = Baseline();
			data["Items"] = Csv(
				"id,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition",
				"bed_basic,bed,180,1,0,1,2,floor,sleep,demo",
				"backpack,decor,55,1,0,0.32,0.2,floor,,full");
			data["Clothing"] = Csv("id,slot,price,edition", "backpack,accessory,55,full");
			data["AssetBindings"] = Csv(
				"logical_id,prefab_guid,license_record,status,definition_catalog,edition",
				"bed_basic,,,UNVERIFIED,Items.csv,demo",
				"bread,,,UNVERIFIED,Food.csv,demo",
				"toast,,,UNVERIFIED,Food.csv,demo",
				"backpack,,,UNVERIFIED,Items.csv,full",
				"backpack,,,UNVERIFIED,Clothing.csv,full");

			ValidationReport report = Validate(data);

			Assert.IsFalse(report.HasErrors, report.ToText(0));
		}

		[Test]
		public void DuplicateBindingInSameDefinitionCatalog_IsError()
		{
			ValidationReport report = ValidateWith("AssetBindings", Csv(
				"logical_id,prefab_guid,license_record,status,definition_catalog,edition",
				"bed_basic,,,UNVERIFIED,Items.csv,demo",
				"bed_basic,,,UNVERIFIED,Items.csv,demo",
				"bread,,,UNVERIFIED,Food.csv,demo",
				"toast,,,UNVERIFIED,Food.csv,demo"));

			ValidationFinding finding = Single(report, "GD006");

			Assert.AreEqual("definition_catalog+logical_id", finding.Field);
		}

		[Test]
		public void VerifiedBindingWithoutGuidOrLicense_IsError()
		{
			ValidationReport report = ValidateWith("AssetBindings", Csv("logical_id,prefab_guid,license_record,status,definition_catalog,edition", "bed_basic,,,VERIFIED,Items.csv,demo", "bread,,,UNVERIFIED,Food.csv,demo", "toast,,,UNVERIFIED,Food.csv,demo"));

			Assert.AreEqual("status", Single(report, "GD044").Field);
		}

		[Test]
		public void MalformedGuid_IsError()
		{
			ValidationReport report = ValidateWith("AssetBindings", Csv("logical_id,prefab_guid,license_record,status,definition_catalog,edition", "bed_basic,NOT-A-GUID,CC0,VERIFIED,Items.csv,demo", "bread,,,UNVERIFIED,Food.csv,demo", "toast,,,UNVERIFIED,Food.csv,demo"));

			Assert.AreEqual("prefab_guid", Single(report, "GD045").Field);
		}

		[Test]
		public void VerifiedGuidMissingFromProject_IsErrorWhenResolverIsGiven()
		{
			string text = Csv("logical_id,prefab_guid,license_record,status,definition_catalog,edition", "bed_basic," + ValidGuid + ",CC0,VERIFIED,Items.csv,demo", "bread,,,UNVERIFIED,Food.csv,demo", "toast,,,UNVERIFIED,Food.csv,demo");
			GameDataValidationOptions missing = new GameDataValidationOptions { GuidExists = guid => false };
			GameDataValidationOptions present = new GameDataValidationOptions { GuidExists = guid => guid == ValidGuid };

			Assert.AreEqual(1, ValidateWith("AssetBindings", text, missing).CountOf("GD046"));
			Assert.AreEqual(0, ValidateWith("AssetBindings", text, present).Findings.Count);
			Assert.AreEqual(0, ValidateWith("AssetBindings", text).Findings.Count);
		}

		[Test]
		public void UnverifiedBindingWithGuid_IsWarning()
		{
			ValidationReport report = ValidateWith("AssetBindings", Csv("logical_id,prefab_guid,license_record,status,definition_catalog,edition", "bed_basic," + ValidGuid + ",,UNVERIFIED,Items.csv,demo", "bread,,,UNVERIFIED,Food.csv,demo", "toast,,,UNVERIFIED,Food.csv,demo"));

			Assert.AreEqual(ValidationSeverity.Warning, Single(report, "GD047").Severity);
		}

		[Test]
		public void UnknownBindingStatus_IsWarning()
		{
			ValidationReport report = ValidateWith("AssetBindings", Csv("logical_id,prefab_guid,license_record,status,definition_catalog,edition", "bed_basic,,,MODEL_AUDITED,Items.csv,demo", "bread,,,UNVERIFIED,Food.csv,demo", "toast,,,UNVERIFIED,Food.csv,demo"));

			Assert.AreEqual(ValidationSeverity.Warning, Single(report, "GD043").Severity);
		}

		[Test]
		public void BindingEditionDifferentFromDefinition_IsWarning()
		{
			ValidationReport report = ValidateWith("AssetBindings", Csv("logical_id,prefab_guid,license_record,status,definition_catalog,edition", "bed_basic,,,UNVERIFIED,Items.csv,full", "bread,,,UNVERIFIED,Food.csv,demo", "toast,,,UNVERIFIED,Food.csv,demo"));

			Assert.AreEqual(ValidationSeverity.Warning, Single(report, "GD048").Severity);
			Assert.IsFalse(report.HasErrors);
		}

		[Test]
		public void NamesRow_NeedsTheColumnOfItsGroup()
		{
			ValidationReport report = ValidateWith("Names", Csv("id,given,family,group", "name.001,,,given", "family.001,,Morgan,other"));

			Assert.AreEqual("given", Single(report, "GD005").Field);
			Assert.AreEqual("group", Single(report, "GD014").Field);
		}

		[Test]
		public void CatalogIndexCountMismatch_IsInfo()
		{
			GameDataSet set = GameDataSet.FromTexts(Baseline(), "| Items.csv | 63 |\n| Food.csv | 2 |\n");
			ValidationReport report = GameDataValidator.Validate(set, null);
			ValidationFinding finding = Single(report, "GD009");

			Assert.AreEqual(ValidationSeverity.Info, finding.Severity);
			Assert.AreEqual("Items.csv", finding.Field);
		}

		[Test]
		public void ReportText_ListsSeverityRuleFileLineFieldAndSuggestion()
		{
			ValidationReport report = ValidateWith("Clothing", Csv("id,slot,price,edition", "tshirt,,20,demo"));
			string text = report.ToText(0);

			StringAssert.Contains("ERROR GD005 Clothing.csv:2 [slot]", text);
			StringAssert.Contains("-> Fill the field", text);
			StringAssert.Contains("GD005: 1", text);
		}

		[Test]
		public void ReportText_LimitsDetailsPerRule()
		{
			ValidationReport report = ValidateWith("Clothing", Csv("id,slot,price,edition", "a,,20,demo", "b,,20,demo", "c,,20,demo"));
			string text = report.ToText(1);

			StringAssert.Contains("2 more in the full report", text);
			Assert.AreEqual(3, report.CountOf("GD005"));
		}

		[Test]
		public void Validation_DoesNotModifyTheSourceFiles()
		{
			string directory = Path.Combine(Path.GetTempPath(), "lifesim_gamedata_" + System.Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(directory);

			try
			{
				Dictionary<string, string> baseline = Baseline();
				Directory.CreateDirectory(Path.Combine(directory, "Texts"));

				foreach (KeyValuePair<string, string> pair in baseline)
				{
					File.WriteAllText(Path.Combine(directory, pair.Key + ".csv"), pair.Value);
				}

				foreach (KeyValuePair<string, string> pair in BaselineTexts(baseline))
				{
					File.WriteAllText(Path.Combine(directory, "Texts", pair.Key + ".csv"), pair.Value);
				}

				string before = string.Join("|", Directory.GetFiles(directory));
				long stamp = new FileInfo(Path.Combine(directory, "Items.csv")).LastWriteTimeUtc.Ticks;
				ValidationReport report = GameDataValidator.Validate(GameDataSet.LoadFromDirectory(directory), null);

				Assert.AreEqual(0, report.Findings.Count, report.ToText(0));
				Assert.AreEqual(before, string.Join("|", Directory.GetFiles(directory)));
				Assert.AreEqual(stamp, new FileInfo(Path.Combine(directory, "Items.csv")).LastWriteTimeUtc.Ticks);
			}
			finally
			{
				Directory.Delete(directory, true);
			}
		}

		[Test]
		public void RealGameData_HasAllCatalogsAndParses()
		{
			string directory = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", RealGameDataFolder));

			if (!Directory.Exists(directory))
			{
				Assert.Ignore("GameData folder is not present: " + directory);
			}

			ValidationReport report = GameDataValidator.Validate(GameDataSet.LoadFromDirectory(directory), null);

			Assert.AreEqual(0, report.CountOf("GD001"), report.ToText(5));
			Assert.AreEqual(0, report.CountOf("GD003"), report.ToText(5));
			Assert.AreEqual(0, report.CountOf("GD004"), report.ToText(5));
			Assert.AreEqual(0, report.CountOf("GD030"), report.ToText(5));
			Assert.AreEqual(0, report.CountOf("GD031"), report.ToText(5));
			Assert.AreEqual(0, report.CountOf("GD040"), report.ToText(5));
			Assert.AreEqual(0, report.CountOf("GD041"), report.ToText(5));
			Assert.AreEqual(0, report.CountOf("GD042"), report.ToText(5));
			Assert.AreEqual(0, report.CountOf("GD043"), report.ToText(5));
			Assert.AreEqual(0, report.CountOf("GD044"), report.ToText(5));
			Assert.AreEqual(0, report.CountOf("GD045"), report.ToText(5));
		}
	}
}
