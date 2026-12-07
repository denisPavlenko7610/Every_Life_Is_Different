using System.Collections.Generic;
using System.IO;
using LifeSim.Editor.Content;
using NUnit.Framework;

namespace LifeSim.Tests
{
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
				{ "Items", Csv("id,name_en,name_ru,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,Bed,Кровать,bed,180,1,0,1,2,floor,sleep,demo") },
				{ "Food", Csv("id,name_en,name_ru,kind,price,hunger,edition", "bread,Bread,Хлеб,ingredient,3,10,demo", "toast,Toast,Тост,meal,4,30,demo") },
				{ "Recipes", Csv("id,name_en,name_ru,ingredients,output,skill_min,minutes,equipment,edition", "make_toast,Toast,Тост,bread:1,toast:1,0,5,bed_basic,demo") },
				{ "Actions", Csv("id,name_en,name_ru,minutes,effects,edition", "sleep,Sleep,Спать,480,energy:+85,demo", "cook,Cook,Готовить,0,recipe_defined,demo") },
				{ "SocialActions", Csv("id,name_en,name_ru,minutes,edition", "chat,Chat,Беседа,15,demo") },
				{ "Careers", Csv("id,name_en,name_ru,skill,level_min,pay_hour,shift_hours,days_per_week,edition", "waiter,Waiter,Официант,communication,0,16,8,5,demo") },
				{ "Projects", Csv("id,name_en,name_ru,skill,skill_min,pay_min,pay_max,edition", "remote_data,Data,Данные,communication,0,65,100,full") },
				{ "Skills", Csv("id,name_en,name_ru,level_min,level_max,edition", "communication,Communication,Общение,0,10,demo") },
				{ "Traits", Csv("id,name_en,name_ru,conflicts,edition", "ambitious,Ambitious,Амбициозный,laid_back,demo", "laid_back,Laid back,Спокойный,ambitious,demo") },
				{ "Values", Csv("id,name_en,name_ru,edition", "security,Security,Безопасность,demo") },
				{ "Interests", Csv("id,name_en,name_ru,edition", "music,Music,Музыка,demo") },
				{ "Housing", Csv("id,name_en,name_ru,weekly_rent,purchase_price,capacity,edition", "studio,Studio,Студия,300,20000,1,demo") },
				{ "Goals", Csv("id,name_en,name_ru,value,edition", "get_job,Get a job,Работа,security,demo") },
				{ "Trends", Csv("id,name_en,name_ru,edition", "coffee,Coffee,Кофе,demo") },
				{ "EventRules", Csv("id,fact_type,visibility,edition", "rule.job,job_started,public,demo") },
				{ "Emotions", Csv("id,name_en,name_ru,edition", "joy,Joy,Радость,demo") },
				{ "DialogueTemplates", Csv("id,intent,arguments,en,ru,edition", "dialogue.greet.01,greet,name,Hi {name}!,Привет {name}!,demo") },
				{ "NewsTemplates", Csv("id,fact_type,visibility,arguments,title_en,title_ru,body_en,body_ru,edition", "news.job.01,job_started,public,employer,Job,Работа,{employer} hires,{employer} нанимает,demo") },
				{ "UIStrings", Csv("key,en,ru", "hud.day,Day {day},День {day}") },
				{ "StartingConditions", Csv("id,name_en,name_ru,cash,edition", "standard,Standard,Обычный,500,demo") },
				{ "Names", Csv("id,given,family,group", "name.001,Alex,,given", "family.001,,Morgan,family") },
				{ "BusinessTypes", Csv("id,name_en,name_ru,staff_min,staff_max,edition", "cafe,Cafe,Кафе,2,5,full") },
				{ "Parameters", Csv("system,key,value", "needs,start,75") },
				{ "AssetBindings", Csv("logical_id,prefab_guid,license_record,status,definition_catalog,edition", "bed_basic,,,UNVERIFIED,Items.csv,demo", "bread,,,UNVERIFIED,Food.csv,demo", "toast,,,UNVERIFIED,Food.csv,demo") },
				{ "Clothing", Csv("id,name_en,name_ru,slot,price,edition", "tshirt,T-shirt,Футболка,top,20,demo") },
				{ "Employers", Csv("id,name_en,name_ru,edition", "cafe_co,Cafe Co,Кафе Ко,full") },
				{ "Services", Csv("id,name_en,name_ru,price,edition", "haircut,Haircut,Стрижка,20,demo") },
				{ "Activities", Csv("id,name_en,name_ru,min_people,max_people,edition", "dinner,Dinner,Ужин,2,4,demo") }
			};
		}

		private static ValidationReport Validate(Dictionary<string, string> data, GameDataValidationOptions options = null)
		{
			return GameDataValidator.Validate(GameDataSet.FromTexts(data, null), options);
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
			ValidationReport report = ValidateWith("Skills", Csv("id,name_en,name_ru,level_min,level_max,edition", "communication,Communication,Общение,0,10,demo", "broken,Broken,Сломан,0,10"));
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
			ValidationFinding finding = Single(ValidateWith("Skills", Csv("id,name_en,name_ru,level_min,level_max", "communication,Communication,Общение,0,10")), "GD004");

			Assert.AreEqual("edition", finding.Field);
		}

		[Test]
		public void EmptyRequiredValue_IsErrorWithLineAndField()
		{
			ValidationFinding finding = Single(ValidateWith("Skills", Csv("id,name_en,name_ru,level_min,level_max,edition", "communication,,Общение,0,10,demo")), "GD005");

			Assert.AreEqual(2, finding.Line);
			Assert.AreEqual("name_en", finding.Field);
			Assert.IsNotEmpty(finding.Suggestion);
		}

		[Test]
		public void DuplicateId_IsErrorOnSecondRow()
		{
			ValidationFinding finding = Single(ValidateWith("Skills", Csv("id,name_en,name_ru,level_min,level_max,edition", "communication,A,А,0,10,demo", "communication,B,Б,0,10,demo")), "GD006");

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
			Assert.AreEqual("id", Single(ValidateWith("Skills", Csv("id,name_en,name_ru,level_min,level_max,edition", "Bad Id,A,А,0,10,demo")), "GD007").Field);
		}

		[Test]
		public void UnknownEdition_IsError()
		{
			Assert.AreEqual("edition", Single(ValidateWith("Skills", Csv("id,name_en,name_ru,level_min,level_max,edition", "communication,A,А,0,10,both")), "GD008").Field);
		}

		[Test]
		public void NegativePrice_IsOutOfRange()
		{
			ValidationReport report = ValidateWith("Items", Csv("id,name_en,name_ru,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,Bed,Кровать,bed,-5,1,0,1,2,floor,sleep,demo"));

			Assert.AreEqual("price", Single(report, "GD011").Field);
		}

		[Test]
		public void QualityOutsideOneToThree_IsOutOfRange()
		{
			ValidationReport report = ValidateWith("Items", Csv("id,name_en,name_ru,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,Bed,Кровать,bed,180,4,0,1,2,floor,sleep,demo"));

			Assert.AreEqual("quality", Single(report, "GD011").Field);
		}

		[Test]
		public void ComfortAboveTwenty_IsOutOfRange()
		{
			ValidationReport report = ValidateWith("Items", Csv("id,name_en,name_ru,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,Bed,Кровать,bed,180,1,21,1,2,floor,sleep,demo"));

			Assert.AreEqual("comfort", Single(report, "GD011").Field);
		}

		[Test]
		public void NumberWithCommaDecimal_IsNotANumber()
		{
			ValidationReport report = ValidateWith("Items", Csv("id,name_en,name_ru,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,Bed,Кровать,bed,\"1,5\",1,0,1,2,floor,sleep,demo"));

			Assert.AreEqual("price", Single(report, "GD010").Field);
		}

		[Test]
		public void FractionalWholeNumber_IsError()
		{
			ValidationReport report = ValidateWith("Housing", Csv("id,name_en,name_ru,weekly_rent,purchase_price,capacity,edition", "studio,Studio,Студия,300,20000,1.5,demo"));

			Assert.AreEqual("capacity", Single(report, "GD011").Field);
		}

		[Test]
		public void PayMinAbovePayMax_IsError()
		{
			ValidationReport report = ValidateWith("Projects", Csv("id,name_en,name_ru,skill,skill_min,pay_min,pay_max,edition", "remote_data,Data,Данные,communication,0,200,100,full"));

			Assert.AreEqual(2, Single(report, "GD012").Line);
		}

		[Test]
		public void ZeroMinutesWithoutDerivedMarker_IsWarning()
		{
			ValidationFinding finding = Single(ValidateWith("Actions", Csv("id,name_en,name_ru,minutes,effects,edition", "sleep,Sleep,Спать,480,energy:+85,demo", "cook,Cook,Готовить,0,energy:+1,demo")), "GD013");

			Assert.AreEqual(ValidationSeverity.Warning, finding.Severity);
			Assert.AreEqual(3, finding.Line);
		}

		[Test]
		public void ItemActionThatDoesNotExist_IsReferenceError()
		{
			ValidationReport report = ValidateWith("Items", Csv("id,name_en,name_ru,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,Bed,Кровать,bed,180,1,0,1,2,floor,sleep;nap,demo"));

			ValidationFinding finding = Single(report, "GD020");

			Assert.AreEqual("actions", finding.Field);
			StringAssert.Contains("nap", finding.Message);
		}

		[Test]
		public void CommaAsListSeparator_IsReported()
		{
			ValidationReport report = ValidateWith("Items", Csv("id,name_en,name_ru,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,Bed,Кровать,bed,180,1,0,1,2,floor,\"sleep,nap\",demo"));

			Assert.AreEqual("actions", Single(report, "GD021").Field);
		}

		[Test]
		public void RecipeIngredientWithoutQuantity_IsError()
		{
			ValidationReport report = ValidateWith("Recipes", Csv("id,name_en,name_ru,ingredients,output,skill_min,minutes,equipment,edition", "make_toast,Toast,Тост,bread,toast:1,0,5,bed_basic,demo"));

			Assert.AreEqual("ingredients", Single(report, "GD022").Field);
		}

		[Test]
		public void RecipeOutputThatIsNotFood_IsReferenceError()
		{
			ValidationReport report = ValidateWith("Recipes", Csv("id,name_en,name_ru,ingredients,output,skill_min,minutes,equipment,edition", "make_toast,Toast,Тост,bread:1,ghost:1,0,5,bed_basic,demo"));

			Assert.AreEqual("output", Single(report, "GD020").Field);
		}

		[Test]
		public void RecipeEquipmentThatIsNotAnItem_IsReferenceError()
		{
			ValidationReport report = ValidateWith("Recipes", Csv("id,name_en,name_ru,ingredients,output,skill_min,minutes,equipment,edition", "make_toast,Toast,Тост,bread:1,toast:1,0,5,oven_missing,demo"));

			Assert.AreEqual("equipment", Single(report, "GD020").Field);
		}

		[Test]
		public void CareerSkillAndGoalValue_MustExist()
		{
			Assert.AreEqual("skill", Single(ValidateWith("Careers", Csv("id,name_en,name_ru,skill,level_min,pay_hour,shift_hours,days_per_week,edition", "waiter,Waiter,Официант,nothing,0,16,8,5,demo")), "GD020").Field);
			Assert.AreEqual("value", Single(ValidateWith("Goals", Csv("id,name_en,name_ru,value,edition", "get_job,Get a job,Работа,nothing,demo")), "GD020").Field);
		}

		[Test]
		public void DemoItemWithFullOnlyAction_IsAllowedBecauseAvailabilityIsFilteredByEdition()
		{
			Dictionary<string, string> data = Baseline();
			data["Actions"] = Csv("id,name_en,name_ru,minutes,effects,edition", "sleep,Sleep,Спать,480,energy:+85,full", "cook,Cook,Готовить,0,recipe_defined,demo");
			ValidationReport report = Validate(data);

			Assert.AreEqual(0, report.CountOf("GD024"));
			Assert.IsFalse(report.HasErrors);
		}

		[Test]
		public void DemoRecipeWithFullOnlyFood_IsWarning()
		{
			Dictionary<string, string> data = Baseline();
			data["Food"] = Csv(
				"id,name_en,name_ru,kind,price,hunger,edition",
				"bread,Bread,Хлеб,ingredient,3,10,full",
				"toast,Toast,Тост,meal,4,30,demo");
			ValidationReport report = Validate(data);

			Assert.AreEqual(ValidationSeverity.Warning, Single(report, "GD024").Severity);
			Assert.AreEqual("ingredients", Single(report, "GD024").Field);
		}

		[Test]
		public void FullItemWithFullOnlyAction_IsNotReported()
		{
			Dictionary<string, string> data = Baseline();
			data["Actions"] = Csv("id,name_en,name_ru,minutes,effects,edition", "sleep,Sleep,Спать,480,energy:+85,full", "cook,Cook,Готовить,0,recipe_defined,demo");
			data["Items"] = Csv("id,name_en,name_ru,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition", "bed_basic,Bed,Кровать,bed,180,1,0,1,2,floor,sleep,full");
			data["Recipes"] = Csv("id,name_en,name_ru,ingredients,output,skill_min,minutes,equipment,edition", "make_toast,Toast,Тост,bread:1,toast:1,0,5,bed_basic,full");
			data["AssetBindings"] = Csv("logical_id,prefab_guid,license_record,status,definition_catalog,edition", "bed_basic,,,UNVERIFIED,Items.csv,full", "bread,,,UNVERIFIED,Food.csv,demo", "toast,,,UNVERIFIED,Food.csv,demo");

			Assert.AreEqual(0, Validate(data).CountOf("GD024"));
		}

		[Test]
		public void TraitConflictWithoutReverse_IsError()
		{
			ValidationReport report = ValidateWith("Traits", Csv("id,name_en,name_ru,conflicts,edition", "ambitious,Ambitious,Амбициозный,laid_back,demo", "laid_back,Laid back,Спокойный,,demo"));
			ValidationFinding finding = Single(report, "GD023");

			Assert.AreEqual(2, finding.Line);
		}

		[Test]
		public void AdditionalTraitConflict_CompletesSymmetricPair()
		{
			ValidationReport report = ValidateWith("Traits", Csv(
				"id,name_en,name_ru,conflicts,additional_conflicts,edition",
				"adventurous,Adventurous,Авантюрный,,cautious,demo",
				"cautious,Cautious,Осторожный,adventurous,,demo"));

			Assert.IsFalse(report.HasErrors, report.ToText(0));
		}

		[Test]
		public void UnknownAdditionalTraitConflict_IsError()
		{
			ValidationReport report = ValidateWith("Traits", Csv(
				"id,name_en,name_ru,conflicts,additional_conflicts,edition",
				"adventurous,Adventurous,Авантюрный,,missing_trait,demo"));

			Assert.AreEqual("additional_conflicts", Single(report, "GD020").Field);
		}

		[Test]
		public void PlaceholdersThatDifferBetweenLanguages_AreError()
		{
			ValidationReport report = ValidateWith("UIStrings", Csv("key,en,ru", "hud.day,Day {day},День {number}"));

			Assert.AreEqual("ru", Single(report, "GD031").Field);
		}

		[Test]
		public void MalformedPlaceholder_IsError()
		{
			Assert.AreEqual(1, ValidateWith("UIStrings", Csv("key,en,ru", "hud.day,Day {day,День {day}")).CountOf("GD030"));
			Assert.AreEqual(2, ValidateWith("UIStrings", Csv("key,en,ru", "hud.day,Day {1},День {1}")).CountOf("GD030"));
		}

		[Test]
		public void UndeclaredDialogueArgument_IsError()
		{
			ValidationReport report = ValidateWith("DialogueTemplates", Csv("id,intent,arguments,en,ru,edition", "dialogue.greet.01,greet,,Hi {name}!,Привет {name}!,demo"));

			Assert.AreEqual("arguments", Single(report, "GD032").Field);
		}

		[Test]
		public void UnusedDeclaredArgument_IsInfoOnly()
		{
			ValidationReport report = ValidateWith("DialogueTemplates", Csv("id,intent,arguments,en,ru,edition", "dialogue.greet.01,greet,name;mood,Hi {name}!,Привет {name}!,demo"));

			Assert.AreEqual(ValidationSeverity.Info, Single(report, "GD033").Severity);
			Assert.IsFalse(report.HasErrors);
		}

		[Test]
		public void NewsBodyPlaceholderMismatch_IsError()
		{
			ValidationReport report = ValidateWith("NewsTemplates", Csv("id,fact_type,visibility,arguments,title_en,title_ru,body_en,body_ru,edition", "news.job.01,job_started,public,employer,Job,Работа,{employer} hires,hires,demo"));

			Assert.AreEqual("body_ru", Single(report, "GD031").Field);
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
				"id,name_en,name_ru,category,price,quality,comfort,footprint_w_m,footprint_d_m,placement,actions,edition",
				"bed_basic,Bed,Кровать,bed,180,1,0,1,2,floor,sleep,demo",
				"backpack,Backpack,Рюкзак,decor,55,1,0,0.32,0.2,floor,,full");
			data["Clothing"] = Csv("id,name_en,name_ru,slot,price,edition", "backpack,Backpack,Рюкзак,accessory,55,full");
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
			ValidationReport report = ValidateWith("Skills", Csv("id,name_en,name_ru,level_min,level_max,edition", "communication,,Общение,0,10,demo"));
			string text = report.ToText(0);

			StringAssert.Contains("ERROR GD005 Skills.csv:2 [name_en]", text);
			StringAssert.Contains("-> Fill the field", text);
			StringAssert.Contains("GD005: 1", text);
		}

		[Test]
		public void ReportText_LimitsDetailsPerRule()
		{
			ValidationReport report = ValidateWith("Skills", Csv("id,name_en,name_ru,level_min,level_max,edition", "a,,А,0,10,demo", "b,,Б,0,10,demo", "c,,В,0,10,demo"));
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
				foreach (KeyValuePair<string, string> pair in Baseline())
				{
					File.WriteAllText(Path.Combine(directory, pair.Key + ".csv"), pair.Value);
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
		}
	}
}
