using System;
using System.IO;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.Content
{
	public static class GameDataValidationCommands
	{
		public const string MenuPath = "LifeSim/Content/Validate GameData";
		public const string DefaultDirectory = "Docs/Docs/GameData";
		public const string ReportPath = "Library/LifeSim/GameDataValidation.txt";

		private const string DirectoryArgument = "-gameDataDirectory";
		private const int DetailsPerRuleInSummary = 20;
		private const int FailureExitCode = 1;

		[MenuItem(MenuPath)]
		private static void ValidateFromMenu()
		{
			string summary = Run(null, out ValidationReport report);

			if (report.HasErrors)
			{
				Debug.LogWarning(summary);
			}
			else
			{
				Debug.Log(summary);
			}
		}

		[CliCommand("content", "validate_gamedata", "Validate the GameData CSV catalogs (read only); fails when any error is found", Effect = CommandEffect.Idempotent)]
		public static string ValidateFromCli([CliArg("directory", "GameData folder, relative to the project root; default Docs/Docs/GameData")] string directory = "")
		{
			string summary = Run(directory, out ValidationReport report);

			if (report.HasErrors)
			{
				throw new InvalidOperationException(summary);
			}

			return summary;
		}

		public static void ValidateInBatchMode()
		{
			string summary = Run(ReadDirectoryArgument(), out ValidationReport report);
			Console.WriteLine(summary);
			EditorApplication.Exit(report.HasErrors ? FailureExitCode : 0);
		}

		public static string Run(string directory, out ValidationReport report)
		{
			string projectRoot = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
			string resolved = Path.GetFullPath(Path.Combine(projectRoot, string.IsNullOrEmpty(directory) ? DefaultDirectory : directory));

			if (!Directory.Exists(resolved))
			{
				report = new ValidationReport();
				report.Add(ValidationSeverity.Error, "GD001", resolved, 0, null, "GameData folder does not exist", "Pass an existing folder");

				return report.ToText(0);
			}

			GameDataValidationOptions options = new GameDataValidationOptions();
			options.GuidExists = guid => !string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid));
			report = GameDataValidator.Validate(GameDataSet.LoadFromDirectory(resolved), options);

			string fullPath = Path.Combine(projectRoot, ReportPath);
			Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
			File.WriteAllText(fullPath, report.ToText(0));

			return report.ToText(DetailsPerRuleInSummary) + "Full report: " + ReportPath + Environment.NewLine;
		}

		private static string ReadDirectoryArgument()
		{
			string[] arguments = Environment.GetCommandLineArgs();

			for (int index = 0; index < arguments.Length - 1; index++)
			{
				if (arguments[index] == DirectoryArgument)
				{
					return arguments[index + 1];
				}
			}

			return null;
		}
	}
}
