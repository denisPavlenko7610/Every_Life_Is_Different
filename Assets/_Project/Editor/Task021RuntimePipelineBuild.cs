using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class Task021RuntimePipelineBuild
{
	private const string RuntimePipelineDevelopmentDefine = "ENABLE_RUNTIME_PIPELINE_DEV";

	public static void Build()
	{
		NamedBuildTarget target = NamedBuildTarget.Standalone;
		string originalDefines = PlayerSettings.GetScriptingDefineSymbols(target);
		int exitCode = 1;

		try
		{
			PlayerSettings.SetScriptingDefineSymbols(target, AddDefine(originalDefines, RuntimePipelineDevelopmentDefine));

			List<string> scenes = new List<string>();
			foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
			{
				if (scene.enabled)
				{
					scenes.Add(scene.path);
				}
			}

			BuildPlayerOptions options = new BuildPlayerOptions
			{
				scenes = scenes.ToArray(),
				locationPathName = GetOutputPath(),
				target = BuildTarget.StandaloneWindows64,
				options = BuildOptions.Development
			};

			BuildReport report = BuildPipeline.BuildPlayer(options);
			if (report.summary.result == BuildResult.Succeeded)
			{
				Debug.Log($"Task 021 Runtime Pipeline Development Player build succeeded: {report.summary.totalErrors} errors, {report.summary.totalWarnings} warnings.");
				exitCode = 0;
			}
			else
			{
				Debug.LogError($"Task 021 Runtime Pipeline Development Player build failed: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalWarnings} warnings.");
			}
		}
		catch (Exception exception)
		{
			Debug.LogException(exception);
		}
		finally
		{
			PlayerSettings.SetScriptingDefineSymbols(target, originalDefines);
		}

		EditorApplication.Exit(exitCode);
	}

	private static string AddDefine(string defines, string symbol)
	{
		string[] values = defines.Split(';');
		foreach (string value in values)
		{
			if (string.Equals(value.Trim(), symbol, StringComparison.Ordinal))
			{
				return defines;
			}
		}

		return string.IsNullOrEmpty(defines) ? symbol : $"{defines};{symbol}";
	}

	private static string GetOutputPath()
	{
		string[] arguments = Environment.GetCommandLineArgs();
		for (int i = 0; i < arguments.Length - 1; i++)
		{
			if (string.Equals(arguments[i], "-buildOutput", StringComparison.Ordinal))
			{
				return Path.GetFullPath(arguments[i + 1]);
			}
		}

		throw new InvalidOperationException("Unity build did not provide -buildOutput.");
	}
}