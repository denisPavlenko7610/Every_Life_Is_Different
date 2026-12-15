using System;
using System.IO;
using LifeSim.Gameplay.Content;
using LifeSim.Infrastructure.Content;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEngine;

namespace LifeSim.Editor.Simulation
{
	public static class HeadlessSimulationCommands
	{
		private const string MenuPath = "LifeSim/Simulation/Run Headless Scenario...";

		[MenuItem(MenuPath)]
		private static void RunFromMenu()
		{
			string projectRoot = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
			string scenarioPath = EditorUtility.OpenFilePanel("Run headless scenario", Path.Combine(projectRoot, "Tools"), "json");

			if (string.IsNullOrWhiteSpace(scenarioPath))
			{
				return;
			}

			try
			{
				Debug.Log(RunScenarioFile(scenarioPath));
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
			}
		}

		[CliCommand("simulation", "run_headless", "Run a scene-free simulation scenario and return a JSON report", Effect = CommandEffect.Idempotent)]
		public static string RunFromCli([CliArg("scenario", "Scenario JSON file; relative paths resolve from the project root")] string scenarioPath)
		{
			return RunScenarioFile(scenarioPath);
		}

		private static string RunScenarioFile(string scenarioPath)
		{
			if (string.IsNullOrWhiteSpace(scenarioPath))
			{
				throw new ArgumentException("Scenario path must not be empty.", nameof(scenarioPath));
			}

			string projectRoot = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
			string resolvedScenarioPath = Path.GetFullPath(Path.IsPathRooted(scenarioPath)
				? scenarioPath
				: Path.Combine(projectRoot, scenarioPath));

			if (!File.Exists(resolvedScenarioPath))
			{
				throw new FileNotFoundException("Headless scenario file was not found.", resolvedScenarioPath);
			}

			HeadlessSimulationScenario scenario = JsonUtility.FromJson<HeadlessSimulationScenario>(File.ReadAllText(resolvedScenarioPath));

			if (scenario == null || string.IsNullOrWhiteSpace(scenario.DefinitionsAssetPath))
			{
				throw new InvalidOperationException("Scenario must contain a GameData definitions asset path.");
			}

			GameDataDefinitionsAsset definitions = AssetDatabase.LoadAssetAtPath<GameDataDefinitionsAsset>(scenario.DefinitionsAssetPath);

			if (definitions == null)
			{
				throw new InvalidOperationException("GameData definitions asset could not be loaded: " + scenario.DefinitionsAssetPath);
			}

			GameDataCatalog catalog = GameDataDefinitionLoader.Load(definitions);
			HeadlessSimulationVersionInfo versions = new HeadlessSimulationVersionInfo(
				PlayerSettings.bundleVersion,
				UnityEngine.Application.unityVersion,
				definitions.CurrentFingerprint);
			HeadlessSimulationRunReport report = HeadlessSimulationRunner.Run(scenario, catalog, versions);

			return JsonUtility.ToJson(report, true);
		}
	}
}