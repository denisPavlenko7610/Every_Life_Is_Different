using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace LifeSim.Editor
{
	public sealed class EditorToolAssemblyFilter : IFilterBuildAssemblies
	{
		private const string McpPrefix = "MCPForUnity.";
		private const string PipelineAssembly = "Unity.Pipeline";
		private const string PipelinePrefix = "Unity.Pipeline.";
		private const string PipelineLibraryPrefix = "UnityPipeline.";

		public int callbackOrder => -1;

		public string[] OnFilterAssemblies(BuildOptions buildOptions, string[] assemblies)
		{
			bool isDevelopment = (buildOptions & BuildOptions.Development) != 0;
			string[] kept = Filter(assemblies, isDevelopment);

			if (kept.Length != assemblies.Length)
			{
				Debug.Log($"Editor tool assemblies left out of the player: {assemblies.Length - kept.Length}.");
			}

			return kept;
		}

		public static string[] Filter(string[] assemblies, bool isDevelopment)
		{
			List<string> kept = new List<string>(assemblies.Length);

			foreach (string assembly in assemblies)
			{
				if (!IsEditorTool(Path.GetFileNameWithoutExtension(assembly), isDevelopment))
				{
					kept.Add(assembly);
				}
			}

			return kept.ToArray();
		}

		private static bool IsEditorTool(string name, bool isDevelopment)
		{
			if (name.StartsWith(McpPrefix, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}

			return !isDevelopment
				&& (string.Equals(name, PipelineAssembly, StringComparison.OrdinalIgnoreCase)
					|| name.StartsWith(PipelinePrefix, StringComparison.OrdinalIgnoreCase)
					|| name.StartsWith(PipelineLibraryPrefix, StringComparison.OrdinalIgnoreCase));
		}
	}
}
